using System.Collections.Generic;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// The facility finish tier (T612, FR-027c, OD7-15, data-model FacilityFinishTiers): 1 to 3 ascending prestige counts give 2 to 4 tiers
    /// including tier 0, <c>tier(prestigeCount) = count(thresholds where prestigeCount &gt;= t)</c>. The input is the already persisted
    /// <c>PermanentState.PrestigeCount</c>, passed in by the caller as a value; this type holds no reference to the simulation, never writes it and
    /// adds no save field, so the tier survives every reset (a prestige only raises the count). It is pure, total and allocation-free, and adds no
    /// reward, currency, unlock, cost or rate (FR-001). Combines orthogonally with <see cref="MachineBuildOutStages"/> (FR-027a, FR-027c).
    /// The defaults 1, 3 and 6 are the prestige counts at which the existing rising prestige threshold (10 M x 1.1^n, content <c>prestige</c>)
    /// is still within a few runs of play; Game Systems may move them.
    /// </summary>
    public sealed class FacilityFinishTiers
    {
        public const int MinThresholds = 1;
        public const int MaxThresholds = 3;

        private readonly long[] thresholds;

        /// <summary>The shipped defaults: tiers 0 to 3 at prestige counts 1, 3 and 6.</summary>
        public static FacilityFinishTiers Default { get; } = new FacilityFinishTiers(new long[] { 1, 3, 6 });

        private FacilityFinishTiers(long[] thresholds)
        {
            this.thresholds = thresholds;
        }

        /// <summary>The number of thresholds (1 to 3).</summary>
        public int ThresholdCount => thresholds.Length;

        /// <summary>The number of tiers, tier 0 included (2 to 4).</summary>
        public int TierCount => thresholds.Length + 1;

        /// <summary>The prestige count that first shows tier <paramref name="index"/> + 1.</summary>
        public long ThresholdAt(int index) => thresholds[index];

        /// <summary>The problem of a threshold list, or null when it is valid: 1 to 3 entries, each at least 1, strictly ascending.</summary>
        public static string Validate(IReadOnlyList<long> candidate)
        {
            if (candidate == null)
            {
                return "the finish-tier thresholds are missing";
            }

            if (candidate.Count < MinThresholds || candidate.Count > MaxThresholds)
            {
                return "finish tiers need " + MinThresholds + " to " + MaxThresholds + " thresholds, not " + candidate.Count;
            }

            for (int i = 0; i < candidate.Count; i++)
            {
                if (candidate[i] < 1)
                {
                    return "a finish-tier threshold is a prestige count of at least 1";
                }

                if (i > 0 && candidate[i] <= candidate[i - 1])
                {
                    return "finish-tier thresholds must be strictly ascending";
                }
            }

            return null;
        }

        /// <summary>Builds a set from <paramref name="candidate"/> after validating it; the set copies the values.</summary>
        public static bool TryCreate(IReadOnlyList<long> candidate, out FacilityFinishTiers result, out string error)
        {
            result = null;
            error = Validate(candidate);
            if (error != null)
            {
                return false;
            }

            var copy = new long[candidate.Count];
            for (int i = 0; i < copy.Length; i++)
            {
                copy[i] = candidate[i];
            }

            result = new FacilityFinishTiers(copy);
            return true;
        }

        /// <summary>The tier (0 to <see cref="TierCount"/> - 1) for a persisted prestige count. A count below 1 is tier 0. Allocation-free.</summary>
        public int TierFor(long prestigeCount)
        {
            int tier = 0;
            for (int i = 0; i < thresholds.Length; i++)
            {
                if (prestigeCount >= thresholds[i])
                {
                    tier++;
                }
            }

            return tier;
        }
    }

    /// <summary>The finish look of a machine: its build-out stage (current level) and the facility finish tier (persisted prestige count), which combine independently (FR-027a, FR-027c).</summary>
    public readonly struct MachineFinish : System.IEquatable<MachineFinish>
    {
        public MachineFinish(int stage, int tier)
        {
            Stage = stage;
            Tier = tier;
        }

        public int Stage { get; }

        public int Tier { get; }

        /// <summary>The finish of a machine at <paramref name="level"/> with <paramref name="prestigeCount"/> prestiges. Pure, allocation-free.</summary>
        public static MachineFinish Of(MachineBuildOutStages stages, FacilityFinishTiers tiers, string machineDefinitionId, int level, long prestigeCount) =>
            new MachineFinish(stages.StageFor(machineDefinitionId, level), tiers.TierFor(prestigeCount));

        public bool Equals(MachineFinish other) => Stage == other.Stage && Tier == other.Tier;

        public override bool Equals(object obj) => obj is MachineFinish other && Equals(other);

        public override int GetHashCode() => Stage * 31 + Tier;
    }
}
