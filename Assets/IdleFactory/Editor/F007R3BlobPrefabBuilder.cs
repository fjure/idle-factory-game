using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using IdleFactory.Unity.Presentation;
using UnityEditor;
using UnityEngine;

namespace IdleFactory.Editor
{
    /// <summary>
    /// Reproducible production builder for the five F007 R3-blob 3D machine prefabs
    /// (miner, smelter, press, assembler, depot) using only production shaders and DynamicVisualPool compatibility.
    /// Run in batch mode with: -executeMethod IdleFactory.Editor.F007R3BlobPrefabBuilder.BuildAll
    /// </summary>
    public static class F007R3BlobPrefabBuilder
    {
        public const string ArtRoot = "Assets/IdleFactory/Art/F007";
        public const string MaterialsDir = ArtRoot + "/Materials";
        public const string PrefabsDir = ArtRoot + "/Prefabs";

        private static readonly string[] Families = { "miner", "smelter", "press", "assembler", "depot" };

        /// <summary>The asset name of a family at a build-out stage (1 to 3); also its folder and the suffix of its prefab.</summary>
        public static string StageName(string family, int stage) => family + "_s" + stage;

        public static bool HasStage(string family, int stage) => File.Exists($"{ArtRoot}/{StageName(family, stage)}/x4_{StageName(family, stage)}.fbx");

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int MaskMapId = Shader.PropertyToID("_MaskMap");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int EmissionStrengthId = Shader.PropertyToID("_EmissionStrength");
        private static readonly int TopLightId = Shader.PropertyToID("_TopLight");
        private static readonly int StrengthId = Shader.PropertyToID("_Strength");

        public static void BuildAll()
        {
            Directory.CreateDirectory(MaterialsDir);
            Directory.CreateDirectory(PrefabsDir);

            var bakedShader = Shader.Find("IdleFactory/F007/Baked");
            var blobShader = Shader.Find("IdleFactory/F007/Blob");
            if (bakedShader == null || blobShader == null)
            {
                throw new InvalidOperationException("Missing production shaders IdleFactory/F007/Baked or IdleFactory/F007/Blob.");
            }

            var blobTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtRoot}/pools/x4_blob.png");
            var blobMat = CreateOrUpdateBlobMaterial(blobShader, blobTex);
            var plinthMat = CreateOrUpdateBakedMaterial("plinth", bakedShader, warmTop: true, emissive: false);
            var plinthFbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{ArtRoot}/plinth/x4_plinth.fbx");

            BuildPadPrefab(plinthFbx, plinthMat);
            CreateOrUpdatePipeMaterial(bakedShader);
            CreateVapourMaterial();

