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

            var baked = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtRoot}/{family}/x4_{family}_baked.png");
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtRoot}/{family}/x4_{family}_mask.png");
            mat.SetTexture(BaseMapId, baked);
            mat.SetTexture(MaskMapId, mask);
            mat.SetColor(EmissionColorId, emissive ? new Color(1.0f, 0.72f, 0.36f, 1f) : Color.black);
            mat.SetFloat(EmissionStrengthId, emissive ? 1.2f : 0f);
            mat.SetColor(TopLightId, warmTop ? new Color(0.30f, 0.24f, 0.16f, 1f) : new Color(0.14f, 0.12f, 0.10f, 1f));
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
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
                    AddMover(list, modelRoot, "Wheel", F007MachineAnimator.MoverKind.Spin, Vector3.up, 72f, 0f, true);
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
                        localAxis = axis,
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
