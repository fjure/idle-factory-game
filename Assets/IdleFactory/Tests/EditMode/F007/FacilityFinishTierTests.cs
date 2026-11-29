using System;
using System.IO;
using System.Linq;
using IdleFactory.Unity.Presentation;
using NUnit.Framework;

namespace IdleFactory.Tests.EditMode.F007
{
    /// <summary>T612 (FR-027a, FR-027c, OD7-15, GS-1 to GS-3): the facility finish tier is a pure function of the persisted prestige count, and combines orthogonally with the build-out stage.</summary>
    public sealed class FacilityFinishTierTests
    {
        private const string SourcePath = "Assets/IdleFactory/Unity/Presentation/World/FacilityFinishTiers.cs";

        [Test]
        public void TheDefaultsGiveFourTiersIncludingTierZero()
        {
            var tiers = FacilityFinishTiers.Default;
            Assert.That(tiers.ThresholdCount, Is.EqualTo(3));
            Assert.That(tiers.TierCount, Is.EqualTo(4));
            Assert.That(Enumerable.Range(0, tiers.ThresholdCount).Select(tiers.ThresholdAt), Is.EqualTo(new long[] { 1, 3, 6 }));
        }

        [TestCase(long.MinValue, 0)]
        [TestCase(-1L, 0)]
        [TestCase(0L, 0)]
        [TestCase(1L, 1)]
        [TestCase(2L, 1)]
        [TestCase(3L, 2)]
        [TestCase(5L, 2)]
        [TestCase(6L, 3)]
        [TestCase(30L, 3)]
        [TestCase(long.MaxValue, 3)]
        public void TheTierChangesExactlyAtTheThresholds(long prestigeCount, int expected)
        {
            Assert.That(FacilityFinishTiers.Default.TierFor(prestigeCount), Is.EqualTo(expected));
        }

        [Test]
        public void OneToThreeThresholdsGiveTwoToFourTiers()
        {
            for (var count = 1; count <= 3; count++)
            {
                var thresholds = Enumerable.Range(1, count).Select(i => (long)i * 2).ToArray();
                Assert.That(FacilityFinishTiers.TryCreate(thresholds, out var tiers, out var error), Is.True, error);
                Assert.That(tiers.TierCount, Is.EqualTo(count + 1));
                Assert.That(tiers.TierFor(thresholds[count - 1]), Is.EqualTo(count));
                Assert.That(tiers.TierFor(thresholds[count - 1] - 1), Is.EqualTo(count - 1));
            }
        }

        [Test]
        public void TheTierNeverFallsAsPrestigesAccumulateSoItSurvivesEveryReset()
        {
            // A prestige only raises the persisted count (it never lowers it); the machine levels reset but the count does not. The tier is monotone in the count.
            var previous = 0;
            for (long count = 0; count <= 40; count++)
            {
                var tier = FacilityFinishTiers.Default.TierFor(count);
                Assert.That(tier, Is.GreaterThanOrEqualTo(previous), "count " + count);
                previous = tier;
            }
        }

        [Test]
        public void ThePrestigeThatResetsLevelsRaisesTheTierAndDropsOnlyTheStage()
        {
            var stages = MachineBuildOutStages.Default;
            var tiers = FacilityFinishTiers.Default;
            var before = MachineFinish.Of(stages, tiers, "machine.miner", 30, 0);
            var after = MachineFinish.Of(stages, tiers, "machine.miner", 1, 1);
            Assert.That(before, Is.EqualTo(new MachineFinish(2, 0)));
            Assert.That(after, Is.EqualTo(new MachineFinish(0, 1)));
        }

        [Test]
        public void StageAndTierComposeOrthogonally()
        {
            var stages = MachineBuildOutStages.Default;
            var tiers = FacilityFinishTiers.Default;
            var seen = new System.Collections.Generic.HashSet<MachineFinish>();
            foreach (var level in new[] { 1, 10, 25, 50 })
            {
                foreach (var prestiges in new long[] { 0, 1, 3, 6 })
                {
                    var finish = MachineFinish.Of(stages, tiers, "machine.press", level, prestiges);
                    Assert.That(finish.Stage, Is.EqualTo(stages.StageFor(level)), "the stage depends on the level only");
                    Assert.That(finish.Tier, Is.EqualTo(tiers.TierFor(prestiges)), "the tier depends on the prestige count only");
                    seen.Add(finish);
                }
            }

            Assert.That(seen.Count, Is.EqualTo(MachineBuildOutStages.StageCount * tiers.TierCount), "every stage appears with every tier");
        }

