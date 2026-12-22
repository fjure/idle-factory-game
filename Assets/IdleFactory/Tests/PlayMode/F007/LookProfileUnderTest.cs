using System;
using System.Collections.Generic;
using IdleFactory.Unity.Bootstrap;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// A look-profile source for tests (T652). It holds the project's profile assets (editor) and selects the one the run asked for. It is test-only: it lives in the PlayMode test assembly, which no build includes.
    /// </summary>
    internal sealed class TestLookSource : ILookProfileSource
    {
        private readonly Dictionary<string, LookProfile> held = new Dictionary<string, LookProfile>(StringComparer.Ordinal);

        public string Selected { get; set; } = string.Empty;

        public bool IsReady => true;

        public string SelectedProfileId => Selected;

        public event Action Changed;

        public TestLookSource Hold(LookProfile profile)
        {
            held[profile.Id] = profile;
            return this;
        }

        public bool TryGetProfile(string id, out LookProfile profile) => held.TryGetValue(id ?? string.Empty, out profile);

        public void Select(string id)
        {
            Selected = id;
            Changed?.Invoke();
        }
    }

    /// <summary>
    /// The look profile under test (T652, UX-8, FR-001): the profile the run requests through <see cref="EnvironmentVariable"/> (set by <c>scripts/test-unity.ps1 -LookProfile F006|F007-A|F007-B|F007-C</c>; unset means the shipped F006
    /// and nothing is installed). <see cref="Apply"/> resolves it through the real <see cref="LookProfileResolver"/> from the project's profile assets, makes the lattice pitch of the resolved profile the active one (the seam the
    /// bootstrap uses for its world rebuild) and installs the source as the bootstrap's default look source. It throws, and so fails the test that triggered it, when the requested profile is unknown, not found, invalid or not the
    /// active one: there is never a fallback to F006.
    /// </summary>
    internal static class LookProfileUnderTest
    {
        public const string EnvironmentVariable = "IDLEFACTORY_TEST_LOOK_PROFILE";
        public const string ProfileFolder = "Assets/IdleFactory/Art/F007/Profiles/";
        public const string LogMarker = "LOOK_PROFILE_UNDER_TEST";

        private static bool announced;
        private static IdleFactory.Tests.PlayMode.F006.DeckTestRig sceneCatalogRig;
        private static ILookProfileSource previousSource;
        private static LayoutPitch? previousPitch;

        /// <summary>The requested id, or null when the run does not request one.</summary>
        public static string Requested
        {
            get
            {
                var value = Environment.GetEnvironmentVariable(EnvironmentVariable);
                return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            }
        }

        /// <summary>The resolver of the applied profile, or null when nothing is applied.</summary>
        public static LookProfileResolver Resolver { get; private set; }

        /// <summary>The id of the profile that is active now, or null when nothing is applied.</summary>
        public static string ActiveId => Resolver?.Active?.Id;

        public static bool IsApplied => Resolver != null;

        public static string FileOf(string id)
        {
            if (Array.IndexOf(LookProfile.KnownIds, id) < 0 || id == LookProfile.ProductionId)
            {
                throw new InvalidOperationException("T652: '" + id + "' is not a look the tests can request (F006, F007-A, F007-B or F007-C).");
            }

            return ProfileFolder + id + ".asset";
        }

        /// <summary>Resolves <paramref name="id"/> through the real resolver and makes it the active look of the tests. Throws when it does not become active.</summary>
        public static void Apply(string id)
        {
            Release();
            var source = new TestLookSource();
            LookProfile shipped = null;
#if UNITY_EDITOR
            shipped = AssetDatabase.LoadAssetAtPath<LookProfile>(FileOf(LookProfile.F006Id));
            foreach (var known in LookProfile.KnownIds)
            {
                if (known == LookProfile.F006Id || known == LookProfile.ProductionId)
                {
                    continue;
                }

                var path = FileOf(known);
                var asset = AssetDatabase.LoadAssetAtPath<LookProfile>(path);
                if (asset != null)
                {
                    source.Hold(asset);
                }
            }
#endif
            if (shipped == null)
            {
                throw new InvalidOperationException("T652: the shipped F006 profile asset was not found at " + FileOf(LookProfile.F006Id) + " (the look-profile fixture needs the editor assets).");
            }

            if (!string.Equals(id, LookProfile.F006Id, StringComparison.Ordinal))
            {
                if (!source.TryGetProfile(id, out _))
                {
                    throw new InvalidOperationException("T652: the requested look profile '" + id + "' has no asset at " + FileOf(id) + ". The run does not fall back to F006.");
                }

                source.Select(id);
            }

            // The shipped F006 profile draws from the catalog the bootstrap scene serializes; the fixture stands in for it with the F006 test catalog (a prototype profile brings its own catalog).
            sceneCatalogRig = new IdleFactory.Tests.PlayMode.F006.DeckTestRig();
            var resolver = new LookProfileResolver(shipped, sceneCatalogRig.Catalog(), source, true, line => Debug.Log("T652 resolver: " + line));
            if (!resolver.Resolve())
            {
                resolver.Dispose();
                throw new InvalidOperationException("T652: the requested look profile '" + id + "' is invalid: " + resolver.Error);
            }

            if (!string.Equals(resolver.Active.Id, id, StringComparison.Ordinal))
            {
                resolver.Dispose();
                throw new InvalidOperationException("T652: the requested look profile '" + id + "' is not the active one (" + resolver.Active.Id + " is).");
            }

            previousSource = CoreGameFoundationBootstrap.DefaultLookProfileSource;
            previousPitch = LatticeLayoutBuilder.ActivePitch;
            CoreGameFoundationBootstrap.DefaultLookProfileSource = source;
            // F006 keeps the shipped composition untouched (the bootstrap does the same for the shipped default); another look brings its own lattice pitch.
            LatticeLayoutBuilder.UsePitch(string.Equals(id, LookProfile.F006Id, StringComparison.Ordinal) ? (LayoutPitch?)null : resolver.LayoutPitch);
            Resolver = resolver;
            if (!announced)
            {
                announced = true;
                Debug.Log(LogMarker + " active=" + resolver.Active.Id + " pixelsPerUnit=" + resolver.ArtPixelsPerCell + " pitchWorld=" + resolver.LayoutPitch.PitchWorld);
            }
        }

        /// <summary>Puts back what <see cref="Apply"/> replaced.</summary>
        public static void Release()
        {
            sceneCatalogRig?.Dispose();
            sceneCatalogRig = null;
            if (Resolver == null)
            {
                return;
            }

            Resolver.Dispose();
            Resolver = null;
            CoreGameFoundationBootstrap.DefaultLookProfileSource = previousSource;
            LatticeLayoutBuilder.UsePitch(previousPitch);
            previousSource = null;
            previousPitch = null;
        }

        /// <summary>Asserts that the requested profile is the active one now (T652: a run under a profile must fail, never fall back).</summary>
        public static void AssertActive(string id)
        {
            Assert.That(Resolver, Is.Not.Null, "no look profile is applied (is " + EnvironmentVariable + " set?)");
            Assert.That(Resolver.Active, Is.Not.Null, Resolver.Error);
            Assert.That(Resolver.Active.Id, Is.EqualTo(id), "the active look profile is not the requested one");
            if (string.Equals(id, LookProfile.F006Id, StringComparison.Ordinal))
            {
                Assert.That(LatticeLayoutBuilder.ActivePitch.HasValue, Is.False, "F006 uses the shipped composition");
            }
            else
            {
                Assert.That(LatticeLayoutBuilder.ActivePitch.HasValue, Is.True, "a prototype look brings its lattice pitch");
                Assert.That(LatticeLayoutBuilder.ActivePitch.Value.Equals(Resolver.Active.LayoutPitch), Is.True, "the active lattice pitch is the one of the requested profile");
            }
        }
    }
}

