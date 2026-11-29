using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using IdleFactory.Unity.Presentation;
using NUnit.Framework;

namespace IdleFactory.Tests.EditMode.F007
{
    /// <summary>T612/T646 (FR-027a, R11, GS-1 to GS-3, OD7-15, OD7-16): the build-out stage is a pure function of the current machine level.</summary>
    public sealed class BuildOutStageTests
    {
        private const string ContentPath = "Assets/IdleFactory/Content/Iron/iron-factory-content.json";
        private const string SourcePath = "Assets/IdleFactory/Unity/Presentation/World/MachineBuildOutStages.cs";

        [Test]
        public void TheDefaultsAreTenTwentyFiveAndFiftyAndGiveFourStages()
        {
            var stages = MachineBuildOutStages.Default;
            Assert.That(stages.FirstLevel, Is.EqualTo(10));
            Assert.That(stages.SecondLevel, Is.EqualTo(25));
            Assert.That(stages.ThirdLevel, Is.EqualTo(50));
            Assert.That(MachineBuildOutStages.ThresholdCount, Is.EqualTo(3));
            Assert.That(MachineBuildOutStages.StageCount, Is.EqualTo(4));
        }

        [TestCase(int.MinValue, 0)]
        [TestCase(-1, 0)]
        [TestCase(0, 0)]
        [TestCase(1, 0)]
        [TestCase(9, 0)]
        [TestCase(10, 1)]
        [TestCase(11, 1)]
        [TestCase(24, 1)]
        [TestCase(25, 2)]
        [TestCase(26, 2)]
        [TestCase(49, 2)]
        [TestCase(50, 3)]
        [TestCase(51, 3)]
        [TestCase(100, 3)]
        [TestCase(int.MaxValue, 3)]
        public void TheStageChangesExactlyAtTheThresholds(int level, int expected)
        {
            Assert.That(MachineBuildOutStages.Default.StageFor(level), Is.EqualTo(expected));
            Assert.That(MachineBuildOutStages.Default.StageFor("machine.press", level), Is.EqualTo(expected));
        }

        [Test]
        public void TheStageNeverDecreasesAsTheLevelRises()
        {
            var previous = 0;
            for (var level = 0; level <= 100; level++)
            {
                var stage = MachineBuildOutStages.Default.StageFor(level);
                Assert.That(stage, Is.GreaterThanOrEqualTo(previous), "level " + level);
                Assert.That(stage, Is.InRange(0, 3));
                previous = stage;
            }
        }

        [Test]
        public void AMovedThirdThresholdKeepsTheSameFourStages()
        {
            Assert.That(MachineBuildOutStages.TryCreate(new[] { 10, 25, 75 }, null, out var stages, out var error), Is.True, error);
            Assert.That(stages.StageFor(25), Is.EqualTo(2));
            Assert.That(stages.StageFor(74), Is.EqualTo(2));
            Assert.That(stages.StageFor(75), Is.EqualTo(3));
            Assert.That(stages.StageFor(100), Is.EqualTo(3));
        }

        [Test]
        public void TheStageDropsBackWhenTheLevelsResetAfterAPrestige()
        {
            // A prestige resets the machine levels (F005); the stage is derived from the current level, so it follows them down.
            var beforePrestige = MachineBuildOutStages.Default.StageFor("machine.miner", 30);
            var afterPrestige = MachineBuildOutStages.Default.StageFor("machine.miner", 1);
            var regrown = MachineBuildOutStages.Default.StageFor("machine.miner", 10);
            Assert.That(MachineBuildOutStages.Default.StageFor("machine.miner", 50), Is.EqualTo(3), "fully built before the prestige");
            Assert.That(beforePrestige, Is.EqualTo(2));
            Assert.That(afterPrestige, Is.EqualTo(0));
            Assert.That(regrown, Is.EqualTo(1));
        }

