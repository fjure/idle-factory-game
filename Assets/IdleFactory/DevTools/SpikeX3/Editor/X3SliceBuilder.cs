using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using IdleFactory.DevTools.SpikeD2.Anim;
using IdleFactory.DevTools.SpikeX3;
using IdleFactory.Unity.Presentation.Look;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace IdleFactory.DevTools.SpikeD2.Editor
{
    /// <summary>
    /// F007-X3.1 Unity vertical slice (SPIKE ONLY). Compiled into <c>IdleFactory.SpikeD2.Editor</c> through <c>SpikeX3/Editor/X3SliceEditor.asmref</c> so it reuses
    /// the D2 spike's import, placement and prop helpers. Batch entry points:
    /// <list type="bullet">
    /// <item><c>D2SpikeBuilder.BuildX3Slice</c>: imports the X3.1 plates, writes the X3 material bank and prop meshes under <c>SpikeX3/Generated/</c> and saves the
    /// DevTools scene <c>SpikeX3/F007X3Slice.unity</c> (12 slot rigs x 4 machine families, era add-ons, environment movers, plate camera, UI document).</item>
    /// <item><c>D2SpikeBuilder.BuildX3SliceAndroid</c>: a GLES3 ARM64 IL2CPP development APK of only that scene, profiler not auto-connected.</item>
    /// </list>
    /// Writes no game scene, production prefab or Prototype/C asset; the D2 spike's own generated assets stay untouched. Needs the temporary <c>Assets/csc.rsp</c>.
    /// </summary>
    public static partial class D2SpikeBuilder
    {
        public const string X3Root = "Assets/IdleFactory/DevTools/SpikeX3";
        public const string X3ScenePath = X3Root + "/F007X3Slice.unity";
        private const string X3Generated = X3Root + "/Generated";
        private const string X3EnvDir = X3Root + "/Environment";
        private const string X3ContentPath = "Assets/IdleFactory/Content/Iron/iron-factory-content.json";
        private const string X3PanelSettingsPath = X3Generated + "/X3SlicePanelSettings.asset";
        private static readonly string[] X3Sets = { "base", "smelter", "assembler" };

        // era look: rim colour and ramp gain per prestige era (mechanical, electrified, automated, precision) on the D2 spike toon shader
        private static readonly Color[] EraRim = { new Color(0.55f, 0.66f, 0.90f), new Color(0.42f, 0.72f, 1.00f), new Color(0.38f, 0.88f, 0.80f), new Color(1.00f, 0.80f, 0.48f) };
        private static readonly float[] EraGain = { 2.0f, 2.1f, 2.2f, 2.35f };

        private static readonly Dictionary<string, string> X3MachineName = new Dictionary<string, string>
        {
            { "miner", "Erzförderer" }, { "smelter", "Schmelzofen" }, { "press", "Presse" }, { "assembler", "Montage" },
        };

        // environment movers anchored in the X3.1 hall (Unity world, metres): approximate places on the plate's buildings, not plate pixels
        private static readonly (string id, Vector3 position)[] X3EnvPlaces =
        {
            ("fans", new Vector3(-4.9f, 4.1f, 23.2f)),
            ("steam", new Vector3(-5.5f, 7.0f, 25.0f)),
            ("beacons", new Vector3(0f, 2.2f, 23.4f)),
            ("jib", new Vector3(0.6f, 6.2f, 23.0f)),
        };

        public static void BuildX3Slice()
        {
            var code = 0;
            try
            {
                Import();
                X3Import();
                BuildX3Scene();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                code = 1;
            }

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(code);
            }
        }

        public static void BuildX3SliceAndroid() => BuildAndroidCore(X3ScenePath, "F007-x3slice-dev-gles3.apk");

        private static string X3PlatePath(int level, int era) => X3EnvDir + "/plate-L" + level + "-E" + era + ".jpg";

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static void X3Import()
        {
            EnsureFolder(X3Generated);
            for (var level = 1; level <= 5; level++)
            {
                for (var era = 0; era < X3Era.Count; era++)
                {
                    if (File.Exists(X3PlatePath(level, era)))
                    {
                        ImportSprite(X3PlatePath(level, era), 100f, 4096);
                    }
                }
            }

            if (AssetDatabase.LoadAssetAtPath<Sprite>(PuffPath) == null)
            {
                Directory.CreateDirectory(AnimGeneratedDir);
                WritePuff();
            }
        }

        /// <summary>The material bank (set x era x emissive step): copies of the spike materials, so a lamp level or an era is a <c>sharedMaterial</c> swap, never a property block.</summary>
        private static Material[] X3MaterialBank()
        {
            var dir = X3Generated + "/Materials";
            EnsureFolder(dir);
            var bank = new List<Material>();
            foreach (var set in X3Sets)
            {
                var src = AssetDatabase.LoadAssetAtPath<Material>(SpikeMaterialOf(set)) ?? throw new InvalidOperationException("missing " + SpikeMaterialOf(set));
                for (var era = 0; era < X3Era.Count; era++)
                {
                    for (var step = 0; step < X3SliceAnimator.EmissiveSteps.Length; step++)
                    {
                        var path = dir + "/x3-" + set + "-e" + era + "-s" + step + ".mat";
                        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (m == null)
                        {
                            m = new Material(src);
                            AssetDatabase.CreateAsset(m, path);
                        }

                        m.shader = src.shader;
                        m.CopyPropertiesFromMaterial(src);
                        m.renderQueue = src.renderQueue;
                        m.SetFloat("_EmissiveIntensity", X3SliceAnimator.EmissiveSteps[step]);
                        m.SetColor("_RimColor", EraRim[era]);
                        m.SetFloat("_RampGain", EraGain[era]);
                        m.enableInstancing = false;
                        EditorUtility.SetDirty(m);
                        bank.Add(m);
                    }
                }
            }

            AssetDatabase.SaveAssets();
            return bank.ToArray();
        }

        private static Mesh X3Mesh(string name, string shape, Vector3 size, Swatch swatch, Dictionary<string, Mesh> cache)
        {
            var key = name + "|" + shape + "|" + size.ToString("F3");
            if (cache.TryGetValue(key, out var mesh))
            {
                return mesh;
            }

            mesh = PropMesh(shape, size, swatch);
            mesh.name = "x3-" + name + "-" + cache.Count.ToString("D3", CultureInfo.InvariantCulture);
            EnsureFolder(X3Generated + "/Meshes");
            AssetDatabase.CreateAsset(mesh, X3Generated + "/Meshes/" + mesh.name + ".asset");
            cache[key] = mesh;
            return mesh;
        }

        public static void BuildX3Scene()
        {
            var doc = JsonUtility.FromJson<AnimDocument>(File.ReadAllText(AnimDefinitionPath));
            var swatches = LoadSwatches();
            var problems = AnimValidator.Validate(doc, swatches.Keys);
            if (problems.Count > 0)
            {
                throw new InvalidOperationException("the animation definition has " + problems.Count + " problem(s); nothing built");
            }

            AssetDatabase.DeleteAsset(X3Generated + "/Meshes");
            var bank = X3MaterialBank();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath) ?? throw new InvalidOperationException("missing " + PipelinePath);
            var spriteMat = AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath);
            var baseMat = bank[X3SliceAnimator.EmissiveSteps.Length - 1];
            var puff = AssetDatabase.LoadAssetAtPath<Sprite>(PuffPath);
            var meshCache = new Dictionary<string, Mesh>();

            // the Core machine type order (the rigs are indexed by it)
            var content = AssetDatabase.LoadAssetAtPath<TextAsset>(X3ContentPath) ?? throw new InvalidOperationException("missing " + X3ContentPath);
            var probe = new X3SliceGame(content.bytes);
            probe.Start(X3FactoryPreset.Small, 0);
            var kinds = Enumerable.Range(0, probe.TypeCount).Select(i => probe.TypeId(i).Replace("machine.", "")).ToArray();
            foreach (var k in kinds)
            {
                if (!MaterialOf.ContainsKey(k))
                {
                    throw new InvalidOperationException("no D2 model for machine type " + k);
                }
            }

            // camera: the plate camera of x31_blender.py world_camera, physical, lens shift = scroll, focal length = zoom
            X3Layout.PlateCamera(out var camPos, out var camRot, out var focal);
            var camGo = new GameObject("X3 Camera (plate camera, physical)");
            var cam = camGo.AddComponent<Camera>();
            cam.usePhysicalProperties = true;
            cam.sensorSize = new Vector2(X3Layout.SensorWidth, 24f);
            cam.gateFit = Camera.GateFitMode.Horizontal;
            cam.focalLength = focal;
            cam.nearClipPlane = 5f;
            cam.farClipPlane = 300f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.10f, 0.09f, 0.12f, 1f);
            cam.allowMSAA = false;
            cam.allowHDR = false;
            camGo.transform.SetPositionAndRotation(camPos, camRot);
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.tag = "MainCamera";

            // the plate: camera-locked, far behind the hall; transparent sprite (no depth write), so the machines always draw over it
            var plateGo = new GameObject("Plate (camera-locked X3.1 render)");
            plateGo.transform.SetParent(camGo.transform, false);
            plateGo.transform.localPosition = new Vector3(0f, 0f, 200f);
            plateGo.transform.localRotation = Quaternion.identity;
            var plate = plateGo.AddComponent<SpriteRenderer>();
            plate.sharedMaterial = spriteMat;
            plate.sortingOrder = -100;
            var plates = new Sprite[5 * X3Era.Count];
            for (var level = 1; level <= 5; level++)
            {
                for (var era = 0; era < X3Era.Count; era++)
                {
                    plates[(level - 1) * X3Era.Count + era] = AssetDatabase.LoadAssetAtPath<Sprite>(X3PlatePath(level, era));
                }
            }

            plate.sprite = plates[4 * X3Era.Count];
            var width = 200f * X3Layout.SensorWidth / focal;
            var s0 = width / plate.sprite.bounds.size.x;
            plateGo.transform.localScale = new Vector3(s0, s0, 1f);

            // key light: D2's sun (Blender Euler XYZ 52, 0, -62, along local -Z) in the X3 frame (Blender (x, y, z) -> Unity (x, z, y))
            var keyGo = new GameObject("Key (DuskKeyLight colour, D2 sun direction)");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = DuskKeyLight.Colour;
            key.intensity = DuskKeyLight.Intensity;
            key.shadows = LightShadows.None;
            {
                var a = 52f * Mathf.Deg2Rad;
                var c = -62f * Mathf.Deg2Rad;
                var rx = new Vector3(0f, Mathf.Sin(a), -Mathf.Cos(a));
                var b = new Vector3(rx.x * Mathf.Cos(c) - rx.y * Mathf.Sin(c), rx.x * Mathf.Sin(c) + rx.y * Mathf.Cos(c), rx.z);
                keyGo.transform.rotation = Quaternion.LookRotation(X3Layout.B2U(b).normalized, Vector3.up);
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = DuskKeyLight.AmbientColour;

            // slots: one anchor per slot with every machine family (Core type order), the free / locked markings, the light ring and the state cue
            var hall = new GameObject("Hall (12 slot rigs)").transform;
            var machineRot = Quaternion.AngleAxis(135f, Vector3.up);   // Blender yaw +45 under (x, z, y) and the FBX import's 180 degree turn
            var axisRot = Quaternion.AngleAxis(180f, Vector3.up);
            var lockedCue = AssetDatabase.LoadAssetAtPath<Sprite>(LockedCuePath);
            var probeCue = AssetDatabase.LoadAssetAtPath<Sprite>(IndicatorDir + "f007-ind-waiting_00.png") ?? throw new InvalidOperationException("missing indicator sprites");
            var slots = new List<X3SlotRig>();
            for (var s = 0; s < probe.MaxSlots; s++)
            {
                var anchor = new GameObject("Slot " + s).transform;
                anchor.SetParent(hall, false);
                anchor.position = X3Layout.SlotPosition(s);
                var rig = new X3SlotRig { slot = s, anchor = anchor, machines = new X3MachineRig[kinds.Length] };
                for (var t = 0; t < kinds.Length; t++)
                {
                    rig.machines[t] = X3Machine(kinds[t], s, anchor, machineRot, axisRot, doc, bank, spriteMat, puff, swatches, meshCache);
                    rig.machines[t].root.gameObject.SetActive(false);
                }

                // free / locked bay markings (one D2 bays instance; its other children stay off)
                var bays = Place("bays", "Bay markings", anchor.position, axisRot, anchor, new List<D2SpikeDriver.Mover>());
                bays.root.localScale = Vector3.one * X3Layout.MachineScale;
                foreach (Transform child in bays.root)
                {
                    child.gameObject.SetActive(false);
                }

                rig.free = Find(bays.root, "Bay_Free").gameObject;
                rig.locked = Find(bays.root, "Bay_Locked").gameObject;
                if (lockedCue != null)
                {
                    var lockGo = new GameObject("Padlock cue");
                    lockGo.transform.SetParent(rig.locked.transform, false);
                    lockGo.transform.position = anchor.position + new Vector3(0f, 1.1f, 0f);
                    lockGo.transform.rotation = camRot;
                    var lsr = lockGo.AddComponent<SpriteRenderer>();
                    lsr.sprite = lockedCue;
                    lsr.sharedMaterial = spriteMat;
                    lsr.sortingOrder = 100;
                    lockGo.transform.localScale = Vector3.one * (0.9f / Mathf.Max(0.01f, lockedCue.bounds.size.x) / lockGo.transform.parent.lossyScale.x);
                }

                // the event light ring in a frame scaled like the machines
                var ringFrame = new GameObject("Ring frame").transform;
                ringFrame.SetParent(anchor, false);
                ringFrame.SetPositionAndRotation(anchor.position, machineRot);
                ringFrame.localScale = Vector3.one * X3Layout.MachineScale;
                rig.ring = X3Ring(ringFrame, axisRot, baseMat, swatches, meshCache);

                var cueGo = new GameObject("State cue");
                cueGo.transform.SetParent(anchor, false);
                cueGo.transform.position = anchor.position + new Vector3(1.35f, 2.9f, -0.9f);
                cueGo.transform.rotation = camRot;
                var cue = cueGo.AddComponent<SpriteRenderer>();
                cue.sharedMaterial = spriteMat;
                cue.sortingOrder = 100;
                cue.enabled = false;
                cueGo.transform.localScale = Vector3.one * (0.95f / Mathf.Max(0.01f, probeCue.bounds.size.x));
                rig.cue = cue;
                slots.Add(rig);
            }

            // environment movers
            var envParent = new GameObject("Environment movers").transform;
            var envRigs = new List<X3EnvRig>();
            foreach (var (id, position) in X3EnvPlaces)
            {
                var env = Array.Find(doc.environment, e => e.id == id);
                if (env == null)
                {
                    continue;
                }

                var go = new GameObject("Env " + id);
                go.transform.SetParent(envParent, false);
                go.transform.position = position;
                go.transform.localScale = Vector3.one * X3Layout.MachineScale;
                X3AddProps(env, go.transform, go.transform, 0, baseMat, spriteMat, puff, swatches, meshCache, true);
                envRigs.Add(new X3EnvRig { id = id, root = go.transform });
            }

            // dust pool
            var pool = new GameObject("Dust pool (16 sprites)").transform;
            var puffs = new List<SpriteRenderer>();
            for (var i = 0; i < 16; i++)
            {
                var go = new GameObject("Dust " + i);
                go.transform.SetParent(pool, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = puff;
                sr.sharedMaterial = spriteMat;
                sr.sortingOrder = 70;
                sr.color = new Color(0.86f, 0.80f, 0.72f, 0f);
                sr.enabled = false;
                go.transform.localScale = Vector3.one * X3Layout.MachineScale;
                puffs.Add(sr);
            }

            var cueKeys = new[] { "waiting", "missing-input", "storage-full", "paused", "inactive" };
            var cueSprites = cueKeys.Select(k => AssetDatabase.LoadAssetAtPath<Sprite>(IndicatorDir + "f007-ind-" + k + "_00.png") ?? throw new InvalidOperationException("missing cue " + k)).ToArray();

            // UI Toolkit: one panel, scale with screen size against a 390 x 844 pt portrait reference, matched on width
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(X3PanelSettingsPath);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, X3PanelSettingsPath);
            }

            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(390, 844);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 0f;
            panel.clearColor = false;
            // no theme, like the game's CoreGameFoundationPanelSettings: CreateInstance attaches Unity's generated default runtime
            // theme (Assets/UI Toolkit/UnityDefaultRuntimeTheme.tss), which is run noise and never committed; the UI styles itself
            panel.themeStyleSheet = null;
            EditorUtility.SetDirty(panel);
            var uiGo = new GameObject("UI (UI Toolkit dock)");
            var document = uiGo.AddComponent<UIDocument>();
            document.panelSettings = panel;

            var driverGo = new GameObject("X3 Slice Driver");
            var driver = driverGo.AddComponent<X3SliceDriver>();
            driver.Configure(content, AssetDatabase.LoadAssetAtPath<TextAsset>(AnimDefinitionPath), pipeline, cam, plate, plates, null, bank, X3Sets.Length, slots.ToArray(),
                envRigs.ToArray(), cueSprites, cueKeys, puffs.ToArray(), document, kinds.Select(k => X3MachineName.TryGetValue(k, out var n) ? n : k).ToArray());
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, X3ScenePath))
            {
                throw new InvalidOperationException("could not save " + X3ScenePath);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[X3Slice] scene saved " + X3ScenePath + " slots=" + slots.Count + " types=" + string.Join(",", kinds) + " env=" + envRigs.Count + " meshes=" + meshCache.Count
                + " materials=" + bank.Length + " focal=" + focal.ToString("F2", CultureInfo.InvariantCulture));
        }

        /// <summary>One machine family at a slot: the D2 model with its stage variants and era plinths, the study movers and props, the era add-ons and the Lv 100 crown.</summary>
        private static X3MachineRig X3Machine(string kind, int slot, Transform anchor, Quaternion machineRot, Quaternion axisRot, AnimDocument doc, Material[] bank, Material spriteMat,
            Sprite puff, Dictionary<string, Swatch> swatches, Dictionary<string, Mesh> meshCache)
        {
            var movers = new List<D2SpikeDriver.Mover>();
            var bay = Place(kind, kind, anchor.position, machineRot, anchor, movers);
            var root = bay.root;
            root.localScale = Vector3.one * X3Layout.MachineScale;
            var set = Array.IndexOf(X3Sets, MaterialOf[kind]);
            var plinths = Plinths.Select(n => Find(root, n).gameObject).ToArray();
            foreach (var p in plinths)
            {
                p.transform.rotation = axisRot * p.transform.localRotation;
                p.SetActive(false);
            }

            foreach (var m in movers)
            {
                var name = m.part.name;
                var id = name.StartsWith("Carriage_") ? "Carriage" : name.StartsWith("Spinner_") ? "Spinner" : name.StartsWith("Swing_") ? (name.EndsWith("_1") ? "Swing1" : "Swing0") : name;
                var part = m.part.gameObject.AddComponent<D2AnimPart>();
                part.id = id;
                part.stage = StageOf(m.part);
                part.restPosition = m.rest;
                part.restRotation = m.restRotation;
                part.restScale = m.part.localScale;
                part.vector = m.vector;
                part.offset = m.offset;
            }

            var family = Array.Find(doc.families, f => f.id == kind);
            var baseMat = bank[X3SliceAnimator.EmissiveSteps.Length - 1];
            var variants = new List<X3Variant>();
            foreach (var name in MachineVariants)
            {
                var go = Find(root, name).gameObject;
                if (family != null)
                {
                    X3AddProps(family, go.transform, root, StageOf(go.transform), baseMat, spriteMat, puff, swatches, meshCache, false);
                }

                var propRenderers = new HashSet<Renderer>(go.GetComponentsInChildren<D2AnimPart>(true).SelectMany(p => p.renderers ?? Array.Empty<Renderer>()));
                var bodies = go.GetComponentsInChildren<MeshRenderer>(true).Where(r => !propRenderers.Contains(r)).Cast<Renderer>().ToArray();
                var bodyMat = bank[(set * X3Era.Count) * X3SliceAnimator.EmissiveSteps.Length + X3SliceAnimator.EmissiveSteps.Length - 1];
                foreach (var r in bodies)
                {
                    r.sharedMaterial = bodyMat;
                }

                variants.Add(new X3Variant { go = go, bodies = bodies, localBounds = LocalBounds(anchor, go.transform, plinths[1].transform) });
                go.SetActive(false);
            }

            foreach (var p in plinths)
            {
                var r = p.GetComponent<Renderer>();
                if (r != null)
                {
                    r.sharedMaterial = bank[(set * X3Era.Count) * X3SliceAnimator.EmissiveSteps.Length + X3SliceAnimator.EmissiveSteps.Length - 1];
                }
            }

            // era add-ons and crown, sized on the finished (S3) machine; local to the machine root, so they turn with it
            var b = LocalBounds(root, variants[3].go.transform, null);   // the machine body alone, in the machine root's own axes
            var addonRenderers = new List<Renderer>();
            var eraAddons = new GameObject[X3Era.Count];
            GameObject Group(string name)
            {
                var g = new GameObject(name);
                g.transform.SetParent(root, false);
                g.SetActive(false);
                return g;
            }

            void Box(GameObject group, string meshName, string swatch, Vector3 centre, Vector3 size, string shape = "box")
            {
                var go = new GameObject(meshName);
                go.transform.SetParent(group.transform, false);
                go.transform.localPosition = centre;
                go.AddComponent<MeshFilter>().sharedMesh = X3Mesh(meshName + "-" + swatch, shape, size, swatches[swatch], meshCache);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = baseMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                addonRenderers.Add(mr);
            }

            var top = b.max.y;
            var ex = b.extents.x;
            var ez = b.extents.z;
            var cx = b.center.x;
            var cz = b.center.z;
            // era 1 (electrified): a cable mast with a lamp at the back corner
            eraAddons[1] = Group("Era 1 electrified (cable mast)");
            Box(eraAddons[1], "mast", "steel_dk", new Vector3(cx - ex * 0.85f, top * 0.55f, cz + ez * 0.85f), new Vector3(0.07f, top * 1.1f, 0.07f));
            Box(eraAddons[1], "mast-lamp", "lamp", new Vector3(cx - ex * 0.85f, top * 1.12f, cz + ez * 0.85f), new Vector3(0.16f, 0.10f, 0.16f));
            Box(eraAddons[1], "cable", "copper", new Vector3(cx - ex * 0.42f, top * 1.02f, cz + ez * 0.85f), new Vector3(ex * 0.85f, 0.025f, 0.025f));
            // era 2 (automated): a sensor gantry over the machine
            eraAddons[2] = Group("Era 2 automated (sensor gantry)");
            Box(eraAddons[2], "gantry-post", "teal_dk", new Vector3(cx + ex * 0.9f, top * 0.6f, cz - ez * 0.2f), new Vector3(0.06f, top * 1.2f, 0.06f));
            Box(eraAddons[2], "gantry-post-b", "teal_dk", new Vector3(cx - ex * 0.9f, top * 0.6f, cz - ez * 0.2f), new Vector3(0.06f, top * 1.2f, 0.06f));
            Box(eraAddons[2], "gantry-beam", "steel_hi", new Vector3(cx, top * 1.2f, cz - ez * 0.2f), new Vector3(ex * 1.86f, 0.06f, 0.08f));
            Box(eraAddons[2], "gantry-sensor", "lamp", new Vector3(cx, top * 1.15f, cz - ez * 0.2f), new Vector3(0.14f, 0.06f, 0.10f));
            // era 3 (precision): a brass enclosure frame
            eraAddons[3] = Group("Era 3 precision (brass frame)");
            foreach (var (sx, sz) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
            {
                Box(eraAddons[3], "frame-post", "brass", new Vector3(cx + sx * ex * 1.02f, top * 0.5f, cz + sz * ez * 1.02f), new Vector3(0.045f, top, 0.045f));
            }

            Box(eraAddons[3], "frame-top", "brass", new Vector3(cx, top * 1.0f, cz), new Vector3(ex * 2.08f, 0.04f, ez * 2.08f), "ring");
            // stage 4 (Lv 100): a hazard-striped crown with a beacon
            var crown = Group("Crown (Lv 100)");
            Box(crown, "crown-ring", "hazard", new Vector3(cx, top + 0.04f, cz), new Vector3(ex * 1.2f, 0.07f, ez * 1.2f), "ring");
            Box(crown, "crown-beacon", "lamp", new Vector3(cx, top + 0.16f, cz), new Vector3(0.14f, 0.16f, 0.14f));

            return new X3MachineRig { kind = kind, set = set, root = root, variants = variants.ToArray(), plinths = plinths, eraAddons = eraAddons, crown = crown, addonRenderers = addonRenderers.ToArray() };
        }

        /// <summary>Mesh bounds of a variant and the plinth in the machine root's space (independent of the active state).</summary>
        private static Bounds LocalBounds(Transform root, Transform variant, Transform plinth)
        {
            var any = false;
            var b = new Bounds();
            foreach (var t in new[] { variant, plinth })
            {
                if (t == null)
                {
                    continue;
                }

                foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null || mf.GetComponent<D2AnimPart>() is D2AnimPart p && p.renderers != null && p.renderers.Length > 0 && p.renderers[0] is SpriteRenderer)
                    {
                        continue;
                    }

                    var mb = mf.sharedMesh.bounds;
                    var m = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                    for (var i = 0; i < 8; i++)
                    {
                        var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                        var p2 = m.MultiplyPoint3x4(c);
                        if (!any)
                        {
                            b = new Bounds(p2, Vector3.zero);
                            any = true;
                        }
                        else
                        {
                            b.Encapsulate(p2);
                        }
                    }
                }
            }

            return b;
        }

        /// <summary><see cref="AddProps"/> for the slice: meshes under <c>SpikeX3/Generated</c>, sizes scaled with the frame (the machines are 1.55x).</summary>
        private static void X3AddProps(AnimFamily family, Transform scope, Transform frame, int stage, Material mat, Material spriteMat, Sprite puff, Dictionary<string, Swatch> swatches,
            Dictionary<string, Mesh> meshCache, bool environment)
        {
            var scale = frame.lossyScale.x;
            foreach (var prop in family.props ?? Array.Empty<AnimProp>())
            {
                var best = -1;
                for (var i = 0; i + 3 < prop.anchors.Length; i += 4)
                {
                    var s = Mathf.RoundToInt(prop.anchors[i]);
                    if (s <= stage && (best < 0 || s > Mathf.RoundToInt(prop.anchors[best])))
                    {
                        best = i;
                    }
                }

                if (best < 0)
                {
                    continue;
                }

                var parent = scope;
                if (!string.IsNullOrEmpty(prop.parent))
                {
                    parent = scope.GetComponentsInChildren<D2AnimPart>(true).Where(p => p.id == prop.parent).Select(p => p.transform).FirstOrDefault();
                    if (parent == null)
                    {
                        continue;
                    }
                }

                Vector3 ToFrame(Vector3 v) => environment ? new Vector3(v.x, v.z, v.y) : AnimChannels.FromBlender(v.x, v.y, v.z);
                var anchor = new Vector3(prop.anchors[best + 1], prop.anchors[best + 2], prop.anchors[best + 3]);
                var go = new GameObject("Prop_" + prop.id);
                go.transform.position = frame.TransformPoint(ToFrame(anchor));
                go.transform.rotation = prop.shape == "puff" ? Quaternion.identity : frame.rotation;
                go.transform.localScale = prop.shape == "puff" ? Vector3.one * (prop.size[0] * scale) : Vector3.one * scale;
                go.transform.SetParent(parent, true);
                var part = go.AddComponent<D2AnimPart>();
                part.id = prop.id;
                part.stage = stage;
                part.restEmissive = prop.emissive;
                part.basisX = parent.InverseTransformVector(frame.TransformVector(ToFrame(Vector3.right)));
                part.basisY = parent.InverseTransformVector(frame.TransformVector(ToFrame(Vector3.forward)));
                part.basisZ = parent.InverseTransformVector(frame.TransformVector(ToFrame(Vector3.up)));
                part.vector = parent.InverseTransformDirection(frame.TransformDirection(Vector3.up)).normalized;
                if (prop.shape == "puff")
                {
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = puff;
                    sr.sharedMaterial = spriteMat;
                    sr.sortingOrder = 60;
                    sr.color = environment ? new Color(0.93f, 0.93f, 0.96f, 0f) : new Color(0.55f, 0.52f, 0.52f, 0f);
                    part.isSprite = true;
                    part.renderers = new Renderer[] { sr };
                }
                else
                {
                    var mesh = X3Mesh(prop.shape + "-" + prop.swatch + "-" + string.Join("x", prop.size.Select(f => f.ToString("F2", CultureInfo.InvariantCulture))), prop.shape,
                        new Vector3(prop.size[0], prop.size[2], prop.size[1]), swatches[prop.swatch], meshCache);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    mr.lightProbeUsage = LightProbeUsage.Off;
                    mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    part.renderers = new Renderer[] { mr };
                }

                part.restPosition = go.transform.localPosition;
                part.restRotation = go.transform.localRotation;
                part.restScale = go.transform.localScale;
            }
        }

        private static D2AnimPart X3Ring(Transform frame, Quaternion axisRot, Material mat, Dictionary<string, Swatch> swatches, Dictionary<string, Mesh> meshCache)
        {
            var mesh = X3Mesh("bay-ring", "ring", new Vector3(1.78f, 0.05f, 1.78f), swatches["lamp"], meshCache);
            var go = new GameObject("Light ring (events)");
            go.transform.position = frame.TransformPoint(AnimChannels.FromBlender(0f, 0f, 0.16f));
            go.transform.rotation = axisRot;
            go.transform.SetParent(frame, true);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var part = go.AddComponent<D2AnimPart>();
            part.id = "ring";
            part.restPosition = go.transform.localPosition;
            part.restRotation = go.transform.localRotation;
            part.restScale = Vector3.one;
            part.basisX = AnimChannels.FromBlender(1f, 0f, 0f);
            part.basisY = AnimChannels.FromBlender(0f, 1f, 0f);
            part.basisZ = AnimChannels.FromBlender(0f, 0f, 1f);
            part.renderers = new Renderer[] { mr };
            go.transform.localScale = Vector3.zero;
            return part;
        }
    }
}
