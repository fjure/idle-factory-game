using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using IdleFactory.Unity.Presentation.Look;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace IdleFactory.DevTools.SpikeD2.Editor
{
    /// <summary>
    /// F007 D2 Unity feasibility spike (SPIKE ONLY). Batch entry points:
    /// <list type="bullet">
    /// <item><c>-executeMethod IdleFactory.DevTools.SpikeD2.Editor.D2SpikeBuilder.Run</c>: import settings, the DevTools scene <c>F007D2Spike</c>, the Unity renders and
    /// the editor measurements, written to <c>specs/007-stylized-industrial-visual-reboot/mockups/d2/unity-spike/</c>;</item>
    /// <item><c>-executeMethod IdleFactory.DevTools.SpikeD2.Editor.D2SpikeBuilder.BuildAndroid</c>: a GLES3 ARM64 IL2CPP development APK of only that scene, without
    /// profiler autoconnect, with the DevTools define (the project's Android graphics API setting is restored afterwards).</item>
    /// </list>
    /// No game scene, production prefab or Prototype/C asset is written: the scene references the existing C toon materials and sprite material.
    /// Needs the temporary <c>Assets/csc.rsp</c> with <c>-define:IDLEFACTORY_DEV</c> (this assembly and the driver are define-constrained).
    /// </summary>
    public static partial class D2SpikeBuilder
    {
        public const string Root = "Assets/IdleFactory/DevTools/SpikeD2";
        public const string ScenePath = Root + "/F007D2Spike.unity";
        private static string scenePath = ScenePath;      // Gate A builds its own scene per framing
        private const string MeshDir = Root + "/Mesh";
        private const string PlatePath = Root + "/Environment/d2-spike-plate.png";
        private static string platePath = PlatePath;      // Gate A: the study's plate
        private const string PipelinePath = "Assets/IdleFactory/DevTools/Rendering/F007C_UniversalURP.asset";
        private const string SpriteMaterialPath = "Assets/IdleFactory/Art/F007/Prototype/C/Rendering/F007CSpriteUnlit.mat";
        private const string OverdrawShaderPath = "Assets/IdleFactory/Tests/DevTools/T632OverdrawCount.shader";
        private const string IndicatorDir = "Assets/IdleFactory/Art/F007/Prototype/Indicators/";
        // spike-only cue sprites (art-source/f007/spike-d2/make_spike_cues.py): the padlock badge for locked bays, the upgrade badge with a light outline
        private const string LockedCuePath = Root + "/Environment/d2spike-cue-locked.png";
        private const string UpgradeCuePath = Root + "/Environment/d2spike-cue-upgrade.png";
        private const float PlatePixelsPerMetre = 120f;          // 1080 px over D2's 9 m orthographic width
        private const float Cos30 = 0.8660254f;
        private static Vector2 CameraTarget = new Vector2(0.62f, 2.5f);  // D2 world camera target (0.62, 5.0, 0) on the ground: screen y = 0.5 x ground y (Gate A: per framing)
        private static float orthoWidth = 9f;                              // D2 orthographic width (Gate A: per framing)
        private static Vector2[] groundOverride;                            // Gate A: bay ground positions from the plate json (D2_ROW)
        private static Vector2 depotGround = new Vector2(3.1f + 1.15f, 3.6f + 0.4f);
        public static string OutDir => Path.GetFullPath("specs/007-stylized-industrial-visual-reboot/mockups/d2/unity-spike");

        // machine -> R1 ramp set (the same sets as d2_spike_build.py RAMP_SET); the spike material of a set is a copy of the R1 material with the spike shader,
        // the spike atlas (R1 swatches + exact D2 swatches), the spike ramp of that set (R1 rows + metal + stone) and the baked-AO strength
        private static readonly Dictionary<string, string> MaterialOf = new Dictionary<string, string>
        {
            { "miner", "assembler" },     // R1 assembler ramp set: teal steel row
            { "smelter", "smelter" },     // R1 smelter ramp set: brick concrete row
            { "press", "base" },
            { "assembler", "base" },
            { "depot", "base" },
            { "bays", "base" },           // free / locked bay markings (runtime overlays)
        };

        private const string R1Rendering = "Assets/IdleFactory/Art/F007/Prototype/C/Rendering/";
        private const string R1Mesh = "Assets/IdleFactory/Art/F007/Prototype/C/Mesh/";
        private const string SpikeMaterials = Root + "/Materials/";
        private const string SpikeShaderPath = Root + "/Shaders/D2SpikeToon.shader";
        private const float AOStrength = 0.85f;

        private static string R1MaterialOf(string set) => R1Rendering + (set == "assembler" ? "F007CAssemblerToon" : set == "smelter" ? "F007CSmelterToon" : "F007CBaseToon") + ".mat";

        private static string SpikeMaterialOf(string set) => SpikeMaterials + "D2Spike" + char.ToUpperInvariant(set[0]) + set.Substring(1) + "Toon.mat";

        private static void CopyTextureImport(string from, string to)
        {
            var src = (TextureImporter)AssetImporter.GetAtPath(from) ?? throw new InvalidOperationException("missing " + from);
            var dst = (TextureImporter)AssetImporter.GetAtPath(to) ?? throw new InvalidOperationException("missing " + to);
            var settings = new TextureImporterSettings();
            src.ReadTextureSettings(settings);
            dst.SetTextureSettings(settings);
            dst.SetPlatformTextureSettings(src.GetDefaultPlatformTextureSettings());
            foreach (var platform in new[] { "Android", "Standalone" })
            {
                var ps = src.GetPlatformTextureSettings(platform);
                ps.name = platform;
                dst.SetPlatformTextureSettings(ps);
            }

            dst.SaveAndReimport();
        }

        private static void BuildSpikeMaterials()
        {
            CopyTextureImport(R1Mesh + "f007-c-miner.albedo.png", SpikeMaterials + "d2spike-albedo.png");
            CopyTextureImport(R1Mesh + "f007-c-miner.emissive.png", SpikeMaterials + "d2spike-emissive.png");
            // the spike emissive texture is colour (RGB) + mask (A), not the R1 single-channel mask: keep all four channels, uncompressed, no filtering across cells
            var emi = (TextureImporter)AssetImporter.GetAtPath(SpikeMaterials + "d2spike-emissive.png");
            emi.alphaSource = TextureImporterAlphaSource.FromInput;
            emi.alphaIsTransparency = false;
            emi.sRGBTexture = true;
            foreach (var platform in new[] { "Android", "Standalone" })
            {
                var ps = emi.GetPlatformTextureSettings(platform);
                ps.overridden = true;
                ps.format = TextureImporterFormat.RGBA32;
                emi.SetPlatformTextureSettings(ps);
            }

            var def = emi.GetDefaultPlatformTextureSettings();
            def.textureCompression = TextureImporterCompression.Uncompressed;
            def.format = TextureImporterFormat.RGBA32;
            emi.SetPlatformTextureSettings(def);
            emi.SaveAndReimport();
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(SpikeShaderPath) ?? throw new InvalidOperationException("missing " + SpikeShaderPath);
            foreach (var set in new[] { "base", "smelter", "assembler" })
            {
                CopyTextureImport(R1Mesh + "f007-c-r1-" + set + "-ramp.png", SpikeMaterials + "d2spike-ramp-" + set + ".png");
                var r1 = AssetDatabase.LoadAssetAtPath<Material>(R1MaterialOf(set)) ?? throw new InvalidOperationException("missing " + R1MaterialOf(set));
                var path = SpikeMaterialOf(set);
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(shader);
                    AssetDatabase.CreateAsset(m, path);
                }

                m.shader = shader;
                m.CopyPropertiesFromMaterial(r1);
                m.shader = shader;
                m.renderQueue = r1.renderQueue;
                m.SetTexture("_AlbedoTex", AssetDatabase.LoadAssetAtPath<Texture2D>(SpikeMaterials + "d2spike-albedo.png"));
                m.SetTexture("_EmissiveTex", AssetDatabase.LoadAssetAtPath<Texture2D>(SpikeMaterials + "d2spike-emissive.png"));
                m.SetTexture("_RampTex", AssetDatabase.LoadAssetAtPath<Texture2D>(SpikeMaterials + "d2spike-ramp-" + set + ".png"));
                m.SetFloat("_AOStrength", AOStrength);
                EditorUtility.SetDirty(m);
            }

            AssetDatabase.SaveAssets();
        }

        // Compiled GLES3 code of the ForwardLit pass, CToon against the spike shader: a size proxy for the instruction count (no offline Mali compiler on this host).
        private static string ShaderCost()
        {
            var sb = new StringBuilder("{");
            var dir = Path.Combine(OutDir, "shader-cost");
            Directory.CreateDirectory(dir);
            var first = true;
            foreach (var (label, path) in new[] { ("CToon", R1Rendering + "F007CToon.shader"), ("D2SpikeToon", SpikeShaderPath) })
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
                var data = ShaderUtil.GetShaderData(shader);
                var pass = data.GetSubshader(0).GetPass(0);
                foreach (var (kw, keywords) in new[] { ("base", new string[0]), ("additionalLights", new[] { "_ADDITIONAL_LIGHTS" }) })
                {
                    foreach (var stage in new[] { UnityEditor.Rendering.ShaderType.Vertex, UnityEditor.Rendering.ShaderType.Fragment })
                    {
                        var info = pass.CompileVariant(stage, keywords, UnityEditor.Rendering.ShaderCompilerPlatform.GLES3x, BuildTarget.Android);
                        var code = info.Success && info.ShaderData != null ? Encoding.UTF8.GetString(info.ShaderData) : "";
                        var name = label + "-" + kw + "-" + stage.ToString().ToLowerInvariant();
                        File.WriteAllText(Path.Combine(dir, name + ".glsl.txt"), code);
                        var statements = code.Count(c => c == ';');
                        var samples = CountOf(code, "texture(") + CountOf(code, "textureLod(");
                        sb.Append(first ? "" : ", ").Append('"').Append(name).Append("\": {\"ok\": ").Append(info.Success ? "true" : "false")
                            .Append(", \"bytes\": ").Append(code.Length).Append(", \"statements\": ").Append(statements).Append(", \"textureSamples\": ").Append(samples)
                            .Append(", \"attributes\": ").Append(info.Attributes?.Length ?? 0).Append('}');
                        first = false;
                        if (!info.Success)
                        {
                            Debug.LogWarning("[D2Spike] shader compile " + name + ": " + string.Join(" | ", info.Messages.Select(m => m.message)));
                        }
                    }
                }
            }

            return sb.Append('}').ToString();
        }

        private static int CountOf(string text, string needle)
        {
            var n = 0;
            for (var i = text.IndexOf(needle, StringComparison.Ordinal); i >= 0; i = text.IndexOf(needle, i + needle.Length, StringComparison.Ordinal))
            {
                n++;
            }

            return n;
        }

        // slot -> machine, stage: the same layout as art-source/f007/spike-d2/d2_spike_plate.py SPIKE_LAYOUT (slots 0-2 = back row)
        private static readonly (int slot, string kind, int stage)[] Layout =
        {
            (0, "smelter", 3), (1, "press", 3), (2, "miner", 3), (3, "assembler", 3),
            (4, "smelter", 0), (5, "press", 0), (6, "miner", 0), (7, "assembler", 0),
        };

        public static readonly string[] MachineVariants = { "S0_T1", "S1_T1", "S2_T1", "S3_T1", "S3_T0", "S3_T2", "S3_T3" };
        public static readonly string[] Plinths = { "Plinth_T0", "Plinth_T1", "Plinth_T2", "Plinth_T3" };
        public static readonly string[] DepotFills = { "Fill_Empty", "Fill_Low", "Fill_High", "Fill_Full" };

        [Serializable]
        private sealed class MotionItem
        {
            public string child;
            public string kind;
            public float[] origin;
            public float[] vector;
            public float period;
            public float[] offset;
            public float cycle;
            public float degrees;
            public float phase;
        }

        [Serializable]
        private sealed class MotionDoc
        {
            public MotionItem[] items;
        }

        // ------------------------------------------------------------------ entry points

        public static void Run()
        {
            var code = 0;
            try
            {
                Import();
                BuildScene();
                RenderAndMeasure();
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

        public static void BuildAndroid() => BuildAndroidCore(ScenePath, "F007-d2spike-dev-gles3.apk");

        private static void BuildAndroidCore(string sceneToBuild, string apkName)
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
                global::IdleFactory.Editor.DevSceneScriptCheck.AssertResolvable(new[] { sceneToBuild });
                var output = Path.GetFullPath("Builds/apk/" + apkName);
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { sceneToBuild },
                    locationPathName = output,
                    target = BuildTarget.Android,
                    options = BuildOptions.Development,
                    extraScriptingDefines = new[] { "IDLEFACTORY_DEV" },
                });
                Debug.Log("[D2Spike] Android build " + report.summary.result + ", " + report.summary.totalSize + " bytes, " + report.summary.totalTime + ", " + output
                    + ", profiler autoconnect False, GLES3, IL2CPP ARM64");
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

        // ------------------------------------------------------------------ import

        public static void Import()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var kind in MaterialOf.Keys)
            {
                var path = MeshDir + "/f007-d2spike-" + kind + ".fbx";
                var mi = (ModelImporter)AssetImporter.GetAtPath(path) ?? throw new InvalidOperationException("missing " + path);
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.importAnimation = false;
                mi.animationType = ModelImporterAnimationType.None;
                mi.importCameras = false;
                mi.importLights = false;
                mi.importBlendShapes = false;
                mi.meshCompression = ModelImporterMeshCompression.Off;
                mi.isReadable = false;
                mi.importNormals = ModelImporterNormals.Import;
                mi.importTangents = ModelImporterTangents.None;
                mi.globalScale = 1f;
                mi.useFileScale = true;
                mi.SaveAndReimport();
                ImportSprite(MeshDir + "/f007-d2spike-" + kind + ".blob.png", 48f, 2048);
            }

            ImportSprite(PlatePath, PlatePixelsPerMetre, 4096);
            foreach (var cue in new[] { LockedCuePath, UpgradeCuePath })
            {
                CopyTextureImport(IndicatorDir + "f007-ind-upgrade_00.png", cue);
            }

            BuildSpikeMaterials();
        }

        private static void ImportSprite(string path, float ppu, int maxSize)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path) ?? throw new InvalidOperationException("missing " + path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = ppu;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.maxTextureSize = maxSize;
            ti.alphaIsTransparency = true;
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            ti.SetTextureSettings(settings);
            ti.SaveAndReimport();
        }

        // ------------------------------------------------------------------ scene

        // D2's sun (d2_blender.py: Euler XYZ 52, 0, -62 degrees, shining along its local -Z) in the spike's Unity frame: Blender world -> FBX axes (-x, z, -y)
        // -> D2 yaw 0 = Unity yaw 180 -> the 30 degree ground tilt; the same chain that places the machines.
        private static Quaternion D2SunRotation()
        {
            var a = 52f * Mathf.Deg2Rad;
            var c = -62f * Mathf.Deg2Rad;
            var rx = new Vector3(0f, Mathf.Sin(a), -Mathf.Cos(a));
            var b = new Vector3(rx.x * Mathf.Cos(c) - rx.y * Mathf.Sin(c), rx.x * Mathf.Sin(c) + rx.y * Mathf.Cos(c), rx.z);
            var unity = new Vector3(-b.x, b.z, -b.y);
            var ground = MeshDepthSettings.ForPrototypeC();
            var d = Quaternion.AngleAxis(-ground.ElevationDegrees, Vector3.right) * Quaternion.AngleAxis(180f, Vector3.up) * unity;
            return Quaternion.LookRotation(d.normalized, Vector3.up);
        }

        private static Vector3 BayPosition(float gx, float gy) => new Vector3(gx, 0.5f * gy, Cos30 * gy);

        private static Vector2 Ground(int slot) => groundOverride != null ? groundOverride[slot] : new Vector2((slot % 3 - 1) * 2f, (3 - slot / 3) * 3.6f);

        public static void BuildScene() => BuildScene(scenePath);

        /// <summary>Builds the spike scene and saves it at <paramref name="path"/> (the animation study saves its own copy and adds to it).</summary>
        public static D2SpikeDriver BuildScene(string path)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath) ?? throw new InvalidOperationException("missing " + PipelinePath);
            var spriteMat = AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath);
            // blobs get their own copy of the sprite material: drawn right after the plate with the shared material, the editor
            // batch run sampled the plate texture for them (sprite batch across different textures). One material asset, built here once.
            const string blobMatPath = "Assets/IdleFactory/DevTools/SpikeD2/D2SpikeBlob.mat";
            var blobMat = AssetDatabase.LoadAssetAtPath<Material>(blobMatPath);
            if (blobMat == null)
            {
                blobMat = new Material(spriteMat) { name = "D2SpikeBlob" };
                AssetDatabase.CreateAsset(blobMat, blobMatPath);
                AssetDatabase.SaveAssets();
            }

            var camGo = new GameObject("D2 Spike Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthoWidth * 2400f / 1080f / 2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.10f, 0.09f, 0.12f, 1f);
            cam.allowMSAA = false;
            cam.allowHDR = false;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
            camGo.transform.position = new Vector3(CameraTarget.x, CameraTarget.y, -60f);
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.tag = "MainCamera";

            var keyGo = new GameObject("Key (DuskKeyLight colour, D2 sun direction)");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = DuskKeyLight.Colour;
            key.intensity = DuskKeyLight.Intensity;
            key.shadows = LightShadows.None;
            keyGo.transform.rotation = D2SunRotation();   // the game's DuskKeyLight.LightRotation() lights the D2 machines from another side (see README)
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = DuskKeyLight.AmbientColour;

            var plate = new GameObject("Environment plate (pre-rendered D2 site)");
            var pr = plate.AddComponent<SpriteRenderer>();
            pr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(platePath);
            pr.sharedMaterial = spriteMat;
            pr.sortingOrder = -100;
            plate.transform.position = new Vector3(CameraTarget.x, CameraTarget.y, 40f);

            var machinesRoot = new GameObject("Machines");
            var bays = new List<D2SpikeDriver.Bay>();
            var movers = new List<D2SpikeDriver.Mover>();
            var ground = MeshDepthSettings.ForPrototypeC();
            // D2 places machines at Blender yaw +45 (counter-clockwise) on axis-aligned plinths, camera looking along +Y.
            // The FBX import turns Blender ground by 180 degrees and Unity yaw is clockwise, so D2 yaw a is Unity yaw 180 - a:
            // machines 135, plinths and depot 180. The game's yaw 225 (C machines) would show these D2 machines rotated by 90 degrees.
            var tilt = Quaternion.AngleAxis(-ground.ElevationDegrees, Vector3.right);
            var machineRot = tilt * Quaternion.AngleAxis(180f - 45f, Vector3.up);
            var axisRot = tilt * Quaternion.AngleAxis(180f, Vector3.up);
            foreach (var (slot, kind, stage) in Layout)
            {
                var g = Ground(slot);
                var bay = Place(kind, "Bay" + slot + " " + kind + " s" + stage, BayPosition(g.x, g.y), machineRot, machinesRoot.transform, movers);
                bay.variants = MachineVariants.Select(n => Find(bay.root, n).gameObject).ToArray();
                bay.plinths = Plinths.Select(n => Find(bay.root, n).gameObject).ToArray();
                foreach (var p in bay.plinths) p.transform.rotation = axisRot * p.transform.localRotation;
                bay.active = stage;
                bay.activePlinth = 1;
                Activate(bay);
                bays.Add(bay);
                Blob(kind, BayPosition(g.x, g.y), machinesRoot.transform, blobMat);
            }

            // the depot: D2 site position (X1 + 1.15, ROW + 0.4), axis-aligned as in D2 (D2 yaw 0 = Unity yaw 180)
            var depotPos = BayPosition(depotGround.x, depotGround.y);
            var depotRot = axisRot;
            var depot = Place("depot", "Depot (fill toggles)", depotPos, depotRot, machinesRoot.transform, movers);
            depot.variants = DepotFills.Select(n => Find(depot.root, n).gameObject).ToArray();
            depot.active = 3;
            Activate(depot);
            bays.Add(depot);
            Blob("depot", depotPos, machinesRoot.transform, blobMat);

            // grid states as runtime overlays (not plate pixels): slot 8 free (pit, dashed outline, cones), slots 9-11 locked (tarp, sandbags) with the padlock cue
            var overlays = new GameObject(OverlayRootName);
            var lockedCue = AssetDatabase.LoadAssetAtPath<Sprite>(LockedCuePath);
            var cues = new GameObject("Cues (F007 indicator sprites)");
            foreach (var slot in new[] { 8, 9, 10, 11 })
            {
                var g = Ground(slot);
                var state = slot == 8 ? "Bay_Free" : "Bay_Locked";
                var ov = Place("bays", "Bay" + slot + " " + (slot == 8 ? "free" : "locked"), BayPosition(g.x, g.y), axisRot, overlays.transform, movers);
                foreach (Transform child in ov.root)
                {
                    child.gameObject.SetActive(child.name == state);
                }

                if (slot != 8)
                {
                    Cue(lockedCue, "Cue locked bay " + slot, CueAnchor(BayPosition(g.x, g.y)), cues.transform, spriteMat);
                }
            }

            // the F007 indicator cue sprites (the real IndicatorView needs the game's world and profile: not wired in a spike), one anchor rule for every bay:
            // the front-right corner of the bay, so a cue never covers the neighbouring bay; the upgrade badge with a light outline (spike copy)
            Cue(AssetDatabase.LoadAssetAtPath<Sprite>(UpgradeCuePath), "Cue upgrade", CueAnchor(BayPosition(Ground(2).x, Ground(2).y)), cues.transform, spriteMat);
            Cue(AssetDatabase.LoadAssetAtPath<Sprite>(IndicatorDir + "f007-ind-missing-input_00.png"), "Cue missing input", CueAnchor(BayPosition(Ground(4).x, Ground(4).y)), cues.transform, spriteMat);
            Cue(AssetDatabase.LoadAssetAtPath<Sprite>(IndicatorDir + "f007-ind-storage-full_00.png"), StorageFullCueName, depotPos + new Vector3(-0.10f, -0.55f, -4f), cues.transform, spriteMat);   // the depot's front edge (its right corner is at the screen edge)

            var driverGo = new GameObject("D2 Spike Driver");
            var rebuildHost = new GameObject("Rebuild test host (Configure pattern)");
            rebuildHost.transform.SetPositionAndRotation(depotPos + new Vector3(100f, 0f, 0f), depotRot);   // active, but off-screen: the instance registers its renderers as in the game, without overdrawing the real depot
            var driver = driverGo.AddComponent<D2SpikeDriver>();
            driver.Configure(pipeline, cam, bays.ToArray(), movers.ToArray(), new[] { machinesRoot, cues, overlays }, orthoWidth, 11f,
                AssetDatabase.LoadAssetAtPath<GameObject>(MeshDir + "/f007-d2spike-depot.fbx"), rebuildHost.transform);
            if (gateA != null)
            {
                GateASceneExtras(gateA, driver, key, pr, machinesRoot, overlays, spriteMat);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new InvalidOperationException("could not save " + path);
            }

            Debug.Log("[D2Spike] scene saved " + path + " bays=" + bays.Count + " movers=" + movers.Count);
            return driver;
        }

        private static void Activate(D2SpikeDriver.Bay bay)
        {
            for (var i = 0; i < bay.variants.Length; i++)
            {
                bay.variants[i].SetActive(i == bay.active);
            }

            for (var i = 0; i < bay.plinths.Length; i++)
            {
                bay.plinths[i].SetActive(i == bay.activePlinth);
            }
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                {
                    return t;
                }
            }

            throw new InvalidOperationException(root.name + " has no child " + name);
        }

        private static D2SpikeDriver.Bay Place(string kind, string name, Vector3 position, Quaternion rotation, Transform parent, List<D2SpikeDriver.Mover> movers)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MeshDir + "/f007-d2spike-" + kind + ".fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SpikeMaterialOf(MaterialOf[kind]));
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            var motion = JsonUtility.FromJson<MotionDoc>(File.ReadAllText(MeshDir + "/f007-d2spike-" + kind + ".motion.json"));
            foreach (var item in motion.items ?? Array.Empty<MotionItem>())
            {
                var part = Find(go.transform, item.child);
                var map = AxisMap(part, item);
                var v = new Vector3(map.x * item.vector[0], item.vector[2], map.y * item.vector[1]);
                var o = item.offset != null && item.offset.Length == 3 ? new Vector3(map.x * item.offset[0], item.offset[2], map.y * item.offset[1]) : Vector3.zero;
                movers.Add(new D2SpikeDriver.Mover
                {
                    part = part,
                    spinner = item.kind == "spinner",
                    rest = part.localPosition,
                    restRotation = part.localRotation,
                    vector = item.kind == "carriage" ? v : v.normalized,
                    period = item.period,
                    offset = o,
                    cycle = item.cycle,
                    swingDegrees = item.kind == "swing" ? item.degrees : 0f,
                    phase = item.phase,
                });
            }

            return new D2SpikeDriver.Bay { kind = kind, root = go.transform };
        }

        /// <summary>The signs that map Blender x and y onto the imported parent space (Unity = (sx * bx, bz, sy * by)), read from the part's imported position.</summary>
        private static Vector2 AxisMap(Transform part, MotionItem item)
        {
            var lp = part.localPosition;
            var sx = Mathf.Abs(item.origin[0]) > 1e-3f ? Mathf.Sign(lp.x / item.origin[0]) : -1f;
            var sy = Mathf.Abs(item.origin[1]) > 1e-3f ? Mathf.Sign(lp.z / item.origin[1]) : -1f;
            Debug.Log("[D2Spike] axis map " + item.child + " blender=(" + string.Join(",", item.origin.Select(f => f.ToString("F3", CultureInfo.InvariantCulture))) + ") unity=" + lp.ToString("F3")
                + " localRotation=" + part.localRotation.eulerAngles.ToString("F1") + " sx=" + sx + " sy=" + sy + " yMatch=" + (Mathf.Abs(lp.y - item.origin[2]) < 1e-3f));
            return new Vector2(sx, sy);
        }

        private static void Blob(string kind, Vector3 position, Transform parent, Material mat)
        {
            var go = new GameObject("Blob " + kind);
            go.transform.SetParent(parent, false);
            go.transform.position = position + new Vector3(0f, 0f, 1.5f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(MeshDir + "/f007-d2spike-" + kind + ".blob.png");
            sr.sharedMaterial = mat;
            sr.sortingOrder = -50;
            if (kind == "depot")
            {
                // the D2 depot is axis-aligned, not diamond-shaped: keep the 2:1 ellipse but its own proportions
                go.transform.localScale = Vector3.one;
            }
        }

        private const string OverlayRootName = "Bay overlays (grid states, runtime)";
        private const string StorageFullCueName = "Cue storage full";

        /// <summary>The one cue anchor of a bay: its front-right plinth corner (ground +0.80, -0.55), slightly raised, in front of the machine.</summary>
        private static Vector3 CueAnchor(Vector3 bay) => bay + new Vector3(0.80f, -0.55f * 0.5f + 0.12f, -4f);

        private static void Cue(Sprite sprite, string name, Vector3 position, Transform parent, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = mat;
            sr.sortingOrder = 100;
            if (sr.sprite != null)
            {
                var width = sr.sprite.bounds.size.x;
                go.transform.localScale = Vector3.one * (0.55f / Mathf.Max(0.01f, width));
            }
        }

        // ------------------------------------------------------------------ renders and editor measurements

        public static void RenderAndMeasure()
        {
            Directory.CreateDirectory(OutDir);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelinePath);
            var previous = QualitySettings.renderPipeline;
            QualitySettings.renderPipeline = pipeline;
            var json = new StringBuilder();
            json.Append("{\n  \"label\": \"Unity editor (batch), F007C Universal renderer, ").Append(SystemInfo.graphicsDeviceType).Append(", ").Append(Application.unityVersion).Append("\",\n");
            try
            {
                var cam = Object.FindFirstObjectByType<Camera>();
                var driver = Object.FindFirstObjectByType<D2SpikeDriver>();
                var bays = driver.Bays;

                // whole scene: portrait (the D2 world frame), landscape and the small landscape class
                // warm-up: in the batch editor the first capture bound one sprite texture for consecutive same-material sprites (all cues showed
                // the upgrade icon); a throwaway render first lets every sprite texture upload
                Render(cam, 1080, 2400, 10f, CameraTarget, Path.Combine(Path.GetTempPath(), "d2spike-warmup.png"), false);
                Render(cam, 1080, 2400, 10f, CameraTarget, Path.Combine(OutDir, "unity-scene-portrait-1080x2400.png"), false);
                Render(cam, 2400, 1080, 5.5f, CameraTarget, Path.Combine(OutDir, "unity-scene-landscape-2400x1080.png"), false);
                Render(cam, 640, 360, 5.5f, CameraTarget, Path.Combine(OutDir, "unity-scene-landscape-640x360.png"), false);

                // phone-density captures (120 px per metre, the 1080 px portrait): depot fill states, and three phases of the moving parts
                var phoneDir = Path.Combine(OutDir, "phone-size");
                Directory.CreateDirectory(phoneDir);
                var depotBay = bays.First(b => b.kind == "depot");
                var storageCue = GameObject.Find(StorageFullCueName);
                var keepFill = depotBay.active;
                for (var f = 0; f < depotBay.variants.Length; f++)
                {
                    D2SpikeDriver.Show(depotBay, f);
                    storageCue.SetActive(f == depotBay.variants.Length - 1);   // the storage-full cue belongs to FULL only
                    var dp = depotBay.root.position;
                    Render(cam, 360, 600, 600f / 240f, new Vector2(dp.x, dp.y + 0.75f), Path.Combine(phoneDir, "depot-" + DepotFills[f].Substring(5).ToLowerInvariant() + ".png"), false);
                }

                D2SpikeDriver.Show(depotBay, keepFill);
                storageCue.SetActive(true);
                foreach (var (kindName, slotIndex) in new[] { ("press", 1), ("assembler", 3), ("miner", 2) })
                {
                    var bp = BayPosition(Ground(slotIndex).x, Ground(slotIndex).y);
                    foreach (var fraction in new[] { 0f, 1f / 3f, 2f / 3f })
                    {
                        driver.PoseAtFraction(fraction);
                        Render(cam, 360, 420, 420f / 240f, new Vector2(bp.x, bp.y + 0.8f), Path.Combine(phoneDir, "motion-" + kindName + "-s3-f" + Mathf.RoundToInt(fraction * 100f) + ".png"), false);
                    }
                }

                driver.ResetPose();

                // tiles: one bay at a time, the D2 tile frame (3.1 m wide, target 0.75 m above the bay; depot 4.6 m, 0.95 m)
                var plate = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(s => s.name.StartsWith("Environment plate"));
                var tileDir = Path.Combine(OutDir, "tiles");
                Directory.CreateDirectory(tileDir);
                var roots = bays.Select(b => b.root.gameObject).ToArray();
                var cues = GameObject.Find("Cues (F007 indicator sprites)");
                var blobs = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(s => s.name.StartsWith("Blob")).ToArray();
                var overlayRoot = GameObject.Find(OverlayRootName);
                plate.gameObject.SetActive(false);
                cues.SetActive(false);
                overlayRoot.SetActive(false);
                var done = new HashSet<string>();
                json.Append("  \"variants\": [\n");
                var firstRow = true;
                foreach (var bay in bays)
                {
                    if (!done.Add(bay.kind))
                    {
                        continue;
                    }

                    foreach (var r in roots)
                    {
                        r.SetActive(r == bay.root.gameObject);
                    }

                    foreach (var b in blobs)
                    {
                        b.gameObject.SetActive(false);
                    }

                    var keep = bay.active;
                    var keepPlinth = bay.activePlinth;
                    var p = bay.root.position;
                    var isDepot = bay.kind == "depot";
                    var target = new Vector2(p.x, p.y + (isDepot ? 0.95f : 0.75f) * Cos30);
                    for (var v = 0; v < bay.variants.Length; v++)
                    {
                        D2SpikeDriver.Show(bay, v);
                        var tier = isDepot ? 1 : int.Parse(bay.variants[v].name.Substring(4, 1), CultureInfo.InvariantCulture);
                        if (bay.plinths.Length > 0)
                        {
                            D2SpikeDriver.ShowPlinth(bay, tier);
                        }

                        var name = isDepot ? "depot-" + bay.variants[v].name.Substring(5).ToLowerInvariant() + "-t1" : bay.kind + "-s" + bay.variants[v].name[1] + "-t" + tier + "-run";
                        Render(cam, 640, 640, (isDepot ? 4.6f : 3.1f) / 2f, target, Path.Combine(tileDir, name + ".png"), true);
                        var tris = Triangles(bay.variants[v]);
                        var plinthTris = bay.plinths.Length > 0 ? Triangles(bay.plinths[bay.activePlinth]) : 0;
                        var renderers = bay.variants[v].GetComponentsInChildren<MeshRenderer>(false).Length + (bay.plinths.Length > 0 ? 1 : 0);
                        json.Append(firstRow ? "" : ",\n").Append("    {\"tile\": \"").Append(name).Append("\", \"machineTriangles\": ").Append(tris).Append(", \"plinthTriangles\": ").Append(plinthTris)
                            .Append(", \"meshRenderers\": ").Append(renderers).Append(", \"materials\": 1}");
                        firstRow = false;
                    }

                    D2SpikeDriver.Show(bay, keep);
                    if (bay.plinths.Length > 0)
                    {
                        D2SpikeDriver.ShowPlinth(bay, keepPlinth);
                    }
                }

                json.Append("\n  ],\n");
                foreach (var r in roots)
                {
                    r.SetActive(true);
                }

                foreach (var b in blobs)
                {
                    b.gameObject.SetActive(true);
                }

                plate.gameObject.SetActive(true);
                cues.SetActive(true);
                overlayRoot.SetActive(true);

                // scene totals at the D2 world frame
                var active = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(r => r.enabled).ToArray();
                var meshTris = active.OfType<MeshRenderer>().Sum(r => Triangles(r.gameObject, false));
                var mats = active.Select(r => r.sharedMaterial).Where(m => m != null).Distinct().ToArray();
                json.Append("  \"scene\": {\"renderers\": ").Append(active.Length).Append(", \"meshRenderers\": ").Append(active.OfType<MeshRenderer>().Count())
                    .Append(", \"spriteRenderers\": ").Append(active.OfType<SpriteRenderer>().Count()).Append(", \"meshTriangles\": ").Append(meshTris)
                    .Append(", \"distinctMaterials\": ").Append(mats.Length).Append(", \"materials\": \"").Append(string.Join(", ", mats.Select(m => m.name))).Append("\"},\n");

                // overdraw proxy: the T632 method (additive count shader, ZTest Always, every rasterised fragment counts), portrait at the D2 frame, with and without machines
                json.Append("  \"overdraw\": [").Append(Overdraw(cam, 1080, 2400, 10f, "overdraw-portrait")).Append(", ");
                foreach (var r in roots)
                {
                    r.SetActive(false);
                }

                foreach (var b in blobs)
                {
                    b.gameObject.SetActive(false);
                }

                cues.SetActive(false);
                overlayRoot.SetActive(false);
                json.Append(Overdraw(cam, 1080, 2400, 10f, "overdraw-portrait-plate-only")).Append("],\n");
                overlayRoot.SetActive(true);
                foreach (var r in roots)
                {
                    r.SetActive(true);
                }

                foreach (var b in blobs)
                {
                    b.gameObject.SetActive(true);
                }

                cues.SetActive(true);

                // SetActive switch in the editor (upper bound: editor callbacks run too), allocation and keyword check
                var keywordsBefore = string.Join("|", mats.Select(m => m.name + ":" + string.Join(",", m.shaderKeywords.OrderBy(k => k))));
                var globalBefore = Shader.enabledGlobalKeywords.Length;
                var sw = new System.Diagnostics.Stopwatch();
                var times = new List<double>();
                long bytes = 0;
                for (var i = 0; i < 2000; i++)
                {
                    var bay = bays[i % bays.Length];
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    sw.Restart();
                    D2SpikeDriver.Show(bay, (bay.active + 1) % bay.variants.Length);
                    sw.Stop();
                    bytes += GC.GetAllocatedBytesForCurrentThread() - before;
                    times.Add(sw.Elapsed.TotalMilliseconds * 1000.0);
                }

                times.Sort();
                var keywordsAfter = string.Join("|", mats.Select(m => m.name + ":" + string.Join(",", m.shaderKeywords.OrderBy(k => k))));
                json.Append("  \"editorSwitch\": {\"switches\": 2000, \"meanUs\": ").Append(times.Average().ToString("F2", CultureInfo.InvariantCulture))
                    .Append(", \"p99Us\": ").Append(times[(int)(times.Count * 0.99)].ToString("F2", CultureInfo.InvariantCulture)).Append(", \"maxUs\": ").Append(times.Last().ToString("F2", CultureInfo.InvariantCulture))
                    .Append(", \"allocatedBytes\": ").Append(bytes).Append(", \"materialKeywordsUnchanged\": ").Append(keywordsBefore == keywordsAfter ? "true" : "false")
                    .Append(", \"globalKeywordsBefore\": ").Append(globalBefore).Append(", \"globalKeywordsAfter\": ").Append(Shader.enabledGlobalKeywords.Length)
                    .Append(", \"keywords\": \"").Append(keywordsAfter).Append("\"},\n");
                json.Append("  \"shaderCost\": ").Append(ShaderCost()).Append("\n}\n");
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);   // drop the measurement toggles, keep the saved scene
            }
            finally
            {
                QualitySettings.renderPipeline = previous;
                File.WriteAllText(Path.Combine(OutDir, "measurements-editor.json"), json.ToString());
                Debug.Log("[D2Spike] " + json);
            }
        }

        private static int Triangles(GameObject go, bool children = true)
        {
            var filters = children ? go.GetComponentsInChildren<MeshFilter>(false) : go.GetComponents<MeshFilter>();
            var n = 0;
            foreach (var f in filters)
            {
                if (f.sharedMesh == null)
                {
                    continue;
                }

                for (var s = 0; s < f.sharedMesh.subMeshCount; s++)
                {
                    n += (int)f.sharedMesh.GetIndexCount(s) / 3;
                }
            }

            return n;
        }

        private static void Render(Camera cam, int w, int h, float size, Vector2 target, string path, bool transparent)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            rt.Create();
            var prevPos = cam.transform.position;
            var prevSize = cam.orthographicSize;
            var prevBg = cam.backgroundColor;
            try
            {
                cam.transform.position = new Vector3(target.x, target.y, -60f);
                cam.orthographicSize = size;
                if (transparent)
                {
                    cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                }

                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            finally
            {
                cam.targetTexture = null;
                RenderTexture.active = null;
                cam.transform.position = prevPos;
                cam.orthographicSize = prevSize;
                cam.backgroundColor = prevBg;
                rt.Release();
                Object.DestroyImmediate(rt);
            }
        }

        private static string Overdraw(Camera cam, int w, int h, float size, string prefix)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(OverdrawShaderPath);
            var count = new Material(shader);
            var renderers = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(r => r.enabled).ToList();
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear) { antiAliasing = 1 };
            rt.Create();
            var originals = new Dictionary<Renderer, Material[]>();
            var prevBg = cam.backgroundColor;
            var prevSize = cam.orthographicSize;
            var prevPos = cam.transform.position;
            Texture2D tex;
            try
            {
                foreach (var r in renderers)
                {
                    originals[r] = r.sharedMaterials;
                    r.sharedMaterials = Enumerable.Repeat(count, r.sharedMaterials.Length).ToArray();
                }

                cam.transform.position = new Vector3(CameraTarget.x, CameraTarget.y, -60f);
                cam.orthographicSize = size;
                cam.backgroundColor = new Color(0, 0, 0, 0);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex = new Texture2D(w, h, TextureFormat.RFloat, false, true);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                tex.Apply();
            }
            finally
            {
                foreach (var kv in originals)
                {
                    kv.Key.sharedMaterials = kv.Value;
                }

                cam.targetTexture = null;
                RenderTexture.active = null;
                cam.backgroundColor = prevBg;
                cam.orthographicSize = prevSize;
                cam.transform.position = prevPos;
                rt.Release();
            }

            var px = tex.GetPixelData<float>(0);
            double total = 0;
            long covered = 0;
            var max = 0;
            var hist = new long[64];
            var cols = new Color32[px.Length];
            var pal = new[] { new Color32(0, 0, 0, 255), new Color32(40, 90, 255, 255), new Color32(0, 200, 90, 255), new Color32(255, 230, 0, 255), new Color32(255, 130, 0, 255), new Color32(255, 0, 0, 255), new Color32(255, 0, 200, 255), new Color32(255, 255, 255, 255) };
            for (var i = 0; i < px.Length; i++)
            {
                var c = Mathf.Max(0, Mathf.RoundToInt(px[i]));
                total += c;
                if (c > 0)
                {
                    covered++;
                }

                max = Math.Max(max, c);
                hist[Math.Min(c, 63)]++;
                cols[i] = pal[Math.Min(c, pal.Length - 1)];
            }

            var fc = new Texture2D(w, h, TextureFormat.RGB24, false);
            fc.SetPixels32(cols);
            fc.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, prefix + "-falsecolour.png"), fc.EncodeToPNG());
            Object.DestroyImmediate(fc);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(count);
            double Pct(double p)
            {
                var need = (long)Math.Ceiling(covered * p);
                long acc = 0;
                for (var c = 1; c < hist.Length; c++)
                {
                    acc += hist[c];
                    if (acc >= need)
                    {
                        return c;
                    }
                }

                return hist.Length - 1;
            }

            var ci = CultureInfo.InvariantCulture;
            return "{\"name\": \"" + prefix + "\", \"resolution\": \"" + w + "x" + h + "\", \"renderers\": " + renderers.Count + ", \"meanOverdrawScreen\": " + (total / px.Length).ToString("F3", ci)
                + ", \"meanOverdrawCovered\": " + (covered > 0 ? total / covered : 0).ToString("F3", ci) + ", \"p95Covered\": " + Pct(0.95) + ", \"p99Covered\": " + Pct(0.99) + ", \"max\": " + max
                + ", \"fragmentsMillions\": " + (total / 1e6).ToString("F2", ci) + "}";
        }
    }
}
