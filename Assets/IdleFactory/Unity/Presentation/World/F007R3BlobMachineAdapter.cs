using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// Production runtime bridge connecting the five F007 R3-blob 3D machine prefabs
    /// (miner, smelter, press, assembler, depot) to <see cref="DynamicVisualPool{T}"/> and
    /// <see cref="F007MachineAnimator"/> for the live gameplay factory view (<see cref="SlotGridView"/>).
    /// Zero allocations on the steady-state AdvanceAll path.
    /// </summary>
    public sealed class F007R3BlobMachineAdapter : MonoBehaviour
    {
        public static readonly string[] CanonicalFamilies = { "miner", "smelter", "press", "assembler", "depot" };

        /// <summary>The world depth in front of every machine: the tallest one reaches about -6 in the front row, the near plane of the factory camera lies at -9.7.</summary>
        public const float OverlayDepth = -8f;

        // The back row keeps this distance to the sprite plane at any row pitch, so no machine sinks into the floor.
        private const float BackRowDepth = -1.3f;

        private static readonly int TintId = Shader.PropertyToID("_Tint");
        private static readonly Dictionary<string, string> FamilyOfMachineId = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly char[] TokenSeparators = { '_', '-', '.', '/', ' ' };

        [SerializeField] private GameObject minerPrefab;
        [SerializeField] private GameObject smelterPrefab;
        [SerializeField] private GameObject pressPrefab;
        [SerializeField] private GameObject assemblerPrefab;
        [SerializeField] private GameObject depotPrefab;
        [Tooltip("The build-out stages 1 to 3 of the machines (FR-027a). A stage without a prefab shows the next lower one.")]
        [SerializeField] private StagePrefab[] stagePrefabs = Array.Empty<StagePrefab>();
        [Tooltip("The level thresholds of the stages; without the asset the default 10, 25 and 50 apply.")]
        [SerializeField] private MachineBuildOutStageSettings stageSettings;
        [SerializeField] private Transform poolRoot;
        [SerializeField] private float machineScale = 0.88f;
        [SerializeField] private float zBase = -3.2f;
        [SerializeField] private float elevationDegrees = 30.0f;
        [SerializeField] private float yawDegrees = 180.0f;

        /// <summary>The prefab of one machine family at one build-out stage (1 to 3).</summary>
        [Serializable]
        public struct StagePrefab
        {
            public string family;
            public int stage;
            public GameObject prefab;
        }

        private Light ownedKeyLight;
        // Per family the pool key of each stage: the family itself for stage 0, and the next lower stage that has a prefab for a missing one.
        private readonly Dictionary<string, string[]> stageKeys = new Dictionary<string, string[]>(StringComparer.Ordinal);
        private MachineBuildOutStages stages = MachineBuildOutStages.Default;
        private readonly Dictionary<string, DynamicVisualPool<GameObject>> pools =
            new Dictionary<string, DynamicVisualPool<GameObject>>(StringComparer.Ordinal);
        private readonly List<(string family, GameObject go, F007MachineAnimator anim, bool running)> activeEntries =
            new List<(string, GameObject, F007MachineAnimator, bool)>(64);
        private readonly Dictionary<int, (string family, GameObject go)> slotBindings =
            new Dictionary<int, (string, GameObject)>(32);
        private readonly List<GameObject> ownedInstances = new List<GameObject>(64);
        private readonly Dictionary<GameObject, Color> tints = new Dictionary<GameObject, Color>();
        private readonly List<Renderer> rendererScratch = new List<Renderer>(32);
        private MaterialPropertyBlock tintBlock;
        private readonly List<int> staleSlotsScratch = new List<int>(16);

        private bool initialized;

        public int ActiveCount => activeEntries.Count;

        public void ConfigurePrefabs(GameObject miner, GameObject smelter, GameObject press, GameObject assembler, GameObject depot, Transform root = null)
        {
            ClearAllOwned();
            minerPrefab = miner;
            smelterPrefab = smelter;
            pressPrefab = press;
            assemblerPrefab = assembler;
            depotPrefab = depot;
            poolRoot = root != null ? root : transform;
            initialized = false;
            EnsureInitialized();
        }

        private void OnDestroy()
        {
            ClearAllOwned();
        }

        private void ClearAllOwned()
        {
            if (ownedKeyLight != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(ownedKeyLight.gameObject);
                }
                else
                {
                    DestroyImmediate(ownedKeyLight.gameObject);
                }

                ownedKeyLight = null;
            }

            slotBindings.Clear();
            tints.Clear();
            activeEntries.Clear();
            pools.Clear();
            for (var i = 0; i < ownedInstances.Count; i++)
            {
                if (ownedInstances[i] != null)
                {
                    if (Application.isPlaying)
                    {
                        Destroy(ownedInstances[i]);
                    }
                    else
                    {
                        DestroyImmediate(ownedInstances[i]);
                    }
                }
            }

            ownedInstances.Clear();
            initialized = false;
        }

        /// <summary>Token-exact canonical family lookup (prevents false positives like "compressor" matching "press").</summary>
        public static string NormalizeFamily(string machineId)
        {
            if (string.IsNullOrEmpty(machineId))
            {
                return null;
            }

            // The id of every machine is looked up on each dirty render, so the split happens once per id.
            if (!FamilyOfMachineId.TryGetValue(machineId, out var family))
            {
                family = FindFamily(machineId);
                FamilyOfMachineId[machineId] = family;
            }

            return family;
        }

        private static string FindFamily(string machineId)
        {
            var tokens = machineId.Split(TokenSeparators, StringSplitOptions.RemoveEmptyEntries);
            for (var i = tokens.Length - 1; i >= 0; i--)
            {
                var token = tokens[i];
                if (string.Equals(token, "miner", StringComparison.OrdinalIgnoreCase)) return "miner";
                if (string.Equals(token, "smelter", StringComparison.OrdinalIgnoreCase)) return "smelter";
                if (string.Equals(token, "press", StringComparison.OrdinalIgnoreCase)) return "press";
                if (string.Equals(token, "assembler", StringComparison.OrdinalIgnoreCase)) return "assembler";
                if (string.Equals(token, "depot", StringComparison.OrdinalIgnoreCase)) return "depot";
            }

            return null;
        }

        public void EnsureInitialized()
        {
            if (initialized)
            {
                return;
            }

            pools.Clear();
            var root = poolRoot != null ? poolRoot : transform;
            RegisterPool("miner", minerPrefab, root);
            RegisterPool("smelter", smelterPrefab, root);
            RegisterPool("press", pressPrefab, root);
            RegisterPool("assembler", assemblerPrefab, root);
            RegisterPool("depot", depotPrefab, root);
            RegisterStages(root);
            EnsureKeyLight(root);
            initialized = true;
        }

        private Quaternion DimetricRotation =>
            Quaternion.AngleAxis(-elevationDegrees, Vector3.right) * Quaternion.AngleAxis(yawDegrees, Vector3.up);

        private float DepthFor(float plateY, float yFrontRow, float yBackRow)
        {
            // Keep all 3D machines in front of the z=0 deck sprite plane while preserving
            // back-to-front depth sorting across rows within camera near-clip (-9.7) .. deck (0).
            var span = yBackRow - yFrontRow;
            var slope = span > 0f ? Mathf.Min(0.25f, (BackRowDepth - zBase) / span) : 0.25f;
            return zBase + (plateY - yFrontRow) * slope;
        }

        private void EnsureKeyLight(Transform root)
        {
            if (ownedKeyLight != null)
            {
                return;
            }

            var existingLights = FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (var i = 0; i < existingLights.Length; i++)
            {
                if (existingLights[i].type == LightType.Directional && existingLights[i].enabled)
                {
                    return;
                }
            }

            var go = new GameObject("F007 R3-Blob Key Light");
            go.transform.SetParent(root, false);
            go.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
            ownedKeyLight = go.AddComponent<Light>();
            ownedKeyLight.type = LightType.Directional;
            ownedKeyLight.color = new Color(1.0f, 0.92f, 0.80f, 1f);
            ownedKeyLight.intensity = 1.65f;
            ownedKeyLight.shadows = LightShadows.None;
        }

        private void RegisterStages(Transform root)
        {
            stages = MachineBuildOutStages.Default;
            if (stageSettings != null)
            {
                if (stageSettings.TryCreate(out var authored, out var problem))
                {
                    stages = authored;
                }
                else
                {
                    Debug.LogError("f007.stages.invalid: " + problem + "; the default thresholds apply.", this);
                }
            }

            stageKeys.Clear();
            for (var f = 0; f < CanonicalFamilies.Length; f++)
            {
                var family = CanonicalFamilies[f];
                var keys = new string[MachineBuildOutStages.StageCount];
                keys[0] = family;
                for (var stage = 1; stage < keys.Length; stage++)
                {
                    keys[stage] = keys[stage - 1];
                    for (var i = 0; stagePrefabs != null && i < stagePrefabs.Length; i++)
                    {
                        if (stagePrefabs[i].stage == stage && stagePrefabs[i].prefab != null && string.Equals(stagePrefabs[i].family, family, StringComparison.Ordinal))
                        {
                            keys[stage] = family + "_s" + stage.ToString(System.Globalization.CultureInfo.InvariantCulture);
                            RegisterPool(keys[stage], stagePrefabs[i].prefab, root);
                        }
                    }
                }

                stageKeys[family] = keys;
            }
        }

        /// <summary>The pool key of a machine at its level: its family, with the build-out stage appended from stage 1 on (for example <c>miner_s2</c>); null for an unknown machine.</summary>
        public string VisualKeyOf(string machineId, int level)
        {
            EnsureInitialized();
            var family = NormalizeFamily(machineId);
            return family != null && stageKeys.TryGetValue(family, out var keys) ? keys[stages.StageFor(level)] : null;
        }

        private void RegisterPool(string family, GameObject prefab, Transform root)
        {
            if (prefab == null)
            {
                return;
            }

            pools[family] = new DynamicVisualPool<GameObject>(
                () =>
                {
                    var go = Instantiate(prefab, root);
                    ownedInstances.Add(go);
                    return go;
                },
                onRent: go => go.SetActive(true),
                onReturn: go => go.SetActive(false));
        }

        public bool HasFamily(string machineId)
        {
            EnsureInitialized();
            var family = NormalizeFamily(machineId);
            return family != null && pools.ContainsKey(family);
        }

        public GameObject Acquire(string machineId, Vector3 worldPosition, Quaternion rotation, bool running = true)
        {
            EnsureInitialized();
            return AcquireKey(NormalizeFamily(machineId), worldPosition, rotation, running);
        }

        private GameObject AcquireKey(string family, Vector3 worldPosition, Quaternion rotation, bool running)
        {
            if (family == null || !pools.TryGetValue(family, out var pool))
            {
                return null;
            }

            var go = pool.Rent();
            go.transform.SetPositionAndRotation(worldPosition, rotation);
            var anim = go.GetComponent<F007MachineAnimator>();
            activeEntries.Add((family, go, anim, running));
            return go;
        }

        public void SetRunning(GameObject instance, bool running)
        {
            for (var i = 0; i < activeEntries.Count; i++)
            {
                if (activeEntries[i].go == instance)
                {
                    var e = activeEntries[i];
                    activeEntries[i] = (e.family, e.go, e.anim, running);
                    return;
                }
            }
        }

        public void Release(GameObject instance)
        {
            if (instance == null)
            {
                return;
            }

            ApplyTint(instance, Color.white);
            for (var i = activeEntries.Count - 1; i >= 0; i--)
            {
                if (activeEntries[i].go == instance)
                {
                    var family = activeEntries[i].family;
                    activeEntries.RemoveAt(i);
                    if (pools.TryGetValue(family, out var pool))
                    {
                        pool.Return(instance);
                    }

                    return;
                }
            }
        }

        /// <summary>
        /// Synchronizes live <see cref="SlotGridView"/> slot visuals to pooled F007 R3-blob 3D machines.
        /// Places new machines, releases removed/replaced machines, and updates running state deterministically.
        /// </summary>
        public void SyncSlots(IReadOnlyList<SlotVisual> visuals, Func<int, Vector3> slotWorldPosition)
        {
            EnsureInitialized();
            if (visuals == null || slotWorldPosition == null)
            {
                return;
            }

            staleSlotsScratch.Clear();
            foreach (var kv in slotBindings)
            {
                var found = false;
                for (var i = 0; i < visuals.Count; i++)
                {
                    if (visuals[i].Index == kv.Key && string.Equals(VisualKeyOf(visuals[i].MachineKey, visuals[i].MachineLevel), kv.Value.family, StringComparison.Ordinal))
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    staleSlotsScratch.Add(kv.Key);
                }
            }

            for (var i = 0; i < staleSlotsScratch.Count; i++)
            {
                var slotIndex = staleSlotsScratch[i];
                Release(slotBindings[slotIndex].go);
                slotBindings.Remove(slotIndex);
            }

            var yFrontRow = float.PositiveInfinity;
            var yBackRow = float.NegativeInfinity;
            for (var i = 0; i < visuals.Count; i++)
            {
                var fy = slotWorldPosition(visuals[i].Index).y;
                yFrontRow = Mathf.Min(yFrontRow, fy);
                yBackRow = Mathf.Max(yBackRow, fy);
            }

            if (float.IsInfinity(yFrontRow))
            {
                yFrontRow = 0f;
                yBackRow = 0f;
            }

            var dimRot = DimetricRotation;
            var scale = Vector3.one * machineScale;

            for (var i = 0; i < visuals.Count; i++)
            {
                var v = visuals[i];
                var family = VisualKeyOf(v.MachineKey, v.MachineLevel);
                if (family == null || !pools.ContainsKey(family))
                {
                    continue;
                }

                var running = string.Equals(v.BadgeKey, SlotGridModel.BadgeRunningKey, StringComparison.Ordinal);
                var basePos = slotWorldPosition(v.Index);
                var pos = new Vector3(basePos.x, basePos.y, DepthFor(basePos.y, yFrontRow, yBackRow));
                if (slotBindings.TryGetValue(v.Index, out var existing) && existing.family == family)
                {
                    existing.go.transform.SetPositionAndRotation(pos, dimRot);
                    existing.go.transform.localScale = scale;
                    SetRunning(existing.go, running);
                }
                else
                {
                    var go = AcquireKey(family, pos, dimRot, running);
                    if (go != null)
                    {
                        go.transform.localScale = scale;
                        slotBindings[v.Index] = (family, go);
                    }
                }
            }
        }

        /// <summary>Tints the whole machine of a slot (the build card mutes the occupied locations, FR-032); white restores the authored look. Does nothing for a slot without a machine.</summary>
        public void SetSlotTint(int slotIndex, Color tint)
        {
            if (slotBindings.TryGetValue(slotIndex, out var binding))
            {
                ApplyTint(binding.go, tint);
            }
        }

        /// <summary>The tint a slot's machine draws with now (white without a machine).</summary>
        public Color SlotTintOf(int slotIndex) =>
            slotBindings.TryGetValue(slotIndex, out var binding) && tints.TryGetValue(binding.go, out var tint) ? tint : Color.white;

        private void ApplyTint(GameObject instance, Color tint)
        {
            var plain = tint == Color.white;
            var current = tints.TryGetValue(instance, out var before) ? before : Color.white;
            if (current == tint)
            {
                return;
            }

            instance.GetComponentsInChildren(true, rendererScratch);
            tintBlock ??= new MaterialPropertyBlock();
            tintBlock.SetColor(TintId, tint);
            for (var i = 0; i < rendererScratch.Count; i++)
            {
                rendererScratch[i].SetPropertyBlock(plain ? null : tintBlock); // without a block the machines stay in the SRP batch
            }

            rendererScratch.Clear();
            if (plain)
            {
                tints.Remove(instance);
            }
            else
            {
                tints[instance] = tint;
            }
        }

        /// <summary>Returns every slot-bound machine to its pool (the look changed to one that does not draw R3-blob machines).</summary>
        public void ReleaseSlots()
        {
            foreach (var binding in slotBindings.Values)
            {
                Release(binding.go);
            }

            slotBindings.Clear();
        }

        public GameObject BoundViewOf(int slotIndex) =>
            slotBindings.TryGetValue(slotIndex, out var b) ? b.go : null;

        public void AdvanceAll(float timeSeconds, bool reducedMotion)
        {
            for (var i = 0; i < activeEntries.Count; i++)
            {
                var e = activeEntries[i];
                if (e.anim != null)
                {
                    e.anim.Advance(timeSeconds, e.running, reducedMotion);
                }
            }
        }

        public VisualPoolStats TotalStats()
        {
            EnsureInitialized();
            int inst = 0, active = 0, avail = 0, hwm = 0, reuse = 0, growth = 0;
            foreach (var pool in pools.Values)
            {
                var s = pool.Snapshot();
                inst += s.Instantiated;
                active += s.Active;
                avail += s.Available;
                hwm += s.HighWaterMark;
                reuse += s.ReuseCount;
                growth += s.GrowthEvents;
            }

            return new VisualPoolStats(inst, active, avail, hwm, reuse, growth);
        }
    }
}
