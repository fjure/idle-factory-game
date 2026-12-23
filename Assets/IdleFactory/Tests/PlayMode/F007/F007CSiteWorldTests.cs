using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using IdleFactory.Tests.PlayMode.F006;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// T628 (F007 direction C, FR-008, FR-023, FR-024, FR-025, FR-030, FR-031, SC-007, SC-010): the C site environment in the real world path. The site view draws the pieces of the plan
    /// under the machines at the dense pitch; stopped machines are static; under
    /// reduced motion not one pixel of the C world moves over 120 frames, with a control run that proves the harness sees motion; the steady frame allocates nothing; and the depth tap of
    /// the dense layout selects front, back and edge as recorded for the C pitch. The catalog is synthetic (flat colour at the C sizes and pivots),
    /// so the class also runs in the Windows test player.
    /// </summary>
    [Category("StandalonePlayer")]
    public sealed class F007CSiteWorldTests
    {
        private const int Frames = 120;
        private const int Width = 480;
        private const int Height = 480;

        private static readonly LayoutPitch DensePitch = new LayoutPitchSettings { pitchWorld = new Vector2(2.9166667f, 2.25f) }.ToPitch();

        private DeckTestRig rig;
        private RenderTexture target;
        private Camera camera;

        [SetUp]
        public void SetUp() => rig = new DeckTestRig();

        [TearDown]
        public void TearDown()
        {
            if (target != null)
            {
                RenderTexture.active = null;
                Object.DestroyImmediate(target);
            }

            rig.Dispose();
        }

        private PresentationSpriteCatalog SiteCatalog()
        {
            var entries = new List<PresentationSpriteEntry>();
            var requirements = new List<PresentationSpriteRequirement>();
            var index = 0;
            foreach (var art in SiteArtSet.C.AllArt.Concat(new[] { SiteOverlayArt.BuildHere }))
            {
                var texture = new Texture2D(art.WidthPixels, art.HeightPixels, TextureFormat.RGBA32, false, false) { filterMode = FilterMode.Bilinear, name = art.Key };
                var pixels = new Color32[art.WidthPixels * art.HeightPixels];
                var tone = new Color32((byte)(40 + 11 * (index % 12)), (byte)(60 + 7 * (index % 9)), (byte)(90 + 5 * (index % 7)), 255);
                for (var p = 0; p < pixels.Length; p++)
                {
                    pixels[p] = tone;
                }

                texture.SetPixels32(pixels);
                texture.Apply(false, false);
                var sprite = Sprite.Create(texture, new Rect(0, 0, art.WidthPixels, art.HeightPixels), new Vector2(art.PivotX, art.PivotY), SiteArtSet.C.PixelsPerUnit, 0, SpriteMeshType.FullRect);
                sprite.name = art.Key;
                rig.Owned.Add(texture);
                rig.Owned.Add(sprite);
                entries.Add(new PresentationSpriteEntry(art.Key, sprite));
                requirements.Add(new PresentationSpriteRequirement(art.Key, art.Width, art.Height, art.PivotX, art.PivotY, 1, 1, false, false));
                index++;
            }

            var catalog = new PresentationSpriteCatalog();
            catalog.Configure(entries, requirements);
            Assert.That(catalog.IsValid, Is.True, catalog.Error);
            return catalog;
        }

        private SlotGridView NewLayeredGrid(FactoryWorldLayout layout) => rig.NewGrid(rig.Catalog(), layout);

        private static FactoryWorldLayout DenseLayout(int columns = 3) => DenseLayouts.Shipped(columns, DensePitch);

        private SiteEnvironmentView NewSite(SlotGridView grid)
        {
            var host = new GameObject("f007c-site-view");
            rig.Owned.Add(host);
            var site = host.AddComponent<SiteEnvironmentView>();
            site.Configure(SiteCatalog(), SiteArtSet.C);
            site.Bind(grid);
            return site;
        }

        private static SlotVisual[] Machines(int running, int waiting)
        {
            var visuals = new SlotVisual[12];
            for (var i = 0; i < visuals.Length; i++)
            {
                if (i < running + waiting)
                {
                    var state = i < running ? MachineVisualState.Running : MachineVisualState.Waiting;
                    visuals[i] = new SlotVisual(i, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, DeckTestRig.MinerKey, SlotGridModel.BadgeKeyOf(state), state.ToString(),
                        false, false, false, 0, "Slot " + (i + 1));
                }
                else
                {
                    visuals[i] = new SlotVisual(i, SlotCondition.Empty, SlotGridModel.SlotEmptyKey, null, null, null, false, false, false, 0, "Slot " + (i + 1));
                }
            }

            return visuals;
        }

        // ---------------------------------------------------------------------------------------------- the site view

        [Test]
        public void TheSiteViewDrawsTheStagesAndTheFinishTierBelowTheMachinesAndHidesWhenTheLookDoesNotOwnTheSite()
        {
            var layout = DenseLayout();
            var grid = NewLayeredGrid(layout);
            var site = NewSite(grid);
            Assert.That(site.HasArt, Is.True);
            var open = site.DrawnCount;
            Assert.That(open, Is.GreaterThan(0), "the ground, the floor and the open-deck pieces draw at stage 0");
            site.SetStage(1);
            var walled = site.DrawnCount;
            site.SetStage(2);
            var gantry = site.DrawnCount;
            Assert.That(walled, Is.GreaterThan(open), "stage 1 adds the walls and the conduit");
            Assert.That(gantry, Is.GreaterThan(walled), "stage 2 adds the gantry");
            site.SetFinishTier(1);
            Assert.That(site.DrawnCount, Is.EqualTo(gantry + 1), "finish tier 1 adds the one site patch");

            var machineOrder = grid.RendererOf(0, SlotGridView.SlotRendererRole.Machine).sortingOrder;
            foreach (var renderer in site.Renderers.Where(r => r.enabled))
            {
                Assert.That(renderer.GetComponent<Collider2D>(), Is.Null, "the site never takes a tap");
                Assert.That(renderer.sortingLayerName, Is.EqualTo(SiteEnvironmentPlan.BaseLayer).Or.EqualTo(SiteEnvironmentPlan.DeckLayer), "below the links, the machines and the cues");
            }

            Assert.That(machineOrder, Is.GreaterThanOrEqualTo(0));
            site.Clear();
            Assert.That(site.DrawnCount, Is.EqualTo(0), "a look that does not own the site draws none of it");
        }

        /// <summary>T685: the ground is left out under the opaque floor. No point beside the floor may lose its ground, the picture of the tiles must not shift, and next to nothing may stay hidden under the floor.</summary>
        [Test]
        public void TheGroundIsDrawnEverywhereBesideTheLitFloorAndNotUnderIt([Values(2, 3)] int columns)
        {
            var site = NewSite(NewLayeredGrid(DenseLayout(columns)));
            var material = new Material(Shader.Find("Sprites/Default"));
            rig.Owned.Add(material);
            site.UseLitFloor(new LitFloorChunks(material, material));
            site.Configure(SiteCatalog(), SiteArtSet.C);
            var ground = site.Plan.Of(SiteElementKind.Ground).Single();
            var floor = site.Plan.Of(SiteElementKind.Floor).Single().Rect;
            var strips = site.Renderers.Where(r => r.enabled && r.sprite.name == SiteArtSet.C.Ground.Key)
                .Select(r => new Rect((Vector2)r.transform.localPosition - r.size * 0.5f, r.size)).ToArray();
            Assert.That(strips, Has.Length.EqualTo(4));
            foreach (var strip in strips)
            {
                var column = (strip.xMin - ground.Rect.xMin) / ground.Art.Width;
                var row = (strip.yMin - ground.Rect.yMin) / ground.Art.Height;
                Assert.That(column, Is.EqualTo(Mathf.Round(column)).Within(0.001f), "a strip starts on the tile grid of the ground");
                Assert.That(row, Is.EqualTo(Mathf.Round(row)).Within(0.001f), "a strip starts on the tile grid of the ground");
            }

            var under = 0;
            var hidden = 0;
            for (var x = ground.Rect.xMin + 0.01f; x < ground.Rect.xMax; x += 0.11f)
            {
                for (var y = ground.Rect.yMin + 0.01f; y < ground.Rect.yMax; y += 0.11f)
                {
                    var point = new Vector2(x, y);
                    var drawn = strips.Any(s => s.Contains(point));
                    if (!floor.Contains(point))
                    {
                        Assert.That(drawn, Is.True, $"no ground at {point}, beside the floor {floor}");
                        continue;
                    }

                    under++;
                    hidden += drawn ? 1 : 0;
                }
            }

            Assert.That(hidden, Is.LessThan(under * 0.25f), "ground that the floor hides");
        }

        // ---------------------------------------------------------------------------------------------- stopped machines

        [Test]
        public void ASiteOwnedProfileNeverReachesTheF006DeckPitchPathAndAnUnnamedSiteSetFailsExplicitly()
        {
            // tasks.md F2: FactoryDeckView.CellSize and the DeckPlan pitch constants stay F006; a site-owned look bypasses them. The C pitch equals the F006 pitch, and the deck still draws nothing and logs nothing for a site-owned look.
            var layout = DenseLayout();
            Assert.That(layout.IsF006Lattice, Is.True, "the proposed C pitch (70 x 54 F006 px) is the F006 lattice pitch, so no migration is needed; the site-owned look still never reaches the F006 deck path");
            var grid = NewLayeredGrid(layout);
            var host = new GameObject("f007c-deck");
            rig.Owned.Add(host);
            var deck = host.AddComponent<FactoryDeckView>();
            using (var captured = new CapturedLog())
            {
                deck.UseSiteEnvironment(true);
                deck.Configure(rig.Catalog(), rig.Settings());
                deck.Bind(grid);
                Assert.That(captured.Errors, Is.Empty, "no world.layout.pitch.f006only error for a site-owned look");
            }

            Assert.That(deck.SiteOwned, Is.True);
            Assert.That(deck.PitchUnsupported, Is.False);
            Assert.That(DeckTestRig.TileCount(deck.BaseTilemap) + DeckTestRig.TileCount(deck.DeckTilemap), Is.Zero, "the F006 deck draws no tile for a site-owned look");

            // a look that owns its site must name its art set: no silent default to the A set
            var siteHost = new GameObject("f007c-site-unnamed");
            rig.Owned.Add(siteHost);
            var site = siteHost.AddComponent<SiteEnvironmentView>();
            Assert.Throws<System.ArgumentNullException>(() => site.Configure(SiteCatalog(), null));
            var views = new IdleFactory.Unity.Presentation.Look.LookProfileWorldViews(grid, null, null, null, null, null, null, null, null);
            Assert.Throws<System.ArgumentException>(() => views.Apply(rig.Catalog(), IdleFactory.Unity.Presentation.Look.CueAnchors.F006, true, null, null));
        }

        // ---------------------------------------------------------------------------------------------- a mesh look without its renderer is refused

        [Test]
        public void AMeshProfileWithNoRendererHookIsRefusedWithTheCodedErrorAndTheWorldDrawsNothingForIt()
        {
            var previous = LookRendererHook.Applier;
            var profile = LookProfile.Create(LookProfile.PrototypeCId, true, rig.Catalog(), null, 96);
            rig.Owned.Add(profile);
            try
            {
                LookRendererHook.Applier = null;
                profile.ConfigureRendering(LookWorldRenderer.Universal, LookCameraPolicy.IntegerScale, LookFiltering.Bilinear);
                var prefab = new GameObject("t628-dummy-mesh");
                rig.Owned.Add(prefab);
                profile.ConfigureMeshes(new[] { prefab }, null, SortOrderTable.ForPrototypeC(), MeshDepthSettings.ForPrototypeC());
                Assert.That(profile.DrawsMeshes, Is.True);
                var grid = rig.NewGrid(rig.Catalog(), DenseLayout());
                var views = new LookProfileWorldViews(grid, null, null, null, null, null, null, null, null);
                using (var captured = new CapturedLog())
                {
                    views.Apply(profile, rig.Catalog());
                    Assert.That(captured.Errors, Has.Count.EqualTo(1));
                    Assert.That(captured.Errors[0], Does.Contain(LookRendererHook.UnavailableCode));
                }

                Assert.That(views.MeshWorld, Is.Null, "the profile is refused: no mesh world, no machine-less half world");
                Assert.That(grid.MeshWorld, Is.Null);
                Assert.That(SpriteMaterialPolicy.Explicit, Is.Null, "the explicit sprite material of the refused profile is not left behind");
                Assert.That(grid.gameObject.activeSelf, Is.False, "the previous look's machines are hidden with the refused profile, never shown without a site (R3)");
                views.Apply(rig.Catalog(), CueAnchors.F006, false);
                Assert.That(grid.gameObject.activeSelf, Is.True, "a later successful Apply shows the world again");
            }
            finally
            {
                LookRendererHook.Applier = previous;
                SpriteMaterialPolicy.Explicit = null;
            }
        }

        // ---------------------------------------------------------------------------------------------- reduced motion over 120 frames

        private SlotGridView BuildWorld(SlotVisual[] visuals)
        {
            var layout = DenseLayout();
            var grid = NewLayeredGrid(layout);
            NewSite(grid).SetStage(2);
            grid.SetProjectedPixelsPerCell(24f);
            grid.Render(visuals);

            target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default) { antiAliasing = 1, filterMode = FilterMode.Point, name = "f007c-world" };
            target.Create();
            var cameraObject = new GameObject("f007c-world-camera");
            rig.Owned.Add(cameraObject);
            camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = Height / (2f * DeckTestRig.D);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(17, 24, 39, 255);
            camera.allowMSAA = false;
            camera.allowHDR = false;
            camera.targetTexture = target;
            camera.enabled = false;
            var centre = layout.DeckBounds.center;
            cameraObject.transform.position = new Vector3(Mathf.Round(centre.x * 24f) / 24f, Mathf.Round(centre.y * 24f) / 24f, -10f);
            return grid;
        }

        private Color32[] Capture()
        {
            camera.Render();
            var previous = RenderTexture.active;
            var readback = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false, false);
            try
            {
                RenderTexture.active = target;
                readback.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                readback.Apply(false);
                return readback.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(readback);
            }
        }

        private IEnumerator MovingPixels(SlotGridView grid, bool reduced, int[] result)
        {
            for (var i = 0; i < 3; i++)
            {
                grid.AdvanceFrames(0, reduced);
                Capture();
                yield return null;
            }

            grid.AdvanceFrames(0, reduced);
            var first = Capture();
            var moved = new bool[first.Length];
            for (var frame = 1; frame <= Frames; frame++)
            {
                grid.AdvanceFrames(frame * 125L, reduced);
                var pixels = Capture();
                for (var i = 0; i < pixels.Length; i++)
                {
                    if (!moved[i] && (pixels[i].r != first[i].r || pixels[i].g != first[i].g || pixels[i].b != first[i].b))
                    {
                        moved[i] = true;
                    }
                }

                yield return null;
            }

            result[0] = moved.Count(m => m);
            result[1] = first.Count(p => p.r != 17 || p.g != 24 || p.b != 39);
        }

        [UnityTest]
        public IEnumerator ZeroPixelsOfTheAWorldMoveOver120FramesUnderReducedMotion()
        {
            var grid = BuildWorld(Machines(8, 0));
            var result = new int[2];
            yield return MovingPixels(grid, true, result);
            Assert.That(result[1], Is.GreaterThan(Width * Height / 4), "the site and the machines drew a substantial image");
            Assert.That(result[0], Is.EqualTo(0), "no pixel of the C world changed over " + Frames + " frames");
        }

        [UnityTest]
        public IEnumerator TheControlRunWithTheMachinesRunningShowsMovingPixelsSoTheHarnessSeesMotion()
        {
            var grid = BuildWorld(Machines(8, 0));
            var result = new int[2];
            yield return MovingPixels(grid, false, result);
            Assert.That(result[0], Is.GreaterThan(0), "running machine loops change pixels: the counter is able to see motion");
        }

        [UnityTest]
        public IEnumerator AWorldOfStoppedMachinesIsStillWithMotionAllowed()
        {
            var grid = BuildWorld(Machines(0, 8));
            var result = new int[2];
            yield return MovingPixels(grid, false, result);
            Assert.That(result[0], Is.EqualTo(0), "stopped machines hold still even with reduced motion off, and the site never moves");
        }

        // ---------------------------------------------------------------------------------------------- T658: trunks and the build-here mark

        private static SlotVisual Locked(int index) => new SlotVisual(index, SlotCondition.Locked, SlotGridModel.LockedKey(2), null, null, null, false, false, false, 2, "Slot " + (index + 1) + ", locked");

        // 7 occupied (5 running, 2 waiting), 2 empty and unlocked, 3 locked.
        private static SlotVisual[] Mixed()
        {
            var visuals = Machines(5, 2);
            visuals[7] = new SlotVisual(7, SlotCondition.Empty, SlotGridModel.SlotEmptyKey, null, null, null, false, false, false, 0, "Slot 8");
            visuals[8] = new SlotVisual(8, SlotCondition.Empty, SlotGridModel.SlotEmptyKey, null, null, null, false, false, false, 0, "Slot 9");
            for (var i = 9; i < 12; i++)
            {
                visuals[i] = Locked(i);
            }

            return visuals;
        }

        private SitePipeView NewPipes()
        {
            var host = new GameObject("f007c-pipes");
            rig.Owned.Add(host);
            var pipes = host.AddComponent<SitePipeView>();
            pipes.Configure(null, 38f, Quaternion.identity);
            return pipes;
        }

        [TestCase(0, 0)]
        [TestCase(1, 1)]
        [TestCase(6, 1)]
        [TestCase(7, 2)]
        [TestCase(12, 2)]
        public void TheProductionLinesShowOneBranchPerMachineAndOnlyTheMainsThatAreFed(int machines, int mains)
        {
            var plan = SitePipePlan.Build(DenseLayout());
            var pipes = NewPipes();
            pipes.Show(plan, location => location < machines);
            Assert.That(pipes.ShownBranches, Is.EqualTo(machines), "one branch per occupied location");
            Assert.That(pipes.ShownMains, Is.EqualTo(mains), "a main line without a machine is not drawn");
            Assert.That(pipes.Renderer.enabled, Is.EqualTo(machines > 0), "a site without machines shows no line");
            Assert.That(pipes.GetComponentsInChildren<Collider>(), Is.Empty, "a line never takes a tap");
            Assert.That(pipes.GetComponentsInChildren<Renderer>().Length, Is.EqualTo(1), "all lines are one renderer");
        }

        [Test]
        public void EveryFaceOfTheProductionLinesLooksAtTheCamera()
        {
            var pipes = NewPipes();
            pipes.Show(SitePipePlan.Build(DenseLayout()), _ => true);
            var mesh = pipes.GetComponent<MeshFilter>().sharedMesh;
            var v = mesh.vertices;
            var t = mesh.triangles;
            for (var i = 0; i < t.Length; i += 3)
            {
                Assert.That(Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).z, Is.LessThanOrEqualTo(1e-6f), "triangle " + i / 3);
            }
        }

        [Test]
        public void NoProductionLineLeadsFromOneMachineToAnotherAndNoTwoMainLinesCross()
        {
            foreach (var columns in new[] { 3, 4 })
            {
                var layout = DenseLayout(columns);
                var plan = SitePipePlan.Build(layout);
                Assert.That(plan.Mains.Count, Is.EqualTo(2), "2 to 3 main lines (owner decision), " + columns + " columns");
                for (var a = 0; a < plan.Mains.Count; a++)
                {
                    var main = plan.Mains[a];
                    Assert.That(Mathf.Abs(main.TurnX - plan.Depot.x), Is.LessThan(layout.DepotRect.width * 0.5f), "main " + a + " ends under the depot");
                    for (var b = a + 1; b < plan.Mains.Count; b++)
                    {
                        // The line that starts farther from the depot turns down outside the nearer one: only then do the two corners nest.
                        var other = plan.Mains[b];
                        var outward = Mathf.Sign(plan.Depot.x - layout.PlateCentreOf(new BuildingLocationId(0)).x);
                        var aFarther = Mathf.Abs(main.Y - plan.Depot.y) > Mathf.Abs(other.Y - plan.Depot.y);
                        Assert.That((main.TurnX - other.TurnX) * outward, aFarther ? Is.GreaterThan(0.5f) : Is.LessThan(-0.5f), "mains " + a + " and " + b + " at " + columns + " columns do not cross");
                    }
                }

                for (var i = 0; i < 12; i++)
                {
                    var start = plan.BranchStart(i);
                    var y = plan.Mains[plan.MainOf(i)].Y;
                    var centre = layout.PlateCentreOf(new BuildingLocationId(i));
                    Assert.That(Mathf.Abs(start.x - centre.x), Is.LessThan(1f), "the branch starts under its own machine " + i);
                    for (var j = 0; j < 12; j++)
                    {
                        if (j == i)
                        {
                            continue;
                        }

                        var other = layout.PlateCentreOf(new BuildingLocationId(j));
                        var between = other.y > Mathf.Min(start.y, y) - 0.5f && other.y < Mathf.Max(start.y, y) + 0.5f && Mathf.Abs(other.x - start.x) < 1f;
                        Assert.That(between, Is.False, "the branch of machine " + i + " passes no other machine (" + j + "), " + columns + " columns (FR-024)");
                        Assert.That(plan.MainOf(i) == plan.MainOf(j) && Mathf.Abs(plan.BranchStart(j).x - start.x) < 0.5f, Is.False,
                            "the branches of machines " + i + " and " + j + " never form one straight line (FR-024)");
                    }
                }
            }
        }

        [Test]
        public void TheBuildHereMarkShowsOnEmptyUnlockedLocationsOnlyAndDiffersFromThePlatesByShape()
        {
            var layout = DenseLayout();
            var grid = NewLayeredGrid(layout);
            var site = NewSite(grid);
            grid.Render(Mixed());
            Assert.That(site.ShownBuildHereCount, Is.EqualTo(2));
            for (var i = 0; i < 12; i++)
            {
                var empty = i == 7 || i == 8;
                Assert.That(site.IsBuildHereShown(i), Is.EqualTo(empty), "location " + i + (i < 7 ? " is occupied" : i < 9 ? " is empty" : " is locked"));
                var renderer = site.BuildHereRendererOf(i);
                Assert.That(renderer != null && renderer.enabled, Is.EqualTo(empty));
                if (empty)
                {
                    Assert.That(renderer.GetComponent<Collider2D>(), Is.Null, "the mark takes no tap");
                    Assert.That(renderer.transform.localPosition.x, Is.EqualTo(layout.PlateCentreOf(new BuildingLocationId(i)).x).Within(1e-4f));
                    Assert.That(renderer.transform.localPosition.y, Is.EqualTo(layout.PlateCentreOf(new BuildingLocationId(i)).y).Within(1e-4f));
                    Assert.That(renderer.sortingOrder, Is.GreaterThan(layout.SortKeyOf(new BuildingLocationId(i))), "above the plate of its own slot");
                }
            }

            // an empty location that gets a machine loses its mark; a locked one never had it
            var built = Mixed();
            built[7] = new SlotVisual(7, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, DeckTestRig.MinerKey, SlotGridModel.BadgeKeyOf(MachineVisualState.Waiting), "Waiting", false, false, false, 0, "Slot 8");
            grid.Render(built);
            Assert.That(site.IsBuildHereShown(7), Is.False);
            Assert.That(site.ShownBuildHereCount, Is.EqualTo(1));

            // by shape, not colour alone: the mark art is a dashed outline with a plus (the pixels are checked on the committed PNG by tools/art-pipeline/tests/test_f007_c_trunks_and_marks.py)
            var art = SiteOverlayArt.BuildHere;
            Assert.That((art.WidthPixels, art.HeightPixels), Is.EqualTo((190, 190)), "a square that lies on the pad");
        }

        [Test]
        public void ALookWithoutProductionLinesShowsNeitherLinesNorMarks()
        {
            var layout = DenseLayout();
            var grid = NewLayeredGrid(layout);
            var host = new GameObject("f007a-site-view");
            rig.Owned.Add(host);
            var site = host.AddComponent<SiteEnvironmentView>();
            var entries = new List<PresentationSpriteEntry>();
            var requirements = new List<PresentationSpriteRequirement>();
            foreach (var art in SiteArtSet.B.AllArt)
            {
                var texture = new Texture2D(art.WidthPixels, art.HeightPixels, TextureFormat.RGBA32, false, false) { name = art.Key };
                var sprite = Sprite.Create(texture, new Rect(0, 0, art.WidthPixels, art.HeightPixels), new Vector2(art.PivotX, art.PivotY), SiteArtSet.B.PixelsPerUnit, 0, SpriteMeshType.FullRect);
                rig.Owned.Add(texture);
                rig.Owned.Add(sprite);
                entries.Add(new PresentationSpriteEntry(art.Key, sprite));
                requirements.Add(new PresentationSpriteRequirement(art.Key, art.Width, art.Height, art.PivotX, art.PivotY, 1, 1, false, false));
            }

            var catalog = new PresentationSpriteCatalog();
            catalog.Configure(entries, requirements);
            site.Configure(catalog, SiteArtSet.B);
            site.Bind(grid);
            grid.Render(Mixed());
            Assert.That(site.PipePlan, Is.Null);
            Assert.That(site.Pipes, Is.Null);
            Assert.That(site.ShownBuildHereCount, Is.Zero);
        }

        // ---------------------------------------------------------------------------------------------- allocation

        [UnityTest]
        public IEnumerator ASteadyFrameOfTheAWorldAllocatesNothing()
        {
            var layout = DenseLayout();
            var grid = NewLayeredGrid(layout);
            var site = NewSite(grid);
            site.SetStage(2);
            site.SetFinishTier(1);
            grid.SetProjectedPixelsPerCell(24f);
            grid.Render(Machines(8, 2));
            for (var i = 0; i < 120; i++)
            {
                grid.AdvanceFrames(i * 16L, false);
                site.SetStage(2);
                site.SetFinishTier(1);
                site.Refresh();
            }

            yield return null;
            var allocations = GcAllocationCounter.Count(() =>
            {
                for (var i = 120; i < 720; i++)
                {
                    grid.AdvanceFrames(i * 16L, false);
                    site.SetStage(2);
                    site.SetFinishTier(1);
                    site.Refresh();
                }
            });
            Assert.That(allocations, Is.Zero, "the clock step over the running machines and the unchanged site allocate nothing");
        }
    }
}
