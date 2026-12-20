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

        private static readonly char[] TokenSeparators = { '_', '-', '.', '/', ' ' };

        [SerializeField] private GameObject minerPrefab;
        [SerializeField] private GameObject smelterPrefab;
        [SerializeField] private GameObject pressPrefab;
        [SerializeField] private GameObject assemblerPrefab;
        [SerializeField] private GameObject depotPrefab;
        [SerializeField] private Transform poolRoot;
        [SerializeField] private float machineScale = 0.88f;
        [SerializeField] private float zBase = -3.2f;
        [SerializeField] private float elevationDegrees = 30.0f;
        [SerializeField] private float yawDegrees = 180.0f;

        private Light ownedKeyLight;
        private readonly Dictionary<string, DynamicVisualPool<GameObject>> pools =
            new Dictionary<string, DynamicVisualPool<GameObject>>(StringComparer.Ordinal);
        private readonly List<(string family, GameObject go, F007MachineAnimator anim, bool running)> activeEntries =
            new List<(string, GameObject, F007MachineAnimator, bool)>(64);
        private readonly Dictionary<int, (string family, GameObject go)> slotBindings =
            new Dictionary<int, (string, GameObject)>(32);
        private readonly List<GameObject> ownedInstances = new List<GameObject>(64);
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
            EnsureKeyLight(root);
            initialized = true;
        }

        private Quaternion DimetricRotation =>
            Quaternion.AngleAxis(-elevationDegrees, Vector3.right) * Quaternion.AngleAxis(yawDegrees, Vector3.up);

        private float DepthFor(float plateY, float yFrontRow)
        {
            // Keep all 3D machines in front of the z=0 deck sprite plane while preserving
            // back-to-front depth sorting across rows within camera near-clip (-9.7) .. deck (0).
            return zBase + (plateY - yFrontRow) * 0.25f;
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
            var family = NormalizeFamily(machineId);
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
                    if (visuals[i].Index == kv.Key && NormalizeFamily(visuals[i].MachineKey) == kv.Value.family)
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
            for (var i = 0; i < visuals.Count; i++)
            {
                var fy = slotWorldPosition(visuals[i].Index).y;
                if (fy < yFrontRow)
                {
                    yFrontRow = fy;
                }
            }

            if (float.IsInfinity(yFrontRow))
            {
                yFrontRow = 0f;
            }

            var dimRot = DimetricRotation;
            var scale = Vector3.one * machineScale;

            for (var i = 0; i < visuals.Count; i++)
            {
                var v = visuals[i];
                var family = NormalizeFamily(v.MachineKey);
                if (family == null || !pools.ContainsKey(family))
                {
                    continue;
                }

                var running = string.IsNullOrEmpty(v.BadgeKey)
                              || string.Equals(v.BadgeKey, "running", StringComparison.OrdinalIgnoreCase);
                var basePos = slotWorldPosition(v.Index);
                var pos = new Vector3(basePos.x, basePos.y, DepthFor(basePos.y, yFrontRow));
                if (slotBindings.TryGetValue(v.Index, out var existing) && existing.family == family)
                {
                    existing.go.transform.SetPositionAndRotation(pos, dimRot);
                    existing.go.transform.localScale = scale;
                    SetRunning(existing.go, running);
                }
                else
                {
                    var go = Acquire(v.MachineKey, pos, dimRot, running);
                    if (go != null)
                    {
                        go.transform.localScale = scale;
                        slotBindings[v.Index] = (family, go);
                    }
                }
            }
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
