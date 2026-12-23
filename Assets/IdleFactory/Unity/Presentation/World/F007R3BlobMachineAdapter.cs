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

        /// <summary>The seconds between the clocks of neighbouring slots: chosen so that no two of twelve machines of one type come closer than 6 % of a cycle.</summary>
        public const float SlotPhaseSeconds = 7.69f;

        // The pads and the build preview are the same models in another tint. An empty pad is a little darker than one with a machine, a locked one clearly darker.
        private static readonly Color EmptyPadTint = new Color(0.74f, 0.74f, 0.76f, 1f);
        private static readonly Color LockedPadTint = new Color(0.58f, 0.57f, 0.58f, 1f);
        private static readonly Color PreviewTint = new Color(0.62f, 0.86f, 1.05f, 1f);
        private const string PadKey = "pad";
        private const string DepotFamily = "depot";

        private static readonly int TintId = Shader.PropertyToID("_Tint");
        private static readonly int EmissionStrengthId = Shader.PropertyToID("_EmissionStrength");
        private static readonly Dictionary<string, string> FamilyOfMachineId = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly char[] TokenSeparators = { '_', '-', '.', '/', ' ' };

        [SerializeField] private GameObject minerPrefab;
        [SerializeField] private GameObject smelterPrefab;
        [SerializeField] private GameObject pressPrefab;
        [SerializeField] private GameObject assemblerPrefab;
        [SerializeField] private GameObject depotPrefab;
        [Tooltip("The bare building pad of an empty or locked location.")]
        [SerializeField] private GameObject padPrefab;
        [Tooltip("The material of the production lines on the floor.")]
        [SerializeField] private Material pipeMaterial;
        [Tooltip("The material of steam and glow; without it the machines work without both.")]
        [SerializeField] private Material vapourMaterial;
        [Tooltip("The build-out stages 1 to 3 of the machines (FR-027a). A stage without a prefab shows the next lower one.")]
        [SerializeField] private StagePrefab[] stagePrefabs = Array.Empty<StagePrefab>();
        [Tooltip("The level thresholds of the stages; without the asset the default 10, 25 and 50 apply.")]
        [SerializeField] private MachineBuildOutStageSettings stageSettings;
        [SerializeField] private Transform poolRoot;
        [SerializeField] private float machineScale = 0.88f;
        [SerializeField] private float zBase = -3.2f;
        [SerializeField] private float elevationDegrees = 38.0f;
        [SerializeField] private float yawDegrees = 152.0f;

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
        // Everything the adapter knows about one instantiated model.
        private sealed class Model
        {
            public string Key;
            public GameObject Go;
            public F007MachineAnimator Animator;
            public F007TapSilhouette Silhouette;
            public F007MachineVents Vents;
            public Renderer[] Renderers;
            public float Emission;
            public bool Running;
            public Color Tint = Color.white;
            public Color BaseTint = Color.white;
            public float Glow = 1f;
            public int Stage;
            public bool StageReached;
            public double StageSince = double.NaN;
            public float Swell = 1f;
        }

        private readonly Dictionary<GameObject, Model> models = new Dictionary<GameObject, Model>();
        private readonly List<Model> active = new List<Model>(64);
        private readonly List<GameObject> ownedInstances = new List<GameObject>(64);
        private readonly Dictionary<int, Model> slotBindings = new Dictionary<int, Model>(32);
        private readonly List<int> stalePadsScratch = new List<int>(32);
        private readonly Dictionary<int, Model> padBindings = new Dictionary<int, Model>(32);
        private Model depotModel;
        private Model previewModel;
        private F007DepotStock depotStock;
        private float frontRowY;
        private float backRowY;
        private MaterialPropertyBlock lookBlock;
        private F007VapourView vapour;
        private readonly List<int> staleSlotsScratch = new List<int>(16);

        private bool initialized;

        /// <summary>The machines that are placed now (building pads, the depot of the site and the build preview are not machines).</summary>
        public int ActiveCount
        {
            get
            {
                var count = 0;
                for (var i = 0; i < active.Count; i++)
                {
                    count += active[i].Key != PadKey && active[i] != depotModel && active[i] != previewModel ? 1 : 0;
                }

                return count;
            }
        }

        public Material PipeMaterial => pipeMaterial;

        /// <summary>The steam and the glow of the machines, or null before the first frame and in a look without them.</summary>
        public F007VapourView Vapour => vapour;
        public float ElevationDegrees => elevationDegrees;

        /// <summary>The point on the pad surface above a plate centre, at the depth of that pad: a mark there lies on the pad and a machine in front of it covers it.</summary>
        public Vector3 PadSurface(Vector3 plateCentre)
        {
            const float PadHeight = 0.25f;
            plateCentre.z = DepthFor(plateCentre.y);
            return plateCentre + DimetricRotation * Vector3.up * (PadHeight * machineScale);
        }

        /// <summary>Turns a sprite into the plane of the pads: a square mark then lies on its pad.</summary>
        public Quaternion PadPlane => DimetricRotation * Quaternion.Euler(90f, 0f, 0f);

        /// <summary>True when this adapter draws the pads of empty and locked locations; the flat slot sprites then stay hidden.</summary>
        public bool DrawsPads => padPrefab != null;

        public bool DrawsDepot => depotPrefab != null;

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

            if (vapour != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(vapour.gameObject);
                }
                else
                {
                    DestroyImmediate(vapour.gameObject);
                }

                vapour = null;
            }

            slotBindings.Clear();
            padBindings.Clear();
            depotModel = null;
            depotStock = null;
            previewModel = null;
            models.Clear();
            active.Clear();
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
            RegisterPool(DepotFamily, depotPrefab, root);
            RegisterPool(PadKey, padPrefab, root);
            RegisterStages(root);
            EnsureKeyLight(root);
            if (vapourMaterial != null)
            {
                vapour = new GameObject("Steam and glow").AddComponent<F007VapourView>();
                vapour.transform.SetParent(root, false);
                vapour.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                vapour.Configure(vapourMaterial);
            }

            initialized = true;
        }

        /// <summary>How every model of the site stands: turned to the three-quarter view and tilted to the view elevation.</summary>
        public Quaternion DimetricRotation =>
            Quaternion.AngleAxis(-elevationDegrees, Vector3.right) * Quaternion.AngleAxis(yawDegrees, Vector3.up);

        private float DepthFor(float plateY)
        {
            var yFrontRow = frontRowY;
            var yBackRow = backRowY;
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
                    models[go] = Describe(family, go);
                    return go;
                },
                onRent: go => go.SetActive(true),
                onReturn: go => go.SetActive(false));
        }

        private static Model Describe(string key, GameObject go)
        {
            var model = new Model
            {
                Key = key,
                Go = go,
                Animator = go.GetComponent<F007MachineAnimator>(),
                Silhouette = go.GetComponent<F007TapSilhouette>(),
                Vents = go.GetComponent<F007MachineVents>(),
                Renderers = go.GetComponentsInChildren<Renderer>(true),
            };
            foreach (var part in model.Renderers)
            {
                var material = part.sharedMaterial;
                if (material != null && material.HasProperty(EmissionStrengthId))
                {
                    model.Emission = Mathf.Max(model.Emission, material.GetFloat(EmissionStrengthId));
                }
            }

            return model;
        }

        /// <summary>True when the machine works on the right rim of its pad, where signs stand: the Smelter pours into a ladle there. Its signs take the left rim instead.</summary>
        public static bool WorksOnTheRightRim(string machineId) => string.Equals(NormalizeFamily(machineId), "smelter", StringComparison.Ordinal);

        /// <summary>True when parts of the machine lie on both front corners of its pad: the bottle and the sheets of a Press from level 10 on. Its signs stand higher then, beside the frame.</summary>
        public static bool FillsTheFrontOfItsPad(string machineId) => string.Equals(NormalizeFamily(machineId), "press", StringComparison.Ordinal);

        public bool HasFamily(string machineId)
        {
            EnsureInitialized();
            var family = NormalizeFamily(machineId);
            return family != null && pools.ContainsKey(family);
        }

        public GameObject Acquire(string machineId, Vector3 worldPosition, Quaternion rotation, bool running = true)
        {
            EnsureInitialized();
            return AcquireKey(NormalizeFamily(machineId), worldPosition, rotation, running, 0f)?.Go;
        }

        /// <summary>Like <see cref="Acquire"/>, with the model of the machine's build-out stage at <paramref name="level"/>.</summary>
        public GameObject AcquireAtLevel(string machineId, int level, Vector3 worldPosition, Quaternion rotation, bool running = true) =>
            AcquireKey(VisualKeyOf(machineId, level), worldPosition, rotation, running, 0f)?.Go;

        private Model AcquireKey(string key, Vector3 worldPosition, Quaternion rotation, bool running, float phaseSeconds)
        {
            if (key == null || !pools.TryGetValue(key, out var pool))
            {
                return null;
            }

            var model = models[pool.Rent()];
            model.Go.transform.SetPositionAndRotation(worldPosition, rotation);
            model.Running = running;
            if (model.Animator != null)
            {
                model.Animator.Restart(phaseSeconds);
            }

            active.Add(model);
            return model;
        }

        public void SetRunning(GameObject instance, bool running)
        {
            if (instance != null && models.TryGetValue(instance, out var model))
            {
                model.Running = running;
            }
        }

        public void Release(GameObject instance)
        {
            if (instance == null || !models.TryGetValue(instance, out var model) || !active.Remove(model))
            {
                return;
            }

            SetLook(model, Color.white, 1f);
            model.StageReached = false;
            model.StageSince = double.NaN;
            model.Swell = 1f;
            pools[model.Key].Return(instance);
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
                    if (visuals[i].Index == kv.Key && string.Equals(VisualKeyOf(visuals[i].MachineKey, visuals[i].MachineLevel), kv.Value.Key, StringComparison.Ordinal))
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

            frontRowY = yFrontRow;
            backRowY = yBackRow;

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
                var pos = new Vector3(basePos.x, basePos.y, DepthFor(basePos.y));
                slotBindings.TryGetValue(v.Index, out var model);
                if (model == null || model.Key != family)
                {
                    var previous = model;
                    model = AcquireKey(family, pos, dimRot, running, v.Index * SlotPhaseSeconds);
                    if (previous != null)
                    {
                        // The next build-out stage of the same machine goes on where the last one stood.
                        if (previous.Animator != null && model.Animator != null && SameFamily(previous.Key, family))
                        {
                            model.Animator.ContinueFrom(previous.Animator);
                            model.StageReached = stages.StageFor(v.MachineLevel) > previous.Stage;
                        }

                        Release(previous.Go);
                    }

                    model.Stage = stages.StageFor(v.MachineLevel);
                    slotBindings[v.Index] = model;
                    staleSlotsScratch.Remove(v.Index);
                }

                model.Go.transform.SetPositionAndRotation(pos, dimRot);
                model.Go.transform.localScale = scale * model.Swell;
                model.Running = running;
            }

            for (var i = 0; i < staleSlotsScratch.Count; i++)
            {
                var slotIndex = staleSlotsScratch[i];
                Release(slotBindings[slotIndex].Go);
                slotBindings.Remove(slotIndex);
            }

            SyncPads(visuals, slotWorldPosition);
        }

        private static bool SameFamily(string keyA, string keyB)
        {
            var a = keyA.IndexOf('_');
            var b = keyB.IndexOf('_');
            var length = a < 0 ? keyA.Length : a;
            return length == (b < 0 ? keyB.Length : b) && string.CompareOrdinal(keyA, 0, keyB, 0, length) == 0;
        }

        // The bare pad of every location without a machine.
        private void SyncPads(IReadOnlyList<SlotVisual> visuals, Func<int, Vector3> slotWorldPosition)
        {
            if (padPrefab == null)
            {
                return;
            }

            stalePadsScratch.Clear();
            stalePadsScratch.AddRange(padBindings.Keys);
            for (var i = 0; i < visuals.Count; i++)
            {
                var v = visuals[i];
                var wanted = v.MachineKey == null && v.Condition != SlotCondition.Occupied;
                if (!wanted)
                {
                    continue;
                }

                stalePadsScratch.Remove(v.Index);

                var position = slotWorldPosition(v.Index);
                position.z = DepthFor(position.y);
                if (!padBindings.TryGetValue(v.Index, out var pad))
                {
                    pad = AcquireKey(PadKey, position, DimetricRotation, false, 0f);
                    padBindings[v.Index] = pad;
                }

                pad.Go.transform.SetPositionAndRotation(position, DimetricRotation);
                pad.Go.transform.localScale = Vector3.one * machineScale;
                pad.BaseTint = v.Condition == SlotCondition.Locked ? LockedPadTint : EmptyPadTint;
                SetLook(pad, pad.BaseTint, 1f);
            }

            for (var i = 0; i < stalePadsScratch.Count; i++)
            {
                Release(padBindings[stalePadsScratch[i]].Go);
                padBindings.Remove(stalePadsScratch[i]);
            }
        }

        /// <summary>Shows the depot at its place with the store's fill (0 empty to 3 full, shown as crates beside the hall). It works while <paramref name="running"/>.</summary>
        public void ShowDepot(Vector3 worldPosition, int fill, bool running)
        {
            EnsureInitialized();
            if (depotPrefab == null)
            {
                return;
            }

            worldPosition.z = DepthFor(worldPosition.y);
            if (depotModel == null)
            {
                depotModel = AcquireKey(DepotFamily, worldPosition, DimetricRotation, running, 0f);
                depotStock = depotModel.Go.GetComponent<F007DepotStock>();
            }

            depotModel.Go.transform.SetPositionAndRotation(worldPosition, DimetricRotation);
            depotModel.Go.transform.localScale = Vector3.one * machineScale;
            depotModel.Running = running;
            if (depotStock != null)
            {
                depotStock.Show(fill);
            }
        }

        public void HideDepot()
        {
            if (depotModel != null)
            {
                Release(depotModel.Go);
                depotModel = null;
                depotStock = null;
            }
        }

        /// <summary>The depot model on show, or null.</summary>
        public GameObject DepotView => depotModel?.Go;

        /// <summary>Shows the chosen machine type as a cool, standing preview on an empty pad (FR-033); a null key removes it.</summary>
        public void ShowPreview(string machineId, Vector3 worldPosition)
        {
            EnsureInitialized();
            var key = VisualKeyOf(machineId, 1);
            if (previewModel != null && previewModel.Key != key)
            {
                Release(previewModel.Go);
                previewModel = null;
            }

            if (key == null || !pools.ContainsKey(key))
            {
                return;
            }

            worldPosition.z = DepthFor(worldPosition.y) - 0.05f; // in front of the pad it stands on
            if (previewModel == null)
            {
                previewModel = AcquireKey(key, worldPosition, DimetricRotation, false, 0f);
                previewModel.Animator?.Advance(0d, false, true); // a pooled model may still hold its last pose
            }

            previewModel.Go.transform.SetPositionAndRotation(worldPosition, DimetricRotation);
            previewModel.Go.transform.localScale = Vector3.one * machineScale;
            SetLook(previewModel, PreviewTint, 0f);
        }

        /// <summary>The preview model on show, or null.</summary>
        public GameObject PreviewView => previewModel?.Go;

        /// <summary>
        /// The slot whose machine (or bare pad) is drawn at a world point, or -1. The shape is the drawn silhouette of the model with a small border, so a chimney or a wheel belongs to its machine and the air beside it
        /// does not. Where two shapes cover the point, the front row wins; inside one row the nearer machine does.
        /// </summary>
        public int SlotAt(Vector2 world)
        {
            var best = -1;
            var bestY = float.PositiveInfinity;
            var bestX = float.PositiveInfinity;
            Pick(slotBindings, world, ref best, ref bestY, ref bestX);
            Pick(padBindings, world, ref best, ref bestY, ref bestX);
            return best;
        }

        private static void Pick(Dictionary<int, Model> bindings, Vector2 world, ref int best, ref float bestY, ref float bestX)
        {
            foreach (var binding in bindings)
            {
                var model = binding.Value;
                if (model.Silhouette == null)
                {
                    continue;
                }

                var offset = world - (Vector2)model.Go.transform.position;
                if (!model.Silhouette.Contains(offset))
                {
                    continue;
                }

                var y = model.Go.transform.position.y;
                var x = Mathf.Abs(offset.x);
                if (y < bestY - 0.01f || (y < bestY + 0.01f && x < bestX))
                {
                    best = binding.Key;
                    bestY = y;
                    bestX = x;
                }
            }
        }

        /// <summary>Tints the whole machine of a slot (the build card mutes the occupied locations, FR-032); white restores the authored look. A location without a machine tints its pad.</summary>
        public void SetSlotTint(int slotIndex, Color tint)
        {
            if (slotBindings.TryGetValue(slotIndex, out var model))
            {
                SetLook(model, tint, model.Glow);
            }
            else if (padBindings.TryGetValue(slotIndex, out var pad))
            {
                SetLook(pad, pad.BaseTint * tint, 1f);
            }
        }

        /// <summary>The tint a slot's machine draws with now (its bare pad's without a machine, white without either).</summary>
        public Color SlotTintOf(int slotIndex) => slotBindings.TryGetValue(slotIndex, out var model) || padBindings.TryGetValue(slotIndex, out model) ? model.Tint : Color.white;

        /// <summary>The glow of a slot's machine: 1 with its lamps on, 0 with them out (-1 without a machine).</summary>
        public float SlotGlowOf(int slotIndex) => slotBindings.TryGetValue(slotIndex, out var model) ? model.Glow : -1f;

        private void SetLook(Model model, Color tint, float glow)
        {
            if (model.Tint == tint && model.Glow == glow)
            {
                return;
            }

            model.Tint = tint;
            model.Glow = glow;
            var plain = tint == Color.white && glow >= 1f;
            if (!plain)
            {
                lookBlock ??= new MaterialPropertyBlock();
                lookBlock.SetColor(TintId, tint);
                lookBlock.SetFloat(EmissionStrengthId, model.Emission * glow);
            }

            for (var i = 0; i < model.Renderers.Length; i++)
            {
                model.Renderers[i].SetPropertyBlock(plain ? null : lookBlock); // without a block a machine stays in the SRP batch
            }
        }

        /// <summary>Returns every slot-bound machine to its pool (the look changed to one that does not draw R3-blob machines).</summary>
        public void ReleaseSlots()
        {
            foreach (var model in slotBindings.Values)
            {
                Release(model.Go);
            }

            foreach (var pad in padBindings.Values)
            {
                Release(pad.Go);
            }

            slotBindings.Clear();
            padBindings.Clear();
            HideDepot();
            ShowPreview(null, Vector3.zero);
            if (vapour != null)
            {
                // Nothing advances this adapter any more, so its last steam would stay over the other look.
                vapour.Begin();
                vapour.End();
            }
        }

        /// <summary>The machine of a location, or its bare pad.</summary>
        public GameObject ShownViewOf(int slotIndex) => BoundViewOf(slotIndex) ?? (padBindings.TryGetValue(slotIndex, out var pad) ? pad.Go : null);

        public GameObject BoundViewOf(int slotIndex) =>
            slotBindings.TryGetValue(slotIndex, out var model) ? model.Go : null;

        /// <summary>Moves every shown machine to a presentation time. The time is a double, so a session of many hours still moves in even steps.</summary>
        public void AdvanceAll(double timeSeconds, bool reducedMotion)
        {
            if (vapour != null)
            {
                vapour.Begin();
            }

            for (var i = 0; i < active.Count; i++)
            {
                var model = active[i];
                if (model.Animator != null && model != previewModel)
                {
                    model.Animator.Advance(timeSeconds, model.Running, reducedMotion);
                    SetLook(model, model.Tint, model.Animator.Activity);
                    if (model.StageReached || !double.IsNaN(model.StageSince))
                    {
                        ShowNewStage(model, timeSeconds, reducedMotion);
                    }

                    if (vapour != null && model.Vents != null && model.Animator.Activity > 0f)
                    {
                        AddSteam(model, timeSeconds, reducedMotion);
                    }
                }
            }

            if (vapour != null)
            {
                vapour.End();
            }
        }

        // Steam: few, slow and thin puffs that leave a chimney, grow and fade. A quad stands a little in front of the point it belongs to, so the model does not cut it.
        private const int PuffsPerChimney = 4;
        private const float PuffSeconds = 4.4f;
        private const float PuffRise = 0.8f;
        private const float PuffDrift = 0.36f;
        private const float SteamOpacity = 0.6f;
        private const float InFront = 0.35f;
        private static readonly Color SteamColour = new Color(0.93f, 0.91f, 0.88f, 1f);
        private static readonly Color GlowColour = new Color(1f, 0.46f, 0.12f, 0f);

        // The working machine alone steams and glows; both come and go with its speed. Under reduced motion no steam rises and the glow stands still.
        private void AddSteam(Model model, double time, bool reducedMotion)
        {
            var place = model.Go.transform;
            var activity = model.Animator.Activity;
            // Machines side by side must not steam in step: their places differ by more than a puff.
            var offset = place.position.x * 0.37f + place.position.y * 0.61f;
            if (!reducedMotion)
            {
                var mouth = place.TransformPoint(model.Vents.Chimney);
                for (var i = 0; i < PuffsPerChimney; i++)
                {
                    var age = Mathf.Repeat((float)(time / PuffSeconds % 1d) + offset + i / (float)PuffsPerChimney, 1f);
                    var opacity = SteamOpacity * activity * Mathf.Min(1f, age * 6f) * (1f - age);
                    var centre = mouth + new Vector3(PuffDrift * age * age, 0.05f + PuffRise * age, -InFront);
                    vapour.Add(centre, Mathf.Lerp(0.16f, 0.42f, Mathf.Sqrt(age)), Premultiplied(SteamColour * model.Tint, opacity));
                }
            }

            var flicker = reducedMotion ? 1f : 0.86f + 0.09f * Mathf.Sin((float)((time * 0.9d + offset) % 1d) * 2f * Mathf.PI) + 0.05f * Mathf.Sin((float)((time * 2.3d + offset) % 1d) * 2f * Mathf.PI);
            for (var i = 0; i < model.Vents.HotSpotCount; i++)
            {
                vapour.Add(place.TransformPoint(model.Vents.HotSpot(i)) + new Vector3(0f, 0f, -InFront), i == 0 ? 0.40f : 0.28f, GlowColour * model.Tint * (0.32f * activity * flicker));
            }
        }

        /// <summary>How long a machine shows that it reached its next build-out stage.</summary>
        public const float StageMomentSeconds = 0.9f;

        private const int DustPuffs = 10;
        private static readonly Color DustColour = new Color(0.86f, 0.81f, 0.74f, 1f);
        private static readonly Color StageLight = new Color(1f, 0.74f, 0.34f, 0f);

        // The new stage swells up once and settles, dust leaves its pad on every side and a warm light goes over it. Reduced motion shows the new model alone.
        private void ShowNewStage(Model model, double time, bool reducedMotion)
        {
            if (model.StageReached)
            {
                model.StageReached = false;
                model.StageSince = time;
            }

            var age = (float)(time - model.StageSince) / StageMomentSeconds;
            var over = reducedMotion || age < 0f || age >= 1f;
            model.Swell = over ? 1f : 1f + 0.09f * Mathf.Sin(age * 2f * Mathf.PI) * (1f - age);
            model.Go.transform.localScale = Vector3.one * (machineScale * model.Swell);
            if (over)
            {
                model.StageSince = double.NaN;
                return;
            }

            if (vapour == null)
            {
                return;
            }

            var place = model.Go.transform;
            var spread = 1f - (1f - age) * (1f - age);
            for (var i = 0; i < DustPuffs; i++)
            {
                var turn = (i + 0.5f) / DustPuffs * 2f * Mathf.PI;
                var rim = new Vector3(Mathf.Cos(turn), 0.12f, Mathf.Sin(turn)) * (1.15f + 0.65f * spread);
                rim.y = 0.12f + 0.25f * spread;
                vapour.Add(place.TransformPoint(rim), 0.16f + 0.26f * spread, Premultiplied(DustColour, 0.75f * (1f - age)));
            }

            vapour.Add(place.TransformPoint(new Vector3(0f, 1.3f, 0f)) + new Vector3(0f, 0f, -2f), 1.7f, StageLight * (0.36f * (1f - age) * (1f - age)));
        }

        private static Color Premultiplied(Color colour, float opacity) => new Color(colour.r * opacity, colour.g * opacity, colour.b * opacity, opacity);

        public VisualPoolStats TotalStats()
        {
            EnsureInitialized();
            int inst = 0, inUse = 0, avail = 0, hwm = 0, reuse = 0, growth = 0;
            foreach (var pool in pools.Values)
            {
                var s = pool.Snapshot();
                inst += s.Instantiated;
                inUse += s.Active;
                avail += s.Available;
                hwm += s.HighWaterMark;
                reuse += s.ReuseCount;
                growth += s.GrowthEvents;
            }

            return new VisualPoolStats(inst, inUse, avail, hwm, reuse, growth);
        }
    }
}
