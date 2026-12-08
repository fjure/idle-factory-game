using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using IdleFactory.Tests.PlayMode.F007;
using IdleFactory.Unity.Bootstrap;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif
using Object = UnityEngine.Object;

namespace IdleFactory.Tests.DevTools
{
    /// <summary>
    /// T651 (N2): the shipped development switch moves the real game scene to look C. The switch goes through the shipped path (the development source, the resolver with its content-key check, the bootstrap's
    /// switch handler), not through <c>LookProfileWorldViews.Apply</c>. Before T651 the check asked the sprite catalog of C for the machine keys, C has none (it draws meshes) and the switch was refused with
    /// <c>presentation.key.unresolved</c>, so the mesh world and the T650 key light never became active in the real game. The development source and the renderer registration exist only with
    /// <c>IDLEFACTORY_DEV</c>, which is why this case lives in the DevTools assembly (<c>scripts/test-unity.ps1 -DevTools</c>).
    /// </summary>
    public sealed class LookProfileCSwitchTests
    {
        private sealed class HeldSource : ILookProfileSource
        {
            private readonly Dictionary<string, LookProfile> held = new Dictionary<string, LookProfile>(StringComparer.Ordinal);

            public bool IsReady { get; private set; }

            public string SelectedProfileId { get; private set; }

            public event Action Changed;

            public void Hold(LookProfile profile) => held[profile.Id] = profile;

            public bool TryGetProfile(string id, out LookProfile profile) => held.TryGetValue(id ?? string.Empty, out profile);

            public void MarkReady()
            {
                IsReady = true;
                Changed?.Invoke();
            }

            public void Select(string id)
            {
                SelectedProfileId = id;
                Changed?.Invoke();
            }
        }

        // Keeps the errors (they do not reach the editor log) so that the known, coded refusals of the F006-lattice deck and link views can be told apart from anything else.
        private sealed class ErrorCapture : ILogHandler, IDisposable
        {
            private readonly ILogHandler original = Debug.unityLogger.logHandler;

            public ErrorCapture() => Debug.unityLogger.logHandler = this;

            public List<string> Errors { get; } = new List<string>();

            public void LogFormat(LogType logType, Object context, string format, params object[] args)
            {
                if (logType == LogType.Error || logType == LogType.Assert)
                {
                    Errors.Add(args == null || args.Length == 0 ? format : string.Format(format, args));
                    return;
                }

                original.LogFormat(logType, context, format, args);
            }

            public void LogException(Exception exception, Object context) => original.LogException(exception, context);

            public void Dispose() => Debug.unityLogger.logHandler = original;
        }

        private IDisposable compositionOverride;
        private ILookProfileSource previousSource;
        private Func<LookProfile, Action<string>, bool> previousApplier;
        private Scene scene;
        private string root;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousSource = CoreGameFoundationBootstrap.DefaultLookProfileSource;
            previousApplier = LookRendererHook.Applier;
            LatticeLayoutBuilder.UsePitch(null);
            yield break;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (scene.IsValid() && scene.isLoaded)
            {
                var unload = SceneManager.UnloadSceneAsync(scene);
                while (unload != null && !unload.isDone)
                {
                    yield return null;
                }
            }