/// <summary>
/// T652: the look part of the one assembly-wide set-up fixture, <see cref="LifecyclePlatformTestDefault"/>, which calls it. It must not be a second SetUpFixture: the runner executes only one fixture of the global namespace, and the second one
/// silently switched the lifecycle default off for every lifecycle, offline and session-log test. When the run requests a profile (<see cref="IdleFactory.Tests.PlayMode.F007.LookProfileUnderTest.EnvironmentVariable"/>, set by
/// <c>scripts/test-unity.ps1 -LookProfile</c>) it applies it before the first test and verifies after the last one that it was still the active one; a request that cannot be applied throws from the set-up, which
/// fails every test of the run: no test runs under a silent F006. A run that requests nothing is untouched. (An assembly-level ITestAction was observed not to run in this runner, so a SetUpFixture is the hook.)
/// </summary>
public static class LookProfileUnderTestSetUp
{
    public static void ApplyTheRequestedProfile()
    {
        var requested = IdleFactory.Tests.PlayMode.F007.LookProfileUnderTest.Requested;
        if (requested == null)
        {
            return;
        }

        IdleFactory.Tests.PlayMode.F007.LookProfileUnderTest.Apply(requested);
        IdleFactory.Tests.PlayMode.F007.LookProfileUnderTest.AssertActive(requested);
    }

    public static void VerifyAndRelease()
    {
        var requested = IdleFactory.Tests.PlayMode.F007.LookProfileUnderTest.Requested;
        if (requested == null)
        {
            return;
        }

        try
        {
            IdleFactory.Tests.PlayMode.F007.LookProfileUnderTest.AssertActive(requested);
            Debug.Log(IdleFactory.Tests.PlayMode.F007.LookProfileUnderTest.LogMarker + " end active=" + IdleFactory.Tests.PlayMode.F007.LookProfileUnderTest.ActiveId);
        }
        finally
        {
            IdleFactory.Tests.PlayMode.F007.LookProfileUnderTest.Release();
        }
    }
}
