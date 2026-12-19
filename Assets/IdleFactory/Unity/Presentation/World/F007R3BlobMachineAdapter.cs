using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// Production runtime bridge connecting the five F007 R3-blob 3D machine prefabs
    /// (miner, smelter, press, assembler, depot) to <see cref="DynamicVisualPool{T}"/> and
    /// <see cref="F007MachineAnimator"/> for the live gameplay factory view.
    /// Zero allocations on the steady-state AdvanceAll path.
    /// </summary>
    public sealed class F007R3BlobMachineAdapter : MonoBehaviour
    {
        public static readonly string[] CanonicalFamilies = { "miner", "smelter", "press", "assembler", "depot" };

        [SerializeField] private GameObject minerPrefab;
        [SerializeField] private GameObject smelterPrefab;
        [SerializeField] private GameObject pressPrefab;
        [SerializeField] private GameObject assemblerPrefab;
        [SerializeField] private GameObject depotPrefab;
        [SerializeField] private Transform poolRoot;

        private readonly Dictionary<string, DynamicVisualPool<GameObject>> pools =
            new Dictionary<string, DynamicVisualPool<GameObject>>(StringComparer.Ordinal);
        private readonly List<(string family, GameObject go, F007MachineAnimator anim, bool running)> activeEntries =
            new List<(string, GameObject, F007MachineAnimator, bool)>(64);

        private bool initialized;

        public int ActiveCount => activeEntries.Count;

        public void ConfigurePrefabs(GameObject miner, GameObject smelter, GameObject press, GameObject assembler, GameObject depot, Transform root = null)
        {
            minerPrefab = miner;
            smelterPrefab = smelter;
            pressPrefab = press;
            assemblerPrefab = assembler;
            depotPrefab = depot;
            poolRoot = root != null ? root : transform;
            initialized = false;
            EnsureInitialized();
        }

        public static string NormalizeFamily(string machineId)
        {
            if (string.IsNullOrEmpty(machineId))
            {
                return null;
            }

            if (machineId.IndexOf("miner", StringComparison.OrdinalIgnoreCase) >= 0) return "miner";
            if (machineId.IndexOf("smelter", StringComparison.OrdinalIgnoreCase) >= 0) return "smelter";
            if (machineId.IndexOf("press", StringComparison.OrdinalIgnoreCase) >= 0) return "press";
            if (machineId.IndexOf("assembler", StringComparison.OrdinalIgnoreCase) >= 0) return "assembler";
            if (machineId.IndexOf("depot", StringComparison.OrdinalIgnoreCase) >= 0) return "depot";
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
            initialized = true;
        }

        private void RegisterPool(string family, GameObject prefab, Transform root)
        {
            if (prefab == null)
            {
                return;
            }

            pools[family] = new DynamicVisualPool<GameObject>(
                () => Instantiate(prefab, root),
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
