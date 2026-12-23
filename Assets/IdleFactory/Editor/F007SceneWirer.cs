using System;
using IdleFactory.Unity.Bootstrap;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IdleFactory.Editor
{
    /// <summary>
    /// Wires the production F007R3BlobMachineAdapter (with all 5 R3-blob 3D machine prefabs)
    /// into Assets/IdleFactory/Scenes/CoreGameFoundation.unity using Unity Editor APIs only.
    /// Run in batch mode with: -executeMethod IdleFactory.Editor.F007SceneWirer.WireProductionScene
    /// </summary>
    public static class F007SceneWirer
    {
        public const string ScenePath = "Assets/IdleFactory/Scenes/CoreGameFoundation.unity";
        private const string AdapterObjectName = "F007 R3-Blob Machine Adapter";
        private const string PrefabsDir = "Assets/IdleFactory/Art/F007/Prefabs";

        public static void WireProductionScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open scene: {ScenePath}");
            }

            var bootstrap = UnityEngine.Object.FindFirstObjectByType<CoreGameFoundationBootstrap>();
            if (bootstrap == null)
            {
                throw new InvalidOperationException($"CoreGameFoundationBootstrap not found in {ScenePath}");
            }

            var miner = LoadPrefab("miner");
            var smelter = LoadPrefab("smelter");
            var press = LoadPrefab("press");
            var assembler = LoadPrefab("assembler");
            var depot = LoadPrefab("depot");

            var existing = bootstrap.transform.Find(AdapterObjectName);
            GameObject adapterGo;
            if (existing != null)
            {
                adapterGo = existing.gameObject;
            }
            else
            {
                adapterGo = new GameObject(AdapterObjectName);
                adapterGo.transform.SetParent(bootstrap.transform, false);
            }

            var adapter = adapterGo.GetComponent<F007R3BlobMachineAdapter>();
            if (adapter == null)
            {
                adapter = adapterGo.AddComponent<F007R3BlobMachineAdapter>();
            }

            var adapterSo = new SerializedObject(adapter);
            adapterSo.FindProperty("minerPrefab").objectReferenceValue = miner;
            adapterSo.FindProperty("smelterPrefab").objectReferenceValue = smelter;
            adapterSo.FindProperty("pressPrefab").objectReferenceValue = press;
            adapterSo.FindProperty("assemblerPrefab").objectReferenceValue = assembler;
            adapterSo.FindProperty("depotPrefab").objectReferenceValue = depot;
            adapterSo.FindProperty("padPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(F007R3BlobPrefabBuilder.PadPrefabPath);
            adapterSo.FindProperty("pipeMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(F007R3BlobPrefabBuilder.PipeMaterialPath);
            adapterSo.FindProperty("vapourMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(F007R3BlobPrefabBuilder.VapourMaterialPath);
            // The fully built machines are the tallest meshes; the camera keeps this height free above an open card.
            var profile = AssetDatabase.LoadAssetAtPath<LookProfile>("Assets/IdleFactory/Art/F007/Profiles/F007-C.asset");
            var profileSo = new SerializedObject(profile);
            profileSo.FindProperty("meshDepth.maxMeshHeight").floatValue = MeshDepthSettings.ForPrototypeC().MaxMeshHeight;
            // A tall machine covers the lower part of the row behind it, so a tap belongs to the machine in front.
            profileSo.FindProperty("layoutPitch.depthSelectsOverlap").boolValue = true;
            profileSo.FindProperty("layoutPitch.pitchWorld").vector2Value = MachineView.RowPitch;
            profileSo.ApplyModifiedPropertiesWithoutUndo();

            var stageProp = adapterSo.FindProperty("stagePrefabs");
            stageProp.ClearArray();
            foreach (var family in F007R3BlobMachineAdapter.CanonicalFamilies)
            {
                for (var stage = 1; stage < MachineBuildOutStages.StageCount; stage++)
                {
                    if (!F007R3BlobPrefabBuilder.HasStage(family, stage))
                    {
                        continue;
                    }

                    var index = stageProp.arraySize;
                    stageProp.InsertArrayElementAtIndex(index);
                    var entry = stageProp.GetArrayElementAtIndex(index);
                    entry.FindPropertyRelative("family").stringValue = family;
                    entry.FindPropertyRelative("stage").intValue = stage;
                    entry.FindPropertyRelative("prefab").objectReferenceValue = LoadPrefab(F007R3BlobPrefabBuilder.StageName(family, stage));
                }
            }

            adapterSo.FindProperty("stageSettings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<MachineBuildOutStageSettings>(MachineBuildOutStageSettings.AssetPath);
            adapterSo.FindProperty("poolRoot").objectReferenceValue = adapterGo.transform;
            var scaleProp = adapterSo.FindProperty("machineScale");
            if (scaleProp != null) scaleProp.floatValue = MachineView.Scale;
            var zBaseProp = adapterSo.FindProperty("zBase");
            if (zBaseProp != null) zBaseProp.floatValue = MachineView.FrontRowDepth;
            var elevProp = adapterSo.FindProperty("elevationDegrees");
            if (elevProp != null) elevProp.floatValue = MachineView.ElevationDegrees;
            var yawProp = adapterSo.FindProperty("yawDegrees");
            if (yawProp != null) yawProp.floatValue = MachineView.YawDegrees;
            adapterSo.ApplyModifiedPropertiesWithoutUndo();

            var bootSo = new SerializedObject(bootstrap);
            bootSo.FindProperty("f007R3BlobAdapter").objectReferenceValue = adapter;
            bootSo.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(adapter);
            EditorUtility.SetDirty(bootstrap);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Failed to save scene: {ScenePath}");
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[F007SceneWirer] Wired F007R3BlobMachineAdapter with all 5 3D prefabs into " + ScenePath);
        }

        /// <summary>How the machines stand in the shipped look: the owner's row pitch (variant C of <c>mockups/m5-stages/reihenabstand.jpg</c>) and the three-quarter view of <c>stufen-D.jpg</c>.</summary>
        public static class MachineView
        {
            public static readonly Vector2 RowPitch = new Vector2(2.9166667f, 3.6f);
            public const float ElevationDegrees = 38f;
            public const float YawDegrees = 152f;
            public const float Scale = 0.88f;
            public const float FrontRowDepth = -3.2f;
        }

        private static GameObject LoadPrefab(string family)
        {
            var path = $"{PrefabsDir}/F007_{family}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                throw new InvalidOperationException($"Missing required F007 prefab: {path}");
            }

            return prefab;
        }
    }
}
