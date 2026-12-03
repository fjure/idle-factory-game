using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using IdleFactory.Tests.PlayMode.F006;
using IdleFactory.Unity.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// T623 (F007 direction B, FR-008, FR-023, FR-024, FR-025, FR-030, FR-031, SC-007, SC-010): the B site environment and the layered machines in the real world path. The site view draws the pieces of the plan
    /// under the machines at the dense pitch; a stopped machine holds frame 0 while a running one advances (carry-over 1: the stop is read from the cue row, never from the pitch); under
    /// reduced motion not one pixel of the B world moves over 120 frames, with a control run that proves the harness sees motion; the steady frame allocates nothing; and the depth tap of
    /// the dense layout selects front, back and edge as recorded in the UX-7 check of reviews/directions/B.md. The catalog is synthetic (flat colour at the B sizes and pivots, a four-layer machine),
    /// so the class also runs in the Windows test player.
    /// </summary>
    [Category("StandalonePlayer")]
    public sealed class F007BSiteWorldTests
    {
        private const int Frames = 120;
        private const int Width = 480;
        private const int Height = 480;

        private static readonly LayoutPitch DensePitch = LayoutPitchSettings.F007B().ToPitch();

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
            foreach (var art in SiteArtSet.B.AllArt)
            {
                var texture = new Texture2D(art.WidthPixels, art.HeightPixels, TextureFormat.RGBA32, false, false) { filterMode = FilterMode.Point, name = art.Key };
                var pixels = new Color32[art.WidthPixels * art.HeightPixels];
                var tone = new Color32((byte)(40 + 11 * (index % 12)), (byte)(60 + 7 * (index % 9)), (byte)(90 + 5 * (index % 7)), 255);
                for (var p = 0; p < pixels.Length; p++)
                {
                    pixels[p] = tone;
                }

                texture.SetPixels32(pixels);
                texture.Apply(false, false);
                var sprite = Sprite.Create(texture, new Rect(0, 0, art.WidthPixels, art.HeightPixels), new Vector2(art.PivotX, art.PivotY), SiteArtSet.B.PixelsPerUnit, 0, SpriteMeshType.FullRect);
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

        // The machine of the real path: the Miner key is drawn from four layers (a static body, a three-frame overlay, an emissive mask, a shadow), as the B profile binds it.
        private const string BodyKey = "T623-BODY";
        private const string OverlayKey = "T623-OVERLAY";
        private const string EmissiveKey = "T623-EMISSIVE";
        private const string ShadowKey = "T623-SHADOW";

        private Sprite Solid(int width, int height, float ppu, Color32 colour)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, false) { filterMode = FilterMode.Point };
            var pixels = new Color32[width * height];
            for (var i = 0; i < pixels.Length; i++)
            {
                pixels[i] = colour;
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
            rig.Owned.Add(texture);
            rig.Owned.Add(sprite);
            return sprite;
        }

        private LayeredMachineSet LayeredSet()
        {
            var additive = new Material(Shader.Find("Sprites/Default"));
            var multiply = new Material(Shader.Find("Sprites/Default"));
            rig.Owned.Add(additive);
            rig.Owned.Add(multiply);
            var layout = new LayeredMachineLayout("miner", BodyKey, OverlayKey, EmissiveKey, ShadowKey, new Vector2Int(144, 96), new Color32(60, 80, 120, 255), 0.3f);
            return new LayeredMachineSet(new[] { new LayeredMachineBinding(DeckTestRig.MinerKey, layout) }, additive, multiply);
        }

        private PresentationSpriteCatalog MachineCatalog() => rig.Catalog((entries, requirements) =>
        {
            entries.Add(new PresentationSpriteEntry(BodyKey, Solid(384, 256, 128f, new Color32(80, 90, 110, 255))));
            entries.Add(new PresentationSpriteEntry(OverlayKey, new[]
            {
                Solid(96, 64, 128f, new Color32(200, 40, 40, 255)),
                Solid(96, 64, 128f, new Color32(40, 200, 40, 255)),
                Solid(96, 64, 128f, new Color32(40, 40, 200, 255)),
            }, 8f));
            entries.Add(new PresentationSpriteEntry(EmissiveKey, Solid(192, 128, 64f, new Color32(255, 220, 120, 255))));
            entries.Add(new PresentationSpriteEntry(ShadowKey, Solid(192, 128, 64f, new Color32(60, 80, 120, 80))));
        });

        private SlotGridView NewLayeredGrid(FactoryWorldLayout layout)
        {
            var grid = rig.NewGrid(MachineCatalog(), layout);
            grid.UseLayeredMachines(LayeredSet());
            return grid;
        }

        private static FactoryWorldLayout DenseLayout(int columns = 3) => DenseLayouts.Shipped(columns, DensePitch);

        private SiteEnvironmentView NewSite(SlotGridView grid)
        {
            var host = new GameObject("f007b-site-view");
            rig.Owned.Add(host);
            var site = host.AddComponent<SiteEnvironmentView>();
            site.Configure(SiteCatalog(), SiteArtSet.B);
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

        // ---------------------------------------------------------------------------------------------- stopped machines

        [Test]
        public void AStoppedMachineHoldsFrame0AndDarkLampsWhileARunningOneAdvancesAndReducedMotionHoldsBoth()
        {
            var layout = DenseLayout();
            var grid = NewLayeredGrid(layout);
            grid.SetProjectedPixelsPerCell(24f);
            grid.Render(Machines(1, 1));
            var running = grid.LayeredViewOf(0);
            var waiting = grid.LayeredViewOf(1);
            Assert.That(running, Is.Not.Null, "the running Miner draws from its layers");
            Assert.That(waiting, Is.Not.Null, "the waiting Miner draws from its layers");
            Assert.That(grid.RendererOf(0, SlotGridView.SlotRendererRole.Machine).enabled, Is.False, "the plain sprite of the machine is hidden while the layers draw it");
            Assert.That(running.ActiveRendererCount, Is.EqualTo(4));
            Assert.That(running.EmissiveLevel, Is.EqualTo(1f), "a running machine has its lamps lit");
            Assert.That(waiting.EmissiveLevel, Is.EqualTo(0f), "a stopped machine has its lamps dark: the stop is carried by the lamps and the indicator glyph");

            var runningFrames = new HashSet<int>();
            for (var step = 0; step <= 40; step++)
            {
                grid.AdvanceFrames(step * 125L, false);
                runningFrames.Add(running.OverlayFrame);
                Assert.That(waiting.OverlayFrame, Is.Zero, "the waiting machine holds frame 0 at " + step * 125L + " ms");
            }

            Assert.That(runningFrames.Count, Is.GreaterThan(1), "the running machine advances");

            grid.AdvanceFrames(0, true);
            var held = running.OverlayFrame;
            for (var step = 1; step <= 40; step++)
            {
                grid.AdvanceFrames(step * 125L, true);
                Assert.That(running.OverlayFrame, Is.EqualTo(held), "reduced motion holds the running machine");
            }
        }

        [Test]
        public void AMachineKeyWithoutABindingIsDrawnAsOneSpriteAndALayerTheCatalogLacksFailsClosed()
        {
            var layout = DenseLayout();
            var grid = rig.NewGrid(rig.Catalog(), layout);
            grid.Render(Machines(1, 0));
            Assert.That(grid.LayeredViewOf(0), Is.Null, "a look without layered machines draws the plain sprite");
            Assert.That(grid.RendererOf(0, SlotGridView.SlotRendererRole.Machine).enabled, Is.True);

            // The binding names layers this catalog does not carry: nothing is drawn for the machine, never the plain body of another look (look-profile rule 3).
            grid.UseLayeredMachines(LayeredSet());
            using (var captured = new CapturedLog())
            {
                grid.Render(Machines(1, 0));
                Assert.That(captured.Errors, Has.Count.EqualTo(1), "the unresolved layer is reported once");
                Assert.That(captured.Errors[0], Does.Contain("presentation.key.unresolved"));
            }

            Assert.That(grid.RendererOf(0, SlotGridView.SlotRendererRole.Machine).enabled, Is.False, "the plain sprite stays hidden");
            Assert.That(grid.LayeredViewOf(0) == null || grid.LayeredViewOf(0).ActiveRendererCount == 0, Is.True, "no layer draws");
            grid.UseLayeredMachines(null);
            grid.Render(Machines(1, 0));
            Assert.That(grid.RendererOf(0, SlotGridView.SlotRendererRole.Machine).enabled, Is.True, "switching the look back restores the plain sprite");
        }

        [Test]
        public void ASiteOwnedProfileNeverReachesTheF006DeckPitchPathAndAnUnnamedSiteSetFailsExplicitly()
        {
            // tasks.md F2: FactoryDeckView.CellSize and the DeckPlan pitch constants stay F006; a site-owned look bypasses them. The B pitch is not the F006 lattice, yet the deck draws nothing and logs nothing.
            var layout = DenseLayout();
            Assert.That(layout.IsF006Lattice, Is.False);
            var grid = NewLayeredGrid(layout);
            var host = new GameObject("f007b-deck");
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
            Assert.That(DeckTestRig.TileCount(deck.BaseTilemap) + DeckTestRig.TileCount(deck.DeckTilemap), Is.Zero, "the F006 deck draws no tile at the B pitch");

            // a look that owns its site must name its art set: no silent default to the A set
            var siteHost = new GameObject("f007b-site-unnamed");
            rig.Owned.Add(siteHost);
            var site = siteHost.AddComponent<SiteEnvironmentView>();
            Assert.Throws<System.ArgumentNullException>(() => site.Configure(SiteCatalog(), null));
            var views = new IdleFactory.Unity.Presentation.Look.LookProfileWorldViews(grid, null, null, null, null, null, null, null, null);
            Assert.Throws<System.ArgumentException>(() => views.Apply(rig.Catalog(), IdleFactory.Unity.Presentation.Look.CueAnchors.F006, true, null, null));
        }

        // ---------------------------------------------------------------------------------------------- reduced motion over 120 frames

        private SlotGridView BuildWorld(SlotVisual[] visuals)
        {
            var layout = DenseLayout();
            var grid = NewLayeredGrid(layout);
            NewSite(grid).SetStage(2);
            grid.SetProjectedPixelsPerCell(24f);
            grid.Render(visuals);

            target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default) { antiAliasing = 1, filterMode = FilterMode.Point, name = "f007b-world" };
            target.Create();
            var cameraObject = new GameObject("f007b-world-camera");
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
            Assert.That(result[0], Is.EqualTo(0), "no pixel of the B world changed over " + Frames + " frames");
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

        // ---------------------------------------------------------------------------------------------- UX-7: front, back and edge at the dense pitch

        [Test]
        public void Ux7TheDepthTapSelectsTheFrontMachineWhereTwoBodiesOverlapTheBackOneAboveAndNothingOutsideBoth()
        {
            Assert.That(DensePitch.DepthSelectsOverlap, Is.True);
            Assert.That(DensePitch.Problems(), Is.Empty);
            var layout = DenseLayout();
            var grid = NewLayeredGrid(layout);
            NewSite(grid).SetStage(2);
            var front = new BuildingLocationId(layout.LocationCount - 1);
            var behind = new BuildingLocationId(layout.LocationCount - 1 - layout.ColumnCount);
            var frontRect = layout.MachineRectOf(front);
            var behindRect = layout.MachineRectOf(behind);

            Assert.That(layout.TryHitByDepth(frontRect.center, out var hit), Is.True);
            Assert.That(hit, Is.EqualTo(front), "front: the centre of the body of the front machine");

            var strip = new Vector2(frontRect.center.x, (behindRect.yMin + frontRect.yMax) * 0.5f);
            Assert.That(behindRect.Contains(strip) && frontRect.Contains(strip), Is.True, "the strip lies in both envelopes");
            Assert.That(layout.TryHitByDepth(strip, out hit), Is.True);
            Assert.That(hit, Is.EqualTo(front), "front: where the bodies overlap, the front machine wins");

            var back = new Vector2(behindRect.center.x, behindRect.yMax - 0.05f);
            Assert.That(frontRect.Contains(back), Is.False);
            Assert.That(layout.TryHitByDepth(back, out hit), Is.True);
            Assert.That(hit, Is.EqualTo(behind), "back: the part of the back machine that the front one does not cover");

            var outside = new Vector2(frontRect.xMax + 0.5f + DensePitch.PitchWorld.x, frontRect.center.y);
            Assert.That(layout.TryHitByDepth(outside, out _), Is.False, "edge: a point outside every body selects nothing");
            Assert.That(layout.TryHitByDepth(new Vector2(frontRect.center.x, frontRect.yMin - 0.6f), out _), Is.False, "edge: below the front row selects nothing");
        }
    }
}
