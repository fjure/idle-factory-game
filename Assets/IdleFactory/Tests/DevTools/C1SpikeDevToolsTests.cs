using System.Collections;
using IdleFactory.DevTools;
using IdleFactory.Tests.PlayMode.F007;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace IdleFactory.Tests.DevTools
{
    /// <summary>T625: the dev-only pipeline switch and the sort table of the C1 spike (compiled only with <c>IDLEFACTORY_DEV</c>; run with <c>test-unity.ps1 -DevTools</c>).</summary>
    public sealed class C1SpikeDevToolsTests
    {
        private const string PipelinePath = "Assets/IdleFactory/DevTools/Rendering/F007C_UniversalURP.asset";

        [TearDown]
        public void TearDown() => DevRenderPipelineSwitch.Restore();

        [Test]
        public void TheSwitchAssignsTheDevPipelineThroughQualitySettingsAndRestoresTheShippedOne()
        {
            var shipped = QualitySettings.renderPipeline;
            var dev = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelinePath);
            Assert.That(dev, Is.Not.Null);
            Assert.That(DevRenderPipelineSwitch.Apply(dev), Is.True);
            Assert.That(QualitySettings.renderPipeline, Is.SameAs(dev));
            Assert.That(DevRenderPipelineSwitch.IsApplied, Is.True);
            Assert.That(DevRenderPipelineSwitch.Previous, Is.SameAs(shipped));
            DevRenderPipelineSwitch.Restore();
            Assert.That(QualitySettings.renderPipeline, Is.SameAs(shipped));
            Assert.That(DevRenderPipelineSwitch.IsApplied, Is.False);
        }

        [Test]
        public void ANullAssetChangesNothing()
        {
            var shipped = QualitySettings.renderPipeline;
            Assert.That(DevRenderPipelineSwitch.Apply(null), Is.False);
            Assert.That(QualitySettings.renderPipeline, Is.SameAs(shipped));
            DevRenderPipelineSwitch.Restore();
            Assert.That(QualitySettings.renderPipeline, Is.SameAs(shipped));
        }

        [Test]
        public void TheProfileSortTableOfCIsTheSpikeTableAsProfileData()
        {
            // T626 (F2): the spike's C1SortTable became data of the F007-C profile (SortOrderTable); the numbers must stay equal, or the order tests of the spike no longer describe the profile.
            var table = IdleFactory.Unity.Presentation.Look.SortOrderTable.ForPrototypeC();
            Assert.That(table.MeshLayer, Is.EqualTo(C1SortTable.MeshLayer));
            Assert.That(table.OverlayLayer, Is.EqualTo(C1SortTable.OverlayLayer));
            Assert.That(table.BlobOrder, Is.EqualTo(C1SortTable.BlobOrder));
            Assert.That(table.RowStride, Is.EqualTo(C1SortTable.RowStride));
            for (var key = 0; key < 12; key++)
            {
                Assert.That(table.MeshOrder(key), Is.EqualTo(C1SortTable.MeshOrder(key)), "mesh " + key);
                Assert.That(table.InterleaveOrder(key), Is.EqualTo(C1SortTable.InterleaveOrder(key)), "interleave " + key);
                Assert.That(table.MarkerOrder(key), Is.EqualTo(C1SortTable.MarkerOrder(key)), "marker " + key);
                Assert.That(table.EffectOrder(key), Is.EqualTo(C1SortTable.EffectOrder(key)), "effect " + key);
                Assert.That(table.FrameOrder(key), Is.EqualTo(C1SortTable.FrameOrder(key)), "frame " + key);
                Assert.That(table.IndicatorOrder(key), Is.EqualTo(C1SortTable.IndicatorOrder(key)), "indicator " + key);
            }
        }

        [Test]
        public void TheSortTableMatchesTheCopyInC1SortingTests()
        {
            Assert.That(C1SortTable.FloorBaseLayer, Is.EqualTo(C1SortingTests.FloorBaseLayer));
            Assert.That(C1SortTable.MeshLayer, Is.EqualTo(C1SortingTests.MeshLayer));
            Assert.That(C1SortTable.OverlayLayer, Is.EqualTo(C1SortingTests.OverlayLayer));
            Assert.That(C1SortTable.FloorOrder, Is.EqualTo(C1SortingTests.FloorOrder));
            Assert.That(C1SortTable.BlobOrder, Is.EqualTo(C1SortingTests.BlobOrder));
            Assert.That(C1SortTable.MeshOrderBase, Is.EqualTo(C1SortingTests.MeshOrderBase));
            Assert.That(C1SortTable.MarkerOrderBase, Is.EqualTo(C1SortingTests.MarkerOrderBase));
            Assert.That(C1SortTable.EffectOrderBase, Is.EqualTo(C1SortingTests.EffectOrderBase));
            Assert.That(C1SortTable.FrameOrderBase, Is.EqualTo(C1SortingTests.FrameOrderBase));
            Assert.That(C1SortTable.IndicatorOrderBase, Is.EqualTo(C1SortingTests.IndicatorOrderBase));
            Assert.That(C1SortTable.RowStride, Is.EqualTo(C1SortingTests.RowStride));
            // The row sort key is 0 .. RowCount - 1 (0 to 3 for the 4 x 3 portrait lattice); 12 keys leave room for a taller lattice.
            for (var key = 0; key < 12; key++)
            {
                Assert.That(C1SortTable.MeshOrder(key), Is.EqualTo(C1SortingTests.MeshOrder(key)));
                Assert.That(C1SortTable.InterleaveOrder(key), Is.EqualTo(C1SortingTests.InterleaveOrder(key)));
                Assert.That(C1SortTable.InterleaveOrder(key), Is.GreaterThan(C1SortTable.MeshOrder(key)).And.LessThan(C1SortTable.MeshOrder(key + 1)), "a free order between two rows");
                // Category-major: the highest order of a lower category stays below the lowest of the next one.
                Assert.That(C1SortTable.MeshOrder(key + 1), Is.LessThan(C1SortTable.MarkerOrder(0)));
                Assert.That(C1SortTable.MarkerOrder(key), Is.LessThan(C1SortTable.EffectOrder(0)));
                Assert.That(C1SortTable.EffectOrder(key), Is.LessThan(C1SortTable.FrameOrder(0)));
                Assert.That(C1SortTable.FrameOrder(key), Is.LessThan(C1SortTable.IndicatorOrder(0)));
            }
        }

        [Test]
        public void TheMachineMeshStaysWithinTheBriefBudget()
        {
            var mesh = F007CSpikeMachineMesh.Build(1.6f);
            Assert.That(mesh.triangles.Length / 3, Is.LessThanOrEqualTo(3000));
            Assert.That(mesh.colors32.Length, Is.EqualTo(mesh.vertexCount));
            Object.DestroyImmediate(mesh);
        }

        private const string ScenePath = "Assets/IdleFactory/DevTools/Scenes/F007CSpike.unity";

        [UnityTest]
        public IEnumerator TheSpikeSceneBuildsAndRendersEveryPixelGateVariant(
            [Values("2d-unlit", "uni-b-unlit", "uni-b-lit", "uni-a-unlit")] string variant)
        {
            var parts = variant.Split('-');
            var options = new F007CSpikeOptions
            {
                Pipeline = parts[0] == "2d" ? "2d" : "universal",
                Route = parts[0] == "uni" ? parts[1] : "b",
                Floor = parts[parts.Length - 1],
                StatsSeconds = 0f,
            };
            F007CSpikeRig.OptionsOverride = options;
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                yield return null;
                var rig = Object.FindFirstObjectByType<F007CSpikeRig>();
                Assert.That(rig, Is.Not.Null, "the scene carries the rig");
                Assert.That(DevRenderPipelineSwitch.IsApplied, Is.EqualTo(options.Pipeline == "universal"), "the dev pipeline is assigned before the first frame only for the Universal variants");
                var meshes = rig.GetComponentsInChildren<MeshRenderer>();
                Assert.That(meshes.Length, Is.EqualTo(options.Pipeline == "universal" ? 1 : 0), "one machine mesh under the Universal renderer, none under the 2D control");
                if (meshes.Length == 1)
                {
                    Assert.That(meshes[0].sharedMaterial.renderQueue, Is.EqualTo(options.Route == "a" ? (int)RenderQueue.Geometry : (int)RenderQueue.Transparent));
                    Assert.That(rig.GetComponentsInChildren<Light>().Length, Is.EqualTo(5), "the key light and the 4 lamps");
                }

                Assert.That(rig.GetComponentsInChildren<SpriteRenderer>().Length, Is.GreaterThanOrEqualTo(90), "floor tiles, blob and the four overlays");

                var target = new RenderTexture(540, 1205, 24);
                rig.WorldCamera.targetTexture = target;
                yield return null;
                yield return null;
                var previous = RenderTexture.active;
                RenderTexture.active = target;
                var read = new Texture2D(540, 1205, TextureFormat.RGBA32, false);
                read.ReadPixels(new Rect(0, 0, 540, 1205), 0, 0);
                RenderTexture.active = previous;
                var lit = 0;
                for (var y = 0; y < 1205; y += 15)
                {
                    for (var x = 0; x < 540; x += 15)
                    {
                        var pixel = read.GetPixel(x, y);
                        if (pixel.r + pixel.g + pixel.b > 0.12f)
                        {
                            lit++;
                        }
                    }
                }

                var shots = System.Environment.GetEnvironmentVariable("IDLEFACTORY_C1_SHOTS");
                if (!string.IsNullOrEmpty(shots))
                {
                    System.IO.Directory.CreateDirectory(shots);
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(shots, variant + ".png"), read.EncodeToPNG());
                }

                var samples = (1205 / 15 + 1) * (540 / 15 + 1);
                Assert.That(lit, Is.GreaterThan(samples / 5), "the spike frame is not black (" + lit + " of " + samples + " samples lit)");
                rig.WorldCamera.targetTexture = null;
                target.Release();
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(read);
            }
            finally
            {
                F007CSpikeRig.OptionsOverride = null;
            }
        }

        [Test]
        public void TheOptionsParseTheCommandLineAndClampTheLamps()
        {
            var options = F007CSpikeOptions.Parse(new[] { "-f007c-floor", "LIT", "-f007c-route", "a", "-f007c-lamps", "9", "-f007c-pipeline", "2d" }, null);
            Assert.That(options.Floor, Is.EqualTo("lit"));
            Assert.That(options.Route, Is.EqualTo("a"));
            Assert.That(options.Lamps, Is.EqualTo(4), "never more than the 4 lamps of the brief");
            Assert.That(options.Pipeline, Is.EqualTo("2d"));
        }
    }
}
