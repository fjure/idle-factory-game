using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using IdleFactory.DevTools.SpikeD2.Anim;
using IdleFactory.Unity.Presentation.Look;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace IdleFactory.DevTools.SpikeD2.Editor
{
    /// <summary>
    /// F007 D2 animation study (STUDY ONLY). Batch entry points:
    /// <list type="bullet">
    /// <item><c>D2SpikeBuilder.BuildAnimStudy</c>: the spike scene saved as <c>Anim/F007D2AnimStudy.unity</c>, plus the study parts (procedural meshes on the spike atlas),
    /// per-bay cues and light rings, the environment movers and the <see cref="D2AnimStudyDriver"/>; validates the definition first (fails closed).</item>
    /// <item><c>D2SpikeBuilder.CaptureAnimStudy</c>: Unity-editor clips (H.264 MP4, MediaEncoder) and phase sheets of every scenario into <c>mockups/d2/animation/editor/</c>.</item>
    /// <item><c>D2SpikeBuilder.BuildAnimStudyAndroid</c>: a GLES3 ARM64 IL2CPP development APK of only the study scene, profiler not auto-connected.</item>
    /// </list>
    /// Writes no game scene, production prefab or Prototype/C asset. Needs the temporary <c>Assets/csc.rsp</c> with <c>-define:IDLEFACTORY_DEV</c>.
    /// </summary>
    public static partial class D2SpikeBuilder
    {
        public const string AnimRoot = Root + "/Anim";
        public const string AnimScenePath = AnimRoot + "/F007D2AnimStudy.unity";
        private const string AnimDefinitionPath = AnimRoot + "/d2-animation-study.json";
        private const string AnimGeneratedDir = AnimRoot + "/Generated";
        private const string PuffPath = AnimRoot + "/Generated/d2anim-puff.png";
        private static readonly string[] RampRows = { "steel", "copper", "concrete", "castiron", "glass", "metal", "stone" };
        public static string AnimOutDir => Path.GetFullPath("specs/007-stylized-industrial-visual-reboot/mockups/d2/animation");

        private sealed class Swatch
        {
            public int index;
            public string row;
        }

        // ------------------------------------------------------------------ scene

        public static void BuildAnimStudy()
        {
            var code = 0;
            try
            {
                Import();
                BuildAnimScene();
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

        private static Dictionary<string, Swatch> LoadSwatches()
        {
            var map = new Dictionary<string, Swatch>();
            var re = new Regex("\"(\\w+)\": \\{[^{}]*?\"index\": (\\d+)[^{}]*?\"rampRow\": \"(\\w+)\"");
            foreach (var kind in new[] { "miner", "smelter", "press", "assembler", "depot", "bays" })
            {
                var path = "art-source/f007/spike-d2/export/" + kind + "/f007-d2spike-" + kind + ".nodes.json";
                if (!File.Exists(path))
                {
                    continue;
                }

                foreach (Match m in re.Matches(File.ReadAllText(path)))
                {
                    map[m.Groups[1].Value] = new Swatch { index = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture), row = m.Groups[3].Value };
                }
            }

            return map;
        }

        public static void BuildAnimScene()
        {
            var json = File.ReadAllText(AnimDefinitionPath);
            var doc = JsonUtility.FromJson<AnimDocument>(json);
            var swatches = LoadSwatches();
            var problems = AnimValidator.Validate(doc, swatches.Keys);
            foreach (var p in problems)
            {
                Debug.LogError("[D2Anim] " + p.Code + " " + p.Path + " (" + p.EntryId + "): " + p.Message);
            }

            if (problems.Count > 0)
            {
                throw new InvalidOperationException("the animation definition has " + problems.Count + " problem(s); nothing built");
            }

            Directory.CreateDirectory(AnimGeneratedDir);
            WritePuff();
            var spike = BuildScene(AnimScenePath);
            var scene = EditorSceneManager.GetActiveScene();
            var baseMat = AssetDatabase.LoadAssetAtPath<Material>(SpikeMaterialOf("base"));
            var spriteMat = AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath);
            var puff = AssetDatabase.LoadAssetAtPath<Sprite>(PuffPath);
            var tilt = Quaternion.AngleAxis(-MeshDepthSettings.ForPrototypeC().ElevationDegrees, Vector3.right);
            var axisRot = tilt * Quaternion.AngleAxis(180f, Vector3.up);
            var meshCache = new Dictionary<string, Mesh>();

            // movers: tag every spike mover with its study id and rest pose
            foreach (var m in spike.Movers)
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

            // bays: the spike's machine bays and depot, then the grid-overlay bays
            var studyBays = new List<D2AnimStudyDriver.StudyBay>();
            var cueParent = new GameObject("Study cues (per bay, state driven)").transform;
            foreach (var b in spike.Bays)
            {
                var slot = b.kind == "depot" ? 12 : int.Parse(Regex.Match(b.root.name, "^Bay(\\d+)").Groups[1].Value, CultureInfo.InvariantCulture);
                var sb = new D2AnimStudyDriver.StudyBay { kind = b.kind, slot = slot, root = b.root, variants = b.variants, plinths = b.plinths, active = b.active, activePlinth = b.activePlinth };
                var family = Array.Find(doc.families, f => f.id == b.kind);
                if (family != null)
                {
                    foreach (var v in b.variants)
                    {
                        AddProps(family, v.transform, b.root, StageOf(v.transform), baseMat, spriteMat, puff, swatches, meshCache, false);
                    }
                }

                if (b.kind != "depot")
                {
                    sb.ring = Ring(b.root, axisRot, baseMat, swatches, meshCache);
                    var cue = new GameObject("Cue " + b.root.name);
                    cue.transform.SetParent(cueParent, false);
                    cue.transform.position = CueAnchor(b.root.position);
                    var sr = cue.AddComponent<SpriteRenderer>();
                    sr.sharedMaterial = spriteMat;
                    sr.sortingOrder = 100;
                    sr.enabled = false;
                    var probe = AssetDatabase.LoadAssetAtPath<Sprite>(IndicatorDir + "f007-ind-waiting_00.png");
                    cue.transform.localScale = Vector3.one * (0.55f / Mathf.Max(0.01f, probe.bounds.size.x));
                    sb.cue = sr;

                    // a free-bay marking under every machine bay, shown while a new machine is built there
                    var free = Place("bays", "Free marking " + b.root.name, b.root.position, axisRot, b.root.parent, new List<D2SpikeDriver.Mover>());
                    foreach (Transform child in free.root)
                    {
                        child.gameObject.SetActive(child.name == "Bay_Free");
                    }

                    free.root.gameObject.SetActive(false);
                    sb.overlayFree = free.root.gameObject;
                }
                else
                {
                    // the depot works at HIGH in the study (FULL would show the storage-full warning)
                    for (var i = 0; i < b.variants.Length; i++)
                    {
                        b.variants[i].SetActive(i == 2);
                    }

                    sb.active = 2;
                }

                studyBays.Add(sb);
            }

            var overlayRoot = GameObject.Find(OverlayRootName).transform;
            foreach (Transform ov in overlayRoot)
            {
                var slot = int.Parse(Regex.Match(ov.name, "^Bay(\\d+)").Groups[1].Value, CultureInfo.InvariantCulture);
                var lockedChild = ov.Find("Bay_Locked");
                var freeChild = ov.Find("Bay_Free");
                var sb = new D2AnimStudyDriver.StudyBay { kind = "bay", slot = slot, root = ov, overlayFree = freeChild.gameObject, overlayLocked = lockedChild.gameObject };
                var cueGo = GameObject.Find("Cue locked bay " + slot);
                sb.cue = cueGo != null ? cueGo.GetComponent<SpriteRenderer>() : null;
                studyBays.Add(sb);
            }

            // the spike's fixed cue sprites: the study shows cues per bay from the state instead
            foreach (var name in new[] { "Cue upgrade", "Cue missing input", StorageFullCueName })
            {
                var go = GameObject.Find(name);
                if (go != null)
                {
                    go.SetActive(false);
                }
            }

            // environment movers, anchored on the plate
            var envParent = new GameObject("Environment movers (study)").transform;
            var envRoots = new List<D2AnimStudyDriver.EnvRoot>();
            foreach (var env in doc.environment)
            {
                var go = new GameObject("Env " + env.id);
                go.transform.SetParent(envParent, false);
                go.transform.position = new Vector3(CameraTarget.x + (env.plate[0] - 540f) / PlatePixelsPerMetre, CameraTarget.y + (1200f - env.plate[1]) / PlatePixelsPerMetre, 20f);
                go.transform.rotation = tilt;
                AddProps(env, go.transform, go.transform, 0, baseMat, spriteMat, puff, swatches, meshCache, true);
                envRoots.Add(new D2AnimStudyDriver.EnvRoot { id = env.id, root = go.transform });
            }

            // the dust pool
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
                puffs.Add(sr);
            }

            var cueKeys = new[] { "waiting", "missing-input", "storage-full", "paused", "inactive" };
            var cueSprites = cueKeys.Select(k => AssetDatabase.LoadAssetAtPath<Sprite>(IndicatorDir + "f007-ind-" + k + "_00.png")).ToArray();
            foreach (var path in cueKeys.Select(k => IndicatorDir + "f007-ind-" + k + "_00.png"))
            {
                if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
                {
                    throw new InvalidOperationException("missing cue sprite " + path);
                }
            }

            var driverGo = spike.gameObject;
            var pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelinePath);
            var cam = Object.FindFirstObjectByType<Camera>();
            var depot = studyBays.First(b => b.kind == "depot").root.gameObject;
            Object.DestroyImmediate(spike);
            driverGo.name = "D2 Anim Study Driver";
            var driver = driverGo.AddComponent<D2AnimStudyDriver>();
            driver.Configure(AssetDatabase.LoadAssetAtPath<TextAsset>(AnimDefinitionPath), pipeline, cam, CameraTarget, studyBays.ToArray(), envRoots.ToArray(), cueSprites, cueKeys,
                puffs.ToArray(), depot);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, AnimScenePath))
            {
                throw new InvalidOperationException("could not save " + AnimScenePath);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[D2Anim] scene saved " + AnimScenePath + " bays=" + studyBays.Count + " env=" + envRoots.Count + " meshes=" + meshCache.Count);
        }

        private static int StageOf(Transform t)
        {
            for (var p = t; p != null; p = p.parent)
            {
                var m = Regex.Match(p.name, "^S(\\d)_T\\d$");
                if (m.Success)
                {
                    return m.Groups[1].Value[0] - '0';
                }
            }

            return 0;
        }

        private static void AddProps(AnimFamily family, Transform scope, Transform frame, int stage, Material mat, Material spriteMat, Sprite puff, Dictionary<string, Swatch> swatches,
            Dictionary<string, Mesh> meshCache, bool environment)
        {
            foreach (var prop in family.props ?? Array.Empty<AnimProp>())
            {
                // the anchor of this stage, or of the nearest lower stage; a prop without one does not exist at this stage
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

                Vector3 ToFrame(Vector3 b) => environment ? new Vector3(b.x, b.z, b.y) : AnimChannels.FromBlender(b.x, b.y, b.z);
                var anchor = new Vector3(prop.anchors[best + 1], prop.anchors[best + 2], prop.anchors[best + 3]);
                var go = new GameObject("Prop_" + prop.id);
                go.transform.position = frame.TransformPoint(ToFrame(anchor));
                go.transform.rotation = prop.shape == "puff" ? Quaternion.identity : frame.rotation;
                go.transform.localScale = prop.shape == "puff" ? Vector3.one * prop.size[0] : Vector3.one;   // world scale; SetParent keeps it under a scaled FBX node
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
                    var key = prop.shape + "|" + string.Join(",", prop.size.Select(f => f.ToString("F3", CultureInfo.InvariantCulture))) + "|" + prop.swatch;
                    if (!meshCache.TryGetValue(key, out var mesh))
                    {
                        mesh = PropMesh(prop.shape, new Vector3(prop.size[0], prop.size[2], prop.size[1]), swatches[prop.swatch]);
                        mesh.name = "d2anim-" + prop.shape + "-" + prop.swatch + "-" + meshCache.Count;
                        AssetDatabase.CreateAsset(mesh, AnimGeneratedDir + "/" + mesh.name + ".asset");
                        meshCache[key] = mesh;
                    }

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

        private static D2AnimPart Ring(Transform root, Quaternion axisRot, Material mat, Dictionary<string, Swatch> swatches, Dictionary<string, Mesh> meshCache)
        {
            const string key = "ring|bay";
            if (!meshCache.TryGetValue(key, out var mesh))
            {
                mesh = PropMesh("ring", new Vector3(1.78f, 0.05f, 1.78f), swatches["lamp"]);
                mesh.name = "d2anim-bay-ring";
                AssetDatabase.CreateAsset(mesh, AnimGeneratedDir + "/" + mesh.name + ".asset");
                meshCache[key] = mesh;
            }

            var go = new GameObject("Light ring (events)");
            go.transform.position = root.TransformPoint(AnimChannels.FromBlender(0f, 0f, 0.16f));
            go.transform.rotation = axisRot;
            go.transform.SetParent(root, true);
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

        /// <summary>A box, a square ring or a two-blade fan in local axes (x, y up, z), every vertex on one swatch cell of the spike atlas and its ramp row, AO 1.</summary>
        private static Mesh PropMesh(string shape, Vector3 size, Swatch swatch)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var tris = new List<int>();
            void Box(Vector3 c, Vector3 s)
            {
                var h = s * 0.5f;
                var faces = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
                foreach (var n in faces)
                {
                    var u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
                    var v = Vector3.Cross(n, u);
                    var b = verts.Count;
                    foreach (var (du, dv) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
                    {
                        verts.Add(c + Vector3.Scale(n + u * du + v * dv, h));
                        normals.Add(n);
                    }

                    tris.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
                }
            }

            if (shape == "ring")
            {
                var t = Mathf.Max(0.05f, size.x * 0.06f);
                Box(new Vector3(0f, 0f, (size.z - t) * 0.5f), new Vector3(size.x, size.y, t));
                Box(new Vector3(0f, 0f, -(size.z - t) * 0.5f), new Vector3(size.x, size.y, t));
                Box(new Vector3((size.x - t) * 0.5f, 0f, 0f), new Vector3(t, size.y, size.z - 2f * t));
                Box(new Vector3(-(size.x - t) * 0.5f, 0f, 0f), new Vector3(t, size.y, size.z - 2f * t));
            }
            else if (shape == "fan")
            {
                Box(Vector3.zero, new Vector3(size.x, size.y, size.z * 0.0f + 0.07f));
                Box(Vector3.zero, new Vector3(0.07f, size.y, size.z));
                Box(Vector3.zero, new Vector3(0.10f, size.y * 2f, 0.10f));
            }
            else
            {
                Box(Vector3.zero, size);
            }

            // winding: the shader culls back faces; make every triangle face its normal
            for (var i = 0; i < tris.Count; i += 3)
            {
                var a = verts[tris[i]];
                var b = verts[tris[i + 1]];
                var c = verts[tris[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), normals[tris[i]]) < 0f)
                {
                    (tris[i + 1], tris[i + 2]) = (tris[i + 2], tris[i + 1]);
                }
            }

            var col = swatch.index % 16;
            var row = swatch.index / 16;
            var uv0 = new Vector2((col + 0.5f) / 16f, (row + 0.5f) / 16f);
            var uv1 = new Vector2((Array.IndexOf(RampRows, swatch.row) + 0.5f) / RampRows.Length, 0.5f);
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, Enumerable.Repeat(uv0, verts.Count).ToList());
            mesh.SetUVs(1, Enumerable.Repeat(uv1, verts.Count).ToList());
            mesh.SetColors(Enumerable.Repeat(Color.white, verts.Count).ToList());
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void WritePuff()
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (var y = 0; y < n; y++)
            {
                for (var x = 0; x < n; x++)
                {
                    var dx = (x + 0.5f) / n * 2f - 1f;
                    var dy = (y + 0.5f) / n * 2f - 1f;
                    var r = Mathf.Sqrt(dx * dx + dy * dy);
                    var a = Mathf.Clamp01(1f - r);
                    a = a * a * (3f - 2f * a);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }

            File.WriteAllBytes(PuffPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(PuffPath, ImportAssetOptions.ForceSynchronousImport);
            ImportSprite(PuffPath, n, 64);
        }

        // ------------------------------------------------------------------ editor captures

        private sealed class ClipSpec
        {
            public string name;
            public string scenario;
            public string target;
            public string motion;
            public float seconds;
        }

        public static void CaptureAnimStudy()
        {
            var code = 0;
            try
            {
                CaptureAll(Environment.GetEnvironmentVariable("D2ANIM_CLIPS"));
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

        private static readonly ClipSpec[] Clips =
        {
            new ClipSpec { name = "factory-full", scenario = "full", target = "", motion = "full", seconds = 10f },
            new ClipSpec { name = "factory-reduced", scenario = "full", target = "", motion = "reduced", seconds = 8f },
            new ClipSpec { name = "factory-off", scenario = "full", target = "", motion = "off", seconds = 6f },
            new ClipSpec { name = "states", scenario = "states", target = "", motion = "full", seconds = 8f },
            new ClipSpec { name = "running-vs-stopped", scenario = "toggle", target = "", motion = "full", seconds = 12f },
            new ClipSpec { name = "progress", scenario = "progress", target = "", motion = "full", seconds = 17f },
            new ClipSpec { name = "closeup-press", scenario = "closeup", target = "press", motion = "full", seconds = 17f },
            new ClipSpec { name = "closeup-miner", scenario = "closeup", target = "miner", motion = "full", seconds = 17f },
            new ClipSpec { name = "closeup-smelter", scenario = "closeup", target = "smelter", motion = "full", seconds = 17f },
            new ClipSpec { name = "closeup-assembler", scenario = "closeup", target = "assembler", motion = "full", seconds = 17f },
            new ClipSpec { name = "closeup-depot", scenario = "closeup", target = "depot", motion = "full", seconds = 12f },
            new ClipSpec { name = "closeup-env", scenario = "closeup", target = "env", motion = "full", seconds = 10f },
        };

        private static void CaptureAll(string only)
        {
            var outDir = Path.Combine(AnimOutDir, "editor");
            Directory.CreateDirectory(outDir);
            var pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelinePath);
            var previous = QualitySettings.renderPipeline;
            QualitySettings.renderPipeline = pipeline;
            try
            {
                foreach (var clip in Clips)
                {
                    if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains(clip.name))
                    {
                        continue;
                    }

                    EditorSceneManager.OpenScene(AnimScenePath, OpenSceneMode.Single);
                    var driver = Object.FindFirstObjectByType<D2AnimStudyDriver>();
                    var cam = Object.FindFirstObjectByType<Camera>();
                    cam.orthographicSize = 10f;
                    cam.transform.position = new Vector3(CameraTarget.x, CameraTarget.y, -60f);
                    driver.InitForCapture(clip.scenario, clip.target, clip.motion, false);
                    var closeup = clip.scenario == "closeup";
                    var w = 540;
                    var h = closeup ? 540 : 1200;
                    if (closeup)
                    {
                        // a square close-up: keep the driver's framing height, square aspect
                        cam.aspect = 1f;
                    }

                    const int fps = 30;
                    var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
                    rt.Create();
                    var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    var path = Path.Combine(outDir, clip.name + ".mp4");
                    var attr = new VideoTrackAttributes { frameRate = new MediaRational(fps), width = (uint)w, height = (uint)h, includeAlpha = false, bitRateMode = VideoBitrateMode.High };
                    var frames = Mathf.RoundToInt(clip.seconds * fps);
                    var sheet = new List<Texture2D>();
                    using (var encoder = new MediaEncoder(path, attr))
                    {
                        // a throwaway render first lets every sprite texture upload (spike finding)
                        cam.targetTexture = rt;
                        cam.Render();
                        for (var f = 0; f < frames; f++)
                        {
                            driver.Step(1f / fps);
                            cam.targetTexture = rt;
                            cam.Render();
                            RenderTexture.active = rt;
                            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                            tex.Apply();
                            encoder.AddFrame(tex);
                            if (closeup && f % 6 == 3 && f < 6 * fps)
                            {
                                var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
                                copy.SetPixels32(tex.GetPixels32());
                                sheet.Add(copy);
                            }
                        }
                    }

                    if (sheet.Count > 0)
                    {
                        WriteSheet(sheet, Path.Combine(outDir, clip.name + "-phases.png"), 8, 200);
                    }

                    cam.targetTexture = null;
                    RenderTexture.active = null;
                    rt.Release();
                    Object.DestroyImmediate(rt);
                    Object.DestroyImmediate(tex);
                    Debug.Log("[D2Anim] clip " + path + " frames=" + frames);
                }
            }
            finally
            {
                QualitySettings.renderPipeline = previous;
            }
        }

        private static void WriteSheet(List<Texture2D> frames, string path, int columns, int cell)
        {
            var take = frames.Take(columns * 2).ToList();
            var rows = (take.Count + columns - 1) / columns;
            var sheet = new Texture2D(columns * cell, rows * cell, TextureFormat.RGBA32, false);
            var clear = Enumerable.Repeat(new Color32(24, 22, 28, 255), sheet.width * sheet.height).ToArray();
            sheet.SetPixels32(clear);
            for (var i = 0; i < take.Count; i++)
            {
                var src = take[i];
                var cx = i % columns * cell;
                var cy = (rows - 1 - i / columns) * cell;
                for (var y = 0; y < cell; y++)
                {
                    for (var x = 0; x < cell; x++)
                    {
                        sheet.SetPixel(cx + x, cy + y, src.GetPixelBilinear((x + 0.5f) / cell, (y + 0.5f) / cell));
                    }
                }

                Object.DestroyImmediate(src);
            }

            sheet.Apply();
            File.WriteAllBytes(path, sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
        }

        // ------------------------------------------------------------------ device build

        public static void BuildAnimStudyAndroid()
        {
            var code = 1;
            var apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            var useDefaults = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android);
            var backend = PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android);
            var arch = PlayerSettings.Android.targetArchitectures;
            try
            {
                PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
                EditorUserBuildSettings.connectProfiler = false;
                global::IdleFactory.Editor.DevSceneScriptCheck.AssertResolvable(new[] { AnimScenePath });
                var output = Path.GetFullPath("Builds/apk/F007-d2anim-dev-gles3.apk");
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { AnimScenePath },
                    locationPathName = output,
                    target = BuildTarget.Android,
                    options = BuildOptions.Development,
                    extraScriptingDefines = new[] { "IDLEFACTORY_DEV" },
                });
                Debug.Log("[D2Anim] Android build " + report.summary.result + ", " + report.summary.totalSize + " bytes, " + report.summary.totalTime + ", " + output);
                code = report.summary.result == BuildResult.Succeeded ? 0 : 1;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            finally
            {
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, apis);
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, useDefaults);
                PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, backend);
                PlayerSettings.Android.targetArchitectures = arch;
                AssetDatabase.SaveAssets();
            }

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(code);
            }
        }
    }
}