            scene = default;
            compositionOverride?.Dispose();
            compositionOverride = null;
            CoreGameFoundationBootstrap.DefaultLookProfileSource = previousSource;
            LookRendererHook.Applier = previousApplier;
            SpriteMaterialPolicy.Explicit = null;
            LatticeLayoutBuilder.UsePitch(null);
            try
            {
                if (root != null && Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

#if UNITY_EDITOR
        private const string ScenePath = "Assets/IdleFactory/Scenes/CoreGameFoundation.unity";
        private const string ProfileC = "Assets/IdleFactory/Art/F007/Profiles/F007-C.asset";

        private static int KeyLightCount() => Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Count(l => l.name == MeshLookLighting.KeyLightName);

        private static SlotVisual[] Machines(int count)
        {
            var visuals = new SlotVisual[LatticeLayoutBuilder.ShippedLocationCount];
            for (var i = 0; i < visuals.Length; i++)
            {
                visuals[i] = i < count
                    ? new SlotVisual(i, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, MeshMachineCatalog.MinerKey, SlotGridModel.BadgeKeyOf(MachineVisualState.Running), "Running", false, false, false, 0, "Slot " + (i + 1))
                    : new SlotVisual(i, SlotCondition.Empty, SlotGridModel.SlotEmptyKey, null, null, null, false, false, false, 0, "Slot " + (i + 1));
            }

            return visuals;
        }

        [UnityTest]
        public IEnumerator SwitchingToCThroughTheShippedSwitchPassesTheKeyCheckBuildsTheMeshWorldLightsItAndSwitchingBackRemovesTheLight()
        {
            var profileC = AssetDatabase.LoadAssetAtPath<LookProfile>(ProfileC);
            Assert.That(profileC, Is.Not.Null);
            var source = new HeldSource();
            source.Hold(profileC);
            CoreGameFoundationBootstrap.DefaultLookProfileSource = source;
            root = Path.Combine(Application.temporaryCachePath, "t651-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            var utcNow = new DateTimeOffset(2026, 10, 1, 12, 0, 0, TimeSpan.Zero);
            compositionOverride = CoreGameFoundationBootstrap.OverrideRunCompositionForTests(root, () => utcNow, () => 0d);

            EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            while (!SceneManager.GetSceneByPath(ScenePath).isLoaded)
            {
                yield return null;
            }

            scene = SceneManager.GetSceneByPath(ScenePath);
            yield return null;
            var bootstrap = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<CoreGameFoundationBootstrap>(true)).Single();
            Assert.That(bootstrap.IsInitialized, Is.True, bootstrap.InitializationError);
            for (var frame = 0; frame < 300 && !(bootstrap.RunShell != null && bootstrap.RunShell.IsReady); frame++)
            {
                yield return null;
            }

            if (bootstrap.RuntimeHost != null)
            {
                bootstrap.RuntimeHost.enabled = false;
            }

            var resolver = bootstrap.LookProfiles;
            Assert.That(resolver.Active.Id, Is.EqualTo(LookProfile.F006Id), "the shipped default is F006");
            Assert.That(KeyLightCount(), Is.EqualTo(0), "the real scene has no look C key light");
            Assert.That(bootstrap.SlotGrid.MeshWorld, Is.Null);

            // The shipped switch: the development source selects C; the resolver runs the N2 content-key check against the real gameplay content, and the bootstrap's handler applies the look.
            source.MarkReady();
            using (var captured = new ErrorCapture())
            {
                source.Select(LookProfile.PrototypeCId);

                // C owns its site: the deck and the links are site-owned / depot-only before the layout reaches them, so the switch logs no error at all.
                Assert.That(captured.Errors, Is.Empty, string.Join(" | ", captured.Errors));
            }

            Assert.That(resolver.Error, Is.Empty, "the switch to C is not refused by the key check: " + resolver.Error);
            Assert.That(resolver.Active.Id, Is.EqualTo(LookProfile.PrototypeCId));
            Assert.That(Object.FindObjectsByType<FactoryDeckView>(FindObjectsInactive.Include).All(d => d.SiteOwned), Is.True, "the deck is site-owned");
            Assert.That(Object.FindObjectsByType<DepotLinkView>(FindObjectsInactive.Include).All(l => l.DepotOnly), Is.True, "the links are depot-only");
            Assert.That(bootstrap.SlotGrid.MeshWorld, Is.Not.Null, "the mesh world is built");
            Assert.That(KeyLightCount(), Is.EqualTo(1), "exactly one key light while C is active");

            var grid = bootstrap.SlotGrid;
            grid.SetProjectedPixelsPerCell(24f);
            grid.Render(Machines(3));
            for (var i = 0; i < 3; i++)
            {
                yield return null;
            }

            var renderers = new List<Renderer>();
            for (var slot = 0; slot < 3; slot++)
            {
                Assert.That(grid.MeshViewOf(slot), Is.Not.Null, "slot " + slot + " draws a mesh machine");
                renderers.AddRange(grid.MeshViewOf(slot).GetComponentsInChildren<Renderer>(false));
            }

            var measured = RealSceneLuminance.Measure(bootstrap.FactoryCamera, renderers);
            Debug.Log("T651 machine pixels: n=" + measured.Count + " meanLuminance=" + measured.Mean.ToString("F3") + " p5-p95 spread=" + measured.Spread.ToString("F3"));
            Assert.That(measured.Count, Is.GreaterThan(RealSceneLuminance.Size * RealSceneLuminance.Size / 50), "the machines cover a visible part of the frame");
            Assert.That(measured.Mean, Is.GreaterThan(0.12f), "the machines are lit, not black (mean luminance " + measured.Mean.ToString("F3") + ")");
            Assert.That(measured.Spread, Is.GreaterThan(0.10f), "light, mid and shade separate on the machines (p5-p95 spread " + measured.Spread.ToString("F3") + ")");

            // Back to F006 through the same switch: the mesh world and the light are gone.
            using (var captured = new ErrorCapture())
            {
                source.Select(LookProfile.F006Id);
                Assert.That(captured.Errors, Is.Empty, string.Join(" | ", captured.Errors));
            }

            Assert.That(resolver.Active.Id, Is.EqualTo(LookProfile.F006Id));
            Assert.That(KeyLightCount(), Is.EqualTo(0), "no key light after switching back to F006");
            Assert.That(bootstrap.SlotGrid.MeshWorld, Is.Null, "the mesh world is gone");
            yield return null;
            Assert.That(Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Count(l => l.name == MeshLookLighting.KeyLightName), Is.EqualTo(0), "the light is destroyed, not only hidden");
        }
        [UnityTest]
        public IEnumerator SwitchingToTheSiteOwnedLooksAAndBLogsNoErrorAndSiteOwnedDeckAndDepotOnlyLinksAreInPlaceBeforeTheirLayoutArrives()
        {
            var source = new HeldSource();
            var ids = new List<string>();
            foreach (var path in new[] { "Assets/IdleFactory/Art/F007/Profiles/F007-A.asset", "Assets/IdleFactory/Art/F007/Profiles/F007-B.asset" })
            {
                var profile = AssetDatabase.LoadAssetAtPath<LookProfile>(path);
                Assert.That(profile, Is.Not.Null, path);
                source.Hold(profile);
                ids.Add(profile.Id);
            }

            CoreGameFoundationBootstrap.DefaultLookProfileSource = source;
            root = Path.Combine(Application.temporaryCachePath, "t651b-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            var utcNow = new DateTimeOffset(2026, 10, 1, 12, 0, 0, TimeSpan.Zero);
            compositionOverride = CoreGameFoundationBootstrap.OverrideRunCompositionForTests(root, () => utcNow, () => 0d);
            EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            while (!SceneManager.GetSceneByPath(ScenePath).isLoaded)
            {
                yield return null;
            }

            scene = SceneManager.GetSceneByPath(ScenePath);
            yield return null;
            var bootstrap = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<CoreGameFoundationBootstrap>(true)).Single();
            Assert.That(bootstrap.IsInitialized, Is.True, bootstrap.InitializationError);
            source.MarkReady();
            foreach (var id in ids.Concat(new[] { LookProfile.F006Id }))
            {
                using (var captured = new ErrorCapture())
                {
                    source.Select(id);
                    Assert.That(captured.Errors, Is.Empty, id + ": " + string.Join(" | ", captured.Errors));
                }

                Assert.That(bootstrap.LookProfiles.Active.Id, Is.EqualTo(id), bootstrap.LookProfiles.Error);
                var siteOwned = bootstrap.LookProfiles.Active.UsesSiteEnvironment;
                Assert.That(Object.FindObjectsByType<FactoryDeckView>(FindObjectsInactive.Include).All(d => d.SiteOwned == siteOwned), Is.True, id);
                Assert.That(Object.FindObjectsByType<DepotLinkView>(FindObjectsInactive.Include).All(l => l.DepotOnly == siteOwned), Is.True, id);
            }
        }
#else
        [Test]
        public void TheSwitchNeedsTheEditorSceneLoader()
        {
            Assert.Ignore("The scene loads through the editor in Play Mode.");
        }
#endif
    }
}
