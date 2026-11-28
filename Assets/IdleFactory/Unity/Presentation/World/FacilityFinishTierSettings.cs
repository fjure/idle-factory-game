using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// The authored thresholds of the facility finish tiers (T612, FR-027c, data-model FacilityFinishTiers). Presentation tuning data only (FR-001):
    /// it holds no simulation, content or save reference and is never mutated at runtime. Logic lives in <see cref="FacilityFinishTiers"/>;
    /// <see cref="TryCreate"/> validates the serialized values and fails closed. The asset is created through Unity tooling, never as hand-edited YAML.
    /// </summary>
    public sealed class FacilityFinishTierSettings : ScriptableObject
    {
        public const string AssetPath = "Assets/IdleFactory/Art/F007/Settings/FacilityFinishTierSettings.asset";

        [Tooltip("1 to 3 strictly ascending prestige counts (default 1, 3, 6) that give tiers 1 to 3 after tier 0.")]
        [SerializeField] private long[] thresholds = { 1, 3, 6 };

        /// <summary>Builds the immutable tier function. False with a <paramref name="problem"/> when a serialized value is invalid. Does not change this asset.</summary>
        public bool TryCreate(out FacilityFinishTiers tiers, out string problem) => FacilityFinishTiers.TryCreate(thresholds, out tiers, out problem);
    }
}