        [Test]
        public void ADefinitionOverrideKeysTheThresholdsByMachineDefinitionId()
        {
            var overrides = new Dictionary<string, int[]> { { "machine.smelter", new[] { 5, 15, 30 } } };
            Assert.That(MachineBuildOutStages.TryCreate(new[] { 10, 25, 50 }, overrides, out var stages, out var error), Is.True, error);
            Assert.That(stages.StageFor("machine.smelter", 5), Is.EqualTo(1));
            Assert.That(stages.StageFor("machine.smelter", 15), Is.EqualTo(2));
            Assert.That(stages.StageFor("machine.smelter", 29), Is.EqualTo(2));
            Assert.That(stages.StageFor("machine.smelter", 30), Is.EqualTo(3));
            Assert.That(stages.StageFor("machine.miner", 5), Is.EqualTo(0));
            Assert.That(stages.StageFor("machine.miner", 15), Is.EqualTo(1));
            Assert.That(stages.StageFor("machine.miner", 50), Is.EqualTo(3));
            Assert.That(stages.StageFor(null, 15), Is.EqualTo(1));
        }

        [Test]
        public void ValidationRejectsTheWrongCountAndNonAscendingOrNonPositiveThresholds()
        {
            Assert.That(MachineBuildOutStages.Validate(new[] { 10, 25, 50 }), Is.Null);
            Assert.That(MachineBuildOutStages.Validate(null), Is.Not.Null);
            Assert.That(MachineBuildOutStages.Validate(new int[0]), Is.Not.Null);
            Assert.That(MachineBuildOutStages.Validate(new[] { 10 }), Is.Not.Null);
            Assert.That(MachineBuildOutStages.Validate(new[] { 10, 25 }), Is.Not.Null, "two values");
            Assert.That(MachineBuildOutStages.Validate(new[] { 10, 25, 50, 100 }), Is.Not.Null, "four values");
            Assert.That(MachineBuildOutStages.Validate(new[] { 25, 10, 50 }), Is.Not.Null);
            Assert.That(MachineBuildOutStages.Validate(new[] { 10, 50, 25 }), Is.Not.Null);
            Assert.That(MachineBuildOutStages.Validate(new[] { 50, 25, 10 }), Is.Not.Null);
            Assert.That(MachineBuildOutStages.Validate(new[] { 10, 10, 50 }), Is.Not.Null);
            Assert.That(MachineBuildOutStages.Validate(new[] { 10, 25, 25 }), Is.Not.Null);
            Assert.That(MachineBuildOutStages.Validate(new[] { 0, 10, 20 }), Is.Not.Null);
            Assert.That(MachineBuildOutStages.Validate(new[] { -5, 10, 20 }), Is.Not.Null);

            Assert.That(MachineBuildOutStages.TryCreate(new[] { 25, 10, 50 }, null, out var rejected, out var error), Is.False);
            Assert.That(rejected, Is.Null);
            Assert.That(error, Is.Not.Null.And.Not.Empty);
            Assert.That(MachineBuildOutStages.TryCreate(new[] { 10, 25, 50 }, new Dictionary<string, int[]> { { "machine.press", new[] { 9, 3, 12 } } }, out _, out error), Is.False);
            Assert.That(error, Does.StartWith("machine.press"));
            Assert.That(MachineBuildOutStages.TryCreate(new[] { 10, 25, 50 }, new Dictionary<string, int[]> { { "", new[] { 1, 2, 3 } } }, out _, out _), Is.False);
            Assert.That(MachineBuildOutStages.TryCreate(new[] { 10, 25, 50 }, new Dictionary<string, int[]> { { "machine.press", new[] { 5, 15 } } }, out _, out error), Is.False, "a two-value override");
            Assert.That(error, Does.StartWith("machine.press"));
        }

