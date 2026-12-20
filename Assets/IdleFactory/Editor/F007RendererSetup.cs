using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace IdleFactory.Editor
{
    /// <summary>
    /// Creates the production Universal (3D Forward) renderer asset for F007 R3-blob,
    /// registers it as renderer index 1 on IdleFactoryURP.asset (leaving index 0 = 2D Renderer intact),
    /// and points CoreGameFoundation.unity's factoryCamera at it so F007Baked (UniversalForward) renders.
    /// Uses type lookup to avoid adding a URP assembly dependency to IdleFactory.Editor.asmdef.
    /// Run in batch mode with: -executeMethod IdleFactory.Editor.F007RendererSetup.SetupProduction3DRenderer
    /// </summary>
    public static class F007RendererSetup
    {
        public const string UrpAssetPath = "Assets/IdleFactory/Rendering/IdleFactoryURP.asset";
        public const string UniversalRendererPath = "Assets/IdleFactory/Rendering/IdleFactoryUniversalRenderer.asset";
        public const string ScenePath = "Assets/IdleFactory/Scenes/CoreGameFoundation.unity";

        public static void SetupProduction3DRenderer()
        {
            var urpAsset = AssetDatabase.LoadMainAssetAtPath(UrpAssetPath);
            if (urpAsset == null)
            {
                throw new InvalidOperationException($"Missing URP asset at {UrpAssetPath}");
            }

            var rendererDataType = Type.GetType("UnityEngine.Rendering.Universal.UniversalRendererData, Unity.RenderPipelines.Universal.Runtime");
            var camDataType = Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (rendererDataType == null || camDataType == null)
            {
                throw new InvalidOperationException("Could not locate URP types (UniversalRendererData / UniversalAdditionalCameraData).");
            }

            var rendererData = AssetDatabase.LoadMainAssetAtPath(UniversalRendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance(rendererDataType);
                rendererData.name = "IdleFactoryUniversalRenderer";
                AssetDatabase.CreateAsset(rendererData, UniversalRendererPath);
            }

            var rendererSo = new SerializedObject(rendererData);
            var renderingMode = rendererSo.FindProperty("m_RenderingMode");
            if (renderingMode != null) renderingMode.intValue = 0; // Forward
            var copyDepthMode = rendererSo.FindProperty("m_CopyDepthMode");
            if (copyDepthMode != null) copyDepthMode.intValue = 1; // AfterOpaques
            rendererSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rendererData);

            // Register on IdleFactoryURP.asset at index 1 (keep index 0 = 2D Renderer)
            var urpSo = new SerializedObject(urpAsset);
            var listProp = urpSo.FindProperty("m_RendererDataList");
            if (listProp == null)
            {
                throw new InvalidOperationException("Could not find m_RendererDataList on IdleFactoryURP.asset");
            }

            var targetIndex = -1;
            for (var i = 0; i < listProp.arraySize; i++)
            {
                if (listProp.GetArrayElementAtIndex(i).objectReferenceValue == rendererData)
                {
                    targetIndex = i;
                    break;
                }
            }

            if (targetIndex < 0)
            {
                targetIndex = listProp.arraySize;
                listProp.InsertArrayElementAtIndex(targetIndex);
                listProp.GetArrayElementAtIndex(targetIndex).objectReferenceValue = rendererData;
            }

            urpSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urpAsset);
            AssetDatabase.SaveAssets();

            // Point CoreGameFoundation.unity's main/factory camera at targetIndex
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open scene {ScenePath}");
            }

            var cam = Camera.main;
            if (cam == null)
            {
                cam = UnityEngine.Object.FindAnyObjectByType<Camera>();
            }

            if (cam == null)
            {
                throw new InvalidOperationException("No Camera found in CoreGameFoundation.unity");
            }

            var camData = cam.GetComponent(camDataType);
            if (camData == null)
            {
                camData = cam.gameObject.AddComponent(camDataType);
            }

            var camSo = new SerializedObject(camData);
            var rendererIndexProp = camSo.FindProperty("m_RendererIndex");
            if (rendererIndexProp == null)
            {
                throw new InvalidOperationException("Could not find m_RendererIndex on UniversalAdditionalCameraData");
            }

            rendererIndexProp.intValue = targetIndex;
            camSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(camData);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                throw new InvalidOperationException($"Failed to save scene {ScenePath}");
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[F007RendererSetup] Configured {UniversalRendererPath} as renderer index {targetIndex} on {UrpAssetPath} and assigned to camera '{cam.name}' in {ScenePath}.");
        }
    }
}
