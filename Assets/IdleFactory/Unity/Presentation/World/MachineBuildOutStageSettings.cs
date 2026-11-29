using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>One per-machine-definition override of the build-out thresholds (R11 keys them by machine definition id).</summary>
    [Serializable]
    public sealed class MachineBuildOutStageOverride
    {
        public string machineDefinitionId;
        public int[] thresholds = { MachineBuildOutStages.DefaultFirstLevel, MachineBuildOutStages.DefaultSecondLevel, MachineBuildOutStages.DefaultThirdLevel };
    }

    /// <summary>
    /// The authored thresholds of the machine build-out stages (T612, FR-027a, data-model MachineBuildOutStages). Presentation tuning data only
    /// (FR-001): it holds no simulation, content or save reference and is never mutated at runtime. Logic lives in <see cref="MachineBuildOutStages"/>;
    /// <see cref="TryCreate"/> validates the serialized values and fails closed. The asset is created through Unity tooling, never as hand-edited YAML.
    /// </summary>
    public sealed class MachineBuildOutStageSettings : ScriptableObject
    {
        public const string AssetPath = "Assets/IdleFactory/Art/F007/Settings/MachineBuildOutStageSettings.asset";

        [Tooltip("Exactly 3 strictly ascending machine levels (default 10, 25 and 50) that give stages 0 to 3; stage 3 is the fully built look.")]
        [SerializeField] private int[] thresholds = { MachineBuildOutStages.DefaultFirstLevel, MachineBuildOutStages.DefaultSecondLevel, MachineBuildOutStages.DefaultThirdLevel };
        [Tooltip("Optional thresholds of one machine definition id, instead of the defaults above.")]
        [SerializeField] private MachineBuildOutStageOverride[] overrides = Array.Empty<MachineBuildOutStageOverride>();

        /// <summary>Builds the immutable stage function. False with a <paramref name="problem"/> when any serialized value is invalid. Does not change this asset.</summary>
        public bool TryCreate(out MachineBuildOutStages stages, out string problem)
        {
            Dictionary<string, int[]> map = null;
            if (overrides != null && overrides.Length > 0)
            {
                map = new Dictionary<string, int[]>(overrides.Length, StringComparer.Ordinal);
                foreach (var entry in overrides)
                {
                    if (entry == null || string.IsNullOrEmpty(entry.machineDefinitionId))
                    {
                        stages = null;
                        problem = "a build-out override needs a machine definition id";
                        return false;
                    }

                    if (!map.TryAdd(entry.machineDefinitionId, entry.thresholds))
                    {
                        stages = null;
                        problem = "duplicate build-out override for " + entry.machineDefinitionId;
                        return false;
                    }
                }
            }

            return MachineBuildOutStages.TryCreate(thresholds, map, out stages, out problem);
        }
    }
}
