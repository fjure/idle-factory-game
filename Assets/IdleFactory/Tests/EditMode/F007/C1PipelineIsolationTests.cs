using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace IdleFactory.Tests.EditMode.F007
{
    /// <summary>
    /// T625 (C1 feasibility spike, R06 amendment ARCH-2, OPS-5): guards on the dev-only second URP asset. <c>scripts/check-settings-noise.ps1</c> does not read pipeline assets, so this class pins the
    /// settings that the brief lists (Forward, depth and opaque texture off, MSAA, HDR and post off, no real shadows, at most 4 per-pixel lamps, SRP Batcher on) and proves that the asset is
    /// reachable from neither Graphics settings nor any quality level, so only DevTools can assign it (through <c>QualitySettings.renderPipeline</c>). It reads URP types through serialized
    /// properties so this assembly needs no URP reference. <c>RenderPipelineConfigurationTests</c> keeps guarding the shipped asset (one 2D renderer) and is not changed.
    /// </summary>
    public sealed class C1PipelineIsolationTests
    {
        private const string PipelinePath = "Assets/IdleFactory/DevTools/Rendering/F007C_UniversalURP.asset";
        private const string RendererPath = "Assets/IdleFactory/DevTools/Rendering/F007C_UniversalRenderer.asset";
        private const string ShippedPipelinePath = "Assets/IdleFactory/Rendering/IdleFactoryURP.asset";

        private static SerializedObject Pipeline()
        {
            var asset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelinePath);
            Assert.That(asset, Is.Not.Null, PipelinePath);
            Assert.That(asset.GetType().Name, Is.EqualTo("UniversalRenderPipelineAsset"));
            return new SerializedObject(asset);
        }

        [Test]
        public void TheDevPipelineHasOneForwardUniversalRendererAndTheFeatureBudgetOfTheBrief()
        {
            var pipeline = Pipeline();
            var renderers = pipeline.FindProperty("m_RendererDataList");
            Assert.That(renderers.arraySize, Is.EqualTo(1));
            var renderer = renderers.GetArrayElementAtIndex(0).objectReferenceValue;
            Assert.That(renderer, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(renderer), Is.EqualTo(RendererPath));
            Assert.That(renderer.GetType().Name, Is.EqualTo("UniversalRendererData"));

            var rendererSerialized = new SerializedObject(renderer);
            Assert.That(rendererSerialized.FindProperty("m_RenderingMode").intValue, Is.EqualTo(0), "Forward, not Forward+ or Deferred");
            Assert.That(rendererSerialized.FindProperty("m_DepthPrimingMode").intValue, Is.EqualTo(0), "no depth priming");
            Assert.That(rendererSerialized.FindProperty("postProcessData").objectReferenceValue, Is.Null, "no post-processing data: post is off");

            Assert.That(pipeline.FindProperty("m_RequireDepthTexture").boolValue, Is.False, "depth texture off");
            Assert.That(pipeline.FindProperty("m_RequireOpaqueTexture").boolValue, Is.False, "opaque texture off");
            Assert.That(pipeline.FindProperty("m_SupportsHDR").boolValue, Is.False, "HDR off");
            Assert.That(pipeline.FindProperty("m_MSAA").intValue, Is.EqualTo(1), "MSAA off");
            Assert.That(pipeline.FindProperty("m_MainLightShadowsSupported").boolValue, Is.False, "blob shadows only: no real main light shadows (owner checkpoint 1)");
            Assert.That(pipeline.FindProperty("m_AdditionalLightShadowsSupported").boolValue, Is.False, "no additional light shadows");
            Assert.That(pipeline.FindProperty("m_ShadowCascadeCount").intValue, Is.LessThanOrEqualTo(1), "at most 1 shadow cascade");
            Assert.That(pipeline.FindProperty("m_AdditionalLightsRenderingMode").intValue, Is.EqualTo(1), "additional lights per pixel");
            Assert.That(pipeline.FindProperty("m_AdditionalLightsPerObjectLimit").intValue, Is.EqualTo(4), "capped at the 4 lamps of the brief");
            Assert.That(pipeline.FindProperty("m_UseSRPBatcher").boolValue, Is.True, "SRP Batcher on");
        }

        [Test]
        public void TheDevPipelineIsReachableFromNeitherGraphicsSettingsNorAnyQualityLevel()
        {
            var dev = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelinePath);
            Assert.That(GraphicsSettings.defaultRenderPipeline, Is.Not.SameAs(dev));
            Assert.That(AssetDatabase.GetAssetPath(GraphicsSettings.defaultRenderPipeline), Is.EqualTo(ShippedPipelinePath));
            for (var level = 0; level < QualitySettings.count; level++)
            {
                Assert.That(QualitySettings.GetRenderPipelineAssetAt(level), Is.Not.SameAs(dev), "quality level " + level);
            }

            var root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ProjectSettings"));
            var guid = AssetDatabase.AssetPathToGUID(PipelinePath);
            Assert.That(guid, Is.Not.Empty);
            foreach (var file in new[] { "GraphicsSettings.asset", "QualitySettings.asset", "EditorBuildSettings.asset" })
            {
                Assert.That(File.ReadAllText(Path.Combine(root, file)), Does.Not.Contain(guid), file + " does not reference the dev pipeline");
            }
        }

        [Test]
        public void TheSpikeApplicationIdIsNotLeftInProjectSettings()
        {
            var text = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ProjectSettings", "ProjectSettings.asset")));
            Assert.That(text, Does.Not.Contain("c1spike"), "the spike application id is applied for its build only and restored");
        }
    }
}
