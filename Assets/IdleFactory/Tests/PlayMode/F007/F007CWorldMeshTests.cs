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
            profile.SpriteCatalog.UseRequirementTable(profile.RequirementTable);
            Assert.That(profile.SpriteCatalog.Validate(), Is.True, profile.SpriteCatalog.Error);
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
            // Reduced motion is switched on at 60 x 125 ms: the pose of that frame is the held pose, and it must not change for the next 30 steps.
            grid.AdvanceFrames(60 * 125L, true);
            var reducedCarriage = running.CarriageS;
            var reducedSpin = running.SpinDegrees;
            for (var step = 61; step <= 90; step++)
            {
                grid.AdvanceFrames(step * 125L, true);
                Assert.That(running.CarriageS, Is.EqualTo(reducedCarriage).Within(1e-5f), "reduced motion holds the carriage at " + step * 125L + " ms");
                Assert.That(running.SpinDegrees, Is.EqualTo(reducedSpin).Within(1e-5f), "and the spinner");
            }
        }

        [Test]
        public void TheOrdersOfTheSlotMeshAndItsOverlaysAreTheExactValuesOfTheCSortTable()
        {
            views.Apply(profile, profile.SpriteCatalog);
            grid.SetProjectedPixelsPerCell(24f);
            var visuals = Machines(DeckTestRig.MinerKey, MachineVisualState.Running, 12);
            visuals[4] = new SlotVisual(4, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, DeckTestRig.MinerKey, SlotGridModel.BadgeKeyOf(MachineVisualState.Running), "Running", false, true, false, 0, "Slot 5");
            grid.Render(visuals);
            var table = profile.SortOrders;
            Assert.That(table.FirstProblem(), Is.Null);
            for (var slot = 0; slot < 12; slot++)
            {
                var view = grid.MeshViewOf(slot);
                Assert.That(view, Is.Not.Null, "slot " + slot);
                var row = layout.SortKeyOf(new BuildingLocationId(slot));
                foreach (var renderer in view.MeshRenderers)
                {
                    Assert.That(renderer.sortingLayerName, Is.EqualTo(table.MeshLayer));
                    Assert.That(renderer.sortingOrder, Is.EqualTo(table.MeshOrder(row)), "mesh of slot " + slot);
                }

                Assert.That(view.BlobRenderer.sortingOrder, Is.EqualTo(table.BlobOrder), "blob of slot " + slot);
                var label = grid.RendererOf(slot, SlotGridView.SlotRendererRole.Label);
                Assert.That(label.sortingLayerName, Is.EqualTo(table.OverlayLayer));
                Assert.That(label.sortingOrder, Is.EqualTo(table.MarkerOrder(row)), "label of slot " + slot);
                Assert.That(grid.RendererOf(slot, SlotGridView.SlotRendererRole.Badge).sortingOrder, Is.EqualTo(table.MarkerOrder(row) + 3));
                Assert.That(grid.RendererOf(slot, SlotGridView.SlotRendererRole.Frame).sortingOrder, Is.EqualTo(table.FrameOrder(row)), "frame of slot " + slot);
                Assert.That(grid.RendererOf(slot, SlotGridView.SlotRendererRole.UpgradeMarker).sortingOrder, Is.EqualTo(table.IndicatorOrder(row)), "upgrade marker of slot " + slot);
            }

            Assert.That(table.BlobOrder, Is.LessThan(table.MeshOrder(0)));
            Assert.That(table.MeshOrder(table.MaxSortKey), Is.LessThan(table.MarkerOrder(0)), "a marker is above every mesh");
            Assert.That(table.MarkerOrder(table.MaxSortKey) + 3, Is.LessThan(table.EffectOrder(0)));
            Assert.That(table.EffectOrder(table.MaxSortKey) + 1, Is.LessThan(table.FrameOrder(0)));
            Assert.That(table.FrameOrder(table.MaxSortKey), Is.LessThan(table.IndicatorOrder(0)));
            Assert.That(table.RowStride, Is.GreaterThanOrEqualTo(4), "the +1 to +3 offsets of markers and the +1 of a pop effect stay inside a row band");
        }

        private Texture2D ReadTarget(Camera camera, RenderTexture target)
        {
            camera.Render();
            var texture = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false, false);
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
            texture.Apply(false);
            RenderTexture.active = previous;
            rig.Owned.Add(texture);
            return texture;
        }

        private (Camera camera, RenderTexture target) ProbeCamera(Vector2 centre, float size)
        {
            var cameraObject = new GameObject("t628-probe-camera");
            rig.Owned.Add(cameraObject);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = size;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.07f, 0.09f, 0.15f, 1f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 60f;
            camera.allowMSAA = false;
            camera.allowHDR = false;
            var target = new RenderTexture(640, 480, 24);
            camera.targetTexture = target;
            rig.Owned.Add(target);
            cameraObject.transform.position = new Vector3(centre.x, centre.y, -10f);
            return (camera, target);
        }

        // R2: every pooled site renderer has unit scale after a Refresh that re-uses the pool and switches the draw mode between tiled, sliced and simple, across stage and finish-tier changes.
        [UnityTest]
        public IEnumerator EveryPooledSiteRendererHasUnitScaleAfterRefreshesThatSwitchTheDrawMode()
        {
            var site = NewSite();
            views.Apply(profile, profile.SpriteCatalog);
            grid.SetProjectedPixelsPerCell(30f);
            var seen = new HashSet<SpriteDrawMode>();
            foreach (var (stage, tier) in new[] { (2, 0), (0, 0), (1, 1), (2, 3), (0, 2), (2, 1), (1, 0) })
            {
                site.SetStage(stage);
                site.SetFinishTier(tier);
                yield return null;
                // The floor chunks alone are fitted to the deck. Together they cover it without a gap: each reaches a little under its neighbours (never more than LargestOverlap), so no hairline shows.
                const float LargestOverlap = 0.04f;
                profile.SpriteCatalog.TryGetEntry(profile.SiteArt.Floor.Key, out var floorEntry);
                var floor = site.Plan.Of(SiteElementKind.Floor).Single().Rect;
                var chunks = site.Renderers.Where(r => r.enabled && r.sprite == floorEntry.Sprite).ToArray();
                Assert.That(chunks, Is.Not.Empty);
                var boxes = chunks.Select(r => (Centre: (Vector2)r.transform.localPosition, Size: new Vector2(r.size.x * r.transform.localScale.x, r.size.y * r.transform.localScale.y))).ToArray();
                Assert.That(boxes.Select(b => (Mathf.RoundToInt(b.Centre.x * 100f), Mathf.RoundToInt(b.Centre.y * 100f))).Distinct().Count(), Is.EqualTo(boxes.Length), "no chunk is drawn twice");
                foreach (var axis in new[] { 0, 1 })
                {
                    var lines = boxes.GroupBy(b => Mathf.RoundToInt(b.Centre[axis] * 100f)).OrderBy(g => g.Key).ToArray();
                    Assert.That(lines.Select(g => g.Count()).Distinct().Count(), Is.EqualTo(1), "the chunks form a full grid, axis " + axis);
                    Assert.That(lines.All(g => g.Max(b => b.Size[axis]) - g.Min(b => b.Size[axis]) < 1e-3f), Is.True, "chunks of one line are equally wide, axis " + axis);
                    var edge = floor.min[axis];
                    var leastOverlap = -1e-3f;
                    foreach (var line in lines)
                    {
                        var low = line.First().Centre[axis] - line.First().Size[axis] * 0.5f;
                        Assert.That(edge - low, Is.InRange(leastOverlap, LargestOverlap), "no gap and no wide overlap at stage " + stage + ", axis " + axis + ", " + edge);
                        edge = low + line.First().Size[axis];
                        leastOverlap = 0.02f; // between two chunks the overlap is what hides the hairline
                    }

                    Assert.That(edge - floor.max[axis], Is.InRange(-1e-3f, LargestOverlap), "the last chunk ends on the deck edge at stage " + stage + ", axis " + axis);
                }

                foreach (var chunk in chunks)
                {
                    Assert.That(Vector3.Distance(chunk.transform.localScale, chunks[0].transform.localScale), Is.LessThan(0.02f), "one factor for all chunks, apart from the overlap");
                    Assert.That(chunk.transform.localScale.x, Is.EqualTo(1f).Within(0.12f));
                    Assert.That(chunk.transform.localScale.y, Is.EqualTo(1f).Within(0.12f));
                }

                foreach (var r in site.Renderers)
                {
                    if (!chunks.Contains(r))
                    {
                        Assert.That(r.transform.localScale, Is.EqualTo(Vector3.one), r.name + " at stage " + stage + " tier " + tier);
                    }

                    if (r.enabled)
                    {
                        seen.Add(r.drawMode);
                    }
                }
            }

            Assert.That(seen.Contains(SpriteDrawMode.Tiled) && seen.Contains(SpriteDrawMode.Simple) && seen.Contains(SpriteDrawMode.Sliced), Is.True, "the pool really switched between the three draw modes");
        }

        // R2 probe: what Unity itself does to the transform scale when a pooled renderer switches draw mode and size (logged; the view resets the scale after its setters either way).
        [Test]
        public void TheProbeLogsWhatTheSpriteRendererSettersDoToTheTransformScale()
        {
            var go = new GameObject("t628-scale-probe");
            rig.Owned.Add(go);
            var r = go.AddComponent<SpriteRenderer>();
            profile.SpriteCatalog.TryGetEntry(profile.SiteArt.Floor.Key, out var floor);
            profile.SpriteCatalog.TryGetEntry(profile.SiteArt.SkyBand.Key, out var band);
            var log = new StringBuilder();
            void Step(string what) => log.Append(what).Append(" -> ").Append(go.transform.localScale.ToString("F3")).Append("; ");
            r.sprite = band.Sprite; Step("sprite band");
            r.drawMode = SpriteDrawMode.Sliced; Step("Sliced");
            r.size = new Vector2(30f, 9f); Step("size 30x9");
            r.sprite = floor.Sprite; Step("sprite floor");
            r.drawMode = SpriteDrawMode.Tiled; Step("Tiled");
            r.size = new Vector2(5.83f, 4.5f); Step("size 5.83x4.5");
            r.drawMode = SpriteDrawMode.Simple; Step("Simple");
            r.sprite = band.Sprite; Step("sprite band");
            r.drawMode = SpriteDrawMode.Tiled; Step("Tiled");
            r.size = new Vector2(5.83f, 4.5f); Step("size");
            Debug.Log("T628-MEASURE renderer setter probe: " + log);
        }

        // R1: the sky has no line at a tile join. The window runs from the band up through the zenith/band join (the skyline stays below it). A sky pixel may differ from the mean of its vertical neighbours two pixels away
        // only by the curvature of the gradient (the cross-join difference minus the slope, as in the chunk test), and from its horizontal neighbour not at all (the sky is horizontally constant).
        [UnityTest]
        public IEnumerator TheSkyHasNoLineAtTheTileJoinsAndTheZenithBandJoin()
        {
            var site = NewSite();
            views.Apply(profile, profile.SpriteCatalog);
            site.SetStage(2);
            grid.SetProjectedPixelsPerCell(30f);
            var deck = site.Plan.Deck;
            var zenith = site.Plan.Elements.First(e => e.Kind == SiteElementKind.SkyZenith);
            var centre = new Vector2(deck.center.x, zenith.Rect.yMin + 2f);
            var (camera, target) = ProbeCamera(centre, 3.2f);
            yield return null;
            var shot = ReadTarget(camera, target);
            float C(int x, int y, int ch) { var c = shot.GetPixel(x, y); return (ch == 0 ? c.r : ch == 1 ? c.g : c.b) * 255f; }
            var worstH = 0f;
            var worstV = 0f;
            var where = string.Empty;
            var joinRow = Mathf.RoundToInt(camera.WorldToScreenPoint(new Vector3(centre.x, zenith.Rect.yMin, 0f)).y);
            for (var y = 4; y < 476; y++)
            {
                for (var x = 20; x < 620; x++)
                {
                    for (var ch = 0; ch < 3; ch++)
                    {
                        worstH = Mathf.Max(worstH, Mathf.Abs(C(x, y, ch) - C(x + 1, y, ch)));
                        var kink = Mathf.Abs(C(x, y, ch) - 0.5f * (C(x, y - 2, ch) + C(x, y + 2, ch)));
                        if (kink > worstV) { worstV = kink; where = x + "," + y; }
                    }
                }
            }

            Debug.Log("T628-MEASURE sky: max horizontal step " + worstH.ToString("F2") + ", max vertical kink " + worstV.ToString("F2") + " at " + where + " (zenith/band join row " + joinRow + ")");
            Assert.That(worstH, Is.LessThanOrEqualTo(2f), "no vertical line in the sky");
            Assert.That(worstV, Is.LessThanOrEqualTo(2f), "no horizontal line in the sky (tile join or the zenith/band join) at " + where);
        }

        private static bool Differs(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) > 6;

        [UnityTest]
        public IEnumerator PixelProbeTheDrawOrderOnTheRealWorldIsFloorThenMeshThenMarkerAndFrame()
        {
            var site = NewSite();
            views.Apply(profile, profile.SpriteCatalog);
            site.SetStage(1);
            grid.SetProjectedPixelsPerCell(60f);
            var visuals = Machines(DeckTestRig.MinerKey, MachineVisualState.Running, 12);
            visuals[4] = new SlotVisual(4, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, DeckTestRig.MinerKey, SlotGridModel.BadgeKeyOf(MachineVisualState.Running), "Running", false, true, true, 0, "Slot 5");
            grid.Render(visuals);
            // T650: the key light and the ambient come from the look (MeshLookLighting), not from the test.
            var view = grid.MeshViewOf(4);
            var rect = view.WorldRect;
            var (camera, target) = ProbeCamera(rect.center, 3.2f);
            for (var i = 0; i < 4; i++)
            {
                grid.AdvanceFrames(1000 + i * 125L, false);
                yield return null;
            }

            Vector2Int Screen(Vector2 world)
            {
                var p = camera.WorldToScreenPoint(new Vector3(world.x, world.y, 0f));
                return new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y));
            }

            var body = Screen(rect.center);
            var frameRenderer = grid.RendererOf(4, SlotGridView.SlotRendererRole.Frame);
            Assert.That(frameRenderer.enabled, Is.True, "the selected slot shows its frame");
            var frameBounds = frameRenderer.bounds;
            var framePoint = Screen(new Vector2(frameBounds.min.x + 0.04f, frameBounds.center.y));

            // 1. everything on
            var all = ReadTarget(camera, target);
            // 2. floor only: the meshes and the frame hidden
            view.SetVisible(false);
            frameRenderer.enabled = false;
            var floorOnly = ReadTarget(camera, target);
            Assert.That(Differs(all.GetPixel(body.x, body.y), floorOnly.GetPixel(body.x, body.y)), Is.True, "the mesh draws above the floor at the body of the machine");
            // 3. mesh without the frame: the frame pixel on the plate edge differs from the mesh-only image
            view.SetVisible(true);
            var meshOnly = ReadTarget(camera, target);
            frameRenderer.enabled = true;
            var withFrame = ReadTarget(camera, target);
            Assert.That(Differs(withFrame.GetPixel(framePoint.x, framePoint.y), meshOnly.GetPixel(framePoint.x, framePoint.y)), Is.True, "the frame draws above the floor and the mesh at the edge of the plate");
            // 4. at the body the mesh covers the frame renderer's own area when the frame is a plain rim: with the frame the body pixel must equal the mesh-only pixel (the mesh is not under the frame sprite interior)
            Assert.That(Differs(all.GetPixel(body.x, body.y), meshOnly.GetPixel(body.x, body.y)), Is.False, "the frame rim does not paint over the body of the machine");
            // 5. the label (marker category) above the mesh: hide the label and compare in its box when it is drawn
            var label = grid.RendererOf(4, SlotGridView.SlotRendererRole.Label);
            if (label.enabled && label.sprite != null)
            {
                var c = Screen(label.bounds.center);
                var withLabel = ReadTarget(camera, target);
                label.enabled = false;
                var noLabel = ReadTarget(camera, target);
                label.enabled = true;
                Assert.That(Differs(withLabel.GetPixel(c.x, c.y), noLabel.GetPixel(c.x, c.y)), Is.True, "the label draws above everything below the marker band");
            }
        }

        [UnityTest]
        public IEnumerator AfterAFrameOnlyTheLampPoolOfTheLiveWorldRemains()
        {
            views.Apply(profile, profile.SpriteCatalog);
            grid.SetProjectedPixelsPerCell(24f);
            for (var i = 0; i < 3; i++)
            {
                views.Apply(profile, profile.SpriteCatalog);
                grid.Render(Machines(DeckTestRig.MinerKey, MachineVisualState.Running, 4));
                grid.AdvanceFrames(1000 + i, false);
                yield return null;
            }

            Assert.That(grid.GetComponentsInChildren<LampPool>(true).Length, Is.EqualTo(1));
        }

        // T685: the wide soft patches of the bare floor are soft. A wave computed in half drew hard, jagged patches (49 of 255 from one pixel to the next) with the shaders of the
        // Android target, and none with those of the Windows target. Two pixels next to each other differ only by the slow wave and the fine grain of the art.
        [UnityTest]
        public IEnumerator TheBareFloorHasNoHardEdges()
        {
            var site = NewSite();
            views.Apply(profile, profile.SpriteCatalog);
            site.SetStage(0);
            grid.SetProjectedPixelsPerCell(60f);
            var deck = layout.DeckBounds;
            var (camera, target) = ProbeCamera(deck.center, 7.2f);
            yield return null;
            var shot = ReadTarget(camera, target);
            var from = camera.WorldToScreenPoint(new Vector3(deck.min.x, deck.min.y, 0f));
            var to = camera.WorldToScreenPoint(new Vector3(deck.max.x, deck.max.y, 0f));
            var pixels = shot.GetPixels32();
            float Lum(int x, int y) { var c = pixels[y * shot.width + x]; return 0.299f * c.r + 0.587f * c.g + 0.114f * c.b; }
            var worst = 0f;
            var where = string.Empty;
            var count = 0;
            for (var y = Mathf.Max(4, Mathf.CeilToInt(from.y) + 4); y < Mathf.Min(shot.height - 4, Mathf.FloorToInt(to.y) - 4); y++)
            {
                for (var x = Mathf.Max(4, Mathf.CeilToInt(from.x) + 4); x < Mathf.Min(shot.width - 4, Mathf.FloorToInt(to.x) - 4); x++)
                {
                    count++;
                    var step = Mathf.Max(Mathf.Abs(Lum(x, y) - Lum(x + 1, y)), Mathf.Abs(Lum(x, y) - Lum(x, y + 1)));
                    if (step > worst) { worst = step; where = x + "," + y; }
                }
            }

            Debug.Log("T685-MEASURE floor: " + count + " pixels, max step between neighbours " + worst.ToString("F2") + " at " + where);
            Assert.That(count, Is.GreaterThan(50000), "the probe looks at the floor");
            // Measured: 2.9 with the Windows target. The Android target has its own limit, because its compressed tiles show a thin seam (7.5) that is older than the wave.
#if UNITY_ANDROID
            const float Limit = 10f;
#else
            const float Limit = 6f;
#endif
            Assert.That(worst, Is.LessThanOrEqualTo(Limit), "no hard edge in the bare floor at " + where);
        }

        // M2: the lamp light on the floor is continuous across every chunk boundary. The lit world and the same world with every chunk forced to the key variant are rendered; their difference is the lamp
        // light alone (the machines and the rest cancel), and it must not step across a chunk edge.
        [UnityTest]
        public IEnumerator TheLampLightOnTheFloorHasNoStepAcrossAChunkBoundary()
        {
            var site = NewSite();
            views.Apply(profile, profile.SpriteCatalog);
            site.SetStage(0);
            grid.SetProjectedPixelsPerCell(60f);
            var (camera, target) = ProbeCamera(layout.DeckBounds.center, 7.2f);
            // T650: the bare floor is lit by the key light the look owns (MeshLookLighting); the test adds none.
            var bare = ReadTarget(camera, target);
            var visuals = Machines(DeckTestRig.MinerKey, MachineVisualState.Running, 12);
            visuals[4] = new SlotVisual(4, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, DeckTestRig.MinerKey, SlotGridModel.BadgeKeyOf(MachineVisualState.Running), "Running", false, true, false, 0, "Slot 5");
            grid.Render(visuals);
            var chunks = site.LitFloor;
            Assert.That(chunks, Is.Not.Null);
            for (var i = 0; i < 10; i++)
            {
                grid.AdvanceFrames(1000 + i * 125L, false);
                yield return null;
            }

            var lit = ReadTarget(camera, target);
            var litMaterials = chunks.Chunks.Select(c => c.sharedMaterial).ToArray();
            Assert.That(chunks.LampChunkCount, Is.GreaterThan(0), "a lamp reaches at least one chunk");
            foreach (var chunk in chunks.Chunks)
            {
                chunk.sharedMaterial = chunks.Key;
            }

            var keyOnly = ReadTarget(camera, target);
            for (var i = 0; i < litMaterials.Length; i++)
            {
                chunks.Chunks[i].sharedMaterial = litMaterials[i];
            }

            float Lum(Color32 c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
            float Diff(int x, int y) => Lum(lit.GetPixel(x, y)) - Lum(keyOnly.GetPixel(x, y));
            // A pixel a machine plate or mesh covers (the key-only image differs from the bare floor) says nothing about the floor: a plate edge that falls on a chunk edge is not a lamp step.
            // The jump of the lamp light across an edge beyond the slope of the falloff on both sides: the cross-edge difference minus the mean of the two same-side differences. A smooth falloff gives about 0, a variant step gives its height.
            float Kink(float far0, float near0, float near1, float far1) => Mathf.Abs((near1 - near0) - 0.5f * ((near0 - far0) + (far1 - near1)));

            bool Covered(int x, int y)
            {
                for (var dy = -2; dy <= 2; dy++)
                {
                    for (var dx = -2; dx <= 2; dx++)
                    {
                        if (Differs(bare.GetPixel(x + dx, y + dy), keyOnly.GetPixel(x + dx, y + dy)))
                        {
                            return true;
                        }
                    }
                }

                return false;
            }

            var worst = 0f;
            var where = string.Empty;
            foreach (var chunk in chunks.Chunks)
            {
                var b = chunk.bounds;
                foreach (var (edgeX, horizontal) in new[] { (b.min.x, false), (b.max.x, false), (b.min.y, true), (b.max.y, true) })
                {
                    var sA = camera.WorldToScreenPoint(horizontal ? new Vector3(b.center.x, edgeX, 0f) : new Vector3(edgeX, b.center.y, 0f));
                    var steps = 40;
                    for (var i = 0; i < steps; i++)
                    {
                        var t = (i + 0.5f) / steps;
                        int px, py;
                        if (horizontal)
                        {
                            var x = camera.WorldToScreenPoint(new Vector3(Mathf.Lerp(b.min.x, b.max.x, t), edgeX, 0f));
                            px = Mathf.RoundToInt(x.x);
                            py = Mathf.RoundToInt(x.y);
                            if (px < 10 || px >= 630 || py < 10 || py >= 470) continue;
                            if (Covered(px, py + 2) || Covered(px, py - 2) || Covered(px, py + 6) || Covered(px, py - 6)) continue;
                            var step = Kink(Diff(px, py - 6), Diff(px, py - 2), Diff(px, py + 2), Diff(px, py + 6));
                            if (step > worst) { worst = step; where = chunk.name + " h " + px + "," + py; }
                        }
                        else
                        {
                            var x = camera.WorldToScreenPoint(new Vector3(edgeX, Mathf.Lerp(b.min.y, b.max.y, t), 0f));
                            px = Mathf.RoundToInt(x.x);
                            py = Mathf.RoundToInt(x.y);
                            if (px < 10 || px >= 630 || py < 10 || py >= 470) continue;
                            if (Covered(px + 2, py) || Covered(px - 2, py) || Covered(px + 6, py) || Covered(px - 6, py)) continue;
                            var step = Kink(Diff(px - 6, py), Diff(px - 2, py), Diff(px + 2, py), Diff(px + 6, py));
                            if (step > worst) { worst = step; where = chunk.name + " v " + px + "," + py; }
                        }
                    }
                }
            }

            {
                var dir = System.IO.Path.Combine("test-results", "t628-shots");
                System.IO.Directory.CreateDirectory(dir);
                var diff = new Texture2D(lit.width, lit.height, TextureFormat.RGBA32, false);
                for (var y = 0; y < lit.height; y++)
                {
                    for (var x = 0; x < lit.width; x++)
                    {
                        var d = (byte)Mathf.Clamp(Mathf.Abs(Diff(x, y)) * 4f, 0f, 255f);
                        diff.SetPixel(x, y, new Color32(d, d, d, 255));
                    }
                }

                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "seam-diff.png"), diff.EncodeToPNG());
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "seam-lit.png"), lit.EncodeToPNG());
                Object.DestroyImmediate(diff);
            }

            Debug.Log("T628-MEASURE max lamp-light luminance step across a chunk boundary (0..255): " + worst.ToString("F2") + " at " + where);
            Assert.That(worst, Is.LessThanOrEqualTo(MaxChunkStep), "the lamp light steps by " + worst + " at " + where);
        }

        // The largest jump of the lamp light across a chunk edge beyond the slope of the falloff itself (second difference over 4 px steps); 3 of 255 is below what the eye reads as an edge on the deck.
        private const float MaxChunkStep = 3f;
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
            // PD-R1: the shipped C look needs no applier in a release build; a prototype that names the Universal renderer still does.
            LookRendererHook.Applier = null;
            var prototype = UnityEngine.Object.Instantiate(profile);
            rig.Owned.Add(prototype);
            var serialized = new SerializedObject(prototype);
            serialized.FindProperty("isPrototype").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            using (var captured = new CapturedLog())
            {
                views.Apply(prototype, profile.SpriteCatalog);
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
