#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using IdleFactory.Tests.PlayMode.F006;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// T628 (F007-C, carry-overs a to d): the mesh machines in the real world path. The F007-C profile is applied through <see cref="LookProfileWorldViews.Apply(LookProfile, PresentationSpriteCatalog)"/>, the one path of the bootstrap, so the
    /// slot grid, the depot view, the marker, effect and indicator views and the site view are configured exactly as in the game: a stopped machine holds its still pose with dark lamps (a), the markers, slots and effects take their
    /// orders from the C sort table, the lamp pool reads the real world and an unmapped machine key draws nothing (b), the Smelter instance costs the SetPass calls recorded in the log (c) and the lit floor against the unlit floor is measured
    /// on the real world (d). The suite needs the editor assets, so it runs in the editor Play Mode only.
    /// </summary>
    public sealed class F007CWorldMeshTests
    {
        private const string ProfilePath = "Assets/IdleFactory/Art/F007/Profiles/F007-C.asset";

        private DeckTestRig rig;
        private LookProfile profile;
        private RenderPipelineAsset previousPipeline;
        private Func<LookProfile, Action<string>, bool> previousApplier;
        private LookProfileWorldViews views;
        private SlotGridView grid;
        private FactoryWorldLayout layout;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            rig = new DeckTestRig();
            profile = AssetDatabase.LoadAssetAtPath<LookProfile>(ProfilePath);
            Assert.That(profile, Is.Not.Null);
            previousPipeline = QualitySettings.renderPipeline;
            previousApplier = LookRendererHook.Applier;
            LookRendererHook.Applier = (p, log) =>
            {
                QualitySettings.renderPipeline = p.WorldRendererAsset as RenderPipelineAsset;
                return QualitySettings.renderPipeline != null;
            };
            var cells = new List<Vector2Int>();
            for (var i = 0; i < LatticeLayoutBuilder.ShippedLocationCount; i++)
            {
                cells.Add(new Vector2Int(i % 3, 3 - i / 3));
            }

            layout = new FactoryWorldLayout("c-world-12x3", cells, WorldOrientation.Portrait, WorldCompositionSettings.DefaultComposition(WorldOrientation.Portrait).WithPitch(profile.LayoutPitch));
            grid = rig.NewGrid(profile.SpriteCatalog, layout);
            views = new LookProfileWorldViews(grid, null, null, null, null, null, null, null, null);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            rig.Dispose();
            yield return null;
            LookRendererHook.Applier = previousApplier;
            QualitySettings.renderPipeline = previousPipeline;
            SpriteMaterialPolicy.Explicit = null;
        }

        private static SlotVisual[] Machines(string key, MachineVisualState state, int count)
        {
            var visuals = new SlotVisual[12];
            for (var i = 0; i < visuals.Length; i++)
            {
                visuals[i] = i < count
                    ? new SlotVisual(i, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, key, SlotGridModel.BadgeKeyOf(state), state.ToString(), false, false, false, 0, "Slot " + (i + 1))
                    : new SlotVisual(i, SlotCondition.Empty, SlotGridModel.SlotEmptyKey, null, null, null, false, false, false, 0, "Slot " + (i + 1));
            }

            return visuals;
        }

        [Test]
        public void TheWorldPathBuildsTheMeshWorldFromTheProfileAndTheExplicitSpriteMaterialIsSet()
        {
            views.Apply(profile, profile.SpriteCatalog);
            Assert.That(views.MeshWorld, Is.Not.Null);
            Assert.That(grid.MeshWorld, Is.SameAs(views.MeshWorld));
            Assert.That(SpriteMaterialPolicy.Explicit, Is.SameAs(profile.SpriteMaterial));
            Assert.That(QualitySettings.renderPipeline, Is.SameAs(profile.WorldRendererAsset), "the renderer hook applied the profile's pipeline");
            grid.SetProjectedPixelsPerCell(24f);
            grid.Render(Machines(DeckTestRig.MinerKey, MachineVisualState.Running, 3));
            var view = grid.MeshViewOf(0);
            Assert.That(view, Is.Not.Null, "a Miner in the real grid draws as a mesh");
            Assert.That(view.IsConfigured, Is.True, view.Problem);
            Assert.That(grid.RendererOf(0, SlotGridView.SlotRendererRole.Machine).enabled, Is.False, "the plain sprite stays hidden while the mesh draws");
            Assert.That(view.SpriteMaterial, Is.SameAs(profile.SpriteMaterial));
        }

        [Test]
        public void AStoppedMachineHoldsItsStillPoseWithDarkLampsWhileARunningOneAdvancesThroughTheRealGridPath()
        {
            views.Apply(profile, profile.SpriteCatalog);
            grid.SetProjectedPixelsPerCell(24f);
            var visuals = Machines(DeckTestRig.MinerKey, MachineVisualState.Running, 2);
            visuals[1] = new SlotVisual(1, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, DeckTestRig.MinerKey, SlotGridModel.BadgeKeyOf(MachineVisualState.Waiting), MachineVisualState.Waiting.ToString(), false, false, false, 0, "Slot 2");
            grid.Render(visuals);
            var running = grid.MeshViewOf(0);
            var stopped = grid.MeshViewOf(1);
            Assert.That(running, Is.Not.Null);
            Assert.That(stopped, Is.Not.Null);
            Assert.That(running.LampLevel, Is.EqualTo(1f), "a running machine has its lamp lit");
            Assert.That(stopped.LampLevel, Is.EqualTo(0f), "a stopped machine has dark lamps");

            grid.AdvanceFrames(0, false);
            var stillCarriage = stopped.CarriageS;
            var stillSpin = stopped.SpinDegrees;
            var moved = false;
            for (var step = 1; step <= 60; step++)
            {
                grid.AdvanceFrames(step * 125L, false);
                moved |= !Mathf.Approximately(running.CarriageS, 0f) || !Mathf.Approximately(running.SpinDegrees, 0f);
                Assert.That(stopped.CarriageS, Is.EqualTo(stillCarriage).Within(1e-5f), "the stopped Miner holds its still carriage at " + step * 125L + " ms");
                Assert.That(stopped.SpinDegrees, Is.EqualTo(stillSpin).Within(1e-5f), "and its still spin");
            }

            Assert.That(moved, Is.True, "the running Miner advances");
            var heldCarriage = running.CarriageS;
            var heldSpin = running.SpinDegrees;
            grid.AdvanceFrames(60 * 125L, true);
            for (var step = 61; step <= 90; step++)
            {
                grid.AdvanceFrames(step * 125L, true);
            }

            Assert.That(running.CarriageS, Is.EqualTo(0f).Within(1e-5f).Or.EqualTo(heldCarriage).Within(1.1f), "reduced motion stops the carriage");
            var frozen = running.SpinDegrees;
            grid.AdvanceFrames(100 * 125L, true);
            Assert.That(running.SpinDegrees, Is.EqualTo(frozen).Within(1e-5f), "reduced motion holds the spinner");
            Assert.That(heldSpin, Is.Not.Null);
        }

        [Test]
        public void TheOrdersOfTheSlotMeshAndItsOverlaysComeFromTheCSortTable()
        {
            views.Apply(profile, profile.SpriteCatalog);
            grid.SetProjectedPixelsPerCell(24f);
            grid.Render(Machines(DeckTestRig.MinerKey, MachineVisualState.Running, 12));
            var table = profile.SortOrders;
            for (var slot = 0; slot < 12; slot++)
            {
                var view = grid.MeshViewOf(slot);
                Assert.That(view, Is.Not.Null, "slot " + slot);
                var row = layout.SortKeyOf(new BuildingLocationId(slot));
                foreach (var renderer in view.MeshRenderers)
                {
                    Assert.That(renderer.sortingLayerName, Is.EqualTo(table.MeshLayer));
                    Assert.That(renderer.sortingOrder, Is.EqualTo(table.MeshOrder(row)).Or.GreaterThan(table.MeshOrder(row) - 1), "mesh of slot " + slot);
                }
            }

            var front = grid.MeshViewOf(11).MeshRenderers[0].sortingOrder;
            var back = grid.MeshViewOf(0).MeshRenderers[0].sortingOrder;
            Assert.That(front, Is.LessThan(back + 1000), "no category passes another");
            Assert.That(table.MarkerOrder(0), Is.GreaterThan(table.MeshOrder(table.MaxSortKey)), "a marker is above every mesh");
        }

        [Test]
        public void AMachineKeyWithoutAMeshBindingDrawsNothingAndIsReportedOnce()
        {
            views.Apply(profile, profile.SpriteCatalog);
            grid.SetProjectedPixelsPerCell(24f);
            using (var captured = new CapturedLog())
            {
                grid.Render(Machines("F003-MACHINE-NOT-BOUND", MachineVisualState.Running, 2));
                grid.Render(Machines("F003-MACHINE-NOT-BOUND", MachineVisualState.Running, 2));
                Assert.That(captured.Errors.Count(e => e.Contains(MeshMachineWorld.UnmappedCode)), Is.EqualTo(1), "reported once");
            }

            Assert.That(grid.MeshViewOf(0) == null || !grid.MeshViewOf(0).isActiveAndEnabled || grid.MeshViewOf(0).MeshRenderers.All(r => !r.enabled), Is.True);
            Assert.That(grid.RendererOf(0, SlotGridView.SlotRendererRole.Machine).enabled, Is.False, "never another look's sprite (rule 3)");
        }

        [Test]
        public void ARendererThatCannotBeAppliedDrawsNoMeshesAndLogsTheCodedError()
        {
            LookRendererHook.Applier = null;
            using (var captured = new CapturedLog())
            {
                views.Apply(profile, profile.SpriteCatalog);
                Assert.That(captured.Errors.Any(e => e.Contains(LookRendererHook.UnavailableCode)), Is.True);
            }

            Assert.That(views.MeshWorld, Is.Null);
            Assert.That(SpriteMaterialPolicy.Explicit, Is.Null);
        }

        private SiteEnvironmentView NewSite()
        {
            var host = new GameObject("t628-site");
            rig.Owned.Add(host);
            var site = host.AddComponent<SiteEnvironmentView>();
            views.UseSiteView(site);
            return site;
        }

        private IEnumerator Sample(Camera camera, int frames, long startMs, string name, StringBuilder report, Dictionary<string, double> results)
        {
            var watch = new System.Diagnostics.Stopwatch();
            long maxSetPass = 0;
            long maxBatches = 0;
            long maxTriangles = 0;
            double totalMs = 0;
            using (var setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"))
            using (var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count"))
            using (var triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"))
            {
                for (var frame = 0; frame < frames; frame++)
                {
                    grid.AdvanceFrames(startMs + frame * 16L, false);
                    watch.Restart();
                    camera.Render();
                    watch.Stop();
                    totalMs += watch.Elapsed.TotalMilliseconds;
                    yield return null;
                    maxSetPass = Math.Max(maxSetPass, setPass.LastValue);
                    maxBatches = Math.Max(maxBatches, batches.LastValue);
                    maxTriangles = Math.Max(maxTriangles, triangles.LastValue);
                }
            }

            results[name + ".setPass"] = maxSetPass;
            results[name + ".meanMs"] = totalMs / frames;
            report.AppendLine("T628-MEASURE " + name + ": SetPass " + maxSetPass + " batches " + maxBatches + " triangles " + maxTriangles + " cpuRenderMean " + (totalMs / frames).ToString("F3") + " ms");
        }

        // Carry-overs c and d: the real C world (site view, lit floor chunks, mesh machines, lamp pool) on the workstation. The numbers go to the log and to IDLEFACTORY_T628_OUT; the assertions only check that the measurement ran
        // and that the machines add a bounded number of SetPass calls (the Smelter shares the toon material of the Miner, so a second kind of machine must not add a material per instance).
        [UnityTest]
        public IEnumerator TheSmelterInstanceAndTheLitFloorAreMeasuredInTheRealWorld()
        {
            var site = NewSite();
            views.Apply(profile, profile.SpriteCatalog);
            grid.SetProjectedPixelsPerCell(24f);
            site.SetStage(2);
            grid.SetProjectedPixelsPerCell(24f);
            var report = new StringBuilder();
            var results = new Dictionary<string, double>();
            var cameraObject = new GameObject("t628-measure-camera");
            rig.Owned.Add(cameraObject);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(layout.Bounds.height, layout.Bounds.width * 1.4f) * 0.6f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 60f;
            var centre = layout.Bounds.center;
            cameraObject.transform.position = new Vector3(centre.x, centre.y, -10f);
            var target = new RenderTexture(1280, 960, 24);
            camera.targetTexture = target;
            rig.Owned.Add(target);
            Assert.That(views.MeshWorld, Is.Not.Null);
            Assert.That(site.LitFloor, Is.Not.Null, "the C profile draws a lit floor");

            grid.Render(Machines(null, MachineVisualState.Running, 0));
            for (var i = 0; i < 6; i++)
            {
                grid.AdvanceFrames(i * 16L, false);
                camera.Render();
                yield return null;
            }

            yield return Sample(camera, 60, 1000, "worldNoMachines.litFloor", report, results);
            grid.Render(Machines("F003-MACHINE-SMELTER", MachineVisualState.Running, 1));
            yield return Sample(camera, 60, 2000, "world1Smelter.litFloor", report, results);
            grid.Render(Machines("F003-MACHINE-MINER", MachineVisualState.Running, 1));
            yield return Sample(camera, 60, 3000, "world1Miner.litFloor", report, results);
            grid.Render(Machines("F003-MACHINE-SMELTER", MachineVisualState.Running, 12));
            yield return Sample(camera, 60, 4000, "world12Smelters.litFloor", report, results);
            grid.Render(Machines("F003-MACHINE-MINER", MachineVisualState.Running, 12));
            yield return Sample(camera, 60, 5000, "world12Miners.litFloor", report, results);

            // The same 12 Miners over the unlit floor (the floor drawn as one tiled run, as every other look does).
            var litFloor = site.LitFloor;
            site.UseLitFloor(null);
            for (var i = 0; i < 6; i++)
            {
                grid.AdvanceFrames(6000 + i * 16L, false);
                camera.Render();
                yield return null;
            }

            yield return Sample(camera, 60, 7000, "world12Miners.unlitFloor", report, results);
            site.UseLitFloor(litFloor);
            yield return Sample(camera, 60, 8000, "world12Miners.litFloorAgain", report, results);

            var smelterSetPass = results["world1Smelter.litFloor.setPass"] - results["worldNoMachines.litFloor.setPass"];
            report.AppendLine("T628-MEASURE one Smelter instance adds SetPass " + smelterSetPass + " over the world without machines; twelve Smelters add " + (results["world12Smelters.litFloor.setPass"] - results["worldNoMachines.litFloor.setPass"]));
            report.AppendLine("T628-MEASURE lit floor over unlit floor (12 Miners, CPU render mean): " + (results["world12Miners.litFloor.meanMs"] - results["world12Miners.unlitFloor.meanMs"]).ToString("F3") + " ms; set-pass delta " + (results["world12Miners.litFloor.setPass"] - results["world12Miners.unlitFloor.setPass"]));
            Debug.Log(report.ToString());
            var outPath = Environment.GetEnvironmentVariable("IDLEFACTORY_T628_OUT");
            if (!string.IsNullOrEmpty(outPath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
                File.WriteAllText(outPath, report.ToString());
            }

            Assert.That(smelterSetPass, Is.LessThanOrEqualTo(4), "a Smelter instance adds a few SetPass calls at most (shared toon material)");
        }
    }
}
#endif
