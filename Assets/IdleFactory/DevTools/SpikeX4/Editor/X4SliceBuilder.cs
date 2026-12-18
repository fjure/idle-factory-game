using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using IdleFactory.DevTools.SpikeX4;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace IdleFactory.DevTools.SpikeD2.Editor
{
    /// <summary>
    /// F007-X4 art slice (SPIKE ONLY). Compiled into <c>IdleFactory.SpikeD2.Editor</c> through <c>SpikeX4/Editor/X4SliceEditor.asmref</c> so the X3 machines come
    /// from the same D2 placement helper as in the X3 slice. Batch entry points:
    /// <list type="bullet">
    /// <item><c>D2SpikeBuilder.BuildX4Slice</c>: imports the baked X4 assets under <c>SpikeX4/Art/</c> (FBX + albedo/normal/ORM/emission from
    /// <c>mockups/x4/tools/x4_blender.py</c>, mode export), writes one material per asset and style and a dev copy of the dev URP asset with main-light shadows
    /// under <c>SpikeX4/Generated/</c>, and saves the DevTools scene <c>SpikeX4/F007X4Slice.unity</c>: the X4 hall section (floor, foundation, brick bay with
    /// return wall, pipes, pendants), X4 Miner and Smelter with LOD1 and animated parts, X3 Miner and Smelter for the comparison, phone and close-up cameras.</item>
    /// <item><c>D2SpikeBuilder.BuildX4SliceAndroid</c>: a GLES3 ARM64 IL2CPP development APK of only that scene.</item>
    /// </list>
    /// The layout is the Blender slice's (x4_blender.py slice_x4, Blender x right, y away, z up), mapped to Unity with the axis signs read from the imported FBX.
    /// Writes no game scene, project pipeline asset or ProjectSettings file.
    /// </summary>
    public static partial class D2SpikeBuilder
    {
        public const string X4Root = "Assets/IdleFactory/DevTools/SpikeX4";
        public const string X4ScenePath = X4Root + "/F007X4Slice.unity";
        private const string X4Art = X4Root + "/Art";
        private const string X4Generated = X4Root + "/Generated";
        private const string X4PipelinePath = X4Generated + "/F007X4_UniversalURP.asset";
        private static readonly string[] X4Shaders = { "IdleFactory/Spike/X4/Toon", "IdleFactory/Spike/X4/Soft", "IdleFactory/Spike/X4/Pbr", "IdleFactory/Spike/X4/Simple", "IdleFactory/Spike/X4/Unlit" };
        private static readonly string[] X4Assets = { "miner", "smelter", "plinth", "building", "wallreturn", "floortile", "foundation", "pipes", "lamp" };

        // slice layout (Blender metres), the same numbers as x4_blender.py
        private static readonly Vector2 MinerXY = new Vector2(-2.3f, 1.2f), SmelterXY = new Vector2(2.3f, 0.2f);
        private const float WallY = 6.2f, WallX0 = -6.4f;
        private static readonly Vector2[] FreeBays = { new Vector2(-2.3f, -3.2f), new Vector2(2.3f, -4.2f) };
        private const float MachineYaw = 45f, BodyScale = 1.08f, BodyLift = 0.14f;

        // light rig ("new" lighting of the Blender slice, re-tuned for URP in gamma space)
        private static readonly Color SunColor = new Color(1.00f, 0.81f, 0.60f);
        private static readonly Color AmbSky = new Color(0.52f, 0.56f, 0.66f), AmbEquator = new Color(0.66f, 0.57f, 0.49f), AmbGround = new Color(0.33f, 0.27f, 0.23f);
        private static readonly Color LampColor = new Color(1.00f, 0.74f, 0.48f);
        private static readonly Color Backdrop = new Color(0.86f, 0.68f, 0.56f);

        private static float sx = 1f, sz = 1f;   // Blender x -> Unity sx * x, Blender y -> Unity sz * z (read from the miner FBX)

        public static void BuildX4Slice()
        {
            var code = 0;
            try
            {
                X4Import();
                BuildX4Scene();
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

        public static void BuildX4SliceAndroid() => BuildAndroidCore(X4ScenePath, "F007-x4slice-dev-gles3.apk");

        // ------------------------------------------------------------------ import

        private static void X4Import()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var a in X4Assets)
            {
                var dir = X4Art + "/" + a;
                var mi = (ModelImporter)AssetImporter.GetAtPath(dir + "/x4_" + a + ".fbx") ?? throw new InvalidOperationException("missing " + dir + "/x4_" + a + ".fbx");
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.importAnimation = false;
                mi.animationType = ModelImporterAnimationType.None;
                mi.importCameras = false;
                mi.importLights = false;
                mi.importBlendShapes = false;
                mi.meshCompression = ModelImporterMeshCompression.Off;
                mi.isReadable = false;
                mi.importNormals = ModelImporterNormals.Import;
                mi.importTangents = ModelImporterTangents.Import;
                mi.bakeAxisConversion = true;
                mi.globalScale = 1f;
                mi.useFileScale = true;
                mi.SaveAndReimport();
                foreach (var map in new[] { "albedo", "normal", "orm", "emission", "baked", "mask" })
                {
                    var path = dir + "/x4_" + a + "_" + map + ".png";
                    if (!(AssetImporter.GetAtPath(path) is TextureImporter ti))
                    {
                        continue;
                    }

                    ti.textureType = map == "normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
                    ti.sRGBTexture = map == "albedo" || map == "emission" || map == "baked";
                    ti.mipmapEnabled = true;
                    ti.wrapMode = TextureWrapMode.Clamp;
                    ti.anisoLevel = 2;
                    ti.alphaSource = map == "mask" ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
                    ti.textureCompression = TextureImporterCompression.Compressed;
                    ti.SaveAndReimport();
                }
            }
        }

        // 16 material variants per asset (X4SliceDriver.VariantsPerRenderer): toon, soft and pbr each as full / no normal map / no ORM map / neither (shader_feature
        // keywords _X4_NO_NORMAL and _X4_NO_ORM), then the cheap lit Simple shader and the Unlit shader (F007-X5 cost isolation). Variant 0..3 of each style keep the X4 names.
        private static readonly string[] X4FlagSuffix = { "", "_noN", "_noO", "_noNO" };

        private static Material[] X4Materials(string asset, BakeEntry bake)
        {
            EnsureFolder(X4Generated + "/Materials");
            var dir = X4Art + "/" + asset + "/x4_" + asset + "_";
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "albedo.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "normal.png");
            var orm = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "orm.png");
            var emission = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "emission.png");
            var mats = new Material[X4SliceDriver.VariantsPerRenderer];
            for (var v = 0; v < mats.Length; v++)
            {
                if (v >= 14)
                {
                    var baked = VariantMaterial(asset + (v == 15 ? "_bakedtoon" : "_baked"), "Baked", dir + "baked.png");
                    baked.SetTexture("_MaskMap", RequiredMap(dir + "mask.png"));
                    baked.SetColor("_SkyColor", Color.Lerp(AmbSky, AmbEquator, 0.35f));
                    baked.SetColor("_GroundColor", AmbGround);
                    baked.SetColor("_TopLight", Color.black);
                    var tint = bake.emissionTint;
                    baked.SetColor("_EmissionColor", new Color(tint[0], tint[1], tint[2]));
                    baked.SetFloat("_EmissionStrength", bake.hasEmission ? 1.6f : 0f);
                    SetKeyword(baked, "_X4_TOON", v == 15);
                    mats[v] = baked;
                    continue;
                }
                var shaderIndex = v < 12 ? v / 4 : v == 12 ? 3 : 4;
                var flags = v < 12 ? v % 4 : 0;
                var suffix = v < 12 ? X4SliceDriver.StyleNames[shaderIndex] + X4FlagSuffix[flags] : v == 12 ? "simple" : "unlit";
                var path = X4Generated + "/Materials/X4_" + asset + "_" + suffix + ".mat";
                var shader = Shader.Find(X4Shaders[shaderIndex]) ?? throw new InvalidOperationException("missing shader " + X4Shaders[shaderIndex]);
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(shader);
                    AssetDatabase.CreateAsset(m, path);
                }

                m.shader = shader;
                m.SetTexture("_BaseMap", albedo);
                m.SetTexture("_NormalMap", normal);
                m.SetTexture("_OrmMap", orm);
                if (emission != null)
                {
                    m.SetTexture("_EmissionMap", emission);
                }

                m.SetColor("_SkyColor", Color.Lerp(AmbSky, AmbEquator, 0.35f));
                m.SetColor("_GroundColor", AmbGround);
                m.SetFloat("_EmissionStrength", emission != null ? 1.6f : 0f);
                m.SetFloat("_AOStrength", 0.85f);
                SetKeyword(m, "_X4_NO_NORMAL", (flags & 1) != 0);
                SetKeyword(m, "_X4_NO_ORM", (flags & 2) != 0);
                m.enableInstancing = false;   // SRP Batcher
                EditorUtility.SetDirty(m);
                mats[v] = m;
            }

            return mats;
        }

        private static void SetKeyword(Material m, string keyword, bool on)
        {
            if (on)
            {
                m.EnableKeyword(keyword);
            }
            else
            {
                m.DisableKeyword(keyword);
            }
        }

        private static UniversalRenderPipelineAsset X4Pipeline()
        {
            EnsureFolder(X4Generated);
            if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(X4PipelinePath) == null && !AssetDatabase.CopyAsset(PipelinePath, X4PipelinePath))
            {
                throw new InvalidOperationException("could not copy " + PipelinePath);
            }

            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(X4PipelinePath);
            var so = new SerializedObject(asset);
            void Set(string prop, Action<SerializedProperty> set)
            {
                var p = so.FindProperty(prop) ?? throw new InvalidOperationException("URP asset has no " + prop);
                set(p);
            }

            Set("m_MainLightShadowsSupported", p => p.boolValue = true);
            Set("m_MainLightShadowmapResolution", p => p.intValue = 2048);
            Set("m_SoftShadowsSupported", p => p.boolValue = true);
            Set("m_ShadowDistance", p => p.floatValue = 56f);
            Set("m_ShadowCascadeCount", p => p.intValue = 1);
            Set("m_AdditionalLightShadowsSupported", p => p.boolValue = false);
            Set("m_AdditionalLightsRenderingMode", p => p.intValue = 1);
            Set("m_AdditionalLightsPerObjectLimit", p => p.intValue = 4);
            Set("m_ShadowDepthBias", p => p.floatValue = 1.0f);
            Set("m_ShadowNormalBias", p => p.floatValue = 0.6f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        // ------------------------------------------------------------------ layout helpers

        private static Vector3 B2U(float x, float y, float z) => new Vector3(sx * x, z, sz * y);

        private static Quaternion Yaw(float blenderDegrees) => Quaternion.Euler(0f, -blenderDegrees * sx * sz, 0f);

        private static int x4Group;                              // 0 architecture, 1 machine: set by the scene builder around the instances it creates
        private static readonly List<int> x4Groups = new List<int>();   // parallel to the styled renderer list
        private static readonly List<int> x4Tris = new List<int>();

        private static GameObject X4Instance(string asset, Transform parent, Vector3 position, Quaternion rotation, float scale, Material[] mats,
            List<Renderer> styled, List<Material> styleMats)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(X4Art + "/" + asset + "/x4_" + asset + ".fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            go.name = "X4_" + asset;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = Vector3.one * scale;

            // LOD1 copies ride on their LOD0 part (same pivot), so the animated parts keep both levels together
            var all = go.GetComponentsInChildren<MeshRenderer>(true);
            var lod0 = new List<Renderer>();
            var lod1 = new List<Renderer>();
            foreach (var r in all)
            {
                if (r.name.EndsWith("_LOD1", StringComparison.Ordinal))
                {
                    var main = all.FirstOrDefault(o => o.name == r.name.Substring(0, r.name.Length - 5));
                    if (main != null)
                    {
                        r.transform.SetParent(main.transform, true);
                    }

                    lod1.Add(r);
                }
                else
                {
                    lod0.Add(r);
                }
            }

            foreach (var r in all)
            {
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                styled.Add(r);
                styleMats.AddRange(mats);
                x4Groups.Add(x4Group);
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                var triangles = 0;
                for (var sm = 0; sm < mesh.subMeshCount; sm++)
                {
                    triangles += (int)(mesh.GetIndexCount(sm) / 3);
                }

                x4Tris.Add(triangles);
            }

            if (lod1.Count > 0)
            {
                var group = go.AddComponent<LODGroup>();
                group.SetLODs(new[] { new LOD(0.10f, lod0.ToArray()), new LOD(0.005f, lod1.ToArray()) });
                group.RecalculateBounds();
            }

            return go;
        }

        private static Light PendantLight(Transform parent, string name, float x, float y, float z, float power)
        {
            var lg = new GameObject(name);
            lg.transform.SetParent(parent, false);
            lg.transform.position = B2U(x, y, z - 0.08f);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = LampColor;
            l.intensity = power;
            l.range = 6f;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.ForcePixel;
            return l;
        }

        private static Transform Child(GameObject root, string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name) ?? throw new InvalidOperationException(root.name + " has no " + name);

        private static X4SliceDriver.Mover Mover(Transform part, X4SliceDriver.MoverKind kind, Vector3 axis, float speed, float amount, float phase, int machine = 0,
            bool primary = false) => new X4SliceDriver.Mover
        {
            machine = machine,
            primary = primary,
            part = part,
            kind = kind,
            localAxis = axis,
            speed = speed,
            amount = amount,
            phase = phase,
            restRotation = part.localRotation,
            restScale = part.localScale,
        };

        private static Camera X4Camera(string name, Vector3 target, float width, float aspectHW)
        {
            // cam_x31: perspective telephoto, 46 deg elevation (Euler X 44), 11 deg yaw, 40 m away, horizontal 36 mm sensor fit
            const float dist = 40f;
            var rot = Quaternion.AngleAxis(11f, Vector3.forward) * Quaternion.AngleAxis(44f, Vector3.right);   // Blender XYZ Euler = Rz * Rx
            var fwdB = rot * new Vector3(0f, 0f, -1f);
            var upB = rot * new Vector3(0f, 1f, 0f);
            var fwd = B2U(fwdB.x, fwdB.y, fwdB.z);
            var up = B2U(upB.x, upB.y, upB.z);
            var go = new GameObject(name);
            var cam = go.AddComponent<Camera>();
            cam.usePhysicalProperties = true;
            cam.sensorSize = new Vector2(36f, 36f * aspectHW);
            cam.gateFit = Camera.GateFitMode.Horizontal;
            cam.focalLength = 36f * dist / width;
            cam.nearClipPlane = 20f;
            cam.farClipPlane = 90f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Backdrop;
            cam.allowMSAA = true;
            cam.allowHDR = false;
            go.transform.SetPositionAndRotation(target - fwd * dist, Quaternion.LookRotation(fwd, up));
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderShadows = true;
            data.antialiasing = AntialiasingMode.None;
            return cam;
        }

        // ------------------------------------------------------------------ scene

        private static void BuildX4Scene()
        {
            var pipeline = X4Pipeline();
            var data = JsonUtility.FromJson<BakeEntries>("{\"items\":" + File.ReadAllText(X4Art + "/r1_bake.json") + "}");
            var mats = X4Assets.ToDictionary(a => a, a => X4Materials(a, data.items.Single(e => e.name == a)));
            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var styled = new List<Renderer>();
            var styleMats = new List<Material>();
            x4Groups.Clear();
            x4Tris.Clear();
            x4Group = 0;

            // axis signs from the miner FBX: the wheel pivot sits at Blender x = -0.56 (mast), the smelter door at Blender y < 0 (front)
            var probeMiner = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(X4Art + "/miner/x4_miner.fbx"));
            var probeSmelter = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(X4Art + "/smelter/x4_smelter.fbx"));
            var wheel = Child(probeMiner, "miner_Wheel").localPosition;
            var door = Child(probeSmelter, "smelter_Door").localPosition;
            sx = wheel.x < 0f ? 1f : -1f;
            sz = door.z < 0f ? 1f : -1f;
            Debug.Log("[X4Slice] axis map: wheel " + wheel + " door " + door + " -> sx " + sx + " sz " + sz);
            Object.DestroyImmediate(probeMiner);
            Object.DestroyImmediate(probeSmelter);

            var env = new GameObject("X4 Environment").transform;
            // floor: 7 x 7 tiles of 2 m on FLOOR (-8..6, -6..8), quarter-turned for variation; foundation, building, return wall, pipes
            for (var i = 0; i < 7; i++)
            {
                for (var j = 0; j < 7; j++)
                {
                    var t = X4Instance("floortile", env, B2U(-8f + (i + 0.5f) * 2f, -6f + (j + 0.5f) * 2f, ((i * 7 + j * 13) % 5 - 2) * 0.002f), Yaw(90f * ((i * 3 + j * 5) % 4)), 1f,
                        mats["floortile"], styled, styleMats);
                    t.name = "Tile" + i + "_" + j;
                }
            }

            X4Instance("foundation", env, Vector3.zero, Quaternion.identity, 1f, mats["foundation"], styled, styleMats);
            X4Instance("building", env, B2U(WallX0, WallY, 0f), Quaternion.identity, 1f, mats["building"], styled, styleMats);
            X4Instance("wallreturn", env, B2U(WallX0 - 0.18f, WallY - 4.38f, 0f), Yaw(90f), 1f, mats["wallreturn"], styled, styleMats);
            X4Instance("pipes", env, Vector3.zero, Quaternion.identity, 1f, mats["pipes"], styled, styleMats);
            var freeBays = new List<GameObject>();
            foreach (var b in FreeBays)
            {
                freeBays.Add(X4Instance("plinth", env, B2U(b.x, b.y, 0f), Quaternion.identity, 1f, mats["plinth"], styled, styleMats));
            }

            // F007-X5 extra floor for the 6 and 12 machine layouts: 2 m tiles on x -10..8, y -16..8 outside the original hall floor (x -8..6, y -6..8); inactive until machines > 2
            var extraFloor = new GameObject("X4 Extra Floor");
            extraFloor.transform.SetParent(env, false);
            for (var i = 0; i < 9; i++)
            {
                for (var j = 0; j < 12; j++)
                {
                    var cx = -10f + (i + 0.5f) * 2f;
                    var cy = -16f + (j + 0.5f) * 2f;
                    if (cx > -8f && cx < 6f && cy > -6f && cy < 8f)
                    {
                        continue;
                    }

                    var t = X4Instance("floortile", extraFloor.transform, B2U(cx, cy, ((i * 7 + j * 13) % 5 - 2) * 0.002f), Yaw(90f * ((i * 3 + j * 5) % 4)), 1f,
                        mats["floortile"], styled, styleMats);
                    t.name = "ExtraTile" + i + "_" + j;
                }
            }

            extraFloor.SetActive(false);

            // lamps: the pendant meshes plus real point lights (no shadows); the first three are the X4 pendants, five more extend the additional-light pool (disabled until
            // the driver's addlights count enables them)
            var lamps = new[] { (MinerXY.x + 0.3f, MinerXY.y + 0.9f, 3.75f, 1.7f), (SmelterXY.x - 0.4f, SmelterXY.y + 1.0f, 3.75f, 1.7f), (0f, 4.4f, 3.85f, 0.7f) };
            var lightPool = new List<Light>();
            foreach (var (x, y, z, power) in lamps)
            {
                X4Instance("lamp", env, B2U(x, y, z), Quaternion.identity, 1f, mats["lamp"], styled, styleMats);
                lightPool.Add(PendantLight(env, "Pendant light", x, y, z, power));
            }

            var extraLights = new[] { (-2.0f, -2.3f, 3.75f, 1.7f), (1.9f, -3.2f, 3.75f, 1.7f), (-2.0f, -6.7f, 3.75f, 1.7f), (1.9f, -7.6f, 3.75f, 1.7f), (0f, -12.0f, 3.75f, 1.2f) };
            for (var k = 0; k < extraLights.Length; k++)
            {
                var (x, y, z, power) = extraLights[k];
                var l = PendantLight(env, "Pool light " + (k + 4), x, y, z, power);
                l.enabled = false;
                lightPool.Add(l);
            }

            // X4 machines: plinth at the bay, body scaled 1.08 and lifted onto the plinth, both turned 45 degrees like the Blender slice. Roots 0 and 1 are the original
            // Miner and Smelter, 2..11 the F007-X5 copies (alternating Miner / Smelter, same prefabs, own movers) that the driver moves into the 6 and 12 machine layouts.
            var movers = new List<X4SliceDriver.Mover>();
            var x4Machines = new List<GameObject>();
            var layouts = new Vector3[3 * X4SliceDriver.MaxMachines];
            for (var idx = 0; idx < X4SliceDriver.MaxMachines; idx++)
            {
                var kind = idx % 2 == 0 ? "miner" : "smelter";
                var xy12 = new Vector2(-4.6f + 4.6f * (idx % 3), 0.7f - 4.4f * (idx / 3) + (kind == "miner" ? 0.5f : -0.5f));
                var xy6 = new Vector2(kind == "miner" ? MinerXY.x : SmelterXY.x, (kind == "miner" ? MinerXY.y : SmelterXY.y) - 4.4f * (idx / 2));
                var xy2 = idx == 0 ? MinerXY : idx == 1 ? SmelterXY : xy12;
                layouts[idx] = B2U(xy2.x, xy2.y, 0f);
                layouts[X4SliceDriver.MaxMachines + idx] = idx < 6 ? B2U(xy6.x, xy6.y, 0f) : B2U(xy12.x, xy12.y, 0f);
                layouts[2 * X4SliceDriver.MaxMachines + idx] = B2U(xy12.x, xy12.y, 0f);

                x4Group = 1;
                var root = new GameObject(idx < 2 ? "X4 " + kind : "X4 " + kind + " " + idx.ToString("D2")).transform;
                root.SetPositionAndRotation(layouts[idx], Yaw(MachineYaw));
                X4Instance("plinth", root, root.position, root.rotation, 1f, mats["plinth"], styled, styleMats);
                var body = X4Instance(kind, root, root.TransformPoint(new Vector3(0f, BodyLift, 0f)), root.rotation, BodyScale, mats[kind], styled, styleMats);
                x4Group = 0;
                var degrees = idx * 47f;   // phase offsets so the copies do not move in lockstep
                var cycles = idx * 0.211f;
                if (kind == "miner")
                {
                    movers.Add(Mover(Child(body, "miner_Wheel"), X4SliceDriver.MoverKind.Spin, Vector3.right, 120f, 0f, degrees, idx, true));
                    movers.Add(Mover(Child(body, "miner_DrillHead"), X4SliceDriver.MoverKind.Spin, Vector3.up, 200f, 0f, degrees, idx, false));
                }
                else
                {
                    movers.Add(Mover(Child(body, "smelter_Door"), X4SliceDriver.MoverKind.Swing, Vector3.up, 0.2f, 22f * sx * sz, cycles, idx, true));
                    movers.Add(Mover(Child(body, "smelter_Crucible"), X4SliceDriver.MoverKind.Swing, Vector3.right, 0.16f, 9f, 0.3f + cycles, idx, false));
                    movers.Add(Mover(Child(body, "smelter_Bellows"), X4SliceDriver.MoverKind.Pump, Vector3.up, 0.7f, 0.28f, cycles, idx, false));
                }

                root.gameObject.SetActive(idx < 2);
                x4Machines.Add(root.gameObject);
            }

            // X3 machines (stage 2, tier 1, X3 machine scale, X3 shader and no shadows as shipped): in place of the X4 ones and on the free bays
            var x3Place = new List<GameObject>();
            var x3Side = new List<GameObject>();
            var x3Root = new GameObject("X3 machines").transform;
            foreach (var (kind, xy, list, tag) in new[] { ("miner", MinerXY, x3Place, "place"), ("smelter", SmelterXY, x3Place, "place"),
                ("miner", FreeBays[0], x3Side, "side"), ("smelter", FreeBays[1], x3Side, "side") })
            {
                var bay = Place(kind, "X3 " + kind + " " + tag, B2U(xy.x, xy.y, 0f), Yaw(MachineYaw), x3Root, new List<D2SpikeDriver.Mover>());
                bay.root.localScale = Vector3.one * 1.55f;
                foreach (var v in MachineVariants)
                {
                    Find(bay.root, v).gameObject.SetActive(v == "S2_T1");
                }

                foreach (var p in Plinths)
                {
                    Find(bay.root, p).gameObject.SetActive(p == "Plinth_T1");
                }

                list.Add(bay.root.gameObject);
            }

            // light rig: warm low sun with soft shadows, trilight ambient (the Blender gradient world), pendants above
            var sunGo = new GameObject("Sun (key, soft shadows)");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = SunColor;
            sun.intensity = 1.0f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.82f;
            var sunRot = Quaternion.AngleAxis(-62f, Vector3.forward) * Quaternion.AngleAxis(52f, Vector3.right);
            var d = sunRot * new Vector3(0f, 0f, -1f);
            sunGo.transform.rotation = Quaternion.LookRotation(B2U(d.x, d.y, d.z), Vector3.up);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = AmbSky;
            RenderSettings.ambientEquatorColor = AmbEquator;
            RenderSettings.ambientGroundColor = AmbGround;
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;

            var phone = X4Camera("X4 Camera (phone, X3.1 default zoom)", B2U(0f, 0.9f, 0.9f), 9.4f, 2400f / 1080f);
            var close = X4Camera("X4 Camera (close-up)", B2U(0f, 0.7f, 1.0f), 7.6f, 1350f / 1080f);
            close.enabled = false;

            var driverGo = new GameObject("X4 Slice Driver");
            var decals = BuildDecals(env, lightPool, x4Machines);
            var tops = new[] { "miner", "smelter", "plinth" }.SelectMany(key => mats[key].Skip(14)).ToArray();
            var driver = driverGo.AddComponent<X4SliceDriver>();
            driver.Configure(pipeline, phone, close, styled.ToArray(), styleMats.ToArray(), x4Machines.ToArray(), x3Place.ToArray(), x3Side.ToArray(),
                movers.ToArray(), freeBays.ToArray());
            driver.ConfigureIso(sun, lightPool.ToArray(), x4Groups.ToArray(), x4Tris.ToArray(), extraFloor, layouts,
                new[] { B2U(0f, 0.9f, 0.9f), B2U(0f, -3.7f, 0.9f), B2U(0f, -5.9f, 0.9f) }, new[] { 9.4f, 10.4f, 14.0f }, 40f,
                decals.pools.ToArray(), decals.lightIndices.ToArray(), decals.materials.ToArray(), decals.blobs.ToArray(), tops);
            EditorUtility.SetDirty(driver);

            if (!EditorSceneManager.SaveScene(scene, X4ScenePath))
            {
                throw new InvalidOperationException("could not save " + X4ScenePath);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[X4Slice] built " + X4ScenePath + ": " + styled.Count + " styled renderers, " + movers.Count + " movers, tris "
                + styled.Where(r => !r.name.EndsWith("_LOD1", StringComparison.Ordinal))
                    .Sum(r => (long)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) / 3) + " (LOD0, all instances)");
        }
    }
}
