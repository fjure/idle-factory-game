using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace IdleFactory.F007CSpike.Editor
{
    /// <summary>
    /// Unity tooling of the C1 feasibility spike (T625). It creates, through the editor API and never by hand-edited YAML:
    /// <list type="bullet">
    /// <item>the dev-only second URP asset <c>F007C_UniversalURP.asset</c> and its Universal Renderer data (Forward, no depth or opaque texture, MSAA, HDR and post off, no real shadows,
    /// at most 4 per-pixel lamps, SRP Batcher on), next to the spike shaders under <c>Assets/IdleFactory/DevTools/Rendering/</c>;</item>
    /// <item>three materials (spike toon, lit sprite, unlit sprite) and the one-component scene <c>F007CSpike.unity</c> that the spike player starts in;</item>
    /// <item>a batch build of that scene for the Pixel gate (<see cref="BuildAndroidSpike"/>), which leaves the shipped Player Settings, Graphics APIs and the application id as it found them.</item>
    /// </list>
    /// Run: <c>Unity -batchmode -quit -projectPath . -executeMethod IdleFactory.F007CSpike.Editor.F007CSpikeAssets.CreateAssets</c>, then <c>CreateScene</c> (needs the DevTools assembly,
    /// so the editor domain must compile with <c>IDLEFACTORY_DEV</c>: a temporary, never committed <c>Assets/csc.rsp</c>).
    /// This assembly is editor-only and no release or dev player contains it.
    /// </summary>
    public static class F007CSpikeAssets
    {
        public const string RenderingDirectory = "Assets/IdleFactory/DevTools/Rendering";
        public const string PipelinePath = RenderingDirectory + "/F007C_UniversalURP.asset";
        public const string RendererPath = RenderingDirectory + "/F007C_UniversalRenderer.asset";
        public const string ToonShaderPath = RenderingDirectory + "/F007CSpikeToon.shader";
        public const string LitSpriteShaderPath = RenderingDirectory + "/F007CSpikeLitSprite.shader";
        public const string ToonMaterialPath = RenderingDirectory + "/F007CSpikeToon.mat";
        public const string LitSpriteMaterialPath = RenderingDirectory + "/F007CSpikeLitSprite.mat";
        public const string UnlitSpriteMaterialPath = RenderingDirectory + "/F007CSpikeSpriteUnlit.mat";
        public const string ScenePath = "Assets/IdleFactory/DevTools/Scenes/F007CSpike.unity";
        public const string UnlitSpriteShaderName = "Universal Render Pipeline/2D/Sprite-Unlit-Default";
        public const string RigTypeName = "IdleFactory.DevTools.F007CSpikeRig, IdleFactory.DevTools";

        private const string OutputArgument = "-buildOutput";
        private const string SpikeApplicationId = "com.DefaultCompany.idlefactorygame.c1spike";

        public static void CreateAssets()
        {
            try
            {
                CreatePipeline();
                CreateMaterials();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[F007C] assets created: " + PipelinePath);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        private static void CreatePipeline()
        {
            if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath) != null)
            {
                Debug.Log("[F007C] " + PipelinePath + " exists; settings are re-applied.");
            }
            else
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
                ResourceReloader.ReloadAllNullIn(renderer, UniversalRenderPipelineAsset.packagePath);
                var pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            var serialized = new SerializedObject(asset);

            // T625 (R06 amendment, PERF-6): depth and opaque textures off, MSAA, HDR and post off, at most one cascade or blob shadows only (the owner chose blob only at
            // checkpoint 1), up to 4 per-pixel additional lights (the lamp cap), SRP Batcher on. Real-time shadows are off: the blobs are sprites.
            SetInt(serialized, "m_DefaultRendererIndex", 0);
            SetBool(serialized, "m_RequireDepthTexture", false);
            SetBool(serialized, "m_RequireOpaqueTexture", false);
            SetBool(serialized, "m_SupportsHDR", false);
            SetInt(serialized, "m_MSAA", 1);
            SetFloat(serialized, "m_RenderScale", 1f);
            SetInt(serialized, "m_MainLightRenderingMode", 1);
            SetBool(serialized, "m_MainLightShadowsSupported", false);
            SetInt(serialized, "m_AdditionalLightsRenderingMode", 1);
            SetInt(serialized, "m_AdditionalLightsPerObjectLimit", 4);
            SetBool(serialized, "m_AdditionalLightShadowsSupported", false);
            SetInt(serialized, "m_ShadowCascadeCount", 1);
            SetBool(serialized, "m_AnyShadowsSupported", false);
            SetBool(serialized, "m_SoftShadowsSupported", false);
            SetBool(serialized, "m_UseSRPBatcher", true);
            SetBool(serialized, "m_SupportsDynamicBatching", false);
            SetBool(serialized, "m_SupportsLightLayers", false);
            SetBool(serialized, "m_SupportsLightCookies", false);
            SetBool(serialized, "m_UseAdaptivePerformance", false);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // The renderer: Forward (not Forward+), no depth priming, no copy-depth work, no post-processing data.
            var rendererAsset = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            var rendererSerialized = new SerializedObject(rendererAsset);
            SetInt(rendererSerialized, "m_RenderingMode", 0);
            SetInt(rendererSerialized, "m_DepthPrimingMode", 0);
            SetBool(rendererSerialized, "m_ShadowTransparentReceive", false);
            rendererSerialized.ApplyModifiedPropertiesWithoutUndo();
            rendererAsset.postProcessData = null;

            EditorUtility.SetDirty(asset);
            EditorUtility.SetDirty(rendererAsset);
        }

        private static void SetBool(SerializedObject target, string name, bool value) => Set(target, name, property => property.boolValue = value);

        private static void SetInt(SerializedObject target, string name, int value) => Set(target, name, property => property.intValue = value);

        private static void SetFloat(SerializedObject target, string name, float value) => Set(target, name, property => property.floatValue = value);

        private static void Set(SerializedObject target, string name, Action<SerializedProperty> assign)
        {
            var property = target.FindProperty(name);
            if (property == null)
            {
                Debug.LogWarning("[F007C] serialized property not found (skipped): " + name);
                return;
            }

            assign(property);
        }

        private static void CreateMaterials()
        {
            EnsureMaterial(ToonMaterialPath, AssetDatabase.LoadAssetAtPath<Shader>(ToonShaderPath));
            EnsureMaterial(LitSpriteMaterialPath, AssetDatabase.LoadAssetAtPath<Shader>(LitSpriteShaderPath));
            EnsureMaterial(UnlitSpriteMaterialPath, Shader.Find(UnlitSpriteShaderName));
        }

        private static void EnsureMaterial(string path, Shader shader)
        {
            if (shader == null)
            {
                throw new InvalidOperationException("Shader for " + path + " was not found (did the shader import fail?).");
            }

            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.shader = shader;
                EditorUtility.SetDirty(existing);
                return;
            }

            AssetDatabase.CreateAsset(new Material(shader) { name = Path.GetFileNameWithoutExtension(path), enableInstancing = false }, path);
        }

        public static void CreateScene()
        {
            try
            {
                CreatePipeline();
                CreateMaterials();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                var rigType = Type.GetType(RigTypeName);
                if (rigType == null)
                {
                    throw new InvalidOperationException("IdleFactory.DevTools.F007CSpikeRig is not compiled: the editor domain needs the IDLEFACTORY_DEV define (a temporary Assets/csc.rsp).");
                }

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var host = new GameObject("F007CSpike");
                var rig = host.AddComponent(rigType);
                var serialized = new SerializedObject(rig);
                AssignObject(serialized, "universalPipeline", AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(PipelinePath));
                AssignObject(serialized, "toonMaterial", AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(ToonMaterialPath));
                AssignObject(serialized, "litSpriteMaterial", AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(LitSpriteMaterialPath));
                AssignObject(serialized, "unlitSpriteMaterial", AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(UnlitSpriteMaterialPath));
                AssignObject(serialized, "floorBaseSprite", Sprite("Assets/IdleFactory/Art/F006/ground/f006-ground-base_00.png"));
                AssignObject(serialized, "floorDeckSprite", Sprite("Assets/IdleFactory/Art/F006/ground/f006-ground-deck_00.png"));
                AssignObject(serialized, "frameSprite", Sprite("Assets/IdleFactory/Art/F004/slots/f003-slot-selected-frame_00.png"));
                AssignObject(serialized, "markerSprite", Sprite("Assets/IdleFactory/Art/F004/markers/f003-marker-boosted_00.png"));
                AssignObject(serialized, "indicatorSprite", Sprite("Assets/IdleFactory/Art/F004/cues/f003-badge-waiting_00.png"));
                AssignObject(serialized, "effectSprite", Sprite("Assets/IdleFactory/Art/F006/fx/f006-fx-build-dust_00.png"));
                serialized.ApplyModifiedPropertiesWithoutUndo();

                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                {
                    throw new InvalidOperationException("The scene could not be saved: " + ScenePath);
                }

                AssetDatabase.Refresh();
                Debug.Log("[F007C] scene created: " + ScenePath);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        private static UnityEngine.Object Sprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new InvalidOperationException("Sprite not found: " + path);
            }

            return sprite;
        }

        private static void AssignObject(SerializedObject target, string name, UnityEngine.Object value)
        {
            var property = target.FindProperty(name);
            if (property == null)
            {
                throw new InvalidOperationException("Serialized field not found on the rig: " + name);
            }

            if (value == null)
            {
                throw new InvalidOperationException("Reference for " + name + " is missing.");
            }

            property.objectReferenceValue = value;
        }

        /// <summary>
        /// Android development player of the spike scene for the Pixel gate: IL2CPP, ARM64, OpenGL ES 3 only (the T604 baseline configuration), profiler autoconnect off, the
        /// <c>IDLEFACTORY_DEV</c> define for this build only, a separate application id so the owner's installed game is not replaced. The Graphics API list, the default-API
        /// flag and the application identifier are restored in a <c>finally</c>, then the build exits the editor with the result.
        /// </summary>
        public static void BuildAndroidSpike()
        {
            var succeeded = false;
            var useDefaults = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android);
            var apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            var applicationId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            try
            {
                var output = ReadOutputPath();
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, SpikeApplicationId);

                // S4 (C-spike finding F9, T626): fail closed when the spike scene's DevTools component has no class in the editor domain, instead of building a player scene with a missing script.
                IdleFactory.Editor.DevSceneScriptCheck.AssertResolvable(new[] { ScenePath });

                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = output,
                    target = BuildTarget.Android,
                    options = BuildOptions.Development,
                    extraScriptingDefines = new[] { IdleFactory.Editor.PlatformBuildCommands.DevToolsDefine },
                });
                var summary = report.summary;
                Debug.Log("[F007C] Android spike build " + summary.result + ", " + summary.totalErrors + " errors, " + summary.totalWarnings + " warnings, "
                    + summary.totalSize + " bytes, " + summary.totalTime + ", output " + summary.outputPath);
                succeeded = summary.result == BuildResult.Succeeded;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, applicationId);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, apis);
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, useDefaults);
                AssetDatabase.SaveAssets();
            }

            if (!succeeded)
            {
                EditorApplication.Exit(1);
            }
        }

        private static string ReadOutputPath()
        {
            var arguments = Environment.GetCommandLineArgs();
            for (var index = 0; index < arguments.Length - 1; index++)
            {
                if (arguments[index] == OutputArgument)
                {
                    return arguments[index + 1];
                }
            }

            throw new ArgumentException("Missing required " + OutputArgument + " <path> argument.");
        }
    }
}
