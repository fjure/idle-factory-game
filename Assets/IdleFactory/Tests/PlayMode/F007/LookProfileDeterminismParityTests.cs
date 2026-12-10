using System;
using System.IO;
using System.Linq;
using System.Reflection;
using IdleFactory.Run.Application;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEngine;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// T609 (research R19 amendment, QA-1, QA-2, ARCH-7, contracts/look-profile.md rule 1): a look profile is presentation only. The same scripted run (build,
    /// upgrade, auto-sell, Overdrive, an offline-length gap, a prestige) under F006 and under each other profile yields the same per-tick hash of the full
    /// authoritative state, the same tap results through <c>WorldTapResolver</c> and the same save bytes, also when the profile is switched in the middle of the
    /// run. A planted profile that changes the state is detected, and the <c>Look/</c> folder has no path to a simulation write API.
    /// </summary>
    public sealed class LookProfileDeterminismParityTests
    {
        private LookParityRig rig;
        private ParityOutcome baseline;

        [SetUp]
        public void SetUp()
        {
            rig = new LookParityRig();
            baseline = rig.Run(LookProfile.F006Id, -1, null, null);
        }

        [TearDown]
        public void TearDown() => rig.Dispose();

        private static void AssertSame(ParityOutcome expected, ParityOutcome actual, string what)
        {
            // The only error a run may log is the F006-lattice refusal of the deck and link views for a dense profile (T610 review F2): nothing else is swallowed.
            Assert.That(actual.Errors.Where(e => !e.StartsWith(IdleFactory.Unity.Presentation.FactoryWorldLayout.F006LatticeOnlyCode)), Is.Empty, what + ": unexpected errors");
            Assert.That(actual.TickHashes, Has.Count.EqualTo(expected.TickHashes.Count), what);
            for (var tick = 0; tick < expected.TickHashes.Count; tick++)
            {
                Assert.That(actual.TickHashes[tick], Is.EqualTo(expected.TickHashes[tick]), what + ": state hash of tick " + tick);
            }

            Assert.That(actual.Taps, Is.EqualTo(expected.Taps), what + ": tap results (location id sequences)");
            Assert.That(actual.MidRunSaveBytes, Is.EqualTo(expected.MidRunSaveBytes), what + ": save bytes in the middle of the run");
            Assert.That(actual.SaveBytes, Is.EqualTo(expected.SaveBytes), what + ": save bytes at the end");
        }

        [Test]
        public void TheScriptedRunExercisesBuildUpgradeAutoSellOverdriveGapAndPrestige()
        {
            Assert.That(baseline.TickHashes, Has.Count.EqualTo(LookParityRig.Ticks));
            Assert.That(baseline.Count("build"), Is.GreaterThanOrEqualTo(3), "machines were built");
            Assert.That(baseline.Count("upgrade"), Is.GreaterThanOrEqualTo(1), "a machine was upgraded");
            Assert.That(baseline.Count("autosell"), Is.EqualTo(1));
            Assert.That(baseline.Count("overdrive"), Is.GreaterThanOrEqualTo(1), "Overdrive ran; rejected: " + string.Join(", ", baseline.Reasons));
            Assert.That(baseline.Count("gap"), Is.EqualTo(1), "the offline-length gap was applied");
            Assert.That(baseline.Count("prestige"), Is.EqualTo(1), "the run prestiged once");
            Assert.That(baseline.TickHashes.Distinct().Count(), Is.EqualTo(baseline.TickHashes.Count), "the state moves on every tick");
            Assert.That(baseline.Taps.Any(tap => tap.Contains(":Machine:")), Is.True, "taps hit machines through WorldTapResolver");
            Assert.That(baseline.Taps.Any(tap => tap.Contains(":None:-1")), Is.True, "and a tap outside the world hits nothing");
        }

        [Test]
        public void TheHarnessIsDeterministicSoAMismatchCanOnlyComeFromTheProfile()
        {
            var again = rig.Run(LookProfile.F006Id, -1, null, null);
            AssertSame(baseline, again, "F006 twice");
        }

        [Test]
        public void EveryProfileYieldsTheSameStateHashesTapSequencesAndSaveBytesAsF006()
        {
            foreach (var id in ProfilesUnderParity())
            {
                var other = rig.Run(id, -1, null, null);
                Assert.That(other.ActiveAtEnd, Is.EqualTo(id));
                AssertSame(baseline, other, id);
            }
        }

        // T652 (FR-001 parity C leg): every prototype look is held to F006, F007-C (the mesh world, drawn from the project asset) included. F007-C needs the editor asset.
        private static string[] ProfilesUnderParity() =>
#if UNITY_EDITOR
            new[] { LookProfile.PrototypeAId, LookProfile.PrototypeBId, LookProfile.PrototypeCId };
#else
            new[] { LookProfile.PrototypeAId, LookProfile.PrototypeBId };
#endif

#if UNITY_EDITOR
        // T652: the C leg of FR-001. Look C draws the mesh world (96 pixels per unit, its own pitch) through the real world path; the simulation hashes, the tap results through its camera and lattice, and the save bytes
        // equal F006's, also when C is switched to or from in the middle of the run.
        [Test]
        public void ProfileCDrawsTheMeshWorldAtItsOwnPixelsPerUnitAndPitchAndStillKeepsTheSameStateTapsAndSaveBytes()
        {
            var c = rig.Run(LookProfile.PrototypeCId, -1, null, null);
            var a = rig.Run(LookProfile.PrototypeAId, -1, null, null);

            Assert.That(c.ActiveAtEnd, Is.EqualTo(LookProfile.PrototypeCId), "no fallback: C was the active profile for the whole run");
            Assert.That(c.PixelsPerUnitAtEnd, Is.EqualTo(96));
            Assert.That(c.LayoutIdAtEnd, Is.EqualTo(baseline.LayoutIdAtEnd), "F007-C keeps the F006 lattice pitch (2.9167 x 2.25 world units): its geometry difference is the 96 pixels per unit camera, not the pitch");
            Assert.That(c.TapScreens, Is.Not.EqualTo(baseline.TapScreens), "the 96 pixels per unit camera of C projects the same taps to other device pixels");
            Assert.That(c.TapScreens, Is.Not.EqualTo(a.TapScreens));
            Assert.That(c.TapScreens, Has.Count.EqualTo(baseline.TapScreens.Count));
            AssertSame(baseline, c, "F007-C (96 pixels per unit, mesh world)");
        }

        [Test]
        public void ASwitchToAndFromProfileCIsPresentationOnlyAndRedrawsTheMeshWorld()
        {
            var toC = rig.Run(LookProfile.F006Id, 20, LookProfile.PrototypeCId, null);
            Assert.That(toC.Applied, Is.EqualTo(new[] { LookProfile.PrototypeCId }));
            Assert.That(toC.ActiveAtEnd, Is.EqualTo(LookProfile.PrototypeCId));
            Assert.That(toC.PixelsPerUnitAtEnd, Is.EqualTo(96));
            AssertSame(baseline, toC, "F006 to F007-C at tick 20");

            var fromC = rig.Run(LookProfile.PrototypeCId, 50, LookProfile.F006Id, null);
            Assert.That(fromC.Applied, Is.EqualTo(new[] { LookProfile.F006Id }));
            AssertSame(baseline, fromC, "F007-C to F006 at tick 50");

            var between = rig.Run(LookProfile.PrototypeAId, 30, LookProfile.PrototypeCId, null);
            AssertSame(baseline, between, "F007-A to F007-C at tick 30");
        }

        [Test]
        public void ANegativeControlWithAPlantedMutatingProfileCIsDetected()
        {
            const int plantedTick = 30;

            void Planted(int tick, string activeId, RunSession session, RunCommands commands)
            {
                if (activeId == LookProfile.PrototypeCId && tick == plantedTick)
                {
                    Assert.That(commands.SetAutoSell("iron.ore", false).IsSuccess, Is.True);
                }
            }

            var mutated = rig.Run(LookProfile.PrototypeCId, -1, null, Planted);
            Assert.That(mutated.TickHashes[plantedTick - 1], Is.EqualTo(baseline.TickHashes[plantedTick - 1]), "identical until the mutation");
            Assert.That(mutated.TickHashes[plantedTick], Is.Not.EqualTo(baseline.TickHashes[plantedTick]), "the state hash catches the mutation on its tick");
        }
#endif

        // N3 (T609 architect review, carried to T610): the profiles differ in pixels per unit and in pitch, so the taps are projected through different cameras and
        // resolved on different layouts. Equal location-id sequences are then evidence, not a tautology.
        [Test]
        public void ProfilesThatDifferInPixelsPerUnitAndPitchStillTapTheSameLocationsAndKeepTheSameState()
        {
            var a = rig.Run(LookProfile.PrototypeAId, -1, null, null);
            var b = rig.Run(LookProfile.PrototypeBId, -1, null, null);

            Assert.That(baseline.PixelsPerUnitAtEnd, Is.EqualTo(24));
            Assert.That(a.PixelsPerUnitAtEnd, Is.EqualTo(48));
            Assert.That(b.PixelsPerUnitAtEnd, Is.EqualTo(64));
            Assert.That(baseline.LayoutIdAtEnd, Is.EqualTo("lattice-12x3"), "the F006 layout identity is unchanged");
            Assert.That(a.LayoutIdAtEnd, Is.Not.EqualTo(baseline.LayoutIdAtEnd), "the dense pitch is part of the layout identity");
            Assert.That(b.LayoutIdAtEnd, Is.Not.EqualTo(a.LayoutIdAtEnd), "so is the arrangement");
            Assert.That(a.FirstAnchorAtEnd.y, Is.LessThan(baseline.FirstAnchorAtEnd.y), "the dense rows sit closer: the top machine is lower");
            Assert.That(a.FirstAnchorAtEnd.x, Is.EqualTo(baseline.FirstAnchorAtEnd.x), "the columns do not move");
            Assert.That(a.TapScreens, Is.Not.EqualTo(baseline.TapScreens), "the camera and the lattice of the profile project the same taps to other device pixels");
            Assert.That(b.TapScreens, Is.Not.EqualTo(a.TapScreens));
            Assert.That(a.TapScreens, Has.Count.EqualTo(baseline.TapScreens.Count));

            Assert.That(baseline.Errors, Is.Empty, "F006 draws everything");
            Assert.That(a.Errors, Has.Count.EqualTo(2), "the deck and the link view each refuse the dense lattice once: " + string.Join(" | ", a.Errors));
            Assert.That(b.Errors, Has.Count.EqualTo(2));
            AssertSame(baseline, a, "F007-A (48 pixels per unit, dense pitch)");
            AssertSame(baseline, b, "F007-B (64 pixels per unit, dense pitch with bays)");
        }

        [Test]
        public void ASwitchToAProfileWithAnotherPixelsPerUnitAndPitchChangesTheGeometryFromThatTickOnAndNothingInTheState()
        {
            const int switchTick = 20;
            var switched = rig.Run(LookProfile.F006Id, switchTick, LookProfile.PrototypeAId, null);
            var fromStart = rig.Run(LookProfile.PrototypeAId, -1, null, null);

            AssertSame(baseline, switched, "F006 to F007-A (48 pixels per unit, dense pitch) at tick 20");
            Assert.That(switched.PixelsPerUnitAtEnd, Is.EqualTo(48));
            Assert.That(switched.LayoutIdAtEnd, Is.EqualTo(fromStart.LayoutIdAtEnd), "the world rebuild path ends in the same layout as starting with the profile");

            // 13 tap results per tapped tick, at ticks 0, 10, 20, ...: the first two ticks ran on F006, the rest on F007-A.
            const int perTick = IdleFactory.Unity.Presentation.LatticeLayoutBuilder.ShippedLocationCount + 1;
            Assert.That(switched.TapScreens.Take(2 * perTick), Is.EqualTo(baseline.TapScreens.Take(2 * perTick)), "before the switch the camera is the F006 one");
            Assert.That(switched.TapScreens.Skip(2 * perTick), Is.EqualTo(fromStart.TapScreens.Skip(2 * perTick)), "after it, the camera and lattice of F007-A");
            Assert.That(switched.TapScreens.Skip(2 * perTick), Is.Not.EqualTo(baseline.TapScreens.Skip(2 * perTick)));
        }

        [Test]
        public void AMidRunSwitchChangesNothingInTheSimulationAndRedrawsWithTheNewProfile()
        {
            var switched = rig.Run(LookProfile.F006Id, 20, LookProfile.PrototypeAId, null);

            Assert.That(switched.Applied, Is.EqualTo(new[] { LookProfile.PrototypeAId }));
            Assert.That(switched.ActiveAtEnd, Is.EqualTo(LookProfile.PrototypeAId));
            AssertSame(baseline, switched, "F006 to F007-A at tick 20");

            Assert.That(switched.MinerEntryAfterSwitch, Is.Not.Null, "the new profile carries the Miner body");
            Assert.That(switched.SlotZeroSpriteAfterSwitch, Is.Not.Null, "slot 0 draws a Miner after the switch");
            var frames = Enumerable.Range(0, switched.MinerEntryAfterSwitch.FrameCount).Select(switched.MinerEntryAfterSwitch.GetFrame);
            Assert.That(frames, Does.Contain(switched.SlotZeroSpriteAfterSwitch), "the world views drew the new profile's art on the very tick of the switch");
        }

        [Test]
        public void ASwitchBackAndForthIsPresentationOnlyToo()
        {
            var thereAndBack = rig.Run(LookProfile.F006Id, 30, LookProfile.PrototypeBId, null);
            AssertSame(baseline, thereAndBack, "F006 to F007-B at tick 30");
            var fromPrototype = rig.Run(LookProfile.PrototypeAId, 50, LookProfile.F006Id, null);
            Assert.That(fromPrototype.Applied, Is.EqualTo(new[] { LookProfile.F006Id }));
            AssertSame(baseline, fromPrototype, "F007-A to F006 at tick 50");
        }

        // A detector-sensitivity control (the R19 negative control): it proves that the per-tick hashes and save bytes would catch a profile that changed the
        // simulation. It is not evidence about any real profile; the real profiles are the other tests of this class.
        [Test]
        public void ANegativeControlWithAPlantedMutatingProfileIsDetected()
        {
            const int plantedTick = 30;

            // The planted profile plays a profile that changes the simulation: from tick 30 it switches auto-sell off, which a real profile must never do.
            void Planted(int tick, string activeId, RunSession session, RunCommands commands)
            {
                if (activeId == LookProfile.PrototypeBId && tick == plantedTick)
                {
                    Assert.That(commands.SetAutoSell("iron.ore", false).IsSuccess, Is.True);
                }
            }

            var mutated = rig.Run(LookProfile.PrototypeBId, -1, null, Planted);
            Assert.That(mutated.TickHashes[plantedTick - 1], Is.EqualTo(baseline.TickHashes[plantedTick - 1]), "identical until the mutation");
            Assert.That(mutated.TickHashes[plantedTick], Is.Not.EqualTo(baseline.TickHashes[plantedTick]), "the state hash catches the mutation on its tick");
            Assert.That(mutated.MidRunSaveBytes, Is.Not.EqualTo(baseline.MidRunSaveBytes), "and the save bytes differ");

            // The control is gated by the profile: the same hook under F006 leaves everything equal, so the detection is not an artefact of the harness.
            var unplanted = rig.Run(LookProfile.F006Id, -1, null, Planted);
            AssertSame(baseline, unplanted, "the planted hook under F006");
        }

        [Test]
        public void TheLookFolderHasNoPathToASimulationWriteApi()
        {
            var directory = Path.Combine(Application.dataPath, "IdleFactory", "Unity", "Presentation", "Look");
            var files = Directory.GetFiles(directory, "*.cs");
            Assert.That(files, Is.Not.Empty);
            var forbidden = new[]
            {
                "using IdleFactory.Run", "using IdleFactory.Core", "using IdleFactory.Domain", "IdleFactory.Run.", "IdleFactory.Core.",
                "RunCommands", "RunSession", "RunState", "PermanentState", "RunSimulator", "IRunCheckpointStore", "RunPersistence",
                "SaveV1", "SaveV2", "SaveV3", "Checkpoint", "System.IO", "persistentDataPath",
            };
            foreach (var file in files)
            {
                var text = File.ReadAllText(file);
                foreach (var token in forbidden)
                {
                    Assert.That(text, Does.Not.Contain(token), Path.GetFileName(file) + " must not mention " + token);
                }
            }
        }

        [Test]
        public void NoMemberOfTheLookTypesTakesOrReturnsATypeOfTheSimulationAssembly()
        {
            var assembly = typeof(LookProfileResolver).Assembly;
            var lookTypes = assembly.GetTypes().Where(type => type.Namespace == typeof(LookProfileResolver).Namespace).ToArray();
            Assert.That(lookTypes.Length, Is.GreaterThanOrEqualTo(6));
            const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            foreach (var type in lookTypes)
            {
                var used = type.GetFields(All).Select(field => field.FieldType)
                    .Concat(type.GetProperties(All).Select(property => property.PropertyType))
                    .Concat(type.GetMethods(All).SelectMany(method => method.GetParameters().Select(p => p.ParameterType).Concat(new[] { method.ReturnType })));
                foreach (var used0 in used)
                {
                    var element = used0.HasElementType ? used0.GetElementType() : used0;
                    Assert.That(element.Assembly.GetName().Name, Is.Not.EqualTo("IdleFactory.Core"), type.Name + " uses " + element.FullName);
                }
            }
        }
    }
}
