using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using IdleFactory.Unity.Presentation.Look;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace IdleFactory.DevTools.SpikeD2.Editor
{
    /// <summary>
    /// F007 D2 Gate A (SPIKE ONLY): the Unity lighting studies (V01 A / B / C against the current D), local light (V05) and camera studies (V02).
    /// <list type="bullet">
    /// <item><c>-executeMethod IdleFactory.DevTools.SpikeD2.Editor.D2SpikeBuilder.GateA</c>: copies the generated plates and variant textures from
    /// <c>art-source/f007/spike-d2/export/gate-a/</c>, builds the variant materials, builds the spike scene once per framing (layout, camera and plate from
    /// the plate json, so plate, camera and key always match), renders every study and writes <c>mockups/d2/unity-spike/gate-a/</c> (renders, metrics).
    /// The scene of the proposed framing is saved last as <c>GateA/F007D2SpikeGateA.unity</c>.</item>
    /// <item><c>-executeMethod IdleFactory.DevTools.SpikeD2.Editor.D2SpikeBuilder.BuildAndroidGateA</c>: the device build of that scene; the variant and the
    /// local light are chosen at run time (<c>light=A|B|C|D</c>, <c>local=none|lights|pools|both</c> in the command file).</item>
    /// </list>
    /// No game scene, production prefab or Prototype/C asset is written; no shader change (the variants are data: key light, atlas, ramp, shade floor, rim).
    /// </summary>
    public static partial class D2SpikeBuilder
    {
        private const string GateADir = Root + "/GateA";
        private const string GateAScene = GateADir + "/F007D2SpikeGateA.unity";
        private const string GateASource = "art-source/f007/spike-d2/export/gate-a";
        private const string PoolSprite = Root + "/Environment/d2spike-pool.png";
        private const float PixelsPerPoint = 2.6309f;              // R1 capture class (420 dpi, raised for touch): reviews/comparison-r1/*-layout.json
        private static readonly Rect PortraitUnobstructed = new Rect(0f, 129f, 1080f, 1960f);   // R1 HUD-free world rect (px, from the top)
        private static readonly Rect LandscapeUnobstructed = new Rect(197f, 0f, 1728f, 1080f);
        private static readonly int[] LocalLightSlots = { 0, 1, 4, 5 };                         // the hot machines: Smelter and Press, s3 and s0
        private static readonly string[] SetNames = { "base", "smelter", "assembler" };

        private static string GateAOut => Path.Combine(OutDir, "gate-a");

#pragma warning disable 0649
        [Serializable] private sealed class GVariant { public string name; public string label; public bool current; public float[] keyColour; public float keyIntensity; public float[] shadeFloor; public float[] rimColour; }
        [Serializable] private sealed class GFraming { public string name; public string label; public float[] cam; public float row; public bool landscape; }
        [Serializable] private sealed class GLocal { public float[] colour; public float intensity; public float range; }
        [Serializable] private sealed class GDoc { public string proposed; public GVariant[] variants; public GFraming[] framings; public GLocal local; }
        [Serializable] private sealed class PCam { public float[] target; public float orthoWidth; public int[] resolution; }
        [Serializable] private sealed class PBay { public int slot; public float[] ground; }
        [Serializable] private sealed class PDepot { public float[] ground; }
        [Serializable] private sealed class PDoc { public PCam camera; public PBay[] bays; public PDepot depot; public float row; public string light; }
#pragma warning restore 0649

        private sealed class GateASpec
        {
            public GDoc doc;
            public GFraming framing;
            public string[] lights;
        }

        private static GateASpec gateA;

        private static GDoc LoadGateADoc() => JsonUtility.FromJson<GDoc>(File.ReadAllText(Path.Combine(GateASource, "gate-a-unity.json")));

        private static string PlateAsset(string framing, string light) => GateADir + "/Plates/plate-" + framing + "-" + light + ".png";

        private static string GateAMaterial(string set, string light) => GateADir + "/Materials/D2Spike" + char.ToUpperInvariant(set[0]) + set.Substring(1) + "Toon_" + light + ".mat";

        private static Color Col(float[] c) => new Color(c[0], c[1], c[2], 1f);

        public static void BuildAndroidGateA() => BuildAndroidCore(GateAScene, "F007-d2spike-gatea-dev-gles3.apk");

        public static void GateA()
        {
            var code = 0;
            try
            {
                Import();
                var doc = LoadGateADoc();
                ImportGateA(doc);
                Directory.CreateDirectory(Path.Combine(GateAOut, "renders"));
                var metrics = new StringBuilder("{\n  \"label\": \"Unity editor (batch), F007C Universal renderer, " + Application.unityVersion + "; px per pt " + PixelsPerPoint.ToString("F4", CultureInfo.InvariantCulture)
                    + " (R1 capture class); unobstructed rects from the R1 HUD captures\",\n  \"framings\": [\n");
                var first = true;
                var order = doc.framings.Where(f => !f.landscape && f.name != doc.proposed).Concat(doc.framings.Where(f => f.name == doc.proposed)).ToArray();
                foreach (var f in order)
                {
                    var lights = f.name == doc.proposed ? doc.variants.Select(v => v.name).OrderBy(n => n).ToArray() : new[] { "B" };
                    SetupStudy(doc, f, lights);
                    BuildScene();
                    metrics.Append(first ? "" : ",\n").Append(RenderStudy(doc, f, lights));
                    first = false;
                }

                metrics.Append("\n  ],\n  \"plates\": [").Append(PlateMemory(doc)).Append("]\n}\n");
                File.WriteAllText(Path.Combine(GateAOut, "metrics-editor.json"), metrics.ToString());
                Debug.Log("[D2Spike] Gate A " + metrics);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                code = 1;
            }
            finally
            {
                gateA = null;
                scenePath = ScenePath;
                platePath = PlatePath;
                groundOverride = null;
            }

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(code);
            }
        }

        // ------------------------------------------------------------------ import

        private static void ImportGateA(GDoc doc)
        {
            foreach (var dir in new[] { GateADir, GateADir + "/Plates", GateADir + "/Materials" })
            {
                Directory.CreateDirectory(dir);
            }

            // plates of every study that was rendered (art-source/.../gate-a/plates/<framing>-<light>/), the variant atlases and ramps, the Unity data
            foreach (var dir in Directory.GetDirectories(Path.Combine(GateASource, "plates")))
            {
                var study = Path.GetFileName(dir);
                var png = Path.Combine(dir, "d2-spike-plate.png");
                if (File.Exists(png))
                {
                    File.Copy(png, GateADir + "/Plates/plate-" + study + ".png", true);
                    File.Copy(Path.Combine(dir, "d2-spike-plate.json"), GateADir + "/Plates/plate-" + study + ".json", true);
                }
            }

            foreach (var file in Directory.GetFiles(GateASource, "d2spike-*.png"))
            {
                File.Copy(file, GateADir + "/Materials/" + Path.GetFileName(file), true);
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var json in Directory.GetFiles(GateADir + "/Plates", "*.json"))
            {
                var p = JsonUtility.FromJson<PDoc>(File.ReadAllText(json));
                ImportSprite(Path.ChangeExtension(json, ".png").Replace('\\', '/'), p.camera.resolution[0] / p.camera.orthoWidth, 4096);
            }

            ImportSprite(PoolSprite, 256f / 2.4f, 512);
            foreach (var v in doc.variants.Where(v => !v.current))
            {
                CopyTextureImport(SpikeMaterials + "d2spike-albedo.png", GateADir + "/Materials/d2spike-albedo-" + v.name + ".png");
                foreach (var set in SetNames)
                {
                    CopyTextureImport(SpikeMaterials + "d2spike-ramp-" + set + ".png", GateADir + "/Materials/d2spike-ramp-" + set + "-" + v.name + ".png");
                    var src = AssetDatabase.LoadAssetAtPath<Material>(SpikeMaterialOf(set));
                    var path = GateAMaterial(set, v.name);
                    var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (m == null)
                    {
                        m = new Material(src);
                        AssetDatabase.CreateAsset(m, path);
                    }

                    m.CopyPropertiesFromMaterial(src);
                    m.renderQueue = src.renderQueue;
                    m.SetTexture("_AlbedoTex", AssetDatabase.LoadAssetAtPath<Texture2D>(GateADir + "/Materials/d2spike-albedo-" + v.name + ".png"));
                    m.SetTexture("_RampTex", AssetDatabase.LoadAssetAtPath<Texture2D>(GateADir + "/Materials/d2spike-ramp-" + set + "-" + v.name + ".png"));
                    m.SetColor("_ShadeFloor", Col(v.shadeFloor));
                    m.SetColor("_RimColor", Col(v.rimColour));
                    EditorUtility.SetDirty(m);
                }
            }

            AssetDatabase.SaveAssets();
        }

        private static PDoc PlateDoc(string framing, string light) => JsonUtility.FromJson<PDoc>(File.ReadAllText(GateADir + "/Plates/plate-" + framing + "-" + light + ".json"));

        private static void SetupStudy(GDoc doc, GFraming f, string[] lights)
        {
            var p = PlateDoc(f.name, "B");
            orthoWidth = p.camera.orthoWidth;
            CameraTarget = new Vector2(p.camera.target[0], 0.5f * p.camera.target[1]);
            groundOverride = new Vector2[12];
            foreach (var b in p.bays)
            {
                groundOverride[b.slot] = new Vector2(b.ground[0], b.ground[1]);
            }

            depotGround = new Vector2(p.depot.ground[0], p.depot.ground[1]);
            platePath = PlateAsset(f.name, "B");
            scenePath = GateAScene;
            gateA = new GateASpec { doc = doc, framing = f, lights = lights };
        }

        // ------------------------------------------------------------------ scene extras (called from BuildScene)

        private static void GateASceneExtras(GateASpec spec, D2SpikeDriver driver, Light key, SpriteRenderer plate, GameObject machinesRoot, GameObject overlays, Material spriteMat)
        {
            var dMats = SetNames.Select(s => AssetDatabase.LoadAssetAtPath<Material>(SpikeMaterialOf(s))).ToArray();
            var variants = new List<D2SpikeDriver.LightVariant>();
            foreach (var name in spec.lights)
            {
                var v = spec.doc.variants.First(x => x.name == name);
                variants.Add(new D2SpikeDriver.LightVariant
                {
                    name = name,
                    plate = AssetDatabase.LoadAssetAtPath<Sprite>(PlateAsset(spec.framing.name, name)),
                    keyColour = v.current ? DuskKeyLight.Colour : Col(v.keyColour),
                    keyIntensity = v.current ? DuskKeyLight.Intensity : v.keyIntensity,
                    setMaterials = v.current ? dMats : SetNames.Select(s => AssetDatabase.LoadAssetAtPath<Material>(GateAMaterial(s, name))).ToArray(),
                });
            }

            var renderers = machinesRoot.GetComponentsInChildren<MeshRenderer>(true).Concat(overlays.GetComponentsInChildren<MeshRenderer>(true)).ToArray();
            var sets = renderers.Select(r => Array.IndexOf(dMats, r.sharedMaterial)).ToArray();
            if (sets.Any(s => s < 0))
            {
                throw new InvalidOperationException("a toon renderer has no spike set material");
            }

            // V05: up to 4 real point lights at the hot running machines, or the cheap alternative, a warm decal pool on the floor under them
            const string poolMatPath = Root + "/D2SpikePool.mat";
            var poolMat = AssetDatabase.LoadAssetAtPath<Material>(poolMatPath);
            if (poolMat == null)
            {
                poolMat = new Material(spriteMat) { name = "D2SpikePool" };
                AssetDatabase.CreateAsset(poolMat, poolMatPath);
                AssetDatabase.SaveAssets();
            }

            var local = new GameObject("Local light (V05: lamps or pools)");
            var lamps = new List<GameObject>();
            var pools = new List<GameObject>();
            foreach (var slot in LocalLightSlots)
            {
                var g = Ground(slot);
                var bay = BayPosition(g.x, g.y);
                var lamp = new GameObject("Lamp slot " + slot);
                lamp.transform.SetParent(local.transform, false);
                lamp.transform.position = bay + new Vector3(0f, 0.676f, -1.43f);   // 1.3 m above the floor, 0.9 m in front of the machine (ground frame tilted 30 degrees)
                var l = lamp.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = Col(spec.doc.local.colour);
                l.intensity = spec.doc.local.intensity;
                l.range = spec.doc.local.range;
                l.shadows = LightShadows.None;
                l.renderMode = LightRenderMode.ForcePixel;
                lamp.SetActive(false);
                lamps.Add(lamp);
                var pool = new GameObject("Pool slot " + slot);
                pool.transform.SetParent(local.transform, false);
                // flat on the ground plane, 0.11 m up (just above the 0.10 m plinth top), 0.2 m towards the camera, 3 x 3 m: it warms the plinth top
                // and the floor around it, and the machine body hides it through the depth test
                var tilt = Quaternion.AngleAxis(-MeshDepthSettings.ForPrototypeC().ElevationDegrees, Vector3.right);
                pool.transform.SetPositionAndRotation(bay + tilt * new Vector3(0f, 0.11f, -0.2f), tilt * Quaternion.Euler(90f, 0f, 0f));
                pool.transform.localScale = new Vector3(1.25f, 2.5f, 1f);
                var sr = pool.AddComponent<SpriteRenderer>();
                sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PoolSprite);
                sr.sharedMaterial = poolMat;
                sr.sortingOrder = -55;
                pool.SetActive(false);
                pools.Add(pool);
            }

            var initial = spec.lights.Contains("B") ? "B" : spec.lights[0];
            driver.ConfigureGateA(variants.ToArray(), renderers, sets, plate, key, lamps.ToArray(), pools.ToArray(), initial);
            driver.ApplyLight(initial);
            driver.ApplyLocal("none");
        }

        // ------------------------------------------------------------------ renders and numbers

        private static string RenderStudy(GDoc doc, GFraming f, string[] lights)
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelinePath);
            var previous = QualitySettings.renderPipeline;
            QualitySettings.renderPipeline = pipeline;
            var sb = new StringBuilder();
            try
            {
                var cam = Object.FindFirstObjectByType<Camera>();
                var driver = Object.FindFirstObjectByType<D2SpikeDriver>();
                var size = orthoWidth * 2400f / 1080f / 2f;
                var dir = Path.Combine(GateAOut, "renders");
                Render(cam, 1080, 2400, size, CameraTarget, Path.Combine(Path.GetTempPath(), "d2spike-warmup.png"), false);
                foreach (var light in lights)
                {
                    driver.ApplyLight(light);
                    driver.ApplyLocal("none");
                    Render(cam, 1080, 2400, size, CameraTarget, Path.Combine(dir, f.name + "-" + light + ".png"), false);
                    if (f.name == doc.proposed)
                    {
                        foreach (var local in light == "B" ? new[] { "lights", "pools", "both" } : new[] { "both" })
                        {
                            driver.ApplyLocal(local);
                            Render(cam, 1080, 2400, size, CameraTarget, Path.Combine(dir, f.name + "-" + light + "-" + local + ".png"), false);
                        }

                        driver.ApplyLocal("none");
                    }
                }

                driver.ApplyLight("B");
                sb.Append(Metrics(f.name, f.label, 1080, 2400, size, CameraTarget, false, f.row, driver));
                if (f.name == doc.proposed)
                {
                    // landscape: the wider plate of the landscape framing, the same scene (same row pitch)
                    var land = doc.framings.First(x => x.landscape);
                    var p = PlateDoc(land.name, "B");
                    var target = new Vector2(p.camera.target[0], 0.5f * p.camera.target[1]);
                    var plate = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(s => s.name.StartsWith("Environment plate"));
                    plate.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlateAsset(land.name, "B"));
                    plate.transform.position = new Vector3(target.x, target.y, 40f);
                    var landSize = p.camera.orthoWidth * 1080f / 2400f / 2f;
                    Render(cam, 2400, 1080, landSize, target, Path.Combine(dir, land.name + "-B.png"), false);
                    driver.ApplyLocal("both");
                    Render(cam, 2400, 1080, landSize, target, Path.Combine(dir, land.name + "-B-both.png"), false);
                    driver.ApplyLocal("none");
                    sb.Append(",\n").Append(Metrics(land.name, land.label, 2400, 1080, landSize, target, true, land.row, driver));
                }
            }
            finally
            {
                QualitySettings.renderPipeline = previous;
            }

            return sb.ToString();
        }

        private static string Metrics(string name, string label, int w, int h, float size, Vector2 target, bool landscape, float row, D2SpikeDriver driver)
        {
            var ci = CultureInfo.InvariantCulture;
            var ppm = h / (2f * size);
            Vector2 Px(float x, float y) => new Vector2((x - target.x) * ppm + w / 2f, h / 2f - (y - target.y) * ppm);

            // the active factory: the 12 bays (plinth 1.7 m), the depot (1.7 x 3.6 m) and every visible machine
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            void Grow(float ax, float ay)
            {
                x0 = Mathf.Min(x0, ax);
                x1 = Mathf.Max(x1, ax);
                y0 = Mathf.Min(y0, ay);
                y1 = Mathf.Max(y1, ay);
            }

            for (var s = 0; s < 12; s++)
            {
                var b = BayPosition(Ground(s).x, Ground(s).y);
                Grow(b.x - 0.85f, b.y - 0.425f);
                Grow(b.x + 0.85f, b.y + 0.425f);
            }

            var dp = BayPosition(depotGround.x, depotGround.y);
            Grow(dp.x - 0.85f, dp.y - 0.9f);
            Grow(dp.x + 0.85f, dp.y + 0.9f);
            var machines = GameObject.Find("Machines");
            foreach (var r in machines.GetComponentsInChildren<MeshRenderer>(false))
            {
                Grow(r.bounds.min.x, r.bounds.min.y);
                Grow(r.bounds.max.x, r.bounds.max.y);
            }

            var a = Px(x0, y1);
            var b2 = Px(x1, y0);
            var fac = Rect.MinMaxRect(a.x, a.y, b2.x, b2.y);
            var screen = new Rect(0, 0, w, h);
            var free = landscape ? LandscapeUnobstructed : PortraitUnobstructed;
            float Overlap(Rect p, Rect q) => Mathf.Max(0f, Mathf.Min(p.xMax, q.xMax) - Mathf.Max(p.xMin, q.xMin)) * Mathf.Max(0f, Mathf.Min(p.yMax, q.yMax) - Mathf.Max(p.yMin, q.yMin));
            var covScreen = Overlap(fac, screen) / (w * (float)h);
            var covFree = Overlap(fac, free) / (free.width * free.height);
            var clipped = fac.xMin < free.xMin - 2f || fac.xMax > free.xMax + 2f || fac.yMin < free.yMin - 2f || fac.yMax > free.yMax + 2f;   // 2 px rounding tolerance

            // S3 overlap into the row behind: the top of each family's tallest S3 variant above its bay centre, against the front edge of the plinth behind
            var overlap = new StringBuilder();
            var seen = new HashSet<string>();
            foreach (var bay in driver.Bays)
            {
                if (bay.kind == "depot" || !seen.Add(bay.kind))
                {
                    continue;
                }

                var keep = bay.active;
                var idx = Array.FindIndex(bay.variants, v => v.name == "S3_T3");
                D2SpikeDriver.Show(bay, idx);
                var top = bay.variants[idx].GetComponentsInChildren<MeshRenderer>(false).Max(r => r.bounds.max.y);
                D2SpikeDriver.Show(bay, keep);
                var rel = top - bay.root.position.y;
                var over = rel - 0.5f * (row - 0.85f);
                overlap.Append(overlap.Length == 0 ? "" : ", ").Append('"').Append(bay.kind).Append("\": {\"topAboveBayM\": ").Append(rel.ToString("F3", ci))
                    .Append(", \"overlapIntoRowBehindM\": ").Append(over.ToString("F3", ci)).Append(", \"overlapPt\": ").Append((over * ppm / PixelsPerPoint).ToString("F1", ci))
                    .Append(", \"shareOfPlinthBehind\": ").Append(Mathf.Clamp01(over / 0.85f).ToString("F2", ci)).Append('}');
            }

            return "    {\"name\": \"" + name + "\", \"label\": \"" + label + "\", \"resolution\": \"" + w + "x" + h + "\", \"pixelsPerMetre\": " + ppm.ToString("F1", ci)
                + ", \"rowPitchM\": " + row.ToString("F2", ci) + ", \"cameraTarget\": [" + target.x.ToString("F2", ci) + ", " + target.y.ToString("F2", ci) + "]"
                + ", \"factoryRectPx\": [" + fac.xMin.ToString("F0", ci) + ", " + fac.yMin.ToString("F0", ci) + ", " + fac.xMax.ToString("F0", ci) + ", " + fac.yMax.ToString("F0", ci) + "]"
                + ", \"coverageOfScreen\": " + covScreen.ToString("F3", ci) + ", \"coverageOfHudFreeRect\": " + covFree.ToString("F3", ci) + ", \"factoryClippedByHudOrEdge\": " + (clipped ? "true" : "false")
                + ", \"bayCellPt\": [" + (2.0f * ppm / PixelsPerPoint).ToString("F1", ci) + ", " + (0.5f * row * ppm / PixelsPerPoint).ToString("F1", ci) + "]"
                + ", \"plinthFootprintPt\": [" + (1.7f * ppm / PixelsPerPoint).ToString("F1", ci) + ", " + (0.85f * ppm / PixelsPerPoint).ToString("F1", ci) + "]"
                + ", \"s3\": {" + overlap + "}}";
        }

        private static string PlateMemory(GDoc doc)
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            foreach (var path in Directory.GetFiles(GateADir + "/Plates", "*.png").Select(p => p.Replace('\\', '/')).OrderBy(p => p))
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                var android = ti.GetPlatformTextureSettings("Android");
                var format = android.overridden ? android.format : ti.GetAutomaticFormat("Android");
                var bpp = BitsPerPixel(format);
                sb.Append(sb.Length == 0 ? "\n    " : ",\n    ").Append("{\"plate\": \"").Append(Path.GetFileName(path)).Append("\", \"pixels\": \"").Append(tex.width).Append('x').Append(tex.height)
                    .Append("\", \"rgba32MB\": ").Append((tex.width * (double)tex.height * 4 / 1048576.0).ToString("F2", ci))
                    .Append(", \"androidFormat\": \"").Append(format).Append("\", \"androidMB\": ").Append(bpp > 0 ? (tex.width * (double)tex.height * bpp / 8 / 1048576.0).ToString("F2", ci) : "null").Append('}');
            }

            return sb.Append("\n  ").ToString();
        }

        private static double BitsPerPixel(TextureImporterFormat f)
        {
            switch (f)
            {
                case TextureImporterFormat.ASTC_4x4: return 8.0;
                case TextureImporterFormat.ASTC_5x5: return 5.12;
                case TextureImporterFormat.ASTC_6x6: return 3.56;
                case TextureImporterFormat.ASTC_8x8: return 2.0;
                case TextureImporterFormat.ASTC_10x10: return 1.28;
                case TextureImporterFormat.ASTC_12x12: return 0.89;
                case TextureImporterFormat.ETC2_RGBA8:
                case TextureImporterFormat.ETC2_RGBA8Crunched: return 8.0;
                case TextureImporterFormat.ETC2_RGB4:
                case TextureImporterFormat.ETC_RGB4: return 4.0;
                case TextureImporterFormat.RGBA32: return 32.0;
                case TextureImporterFormat.RGB24: return 24.0;
                default: return -1.0;
            }
        }
    }
}