        [Test]
        public void ValidationRejectsTheWrongCountAndNonAscendingOrNonPositiveThresholds()
        {
            Assert.That(FacilityFinishTiers.Validate(new long[] { 1 }), Is.Null);
            Assert.That(FacilityFinishTiers.Validate(new long[] { 1, 3, 6 }), Is.Null);
            Assert.That(FacilityFinishTiers.Validate(null), Is.Not.Null);
            Assert.That(FacilityFinishTiers.Validate(new long[0]), Is.Not.Null);
            Assert.That(FacilityFinishTiers.Validate(new long[] { 1, 2, 3, 4 }), Is.Not.Null);
            Assert.That(FacilityFinishTiers.Validate(new long[] { 3, 1 }), Is.Not.Null);
            Assert.That(FacilityFinishTiers.Validate(new long[] { 2, 2 }), Is.Not.Null);
            Assert.That(FacilityFinishTiers.Validate(new long[] { 0, 2 }), Is.Not.Null);
            Assert.That(FacilityFinishTiers.Validate(new long[] { -1 }), Is.Not.Null);

            Assert.That(FacilityFinishTiers.TryCreate(new long[] { 3, 1 }, out var rejected, out var error), Is.False);
            Assert.That(rejected, Is.Null);
            Assert.That(error, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public void ACreatedSetCopiesItsThresholds()
        {
            var source = new long[] { 2, 4 };
            Assert.That(FacilityFinishTiers.TryCreate(source, out var tiers, out _), Is.True);
            source[0] = 100;
            Assert.That(tiers.TierFor(2), Is.EqualTo(1));
        }

        [Test]
        public void TheLookupAllocatesNothing()
        {
            var tiers = FacilityFinishTiers.Default;
            var stages = MachineBuildOutStages.Default;
            var sum = 0;
            for (var warm = 0; warm < 100; warm++)
            {
                sum += tiers.TierFor(warm) + MachineFinish.Of(stages, tiers, "machine.press", warm, warm).Tier;
            }

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 10000; i++)
            {
                sum += tiers.TierFor(i % 12) + MachineFinish.Of(stages, tiers, "machine.press", i % 120, i % 12).Stage;
            }

            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(allocated, Is.Zero);
            Assert.That(sum, Is.GreaterThan(0));
        }

        [Test]
        public void TheFunctionOnlyReadsAPrestigeCountValueAndCannotWriteState()
        {
            // FR-001, FR-027c: the input is a long passed by value, and no type of the Core assembly appears in the public surface or the source.
            AssertNoSimulationTypes(typeof(FacilityFinishTiers));
            AssertNoSimulationTypes(typeof(MachineFinish));
            var source = File.ReadAllText(SourcePath);
            Assert.That(source, Does.Not.Contain("using IdleFactory.Run"));
            Assert.That(source, Does.Not.Contain("using IdleFactory.Core"));
            Assert.That(source, Does.Not.Contain("using IdleFactory.Domain"));
            Assert.That(source, Does.Not.Contain("RunSession"));
            Assert.That(source, Does.Not.Contain("TryIncrementPrestige"));
        }

        [Test]
        public void TheShippedAssetLoadsAndEqualsTheDefault()
        {
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<FacilityFinishTierSettings>(FacilityFinishTierSettings.AssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(FacilityFinishTierSettings.AssetPath, Does.Not.Contain("/Resources/"));
            Assert.That(asset.TryCreate(out var tiers, out var problem), Is.True, problem);
            Assert.That(tiers.TierCount, Is.EqualTo(FacilityFinishTiers.Default.TierCount));
            for (var i = 0; i < tiers.ThresholdCount; i++)
            {
                Assert.That(tiers.ThresholdAt(i), Is.EqualTo(FacilityFinishTiers.Default.ThresholdAt(i)));
            }
        }

        [Test]
        public void InvalidSerializedThresholdsFailClosedAndTheAssetIsNotChanged()
        {
            var asset = UnityEngine.ScriptableObject.CreateInstance<FacilityFinishTierSettings>();
            try
            {
                var serialized = new UnityEditor.SerializedObject(asset);
                var thresholds = serialized.FindProperty("thresholds");
                void Set(params long[] values)
                {
                    thresholds.arraySize = values.Length;
                    for (var i = 0; i < values.Length; i++)
                    {
                        thresholds.GetArrayElementAtIndex(i).longValue = values[i];
                    }

                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }

                Set(3, 1);
                Assert.That(asset.TryCreate(out var tiers, out var problem), Is.False);
                Assert.That(tiers, Is.Null);
                Assert.That(problem, Is.Not.Null.And.Not.Empty);
                Set();
                Assert.That(asset.TryCreate(out _, out _), Is.False, "no thresholds");
                Set(1, 2, 3, 4);
                Assert.That(asset.TryCreate(out _, out _), Is.False, "too many thresholds");
                Set(0, 2);
                Assert.That(asset.TryCreate(out _, out _), Is.False, "a threshold below 1");
                Set(2, 2);
                Assert.That(asset.TryCreate(out _, out _), Is.False, "equal thresholds");
                Set(2, 5);
                Assert.That(asset.TryCreate(out var ok, out problem), Is.True, problem);
                Assert.That(ok.TierFor(5), Is.EqualTo(2));

                var before = UnityEngine.JsonUtility.ToJson(asset);
                asset.TryCreate(out _, out _);
                Assert.That(UnityEngine.JsonUtility.ToJson(asset), Is.EqualTo(before), "TryCreate does not change the asset");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(asset);
            }
        }

        private static void AssertNoSimulationTypes(Type type) => BuildOutStageTests.AssertNoSimulationTypes(type);
    }
}
