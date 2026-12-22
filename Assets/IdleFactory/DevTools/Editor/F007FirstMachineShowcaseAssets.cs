using System;
using System.Collections.Generic;
using System.IO;
using IdleFactory.Editor;
using IdleFactory.Editor.Art;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace IdleFactory.F007CSpike.Editor
{
    /// <summary>
    /// Unity tooling of the dev-only first-machine showcase (F007 T647): it creates, through the editor API and never by hand-edited YAML, the two blend materials of the layered machine
    /// view, the one-component scene <c>F007FirstMachines.unity</c> and the registration of <c>F007-A</c> and <c>F007-B</c> in the <c>F007LookProfiles</c> holder scene. The layered
    /// layout of direction B is read from the pipeline manifest (<c>art-source/f007/prototype/B/miner/manifest.json</c>: overlay offset, shadow tint), so no number is typed twice;
    /// direction A is a single-key machine (its one animated key). Direction C (T626) joins through the same seam: its profile, the clay material and the two lit-floor materials; its machine is the mesh prefab of the profile.
    /// Run: <c>Unity -batchmode -quit -projectPath . -executeMethod IdleFactory.F007CSpike.Editor.F007FirstMachineShowcaseAssets.CreateAll</c> with the editor domain compiling
    /// <c>IDLEFACTORY_DEV</c> (a temporary, never committed <c>Assets/csc.rsp</c>), because the scene and the holder carry DevTools components. This assembly is editor-only.
    /// </summary>
    public static class F007FirstMachineShowcaseAssets
    {
        public const string ScenePath = PlatformBuildCommands.DevFirstMachinesScenePath;
        public const string HolderScenePath = PlatformBuildCommands.DevLookProfilesScenePath;
        public const string ShaderPath = "Assets/IdleFactory/Unity/Presentation/World/LayeredSpriteBlend.shader";
        public const string AdditiveMaterialPath = "Assets/IdleFactory/DevTools/Rendering/F007LayerAdditive.mat";
        public const string MultiplyMaterialPath = "Assets/IdleFactory/DevTools/Rendering/F007LayerMultiply.mat";
        public const string DriverTypeName = "IdleFactory.DevTools.FirstMachineShowcase, IdleFactory.DevTools";
        public const string HolderTypeName = "IdleFactory.DevTools.LookProfileHolder, IdleFactory.DevTools";

        public static void CreateAll()
        {
            try
            {
                CreateMaterials();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                BuildScene();
                RegisterProfilesInHolder();
                Debug.Log("[F007FirstMachines] assets, scene and holder registration created");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        public static void CreateMaterials()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader == null)
            {
                throw new InvalidOperationException("The layered sprite shader is missing or failed to import: " + ShaderPath);
            }

            EnsureMaterial(AdditiveMaterialPath, shader, BlendMode.One, BlendMode.One, false);
            EnsureMaterial(MultiplyMaterialPath, shader, BlendMode.DstColor, BlendMode.Zero, true);
        }

        private static void EnsureMaterial(string path, Shader shader, BlendMode source, BlendMode destination, bool multiplyMask)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                material = new Material(shader) { name = Path.GetFileNameWithoutExtension(path), enableInstancing = false };
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetFloat("_SrcBlend", (float)source);
            material.SetFloat("_DstBlend", (float)destination);
            material.SetFloat("_MaskMultiply", multiplyMask ? 1f : 0f);
            if (multiplyMask)
            {
                material.EnableKeyword("_MASK_MULTIPLY");
            }
            else
            {
                material.DisableKeyword("_MASK_MULTIPLY");
            }

            EditorUtility.SetDirty(material);
        }

        public static void BuildScene()
        {
            var driverType = Type.GetType(DriverTypeName);
            if (driverType == null)
            {
                throw new InvalidOperationException("IdleFactory.DevTools.FirstMachineShowcase is not compiled: the editor domain needs the IDLEFACTORY_DEV define (a temporary Assets/csc.rsp).");
            }

            // The assets are loaded after NewScene: creating a scene unloads assets that nothing references, and a profile loaded before it would serialize as a null reference.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var profileA = Profile(F007AArtIntegration.ProfilePath);
            var profileB = Profile(F007BArtIntegration.ProfilePath);
            var profileC = Profile(F007CArtIntegration.ProfilePath);
            var host = new GameObject("F007FirstMachines");
            var driver = host.AddComponent(driverType);
            var serialized = new SerializedObject(driver);
            var list = serialized.FindProperty("directions");
            list.arraySize = 3;
            SetDirection(list.GetArrayElementAtIndex(0), "A", profileA, F007FirstMachineLayouts.LayoutForA());
            SetDirection(list.GetArrayElementAtIndex(1), "B", profileB, F007FirstMachineLayouts.LayoutForB());
            // Direction C is a mesh: no layered layout (an empty one), its first machine is the Miner prefab of its profile's mesh set (T626).
            SetDirection(list.GetArrayElementAtIndex(2), "C", profileC, new LayeredMachineLayout());
            serialized.FindProperty("clayMaterial").objectReferenceValue = MaterialAt(F007CArtIntegration.ClayMaterialPath);
            serialized.FindProperty("floorKeyMaterial").objectReferenceValue = MaterialAt(F007CArtIntegration.FloorKeyMaterialPath);
            serialized.FindProperty("floorLampMaterial").objectReferenceValue = MaterialAt(F007CArtIntegration.FloorLampMaterialPath);
            serialized.FindProperty("additiveMaterial").objectReferenceValue = MaterialAt(AdditiveMaterialPath);
            serialized.FindProperty("multiplyMaterial").objectReferenceValue = MaterialAt(MultiplyMaterialPath);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException("The scene could not be saved: " + ScenePath);
            }

            AssetDatabase.Refresh();
        }

        private static void SetDirection(SerializedProperty element, string id, LookProfile profile, LayeredMachineLayout layout)
        {
            element.FindPropertyRelative("id").stringValue = id;
            element.FindPropertyRelative("profile").objectReferenceValue = profile;
            var target = element.FindPropertyRelative("layout");
            target.FindPropertyRelative("machineId").stringValue = layout.MachineId;
            target.FindPropertyRelative("baseKey").stringValue = layout.BaseKey ?? string.Empty;
            target.FindPropertyRelative("overlayKey").stringValue = layout.OverlayKey ?? string.Empty;
            target.FindPropertyRelative("emissiveKey").stringValue = layout.EmissiveKey ?? string.Empty;
            target.FindPropertyRelative("shadowKey").stringValue = layout.ShadowKey ?? string.Empty;
            target.FindPropertyRelative("overlayOffsetInBaseCanvasPx").vector2IntValue = layout.OverlayOffsetInBaseCanvasPx;
            target.FindPropertyRelative("shadowMultiplyTint").colorValue = layout.ShadowMultiplyTint;
            target.FindPropertyRelative("shadowStrengthCap").floatValue = layout.ShadowStrengthCap;
        }

        /// <summary>Registers <c>F007-A</c>, <c>F007-B</c>, <c>F007-C</c> and <c>F006</c> (the shipped look before F007-C, which a phone comparison needs by name) in the holder of the <c>F007LookProfiles</c> scene (keeping any profile it already holds), through the serialized field.</summary>
        public static void RegisterProfilesInHolder()
        {
            var holderType = Type.GetType(HolderTypeName);
            if (holderType == null)
            {
                throw new InvalidOperationException("IdleFactory.DevTools.LookProfileHolder is not compiled: the editor domain needs the IDLEFACTORY_DEV define (a temporary Assets/csc.rsp).");
            }

            var scene = EditorSceneManager.OpenScene(HolderScenePath, OpenSceneMode.Single);
            var holder = UnityEngine.Object.FindFirstObjectByType(holderType, FindObjectsInactive.Include);
            if (holder == null)
            {
                throw new InvalidOperationException("The holder scene has no LookProfileHolder: " + HolderScenePath);
            }

            var serialized = new SerializedObject(holder);
            var list = serialized.FindProperty("profiles");
            var wanted = new List<LookProfile> { Profile(F007AArtIntegration.ProfilePath), Profile(F007BArtIntegration.ProfilePath), Profile(F007CArtIntegration.ProfilePath), Profile("Assets/IdleFactory/Art/F007/Profiles/F006.asset") };
            for (var i = 0; i < list.arraySize; i++)
            {
                var held = list.GetArrayElementAtIndex(i).objectReferenceValue as LookProfile;
                if (held != null)
                {
                    wanted.RemoveAll(profile => profile.Id == held.Id);
                }
            }

            foreach (var profile in wanted)
            {
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = profile;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (!EditorSceneManager.SaveScene(scene, HolderScenePath))
            {
                throw new InvalidOperationException("The holder scene could not be saved: " + HolderScenePath);
            }

            AssetDatabase.Refresh();
        }

        private static LookProfile Profile(string path)
        {
            var profile = AssetDatabase.LoadAssetAtPath<LookProfile>(path);
            if (profile == null)
            {
                throw new InvalidOperationException("The look profile is missing: " + path);
            }

            return profile;
        }

        private static UnityEngine.Object MaterialAt(string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                throw new InvalidOperationException("The material is missing: " + path + " (run CreateMaterials first).");
            }

            return material;
        }
    }
}