            foreach (var family in Families)
            {
                var mat = CreateOrUpdateBakedMaterial(family, bakedShader, warmTop: family == "miner" || family == "smelter", emissive: true);
                BuildMachinePrefab(family, family, mat, plinthFbx, plinthMat, blobMat);
                for (var stage = 1; stage < MachineBuildOutStages.StageCount; stage++)
                {
                    if (!HasStage(family, stage))
                    {
                        continue;
                    }

                    var name = StageName(family, stage);
                    ApplyStageImport(family, name);
                    BuildMachinePrefab(family, name, CreateOrUpdateBakedMaterial(name, bakedShader, warmTop: family == "miner" || family == "smelter", emissive: true), plinthFbx, plinthMat, blobMat);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[F007R3BlobPrefabBuilder] Built the materials and prefabs of the 5 machines and their build-out stages.");
        }

        public const string PipeMaterialPath = MaterialsDir + "/F007_pipes.mat";
        public const string VapourMaterialPath = MaterialsDir + "/F007_vapour.mat";
        public const string PadPrefabPath = PrefabsDir + "/F007_pad.prefab";

        /// <summary>The four colours of the production lines: muted copper, darker bronze, steel clamps and the shallow channel in the deck. Texel 0 to 3; the second row is the worn floor paint of the yard, then light wood, dark wood and brass of the goods. Read by <see cref="SitePipeView"/>.</summary>
        public static readonly Color32[] PipePalette =
        {
            new Color32(142, 85, 55, 255), new Color32(105, 71, 54, 255), new Color32(70, 69, 74, 255), new Color32(88, 81, 74, 255),
            new Color32(172, 158, 130, 255), new Color32(152, 120, 86, 255), new Color32(104, 80, 60, 255), new Color32(172, 134, 68, 255),
        };

        // Specular, gloss, emission, ambient occlusion per texel: a dull metal, no glow.
        private static readonly Color32[] PipeMask =
        {
            new Color32(70, 80, 0, 255), new Color32(60, 80, 0, 255), new Color32(70, 80, 0, 255), new Color32(0, 0, 0, 230),
            new Color32(0, 0, 0, 255), new Color32(0, 0, 0, 255), new Color32(0, 0, 0, 255), new Color32(0, 0, 0, 255),
        };

        // Steam and glow need no texture and no setting: the vertices carry both colour and shape.
        private static void CreateVapourMaterial()
        {
            var shader = Shader.Find("IdleFactory/F007/Vapour") ?? throw new InvalidOperationException("Missing production shader IdleFactory/F007/Vapour.");
            if (AssetDatabase.LoadAssetAtPath<Material>(VapourMaterialPath) == null)
            {
                AssetDatabase.CreateAsset(new Material(shader), VapourMaterialPath);
            }
        }

        private static void CreateOrUpdatePipeMaterial(Shader shader)
        {
            Directory.CreateDirectory(ArtRoot + "/pipes");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(PipeMaterialPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, PipeMaterialPath);
            }

            mat.shader = shader;
            mat.SetTexture(BaseMapId, WritePalette("palette", PipePalette));
            mat.SetTexture(MaskMapId, WritePalette("mask", PipeMask));
            ApplyLight(mat, false);
            mat.SetColor(EmissionColorId, Color.black);
            mat.SetFloat(EmissionStrengthId, 0f);
            EditorUtility.SetDirty(mat);
        }

