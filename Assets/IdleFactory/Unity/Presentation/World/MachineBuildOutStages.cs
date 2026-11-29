using System;
using System.Collections.Generic;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// The build-out stage of a machine (T612, FR-027a, research R11, data-model MachineBuildOutStages): exactly 3 ascending machine levels give the
    /// stages 0 to 3, <c>stage(level) = count(thresholds where level &gt;= t)</c>. Stage 3 is the fully built look; no look is tied to level 100 or
    /// "maxed". The defaults 10, 25 and 50 (OD7-16) are the first three entries of the existing speed <c>milestones</c> in
    /// <c>iron-factory-content.json</c>. The function is pure and total, reads the machine's current level and nothing else, never persists, never writes and never
    /// reaches the simulation, so the stage follows the current level and drops back together with the levels after a prestige (O-3). It adds no
    /// reward, cost, rate, unlock or save value (FR-001). Stage and <see cref="FacilityFinishTiers"/> tier are two independent numbers; the art
    /// picks parts by both (FR-027a, FR-027c).
    /// A set is immutable, a lookup allocates nothing, and an optional per-definition override keys the thresholds by machine definition id (R11).
    /// </summary>
    public sealed class MachineBuildOutStages
    {
        /// <summary>The number of ascending thresholds a set carries.</summary>
        public const int ThresholdCount = 3;

        /// <summary>The number of stages: 0 to <see cref="ThresholdCount"/>.</summary>
        public const int StageCount = ThresholdCount + 1;

        public const int DefaultFirstLevel = 10;
        public const int DefaultSecondLevel = 25;
        public const int DefaultThirdLevel = 50;

        private readonly int first;
        private readonly int second;
        private readonly int third;
        private readonly Dictionary<string, MachineBuildOutStages> overrides;

        /// <summary>The shipped defaults: stages change at level 10, 25 and 50 for every machine type.</summary>
        public static MachineBuildOutStages Default { get; } = new MachineBuildOutStages(DefaultFirstLevel, DefaultSecondLevel, DefaultThirdLevel, null);

        private MachineBuildOutStages(int first, int second, int third, Dictionary<string, MachineBuildOutStages> overrides)
        {
            this.first = first;
            this.second = second;
            this.third = third;
            this.overrides = overrides;
        }

        /// <summary>The first level that shows stage 1.</summary>
        public int FirstLevel => first;

        /// <summary>The first level that shows stage 2.</summary>
        public int SecondLevel => second;

        /// <summary>The first level that shows stage 3, the fully built look.</summary>
        public int ThirdLevel => third;

        /// <summary>The problem of a threshold list, or null when it is valid: exactly <see cref="ThresholdCount"/> entries, each at least 1, strictly ascending.</summary>
        public static string Validate(IReadOnlyList<int> thresholds)
        {
            if (thresholds == null)
            {
                return "the build-out thresholds are missing";
            }

            if (thresholds.Count != ThresholdCount)
            {
                return "build-out stages need exactly " + ThresholdCount + " thresholds, not " + thresholds.Count;
            }

            if (thresholds[0] < 1)
            {
                return "a build-out threshold is a machine level of at least 1";
            }

            for (var i = 1; i < ThresholdCount; i++)
            {
                if (thresholds[i] <= thresholds[i - 1])
                {
                    return "build-out thresholds must be strictly ascending";
                }
            }

            return null;
        }

        /// <summary>Builds a set from <paramref name="thresholds"/> (validated) and optional per-machine-definition overrides (each validated too).</summary>
        public static bool TryCreate(IReadOnlyList<int> thresholds, IReadOnlyDictionary<string, int[]> perDefinition, out MachineBuildOutStages result, out string error)
        {
            result = null;
            error = Validate(thresholds);
            if (error != null)
            {
                return false;
            }

            Dictionary<string, MachineBuildOutStages> map = null;
            if (perDefinition != null && perDefinition.Count > 0)
            {
                map = new Dictionary<string, MachineBuildOutStages>(perDefinition.Count, StringComparer.Ordinal);
                foreach (var pair in perDefinition)
                {
                    if (string.IsNullOrEmpty(pair.Key))
                    {
                        error = "a build-out override needs a machine definition id";
                        return false;
                    }

                    var problem = Validate(pair.Value);
                    if (problem != null)
                    {
                        error = pair.Key + ": " + problem;
                        return false;
                    }

                    map[pair.Key] = new MachineBuildOutStages(pair.Value[0], pair.Value[1], pair.Value[2], null);
                }
            }

            result = new MachineBuildOutStages(thresholds[0], thresholds[1], thresholds[2], map);
            return true;
        }

        /// <summary>The stage (0 to 3) of a machine at <paramref name="level"/>. A level below 1 (an unbuilt location) is stage 0. Allocation-free.</summary>
        public int StageFor(int level)
        {
            return (level >= first ? 1 : 0) + (level >= second ? 1 : 0) + (level >= third ? 1 : 0);
        }

        /// <summary>The stage of machine <paramref name="machineDefinitionId"/> at <paramref name="level"/>: its override when one exists, else the default thresholds. Allocation-free.</summary>
        public int StageFor(string machineDefinitionId, int level)
        {
            if (overrides != null && machineDefinitionId != null && overrides.TryGetValue(machineDefinitionId, out var own))
            {
                return own.StageFor(level);
            }

            return StageFor(level);
        }
    }
}