        [Test]
        public void TheDefaultsAreTheFirstThreeExistingSpeedMilestonesOfEveryMachine()
        {
            var json = File.ReadAllText(ContentPath);
            var blocks = Regex.Matches(json, "\"milestones\":\\s*\\[(.*?)\\]", RegexOptions.Singleline)
                .Cast<Match>()
                .Select(block => Regex.Matches(block.Groups[1].Value, "\"level\":\\s*(\\d+)").Cast<Match>().Select(m => int.Parse(m.Groups[1].Value)).ToArray())
                .Where(levels => levels.Length > 0)
                .ToArray();
            Assert.That(blocks.Length, Is.GreaterThan(0), "the machine speed milestones");
            foreach (var levels in blocks)
            {
                Assert.That(levels.Take(2), Is.EqualTo(new[] { MachineBuildOutStages.DefaultFirstLevel, MachineBuildOutStages.DefaultSecondLevel }));
                Assert.That(levels, Does.Contain(MachineBuildOutStages.DefaultThirdLevel), "OD7-16: the third threshold is an existing milestone too");
            }
        }

        [Test]
        public void TheFixtureLevelsAreReachableWithinTheMachineMaxLevel()
        {
            // GS-3: the M2 fixture shows stages 1 to 3 at levels 10, 25 and 50; all are at or below every machine's maxLevel (100).
            var json = File.ReadAllText(ContentPath);
            var maxLevels = Regex.Matches(json, "\"maxLevel\":\\s*(\\d+)").Cast<Match>().Select(m => int.Parse(m.Groups[1].Value)).ToArray();
            Assert.That(maxLevels, Is.Not.Empty);
            Assert.That(maxLevels.Where(max => max >= 50), Is.Not.Empty);
            Assert.That(MachineBuildOutStages.Default.ThirdLevel, Is.LessThanOrEqualTo(maxLevels.Where(max => max >= 50).Min()));
        }

        [Test]
        public void TheLookupAllocatesNothing()
        {
            var stages = MachineBuildOutStages.Default;
            var sum = 0;
            for (var warm = 0; warm < 100; warm++)
            {
                sum += stages.StageFor("machine.press", warm) + stages.StageFor(warm);
            }

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var level = 0; level < 10000; level++)
            {
                sum += stages.StageFor("machine.press", level % 120) + stages.StageFor(level % 120);
            }

            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(allocated, Is.Zero);
            Assert.That(sum, Is.GreaterThan(0));
        }

        [Test]
        public void TheFunctionCannotWriteSimulationState()
        {
            // FR-001: the type's public surface and fields only mention primitives, strings and BCL collections, never a type of the Core assembly.
            AssertNoSimulationTypes(typeof(MachineBuildOutStages));
            var source = File.ReadAllText(SourcePath);
            Assert.That(source, Does.Not.Contain("using IdleFactory.Run"));
            Assert.That(source, Does.Not.Contain("using IdleFactory.Core"));
            Assert.That(source, Does.Not.Contain("using IdleFactory.Domain"));
            Assert.That(source, Does.Not.Contain("PermanentState"));
            Assert.That(source, Does.Not.Contain("RunSession"));
        }