        // 4 x 4 texels, two rows of four colours, each colour one column wide and two texels high; point sampled and uncompressed.
        private static Texture2D WritePalette(string name, Color32[] columns)
        {
            var path = ArtRoot + "/pipes/f007_pipes_" + name + ".png";
            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            for (var i = 0; i < 16; i++)
            {
                texture.SetPixel(i % 4, i / 4, columns[i / 8 * 4 + i % 4]);
            }

            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void BuildPadPrefab(GameObject plinthFbx, Material plinthMat)
        {
            var root = new GameObject("F007_pad");
            try
            {
                var plinth = (GameObject)PrefabUtility.InstantiatePrefab(plinthFbx);
                plinth.name = "Plinth";
                plinth.transform.SetParent(root.transform, false);
                ApplyMaterial(plinth, plinthMat);
                BakeSilhouette(root);
                PrefabUtility.SaveAsPrefabAsset(root, PadPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // The Smelter steams from its chimney, the highest part of its body, and glows at the fire door and in the ladle.
        private static void AddVents(GameObject root)
        {
            MeshFilter Part(string token) => root.transform.Find("Model").GetComponentsInChildren<MeshFilter>(true).Single(f => f.name.EndsWith("_" + token, StringComparison.Ordinal));
            var body = Part("Body");
            var toRoot = root.transform.worldToLocalMatrix * body.transform.localToWorldMatrix;
            Vector3[] points;
            using (var data = MeshUtility.AcquireReadOnlyMeshData(body.sharedMesh))
            {
                var vertices = new global::Unity.Collections.NativeArray<Vector3>(data[0].vertexCount, global::Unity.Collections.Allocator.Temp);
                data[0].GetVertices(vertices);
                points = vertices.ToArray().Select(v => toRoot.MultiplyPoint3x4(v)).ToArray();
                vertices.Dispose();
            }

            var top = points.Max(p => p.y);
            var rim = new Bounds();
            var first = true;
            foreach (var p in points.Where(p => p.y > top - 0.12f))
            {
                if (first) rim = new Bounds(p, Vector3.zero);
                else rim.Encapsulate(p);
                first = false;
            }

            Vector3 Middle(MeshFilter part) => root.transform.InverseTransformPoint(part.transform.TransformPoint(part.sharedMesh.bounds.center));
            root.AddComponent<F007MachineVents>().Set(new Vector3(rim.center.x, top, rim.center.z), new[] { Middle(Part("Door")), Middle(Part("Crucible")) });
        }

        // The goods of the depot: crates on the free front corner of its pad and on the painted loading bay before it, more with every fill step. Two pallets lie on the bay for good. One small mesh per step.
        private static void AddDepotStock(GameObject root, Material mat)
        {
            const float OnPad = 0.22f, Small = 0.38f, Large = 0.62f, PalletHeight = 0.12f;
            var bay = BayInModelSpace();
            Vector3 Bay(float x, float y, float z) => bay + new Vector3(x, y, z);
            var shade = new CombineInstance { mesh = Boxes((new Vector3(0f, 0.005f, 0f), new Vector3(1.80f, 0.01f, 1.66f), Shade, Shade)), transform = Matrix4x4.Translate(bay) };
            var pallets = new[] { shade, PalletAt(Bay(-0.42f, 0f, 0f)), PalletAt(Bay(0.42f, 0f, 0f)) };
            var steps = new[]
            {
                new[] { CrateAt(new Vector3(-0.98f, OnPad, 1.00f), Small, 3f), CrateAt(Bay(-0.42f, PalletHeight, 0.36f), Large, 4f), CrateAt(Bay(-0.44f, PalletHeight, -0.34f), Large, -3f) },
                new[] { CrateAt(new Vector3(-0.56f, OnPad, 1.04f), Small, -6f), CrateAt(Bay(0.42f, PalletHeight, 0.35f), Large, -5f), CrateAt(Bay(0.40f, PalletHeight, -0.35f), Large, 2f) },
                new[] { CrateAt(new Vector3(-0.80f, OnPad + Small, 1.01f), Small, 9f), CrateAt(Bay(-0.42f, PalletHeight + Large, 0.02f), Large, 10f), CrateAt(Bay(0.40f, PalletHeight + Large, 0.06f), Large, -8f) },
            };
            AddStockMesh(root, mat, "Bay_Pallets", $"{ArtRoot}/depot/f007_depot_pallets.asset", pallets);
            root.AddComponent<F007DepotStock>().SetSteps(steps.Select((parts, i) =>
            {
                var go = AddStockMesh(root, mat, "Stock_" + (i + 1), $"{ArtRoot}/depot/f007_depot_stock_{i + 1}.asset", parts);
                go.SetActive(false);
                return go;
            }).ToArray());
        }

        // The middle of the painted bay in the space of the depot model: the point of the floor that the view of the machines shows there.
        private static Vector3 BayInModelSpace()
        {
            var seen = SitePipeView.BayFromDepot / F007SceneWirer.MachineView.Scale;
            var turned = new Vector3(seen.x, 0f, seen.y / Mathf.Sin(F007SceneWirer.MachineView.ElevationDegrees * Mathf.Deg2Rad));
            return Quaternion.AngleAxis(-F007SceneWirer.MachineView.YawDegrees, Vector3.up) * turned;
        }

        private static GameObject AddStockMesh(GameObject root, Material mat, string name, string path, CombineInstance[] parts)
        {
            var mesh = new Mesh { name = Path.GetFileNameWithoutExtension(path) };
            mesh.CombineMeshes(parts, true, true);
            var stored = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (stored == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                stored = mesh;
            }
            else
            {
                EditorUtility.CopySerialized(mesh, stored);
            }

            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = stored;
            go.AddComponent<MeshRenderer>();
            ApplyMaterial(go, mat);
            return go;
        }

        // The colours of the goods in the upper half of the pipes palette: light wood, dark wood, brass; 1 and up means the lower half: the dark ground under the pallets.
        private const float LightWood = 0.375f, DarkWood = 0.625f, Brass = 0.875f, Shade = 1.875f;

        private static CombineInstance CrateAt(Vector3 foot, float size, float turn) => new CombineInstance
        {
            mesh = Boxes((Vector3.zero, Vector3.one, LightWood, DarkWood), (new Vector3(-0.27f, 0f, 0f), new Vector3(0.10f, 1.04f, 1.04f), Brass, Brass), (new Vector3(0.27f, 0f, 0f), new Vector3(0.10f, 1.04f, 1.04f), Brass, Brass)),
            transform = Matrix4x4.TRS(foot + Vector3.up * size * 0.5f, Quaternion.Euler(0f, turn, 0f), Vector3.one * size),
        };

        private static CombineInstance PalletAt(Vector3 foot) => new CombineInstance
        {
            mesh = Boxes(
                (new Vector3(-0.26f, 0.08f, 0f), new Vector3(0.20f, 0.06f, 1.44f), LightWood, DarkWood),
                (new Vector3(0f, 0.08f, 0f), new Vector3(0.20f, 0.06f, 1.44f), LightWood, DarkWood),
                (new Vector3(0.26f, 0.08f, 0f), new Vector3(0.20f, 0.06f, 1.44f), LightWood, DarkWood),
                (new Vector3(0f, 0.03f, -0.60f), new Vector3(0.72f, 0.06f, 0.14f), DarkWood, DarkWood),
                (new Vector3(0f, 0.03f, 0.60f), new Vector3(0.72f, 0.06f, 0.14f), DarkWood, DarkWood)),
            transform = Matrix4x4.Translate(foot),
        };

        // Plain boxes in one mesh; the top of a box shows one texel of the palette, its sides another.
        private static Mesh Boxes(params (Vector3 Centre, Vector3 Size, float Top, float Side)[] boxes)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var unit = cube.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.DestroyImmediate(cube);
            var mesh = new Mesh();
            mesh.CombineMeshes(boxes.Select(b =>
            {
                var part = UnityEngine.Object.Instantiate(unit);
                part.uv = part.normals.Select(n => Mathf.Abs(n.y) > 0.5f ? b.Top : b.Side).Select(c => new Vector2(c % 1f, c < 1f ? 0.75f : 0.25f)).ToArray();
                return new CombineInstance { mesh = part, transform = Matrix4x4.TRS(b.Centre, Quaternion.identity, b.Size) };
            }).ToArray(), true, true);
            return mesh;
        }

        /// <summary>
        /// Bakes the drawn outline of a model into its <see cref="F007TapSilhouette"/>: every LOD0 triangle in its rest pose, seen as the scene adapter shows it (<see cref="F007SceneWirer.MachineView"/>), filled into the grid
        /// and widened by the padding.
        /// </summary>
        private static void BakeSilhouette(GameObject root)
        {
            var view = Matrix4x4.TRS(Vector3.zero, Quaternion.AngleAxis(-F007SceneWirer.MachineView.ElevationDegrees, Vector3.right) * Quaternion.AngleAxis(F007SceneWirer.MachineView.YawDegrees, Vector3.up),
                Vector3.one * F007SceneWirer.MachineView.Scale);
            var points = new List<Vector2>();
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.name == "BlobShadow" || filter.name.EndsWith("_LOD1", StringComparison.Ordinal))
                {
                    continue;
                }

                var matrix = view * root.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                using (var data = MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh))
                {
                    var vertices = new global::Unity.Collections.NativeArray<Vector3>(data[0].vertexCount, global::Unity.Collections.Allocator.Temp);
                    data[0].GetVertices(vertices);
                    for (var sub = 0; sub < data[0].subMeshCount; sub++)
                    {
                        var indices = new global::Unity.Collections.NativeArray<int>(data[0].GetSubMesh(sub).indexCount, global::Unity.Collections.Allocator.Temp);
                        data[0].GetIndices(indices, sub);
                        for (var i = 0; i < indices.Length; i++)
                        {
                            points.Add(matrix.MultiplyPoint3x4(vertices[indices[i]]));
                        }

                        indices.Dispose();
                    }

                    vertices.Dispose();
                }
            }

            const float Cell = F007TapSilhouette.CellWorld;
            const float Pad = F007TapSilhouette.PaddingWorld;
            var min = new Vector2(points.Min(p => p.x), points.Min(p => p.y)) - Vector2.one * (Pad + Cell);
            var max = new Vector2(points.Max(p => p.x), points.Max(p => p.y)) + Vector2.one * (Pad + Cell);
            var width = Mathf.CeilToInt((max.x - min.x) / Cell);
            var height = Mathf.CeilToInt((max.y - min.y) / Cell);
            var filled = new bool[width * height];
            for (var i = 0; i < points.Count; i += 3)
            {
                Vector2 a = points[i], b = points[i + 1], c = points[i + 2];
                // A cell belongs to the shape when its centre lies within the padding of the triangle.
                var x0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - Pad - min.x) / Cell));
                var x1 = Mathf.Min(width - 1, Mathf.FloorToInt((Mathf.Max(a.x, Mathf.Max(b.x, c.x)) + Pad - min.x) / Cell));
                var y0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - Pad - min.y) / Cell));
                var y1 = Mathf.Min(height - 1, Mathf.FloorToInt((Mathf.Max(a.y, Mathf.Max(b.y, c.y)) + Pad - min.y) / Cell));
                for (var y = y0; y <= y1; y++)
                {
                    for (var x = x0; x <= x1; x++)
                    {
                        if (!filled[y * width + x] && DistanceToTriangle(min + new Vector2(x + 0.5f, y + 0.5f) * Cell, a, b, c) <= Pad)
                        {
                            filled[y * width + x] = true;
                        }
                    }
                }
            }

            root.AddComponent<F007TapSilhouette>().SetGrid(min, width, height, filled);
        }

        private static float DistanceToTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;
            var d0 = Cross(b - a, p - a);
            var d1 = Cross(c - b, p - b);
            var d2 = Cross(a - c, p - c);
            if ((d0 >= 0f && d1 >= 0f && d2 >= 0f) || (d0 <= 0f && d1 <= 0f && d2 <= 0f))
            {
                return 0f;
            }

            return Mathf.Min(HandleUtility.DistancePointToLineSegment(p, a, b), Mathf.Min(HandleUtility.DistancePointToLineSegment(p, b, c), HandleUtility.DistancePointToLineSegment(p, c, a)));
        }

        private static Material CreateOrUpdateBlobMaterial(Shader shader, Texture2D blobTex)
        {
            var path = $"{MaterialsDir}/F007_blob.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetTexture(BaseMapId, blobTex);
            mat.SetFloat(StrengthId, 0.58f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateBakedMaterial(string family, Shader shader, bool warmTop, bool emissive)
        {
            var path = $"{MaterialsDir}/F007_{family}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            ImportTexture($"{ArtRoot}/{family}/x4_{family}_baked.png", 1024);
            ImportTexture($"{ArtRoot}/{family}/x4_{family}_mask.png", 512);
            var baked = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtRoot}/{family}/x4_{family}_baked.png");
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtRoot}/{family}/x4_{family}_mask.png");
            mat.SetTexture(BaseMapId, baked);
            mat.SetTexture(MaskMapId, mask);
            mat.SetColor(EmissionColorId, emissive ? new Color(1.0f, 0.72f, 0.36f, 1f) : Color.black);
            mat.SetFloat(EmissionStrengthId, emissive ? 1.2f : 0f);
            ApplyLight(mat, warmTop);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>The Android format of the machine textures: ASTC 6x6. The masks carry only soft metal, gloss, glow and shade values, so half the size of the colour texture is enough.</summary>
        private static void ImportTexture(string path, int androidSize)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
            {
                return;
            }

            var android = importer.GetPlatformTextureSettings("Android");
            if (android.overridden && android.maxTextureSize == androidSize && android.format == TextureImporterFormat.ASTC_6x6)
            {
                return;
            }

            android.overridden = true;
            android.maxTextureSize = androidSize;
            android.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(android);
            importer.SaveAndReimport();
        }

        private static void ApplyLight(Material mat, bool warmTop)
        {
            // Nearly neutral light: a warm one turned the cream parts yellow and the green ones dark.
            mat.SetColor(TopLightId, warmTop ? new Color(0.06f, 0.05f, 0.04f, 1f) : new Color(0.05f, 0.05f, 0.05f, 1f));
            mat.SetColor("_SkyColor", new Color(0.66f, 0.67f, 0.70f, 1f));
            mat.SetColor("_GroundColor", new Color(0.62f, 0.60f, 0.60f, 1f));
            mat.SetColor("_ShadowTint", new Color(0.62f, 0.58f, 0.64f, 1f));
            mat.SetColor("_RimColor", new Color(1f, 0.94f, 0.86f, 1f));
        }

        // A stage imports exactly like its stage-0 machine: the same model and texture settings, platform overrides included.
        private static void ApplyStageImport(string family, string name)
        {
            foreach (var suffix in new[] { ".fbx", "_baked.png", "_mask.png" })
            {
                var source = AssetImporter.GetAtPath($"{ArtRoot}/{family}/x4_{family}{suffix}");
                var target = AssetImporter.GetAtPath($"{ArtRoot}/{name}/x4_{name}{suffix}");
                if (source == null || target == null)
                {
                    throw new FileNotFoundException($"Missing stage asset x4_{name}{suffix} or its stage-0 source.");
                }

                if (!new UnityEditor.Presets.Preset(source).ApplyTo(target))
                {
                    throw new InvalidOperationException($"The import settings of x4_{family}{suffix} do not apply to x4_{name}{suffix}.");
                }

                target.SaveAndReimport();
            }
        }

        // How a model stands on its pad. In the view of the approved picture the frames of the Press and the Assembler cover each other by 0.75; with the Assembler turned by a quarter no two types share more than 0.70 of their
        // outline at any stage (SC-003).
        private static float ModelYaw(string family) => family == "assembler" ? 90f : 0f;

        private static void BuildMachinePrefab(string family, string assetName, Material mat, GameObject plinthFbx, Material plinthMat, Material blobMat)
        {
            var fbxPath = $"{ArtRoot}/{assetName}/x4_{assetName}.fbx";
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null)
            {
                throw new FileNotFoundException($"Missing FBX asset: {fbxPath}");
            }

            var root = new GameObject($"F007_{assetName}");
            try
            {
                // Plinth
                if (plinthFbx != null)
                {
                    var plinth = (GameObject)PrefabUtility.InstantiatePrefab(plinthFbx);
                    plinth.name = "Plinth";
                    plinth.transform.SetParent(root.transform, false);
                    ApplyMaterial(plinth, plinthMat);
                }

                // Soft R3-blob contact shadow quad below plinth
                var blob = GameObject.CreatePrimitive(PrimitiveType.Quad);
                blob.name = "BlobShadow";
                var col = blob.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
                blob.transform.SetParent(root.transform, false);
                blob.transform.localPosition = new Vector3(0f, 0.01f, 0f);
                blob.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                blob.transform.localScale = new Vector3(3.1f, 3.1f, 1f);
                var blobMr = blob.GetComponent<MeshRenderer>();
                blobMr.sharedMaterial = blobMat;
                blobMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                blobMr.receiveShadows = false;

                // Machine model
                var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                model.name = "Model";
                model.transform.SetParent(root.transform, false);
                model.transform.localRotation = Quaternion.AngleAxis(ModelYaw(family), Vector3.up) * model.transform.localRotation;
                ApplyMaterial(model, mat);

                // Configure LODGroup from _LOD0 / _LOD1 suffixes when present
                var lod0 = new List<Renderer>();
                var lod1 = new List<Renderer>();
                foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name.EndsWith("_LOD1", StringComparison.Ordinal)) lod1.Add(r);
                    else lod0.Add(r);
                }

                if (lod0.Count > 0 && lod1.Count > 0)
                {
                    var group = root.AddComponent<LODGroup>();
                    group.SetLODs(new[]
                    {
                        new LOD(0.28f, lod0.ToArray()),
                        new LOD(0.02f, lod1.ToArray())
                    });
                    group.RecalculateBounds();
                }

                // Configure F007MachineAnimator with family-specific moving parts
                var animator = root.AddComponent<F007MachineAnimator>();
                animator.SetMovers(BuildMovers(family, model.transform));

                BakeSilhouette(root);
                if (family == "smelter")
                {
                    AddVents(root);
                }

                if (family == "depot")
                {
                    AddDepotStock(root, AssetDatabase.LoadAssetAtPath<Material>(PipeMaterialPath));
                }

                var prefabPath = $"{PrefabsDir}/F007_{assetName}.prefab";
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void ApplyMaterial(GameObject go, Material mat)
        {
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        private static F007MachineAnimator.MoverBinding[] BuildMovers(string family, Transform modelRoot)
        {
            var list = new List<F007MachineAnimator.MoverBinding>();
            switch (family)
            {
                case "miner":
                    AddMover(list, modelRoot, "Wheel", F007MachineAnimator.MoverKind.Spin, Vector3.right, 72f, 0f, true);
                    AddMover(list, modelRoot, "DrillHead", F007MachineAnimator.MoverKind.Spin, Vector3.up, 180f, 0f, false);
                    break;
                case "smelter":
                    AddMover(list, modelRoot, "Door", F007MachineAnimator.MoverKind.Swing, Vector3.up, 0.35f, 22f, false);
                    AddMover(list, modelRoot, "Crucible", F007MachineAnimator.MoverKind.Swing, Vector3.right, 0.35f, 16f, true);
                    AddMover(list, modelRoot, "Bellows", F007MachineAnimator.MoverKind.PumpZ, Vector3.up, 0.65f, 0.08f, false);
                    break;
                case "press":
                    AddMover(list, modelRoot, "Ram", F007MachineAnimator.MoverKind.PumpZ, Vector3.down, 0.55f, 0.42f, true);
                    AddMover(list, modelRoot, "Flywheel", F007MachineAnimator.MoverKind.Spin, Vector3.right, 110f, 0f, false);
                    break;
                case "assembler":
                    AddMover(list, modelRoot, "ArmPivot", F007MachineAnimator.MoverKind.Swing, Vector3.up, 0.40f, 38f, true);
                    AddMover(list, modelRoot, "Spindle", F007MachineAnimator.MoverKind.Spin, Vector3.up, 160f, 0f, false);
                    break;
                case "depot":
                    AddMover(list, modelRoot, "CraneArm", F007MachineAnimator.MoverKind.Swing, Vector3.up, 0.22f, 28f, true);
                    AddMover(list, modelRoot, "VentFan", F007MachineAnimator.MoverKind.Spin, Vector3.up, 140f, 0f, false);
                    break;
            }

            return list.ToArray();
        }

        private static void AddMover(
            List<F007MachineAnimator.MoverBinding> list,
            Transform root,
            string token,
            F007MachineAnimator.MoverKind kind,
            Vector3 axis,
            float speed,
            float amount,
            bool primary)
        {
            // Every LOD of the part moves (at the play distance the machines draw LOD1), and all LODs of one part share its phase.
            var phase = list.Select(m => m.phase).Distinct().Count() * 0.25f;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.EndsWith("_" + token, StringComparison.Ordinal) || t.name.EndsWith("_" + token + "_LOD1", StringComparison.Ordinal))
                {
                    list.Add(new F007MachineAnimator.MoverBinding
                    {
                        target = t,
                        kind = kind,
                        // The axis is the one of the part itself: the great wheel of the later stages stands a quarter turn against the small one.
                        localAxis = kind == F007MachineAnimator.MoverKind.Spin && axis == Vector3.right ? t.localRotation * axis : axis,
                        speed = speed,
                        amount = amount,
                        phase = phase,
                        primary = primary
                    });
                }
            }
        }
    }
}
