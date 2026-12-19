using System;
using System.Collections;
using System.Linq;
using IdleFactory.DevTools.SpikeX4;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace IdleFactory.Tests.DevTools.X4
{
    /// <summary>F007-X5 rendering-cost isolation (SPIKE ONLY): each runtime knob of the X4 slice changes the state it is meant to change, and the sampling loop allocates nothing.</summary>
    [Category("X4Isolation")]
    public sealed class X4IsolationTests
    {
        private const string ProjectPipelinePath = "Assets/IdleFactory/DevTools/SpikeX4/Generated/F007X4_UniversalURP.asset";

        private static X4SliceDriver Driver => Object.FindFirstObjectByType<X4SliceDriver>();

        private static X4IsoConfig With(params string[] pairs)
        {
            var c = new X4IsoConfig();
            for (var i = 0; i < pairs.Length; i += 2)
            {
                Assert.That(c.Parse(pairs[i], pairs[i + 1]), Is.True, pairs[i] + "=" + pairs[i + 1]);
            }

            return c;
        }

        private static bool IsMachine(Renderer r) => r.transform.root.name.StartsWith("X4 miner", StringComparison.Ordinal)
            || r.transform.root.name.StartsWith("X4 smelter", StringComparison.Ordinal);

        [Test]
        public void CommandKeysParseAndUnknownKeysAreReported()
        {
            var c = With("shadows", "hard", "shadowres", "1024", "shadowdist", "30", "casters", "machines", "addlights", "2", "addlightmode", "pervertex", "normal", "off", "orm", "off",
                "lod", "1", "mat", "bakedtoon", "machines", "12", "anim", "reduced", "msaa", "4", "hdr", "on", "renderscale", "0.75", "sample", "600",
                "lights", "baked", "pools", "8", "poolgain", "1.25", "toplight", "0.5", "contact", "blob", "shadowfit", "1", "stills", "on");
            Assert.That(c.shadows, Is.EqualTo(X4IsoConfig.ShadowMode.Hard));
            Assert.That(c.machines, Is.EqualTo(12));
            Assert.That(c.sample, Is.EqualTo(600f));
            Assert.That(c.mat, Is.EqualTo(X4IsoConfig.MaterialSet.BakedToon));
            Assert.That(c.lights, Is.EqualTo(X4IsoConfig.LightSource.Baked));
            Assert.That(c.pools, Is.EqualTo(8));
            Assert.That(c.poolGain, Is.EqualTo(1.25f));
            Assert.That(c.topLight, Is.EqualTo(0.5f));
            Assert.That(c.contact, Is.EqualTo(X4IsoConfig.ContactMode.Blob));
            Assert.That(c.shadowFit && c.stills, Is.True);
            Assert.That(c.ToString(), Does.Contain("shadows=hard").And.Contain("machines=12").And.Contain("renderscale=0.75"));
            Assert.That(c.ToString(), Does.Contain("mat=bakedtoon").And.Contain("lights=baked pools=8 poolgain=1.25 toplight=0.5 contact=blob stills=on")
                .And.Contain("shadowfit=1"));
            Assert.That(c.Parse("shadow", "off"), Is.False, "typo'd key");
            Assert.That(c.Parse("machines", "13"), Is.False, "more machines than roots");
            Assert.That(c.Parse("pools", "9"), Is.False);
            Assert.That(c.Parse("pools", "3.5"), Is.False);
            Assert.That(c.Parse("poolgain", "NaN"), Is.False);
            Assert.That(c.errors, Does.Contain("unknown key 'shadow'").And.Contain("bad value '13'"));
            Assert.That(new X4IsoConfig().ToString(), Does.Contain("shadows=soft shadowres=2048 shadowdist=56").And.Contain("addlights=3"), "defaults = the as-measured soft run");
            Assert.That(new X4IsoConfig().ToString(), Does.Contain("lights=real pools=3 poolgain=1 toplight=0.3 contact=none stills=off"));
        }

        [UnityTest]
        public IEnumerator ShadowKnobsChangeLightCastersAndTheRuntimePipelineOnly()
        {
            yield return X4SliceTests.Load();
            var d = Driver;
            var asset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(ProjectPipelinePath);
            Assert.That(d.RuntimePipeline, Is.Not.Null.And.Not.SameAs(asset), "the driver changes a runtime clone");
            Assert.That(d.Sun.shadows, Is.EqualTo(LightShadows.Soft), "default = as measured");

            d.ApplyConfig(With("shadows", "off"));
            Assert.That(d.Sun.shadows, Is.EqualTo(LightShadows.None));
            Assert.That(d.Stats().shadowCasters, Is.EqualTo(0), "no shadow casters counted while the sun casts no shadow");

            d.ApplyConfig(With("shadows", "hard", "shadowres", "1024", "shadowdist", "30"));
            Assert.That(d.Sun.shadows, Is.EqualTo(LightShadows.Hard));
            Assert.That(Convert.ToInt32(d.AssetValue("m_MainLightShadowmapResolution")), Is.EqualTo(1024));
            Assert.That(Convert.ToSingle(d.AssetValue("m_ShadowDistance")), Is.EqualTo(30f));

            d.ApplyConfig(With("shadows", "soft", "casters", "machines"));
            var all = d.Styled.Where(r => r.shadowCastingMode == ShadowCastingMode.On).ToArray();
            Assert.That(all.Length, Is.GreaterThan(0));
            Assert.That(all.All(IsMachine), Is.True, "only machine renderers cast");
            Assert.That(d.Styled.Where(r => !IsMachine(r)).All(r => r.shadowCastingMode == ShadowCastingMode.Off), Is.True, "architecture does not cast");
            d.ApplyConfig(With("casters", "none"));
            Assert.That(d.Styled.All(r => r.shadowCastingMode == ShadowCastingMode.Off), Is.True);
            d.ApplyConfig(With("shadowdist", "56", "shadowres", "2048"));
            Assert.That(d.Stats().shadowCasters, Is.GreaterThan(100), "all casters back");

            var so = new SerializedObject(asset);
            Assert.That(so.FindProperty("m_ShadowDistance").floatValue, Is.EqualTo(56f), "the generated project asset is untouched");
            Assert.That(so.FindProperty("m_MainLightShadowmapResolution").intValue, Is.EqualTo(2048));
            Assert.That(d.ReflectionErrors, Is.Empty, "every URP field the knobs write exists");
        }

        [UnityTest]
        public IEnumerator AdditionalLightsPostKnobsAndMaterialVariants()
        {
            yield return X4SliceTests.Load();
            var d = Driver;
            Assert.That(d.Stats().additionalLights, Is.EqualTo(3), "default: the three pendants");
            foreach (var n in new[] { 0, 1, 2, 5 })
            {
                d.ApplyConfig(With("addlights", n.ToString()));
                Assert.That(d.AdditionalLights.Count(l => l.enabled), Is.EqualTo(n));
            }

            d.ApplyConfig(With("addlightmode", "off", "msaa", "4", "hdr", "on", "renderscale", "0.5"));
            Assert.That(Convert.ToInt32(d.AssetValue("m_AdditionalLightsRenderingMode")), Is.EqualTo(0));
            Assert.That(Convert.ToInt32(d.AssetValue("m_MSAA")), Is.EqualTo(4));
            Assert.That((bool)d.AssetValue("m_SupportsHDR"), Is.True);
            Assert.That(d.PhoneCamera.allowHDR, Is.True);
            Assert.That(Convert.ToSingle(d.AssetValue("m_RenderScale")), Is.EqualTo(0.5f));

            d.ApplyConfig(With("normal", "off"));
            Assert.That(d.Styled.All(r => r.sharedMaterial.IsKeywordEnabled("_X4_NO_NORMAL") && !r.sharedMaterial.IsKeywordEnabled("_X4_NO_ORM")), Is.True, "normal=off");
            d.ApplyConfig(With("orm", "off"));
            Assert.That(d.Styled.All(r => r.sharedMaterial.IsKeywordEnabled("_X4_NO_ORM") && !r.sharedMaterial.IsKeywordEnabled("_X4_NO_NORMAL")), Is.True, "orm=off");
            d.ApplyConfig(With("normal", "off", "orm", "off", "style", "pbr"));
            Assert.That(d.Styled.All(r => r.sharedMaterial.shader.name == "IdleFactory/Spike/X4/Pbr" && r.sharedMaterial.IsKeywordEnabled("_X4_NO_ORM")), Is.True);
            d.ApplyConfig(With("mat", "simple"));
            Assert.That(d.Styled.All(r => r.sharedMaterial.shader.name == "IdleFactory/Spike/X4/Simple" && r.sharedMaterial.shader.isSupported), Is.True);
            d.ApplyConfig(With("mat", "unlit"));
            Assert.That(d.Styled.All(r => r.sharedMaterial.shader.name == "IdleFactory/Spike/X4/Unlit" && r.sharedMaterial.shader.isSupported), Is.True);
            d.ApplyConfig(With());
            Assert.That(d.Styled.All(r => r.sharedMaterial.shader.name == "IdleFactory/Spike/X4/Soft" && !r.sharedMaterial.IsKeywordEnabled("_X4_NO_NORMAL")), Is.True, "back to full soft");
        }

        [UnityTest]
        public IEnumerator MachineCountsLayoutCameraAndLodAreExact()
        {
            yield return X4SliceTests.Load();
            var d = Driver;
            int Roots() => d.MachineRoots.Count(g => g.activeSelf);
            Assert.That(Roots(), Is.EqualTo(2));
            var tris2 = d.Stats();
            var focal2 = d.PhoneCamera.focalLength;
            d.ApplyConfig(With("machines", "6"));
            Assert.That(Roots(), Is.EqualTo(6));
            var tris6 = d.Stats();
            d.ApplyConfig(With("machines", "12"));
            Assert.That(Roots(), Is.EqualTo(12));
            var tris12 = d.Stats();
            Assert.That(tris6.trisLod0, Is.GreaterThan(tris2.trisLod0));
            Assert.That(tris12.trisLod0, Is.GreaterThan(tris6.trisLod0));
            Assert.That(tris12.activeRenderers, Is.GreaterThan(tris6.activeRenderers));
            Assert.That(d.PhoneCamera.focalLength, Is.LessThan(focal2), "the 12 machine framing is wider");
            Assert.That(d.MachineRoots.Select(g => g.transform.position).Distinct().Count(), Is.EqualTo(12), "12 distinct bays");
            d.ApplyConfig(With("machines", "6"));
            Debug.Log("X4ISO describe m6: " + d.Describe());
            d.ApplyConfig(With("machines", "12"));
            Debug.Log("X4ISO describe m12: " + d.Describe());
            Debug.Log("X4ISO counts renderers/trisLOD0/trisLOD1: m2 " + tris2.activeRenderers + "/" + tris2.trisLod0 + "/" + tris2.trisLod1 + " m6 " + tris6.activeRenderers + "/"
                + tris6.trisLod0 + "/" + tris6.trisLod1 + " m12 " + tris12.activeRenderers + "/" + tris12.trisLod0 + "/" + tris12.trisLod1);

            d.ApplyConfig(With("machines", "2"));
            Assert.That(Roots(), Is.EqualTo(2));
            Assert.That(d.PhoneCamera.focalLength, Is.EqualTo(focal2).Within(1e-3f), "back to the X3.1 default zoom");

            bool InLod(Renderer r) => r.GetComponentInParent<LODGroup>(true) != null;
            var lod0 = d.Styled.Where(r => InLod(r) && !r.name.EndsWith("_LOD1", StringComparison.Ordinal)).ToArray();
            var lod1 = d.Styled.Where(r => r.name.EndsWith("_LOD1", StringComparison.Ordinal)).ToArray();
            Assert.That(lod0.Length, Is.GreaterThan(20));
            Assert.That(lod1.Length, Is.GreaterThan(20));
            d.ApplyConfig(With("lod", "1"));
            Assert.That(lod1.All(r => r.enabled) && lod0.All(r => !r.enabled), Is.True, "lod=1: only LOD1 renderers enabled");
            Assert.That(Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None).All(g => !g.enabled), Is.True);
            Assert.That(d.Stats().trisRendered, Is.LessThan(tris2.trisRendered), "LOD1 renders fewer triangles");
            d.ApplyConfig(With("lod", "0"));
            Assert.That(lod0.All(r => r.enabled) && lod1.All(r => !r.enabled), Is.True, "lod=0: only LOD0");
            d.ApplyConfig(With());
            Assert.That(lod0.Concat(lod1).All(r => r.enabled), Is.True);
            Assert.That(Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None).All(g => g.enabled), Is.True, "auto: the LODGroups decide");
        }

        [UnityTest]
        public IEnumerator BakedLightVariantsUseTheRigAndRestoreTheAsMeasuredState()
        {
            yield return X4SliceTests.Load();
            var d = Driver;
            d.ApplyConfig(With("mat", "baked", "lights", "baked", "toplight", "0.5", "contact", "blob", "machines", "12"));
            Assert.That(d.Styled.All(r => r.sharedMaterial.shader.name == "IdleFactory/Spike/X4/Baked"
                && r.sharedMaterial.shader.isSupported && !r.sharedMaterial.IsKeywordEnabled("_X4_TOON")), Is.True);
            Assert.That(d.Styled.Where(IsMachine).Any(r => r.sharedMaterial.GetVector("_TopLight").x == 0.5f), Is.True);
            Assert.That(d.AdditionalLights.Count(l => l.enabled), Is.Zero);
            Assert.That(Convert.ToInt32(d.AssetValue("m_AdditionalLightsRenderingMode")), Is.Zero);

            var stats = d.Stats();
            Assert.That(stats.activePoolDecals, Is.EqualTo(6), "each of the three pendants lights the floor and back wall");
            Assert.That(stats.activeBlobs, Is.EqualTo(12));

            d.ApplyConfig(With("lights", "baked", "pools", "8", "machines", "2"));
            Assert.That(d.Stats().activePoolDecals, Is.EqualTo(6), "no extension lights over missing floor");
            d.ApplyConfig(With("lights", "baked", "pools", "8", "machines", "12"));
            Assert.That(d.Stats().activePoolDecals, Is.EqualTo(11));
            d.SetCompare(X4SliceDriver.Compare.SideBySide);
            Assert.That(d.Stats().activePoolDecals, Is.EqualTo(6));
            d.SetCompare(X4SliceDriver.Compare.X4);
            Assert.That(d.Stats().activePoolDecals, Is.EqualTo(11));

            d.ApplyConfig(With("mat", "bakedtoon", "lights", "baked", "pools", "0", "shadows", "hard",
                "shadowres", "1024", "casters", "machines", "shadowfit", "1", "lod", "0"));
            Assert.That(d.Styled.All(r => r.sharedMaterial.shader.name == "IdleFactory/Spike/X4/Baked"
                && r.sharedMaterial.IsKeywordEnabled("_X4_TOON")), Is.True);
            Assert.That(d.Stats().activePoolDecals, Is.Zero);
            Assert.That(d.Stats().activeBlobs, Is.Zero);
            Assert.That(d.Stats().casterDistMax, Is.GreaterThan(0f));
            var fittedDistance = Convert.ToSingle(d.AssetValue("m_ShadowDistance"));
            Assert.That(fittedDistance, Is.EqualTo(Mathf.Ceil(d.Stats().casterDistMax + 2f)).And.LessThanOrEqualTo(56f));

            d.ApplyConfig(With("mat", "baked"));
            Assert.That(d.Styled.Where(IsMachine).All(r => r.sharedMaterial.GetVector("_TopLight") == Vector4.zero), Is.True);

            d.ApplyConfig(With());
            stats = d.Stats();
            Assert.That(stats.additionalLights, Is.EqualTo(3));
            Assert.That(stats.activePoolDecals, Is.Zero);
            Assert.That(stats.activeBlobs, Is.Zero);
            Assert.That(Convert.ToSingle(d.AssetValue("m_ShadowDistance")), Is.EqualTo(56f));
            Assert.That(d.Styled.All(r => r.sharedMaterial.shader.name == "IdleFactory/Spike/X4/Soft"), Is.True);
        }

        [UnityTest]
        public IEnumerator AnimationModesAndTheSamplingLoopAllocateNothing()
        {
            yield return X4SliceTests.Load();
            var d = Driver;
            d.ApplyConfig(With("anim", "off"));
            var held = d.Movers.Select(m => m.part.localRotation).ToArray();
            d.Advance(0.9f);
            for (var i = 0; i < d.Movers.Length; i++)
            {
                Assert.That(Quaternion.Angle(held[i], d.Movers[i].part.localRotation), Is.LessThan(0.01f), "anim=off holds the t=0 pose");
            }

            d.ApplyConfig(With("anim", "reduced"));
            var before = d.Movers.Select(m => (m.part.localRotation, m.part.localScale)).ToArray();
            d.Advance(2.0f);
            var moved = d.Movers.Take(5).Select((m, i) => Quaternion.Angle(before[i].localRotation, m.part.localRotation) > 0.5f || (before[i].localScale - m.part.localScale).sqrMagnitude > 1e-5f).ToArray();
            Assert.That(moved.Count(x => x), Is.EqualTo(2), "reduced motion: one primary mover per machine runs");

            d.ApplyConfig(With("anim", "full", "warmup", "0", "sample", "100000"));
            d.StartSampling(100000f);
            d.Sample(1f, 1f / 60f);   // the first call logs the warm-up marker (allocates once)
            var t = 1f;
            var warm = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 600; i++)
            {
                t += 1f / 60f;
                d.Advance(1f / 60f);
                d.Sample(t, 1f / 60f + (i % 50 == 0 ? 0.02f : 0f));   // some frames > 25 ms and > 33 ms
            }

            var allocated = GC.GetAllocatedBytesForCurrentThread() - warm;
            Assert.That(allocated, Is.EqualTo(0), "sampling + animation allocate nothing per frame");
            Assert.That(d.SampledFrames, Is.GreaterThanOrEqualTo(601));
        }
    }
}
