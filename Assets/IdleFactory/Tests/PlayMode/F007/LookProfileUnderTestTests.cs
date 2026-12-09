using System;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// T652 (UX-8 per profile): the self-test of the look-profile fixture. Run under <c>scripts/test-unity.ps1 -LookProfile &lt;id&gt;</c> it fails when the requested profile is not the active one; without a request it proves that an
    /// ordinary run stays on the shipped F006 path. The negative controls show that the fixture refuses an unknown profile and detects a profile that is not active, so a run never falls back to F006 unnoticed.
    /// </summary>
    public sealed class LookProfileUnderTestTests
    {
        [TearDown]
        public void Release()
        {
            // The assembly-wide set-up fixture applies the requested profile once; a test of this class that applied another one puts the requested one back.
            LookProfileUnderTest.Release();
            if (LookProfileUnderTest.Requested != null)
            {
                LookProfileUnderTest.Apply(LookProfileUnderTest.Requested);
            }
        }

        [Test]
        public void TheRequestedProfileIsTheActiveOneAndAnOrdinaryRunStaysOnTheShippedPath()
        {
            var requested = LookProfileUnderTest.Requested;
            if (requested == null)
            {
                Assert.That(LookProfileUnderTest.IsApplied, Is.False, "an ordinary run installs no look profile");
                Assert.That(LatticeLayoutBuilder.ActivePitch.HasValue, Is.False, "and the shipped composition is untouched");
                return;
            }

            Assert.That(Array.IndexOf(LookProfile.KnownIds, requested), Is.GreaterThanOrEqualTo(0), "the request names a known look: " + requested);
            Assert.That(LookProfileUnderTest.IsApplied, Is.True, "the run requested " + requested + " but the fixture did not apply it");
            LookProfileUnderTest.AssertActive(requested);
            Assert.That(LookProfileUnderTest.ActiveId, Is.EqualTo(requested));
        }

        [TestCase(LookProfile.F006Id, 24)]
        [TestCase(LookProfile.PrototypeAId, 48)]
        [TestCase(LookProfile.PrototypeBId, 128)]
        [TestCase(LookProfile.PrototypeCId, 96)]
        public void EveryTestableProfileResolvesThroughTheRealResolverToItself(string id, int pixelsPerUnit)
        {
            LookProfileUnderTest.Apply(id);
            LookProfileUnderTest.AssertActive(id);
            Assert.That(LookProfileUnderTest.Resolver.ArtPixelsPerCell, Is.EqualTo(pixelsPerUnit));
        }

        [Test]
        public void AProfileThatIsNotTheActiveOneIsDetectedAndNeverFallsBackToF006()
        {
            LookProfileUnderTest.Apply(LookProfile.F006Id);
            Assert.Throws<AssertionException>(() => LookProfileUnderTest.AssertActive(LookProfile.PrototypeAId), "F006 is active, so a run that asked for F007-A must fail");
            LookProfileUnderTest.Apply(LookProfile.PrototypeAId);
            Assert.Throws<AssertionException>(() => LookProfileUnderTest.AssertActive(LookProfile.F006Id), "F007-A is active, so a run that asked for F006 must fail");
            Assert.Throws<AssertionException>(() => LookProfileUnderTest.AssertActive(LookProfile.PrototypeCId));
        }

        [Test]
        public void ARequestForAnUnknownOrUnheldProfileThrowsInsteadOfFallingBack()
        {
            var unknown = Assert.Throws<InvalidOperationException>(() => LookProfileUnderTest.Apply("F007-X"));
            StringAssert.Contains("not a look the tests can request", unknown.Message);
            Assert.That(LookProfileUnderTest.IsApplied, Is.False, "nothing is left applied after a refused request");
            Assert.Throws<InvalidOperationException>(() => LookProfileUnderTest.Apply(LookProfile.ProductionId));
            Assert.Throws<InvalidOperationException>(() => LookProfileUnderTest.Apply(null));
            Assert.That(LookProfileUnderTest.IsApplied, Is.False);
        }

        [Test]
        public void ReleasingPutsTheShippedCompositionAndTheDefaultSourceBack()
        {
            LookProfileUnderTest.Release();
            var before = IdleFactory.Unity.Bootstrap.CoreGameFoundationBootstrap.DefaultLookProfileSource;
            LookProfileUnderTest.Apply(LookProfile.PrototypeBId);
            Assert.That(LatticeLayoutBuilder.ActivePitch.HasValue, Is.True);
            Assert.That(IdleFactory.Unity.Bootstrap.CoreGameFoundationBootstrap.DefaultLookProfileSource, Is.Not.SameAs(before));
            LookProfileUnderTest.Release();
            Assert.That(LatticeLayoutBuilder.ActivePitch.HasValue, Is.False);
            Assert.That(IdleFactory.Unity.Bootstrap.CoreGameFoundationBootstrap.DefaultLookProfileSource, Is.SameAs(before));
        }
    }
}
