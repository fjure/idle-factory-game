using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace IdleFactory.Editor
{
    /// <summary>
    /// Promotes F007-C from prototype to the shipped production look profile in CoreGameFoundation.unity,
    /// replacing its DevTools URP reference with a clean production IdleFactoryUniversalURP.asset (index 1
    /// pointing to IdleFactoryUniversalRenderer.asset) so release builds have zero DevTools dependencies.
    /// Run in batch mode with: -executeMethod IdleFactory.Editor.F007FullLookSwitch.Apply
    /// </summary>
    public static class F007FullLookSwitch
    {
        public const string BaseUrpPath = "Assets/IdleFactory/Rendering/IdleFactoryURP.asset";
        public const string UniversalUrpPath = "Assets/IdleFactory/Rendering/IdleFactoryUniversalURP.asset";
        public const string UniversalRendererPath = "Assets/IdleFactory/Rendering/IdleFactoryUniversalRenderer.asset";
        public const string ProfileCPath = "Assets/IdleFactory/Art/F007/Profiles/F007-C.asset";
        public const string ScenePath = "Assets/IdleFactory/Scenes/CoreGameFoundation.unity";

        public static void Apply()
        {
            // Ensure production Universal URP asset exists with UniversalRenderer as default (zero DevTools dependency)
            if (AssetDatabase.LoadMainAssetAtPath(UniversalUrpPath) == null)
            {
                if (!AssetDatabase.CopyAsset(BaseUrpPath, UniversalUrpPath))
                {
                    throw new InvalidOperationException($"Failed to copy {BaseUrpPath} to {UniversalUrpPath}");
                }

                AssetDatabase.Refresh();
            }

            var universalUrp = AssetDatabase.LoadMainAssetAtPath(UniversalUrpPath);
            var universalRenderer = AssetDatabase.LoadMainAssetAtPath(UniversalRendererPath);
            if (universalUrp == null || universalRenderer == null)
            {
                throw new InvalidOperationException("Missing IdleFactoryUniversalURP.asset or IdleFactoryUniversalRenderer.asset");
            }

            var urpSo = new SerializedObject(universalUrp);
            var listProp = urpSo.FindProperty("m_RendererDataList");
            if (listProp != null)
            {
                var foundIdx = -1;
                for (var i = 0; i < listProp.arraySize; i++)
                {
                    if (listProp.GetArrayElementAtIndex(i).objectReferenceValue == universalRenderer)
                    {
                        foundIdx = i;
                        break;
                    }
                }

                if (foundIdx < 0)
                {
                    foundIdx = listProp.arraySize;
                    listProp.InsertArrayElementAtIndex(foundIdx);
                    listProp.GetArrayElementAtIndex(foundIdx).objectReferenceValue = universalRenderer;
                }

                var defaultIdx = urpSo.FindProperty("m_DefaultRendererIndex");
                if (defaultIdx != null)
                {
                    defaultIdx.intValue = foundIdx;
                }
            }

            urpSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(universalUrp);

            // Promote F007-C.asset to shipped production profile pointing to production Universal URP asset
            var profileC = AssetDatabase.LoadMainAssetAtPath(ProfileCPath);
            if (profileC == null)
            {
                throw new InvalidOperationException($"Missing look profile at {ProfileCPath}");
            }

            var profSo = new SerializedObject(profileC);
            var isProto = profSo.FindProperty("isPrototype");
            if (isProto != null)
            {
                isProto.boolValue = false;
            }

            var rendererAssetProp = profSo.FindProperty("worldRendererAsset");
            if (rendererAssetProp != null)
            {
                rendererAssetProp.objectReferenceValue = universalUrp;
            }

            profSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(profileC);
            AssetDatabase.SaveAssets();

            // Assign F007-C.asset as shippedLookProfile on CoreGameFoundationBootstrap
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open scene {ScenePath}");
            }

            var bootstrapType = Type.GetType("IdleFactory.Unity.Bootstrap.CoreGameFoundationBootstrap, IdleFactory.Unity");
            var bootstrap = bootstrapType != null ? UnityEngine.Object.FindAnyObjectByType(bootstrapType) : null;
            if (bootstrap == null)
            {
                throw new InvalidOperationException("CoreGameFoundationBootstrap not found in CoreGameFoundation.unity");
            }

            var profileCAfter = AssetDatabase.LoadAssetAtPath<ScriptableObject>(ProfileCPath);
            if (profileCAfter == null)
            {
                throw new InvalidOperationException($"Missing look profile at {ProfileCPath} after OpenScene.");
            }

            var bootSo = new SerializedObject(bootstrap);
            var shippedProp = bootSo.FindProperty("shippedLookProfile");
            if (shippedProp == null)
            {
                throw new InvalidOperationException("Could not find shippedLookProfile on CoreGameFoundationBootstrap");
            }

            shippedProp.objectReferenceValue = profileCAfter;
            bootSo.ApplyModifiedPropertiesWithoutUndo();
            if (shippedProp.objectReferenceValue == null)
            {
                throw new InvalidOperationException("shippedLookProfile remained null after assignment (type mismatch?).");
            }
            EditorUtility.SetDirty(bootstrap);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                throw new InvalidOperationException($"Failed to save scene {ScenePath}");
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[F007FullLookSwitch] Promoted F007-C to shipped production look with IdleFactoryUniversalURP.asset.");
        }
    }
}