        [Test]
        public void TheShippedAssetLoadsAndEqualsTheDefault()
        {
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<MachineBuildOutStageSettings>(MachineBuildOutStageSettings.AssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(MachineBuildOutStageSettings.AssetPath, Does.Not.Contain("/Resources/"));
            Assert.That(asset.TryCreate(out var stages, out var problem), Is.True, problem);
            Assert.That(stages.FirstLevel, Is.EqualTo(MachineBuildOutStages.Default.FirstLevel));
            Assert.That(stages.SecondLevel, Is.EqualTo(MachineBuildOutStages.Default.SecondLevel));
            Assert.That(stages.ThirdLevel, Is.EqualTo(MachineBuildOutStages.Default.ThirdLevel));
            for (var level = 0; level <= 100; level++)
            {
                Assert.That(stages.StageFor("machine.press", level), Is.EqualTo(MachineBuildOutStages.Default.StageFor("machine.press", level)));
            }
        }

        [Test]
        public void InvalidSerializedThresholdsFailClosedAndTheAssetIsNotChanged()
        {
            var asset = UnityEngine.ScriptableObject.CreateInstance<MachineBuildOutStageSettings>();
            try
            {
                var serialized = new UnityEditor.SerializedObject(asset);
                var thresholds = serialized.FindProperty("thresholds");
                thresholds.arraySize = 3;
                thresholds.GetArrayElementAtIndex(0).intValue = 25;
                thresholds.GetArrayElementAtIndex(1).intValue = 10;
                thresholds.GetArrayElementAtIndex(2).intValue = 50;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(asset.TryCreate(out var stages, out var problem), Is.False);
                Assert.That(stages, Is.Null);
                Assert.That(problem, Is.Not.Null.And.Not.Empty);

                thresholds.arraySize = 2;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(asset.TryCreate(out _, out _), Is.False, "wrong count");

                thresholds.arraySize = 3;
                thresholds.GetArrayElementAtIndex(0).intValue = 10;
                thresholds.GetArrayElementAtIndex(1).intValue = 25;
                thresholds.GetArrayElementAtIndex(2).intValue = 50;
                var overrides = serialized.FindProperty("overrides");
                overrides.arraySize = 1;
                overrides.GetArrayElementAtIndex(0).FindPropertyRelative("machineDefinitionId").stringValue = "";
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(asset.TryCreate(out _, out problem), Is.False, "an override without an id");

                overrides.GetArrayElementAtIndex(0).FindPropertyRelative("machineDefinitionId").stringValue = "machine.press";
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(asset.TryCreate(out _, out problem), Is.False, "an override without thresholds");

                SetOverrideThresholds(overrides.GetArrayElementAtIndex(0), 5, 15, 30);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(asset.TryCreate(out var withOverride, out problem), Is.True, problem);
                Assert.That(withOverride.StageFor("machine.press", 5), Is.EqualTo(1));
                Assert.That(withOverride.StageFor("machine.miner", 5), Is.EqualTo(0));

                overrides.arraySize = 2;
                overrides.GetArrayElementAtIndex(1).FindPropertyRelative("machineDefinitionId").stringValue = "machine.press";
                SetOverrideThresholds(overrides.GetArrayElementAtIndex(1), 5, 15, 30);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(asset.TryCreate(out _, out problem), Is.False, "duplicate override id");

                var before = UnityEngine.JsonUtility.ToJson(asset);
                asset.TryCreate(out _, out _);
                Assert.That(UnityEngine.JsonUtility.ToJson(asset), Is.EqualTo(before), "TryCreate does not change the asset");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(asset);
            }
        }

        private static void SetOverrideThresholds(UnityEditor.SerializedProperty entry, int first, int second, int third)
        {
            var list = entry.FindPropertyRelative("thresholds");
            list.arraySize = 3;
            list.GetArrayElementAtIndex(0).intValue = first;
            list.GetArrayElementAtIndex(1).intValue = second;
            list.GetArrayElementAtIndex(2).intValue = third;
        }

        internal static void AssertNoSimulationTypes(Type type)
        {
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            var used = new List<Type>();
            used.AddRange(type.GetFields(all).Select(field => field.FieldType));
            used.AddRange(type.GetProperties(all).Select(property => property.PropertyType));
            foreach (var method in type.GetMethods(all).Cast<MethodBase>().Concat(type.GetConstructors(all)))
            {
                used.AddRange(method.GetParameters().Select(parameter => parameter.ParameterType));
                if (method is MethodInfo info)
                {
                    used.Add(info.ReturnType);
                }
            }

            foreach (var used1 in used)
            {
                foreach (var leaf in Leaves(used1))
                {
                    Assert.That(leaf.Assembly.GetName().Name, Is.Not.EqualTo("IdleFactory.Core"), type.Name + " reaches " + leaf.FullName);
                    Assert.That(leaf.Namespace ?? string.Empty, Does.Not.StartWith("IdleFactory.Run").And.Not.StartWith("IdleFactory.Domain"), type.Name + " reaches " + leaf.FullName);
                }
            }
        }

        private static IEnumerable<Type> Leaves(Type type)
        {
            if (type.HasElementType)
            {
                return Leaves(type.GetElementType());
            }

            if (type.IsGenericType)
            {
                return type.GetGenericArguments().SelectMany(Leaves).Concat(new[] { type });
            }

            return new[] { type };
        }
    }
}
