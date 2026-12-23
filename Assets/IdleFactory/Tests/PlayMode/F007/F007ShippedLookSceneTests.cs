#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// The look the game ships (F007-C with the R3-blob machines) in the real authored scene, started the way a release build starts it: no development look source and no
    /// development renderer switch. Writes portrait frames to <c>test-results/f007-shipped/</c> as evidence.
    /// </summary>
    [Category("F007Shipped")]
    public sealed class F007ShippedLookSceneTests
    {
        private RunSceneRun run;
        private string root;
        private System.Func<LookProfile, System.Action<string>, bool> previousApplier;

        [SetUp]
        public void SetUp()
        {
            root = RunSceneRun.NewRoot();
            run = new RunSceneRun(root, new RunSceneClock());
            previousApplier = LookRendererHook.Applier;
            LookRendererHook.Applier = null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return run.Stop();
            RunSceneRun.DeleteRoot(root);
            LookRendererHook.Applier = previousApplier;
            SpriteMaterialPolicy.Explicit = null;
        }

        private static byte[] RichContent()
        {
            var text = Encoding.UTF8.GetString(RunSceneRun.IronBytes());
            text = new Regex("\"initialUnlocks\"\\s*:\\s*\\[[^\\]]*\\]").Replace(text,
                "\"initialUnlocks\": [\"iron.ore\", \"machine.miner\", \"machine.smelter\"]", 1);
            text = new Regex("\"startingCash\"\\s*:\\s*\\d+").Replace(text, "\"startingCash\": 1000000000", 1);
            return Encoding.UTF8.GetBytes(text);
        }

        private IEnumerator Start(params string[] machines)
        {
            yield return run.Start(RichContent);
            for (var i = 0; i < 4; i++)
            {
                yield return null;
            }

            Assert.That(run.Bootstrap.IsInitialized, Is.True, run.Bootstrap.InitializationError);
            for (var i = 0; i < machines.Length; i++)
            {
                Assert.That(run.Bootstrap.RunCommands.Build(i, machines[i]).IsSuccess, Is.True, machines[i]);
            }

            for (var i = 0; i < 10; i++)
            {
                yield return null;
            }
        }

        private static void Capture(Camera camera, string name)
        {
            var target = new RenderTexture(1080, 2400, 24, RenderTextureFormat.ARGB32);
            var previousTarget = camera.targetTexture;
            var previousSize = camera.orthographicSize;
            var previousActive = RenderTexture.active;
            var halfWidth = previousSize * camera.aspect;
            camera.targetTexture = target;
            camera.orthographicSize = halfWidth * 2400f / 1080f;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1080, 2400, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1080, 2400), 0, 0);
            image.Apply();
            Directory.CreateDirectory("test-results/f007-shipped");
            File.WriteAllBytes("test-results/f007-shipped/" + name + ".png", image.EncodeToPNG());
            camera.targetTexture = previousTarget;
            camera.orthographicSize = previousSize;
            camera.ResetAspect();
            RenderTexture.active = previousActive;
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(target);
        }

        [UnityTest]
        public IEnumerator TheShippedStartDrawsTheMachinesAndTheDepotAsMeshesWithoutADevelopmentRendererSwitch()
        {
            yield return Start("machine.miner", "machine.smelter");
            var bootstrap = run.Bootstrap;
            Capture(bootstrap.FactoryCamera, "shipped-start");
            var adapter = bootstrap.SlotGrid.R3BlobAdapter;
            Assert.That(adapter, Is.Not.Null, "the shipped look draws the R3-blob machines");
            Assert.That(adapter.BoundViewOf(0), Is.Not.Null, "the Miner");
            Assert.That(adapter.BoundViewOf(1), Is.Not.Null, "the Smelter");
            Assert.That(bootstrap.SlotGrid.MeshViewOf(0), Is.Null, "the superseded C mesh is not drawn (or built) under the R3-blob machine");
            var depot = adapter.DepotView;
            Assert.That(depot, Is.Not.Null, "the 3D depot is drawn from the first frame, not only after a look switch");
            Assert.That(bootstrap.DepotLinkView.MeshDepot == null || !bootstrap.DepotLinkView.MeshDepot.GetComponentsInChildren<Renderer>().Any(r => r.enabled), Is.True, "the superseded depot is not drawn beside it");
            Assert.That(depot.GetComponentsInChildren<Renderer>().Any(r => r.enabled), Is.True);
            var keyLights = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Count(l => l.type == LightType.Directional && l.enabled);
            Assert.That(keyLights, Is.EqualTo(1), "one key light: the look's own");
            bootstrap.SlotGrid.LegacyUpgradeMarker = true; // re-applies the slots without a new render
            Assert.That(bootstrap.SlotGrid.MeshViewOf(0), Is.Null, "a re-apply draws no C mesh under the R3-blob machine");
            Assert.That(bootstrap.SlotGrid.RendererOf(0, SlotGridView.SlotRendererRole.Machine).enabled, Is.False, "nor the sprite");
        }

        private static (Vector3, Quaternion, Vector3)[] Pose(GameObject machine) =>
            machine.GetComponentsInChildren<Transform>(true).Select(part => (part.localPosition, part.localRotation, part.localScale)).ToArray();

        [UnityTest]
        public IEnumerator ARunningMachineMovesInTheLiveSceneAndAMachineWithoutInputStandsStill()
        {
            yield return Start("machine.smelter", "machine.miner");
            var grid = run.Bootstrap.SlotGrid;
            Assert.That(grid.Visuals[0].BadgeKey, Is.EqualTo(SlotGridModel.BadgeMissingInputKey), "precondition: the Smelter has no ore yet");
            Assert.That(grid.Visuals[1].BadgeKey, Is.EqualTo(SlotGridModel.BadgeRunningKey), "precondition: the Miner runs");
            var adapter = grid.R3BlobAdapter;
            adapter.AdvanceAll(0f, false);
            var stillBefore = Pose(adapter.BoundViewOf(0));
            var movingBefore = Pose(adapter.BoundViewOf(1));
            adapter.AdvanceAll(0.37f, false);
            Assert.That(Pose(adapter.BoundViewOf(1)).SequenceEqual(movingBefore), Is.False, "the running Miner moves");
            Assert.That(Pose(adapter.BoundViewOf(0)).SequenceEqual(stillBefore), Is.True, "the waiting Smelter stands still");
        }

        [UnityTest]
        public IEnumerator UpgradingAMachineToLevelTenInTheRunningGameDrawsTheNextStage()
        {
            yield return Start();
            var bootstrap = run.Bootstrap;
            var id = bootstrap.RunCommands.Build(0, "machine.miner").Value.InstanceId;
            for (var i = 0; i < 4; i++)
            {
                yield return null;
            }

            string Model() => bootstrap.SlotGrid.R3BlobAdapter.BoundViewOf(0).name.Replace("(Clone)", string.Empty);
            for (var level = 2; level <= 10; level++)
            {
                Assert.That(Model(), Is.EqualTo("F007_miner"), "below level 10");
                Assert.That(bootstrap.RunCommands.Upgrade(id).IsSuccess, Is.True, "level " + level);
                for (var i = 0; i < 4; i++)
                {
                    yield return null;
                }
            }

            Assert.That(Model(), Is.EqualTo("F007_miner_s1"));
            Assert.That(bootstrap.SlotGrid.GetComponentsInChildren<MeshMachineView>(true), Is.Empty, "no superseded machine is built and hidden");
        }

        [UnityTest]
        public IEnumerator AMachineWithoutInputShowsThePlatedIndicator()
        {
            yield return Start("machine.smelter");
            var indicators = run.Bootstrap.LookViews.IndicatorView;
            Assert.That(indicators, Is.Not.Null, "the shipped look draws the plated indicators");
            Assert.That(indicators.IndicatorRendererOf(0).enabled, Is.True, "the missing-input sign is drawn");
            Assert.That(indicators.IndicatorRendererOf(0).sprite, Is.Not.Null);
            var viewport = run.Bootstrap.FactoryCamera.WorldToViewportPoint(indicators.IndicatorRendererOf(0).transform.position);
            Assert.That(viewport.x, Is.InRange(0f, 1f));
            Assert.That(viewport.y, Is.InRange(0f, 1f));
        }

        [UnityTest]
        public IEnumerator TheStartViewShowsAllTwelveLocations()
        {
            yield return Start();
            var bootstrap = run.Bootstrap;
            Assert.That(bootstrap.FactoryCamera.GetComponent<FactoryCameraController>().Model.IsContinuous, Is.True, "the mesh look zooms continuously");
            for (var i = 0; i < 12; i++)
            {
                var rect = bootstrap.SlotGrid.WorldRectOf(i);
                var low = bootstrap.FactoryCamera.WorldToViewportPoint(new Vector3(rect.xMin, rect.yMin, 0f));
                var high = bootstrap.FactoryCamera.WorldToViewportPoint(new Vector3(rect.xMax, rect.yMax, 0f));
                Assert.That(Mathf.Min(low.x, low.y), Is.GreaterThanOrEqualTo(-0.001f), "location " + (i + 1));
                Assert.That(Mathf.Max(high.x, high.y), Is.LessThanOrEqualTo(1.001f), "location " + (i + 1));
            }
        }

        [UnityTest]
        public IEnumerator TheSiteFollowsTheFactoryLevel()
        {
            yield return Start();
            var bootstrap = run.Bootstrap;
            Assert.That(bootstrap.SiteView.HasArt, Is.True, "the site art of the shipped look");
            Assert.That(bootstrap.SiteView.Stage, Is.EqualTo(0));
            for (var level = 0; level < 2; level++)
            {
                Assert.That(bootstrap.RunCommands.UpgradeFactory().IsSuccess, Is.True);
                for (var i = 0; i < 4; i++)
                {
                    yield return null;
                }
            }

            Assert.That(bootstrap.SiteView.Stage, Is.EqualTo(1), "8 of 12 locations");
        }
    }
}
#endif
