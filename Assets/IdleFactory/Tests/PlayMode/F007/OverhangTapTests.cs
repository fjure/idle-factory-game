using System;
using System.Collections.Generic;
using System.Linq;
using IdleFactory.Run.Application;
using IdleFactory.Run.Content;
using IdleFactory.Run.Domain;
using IdleFactory.Run.Simulation;
using IdleFactory.Tests.PlayMode.F006;
using IdleFactory.Unity.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// T610 and T645 (F007, UX-4, research R19 amendment, contracts/look-profile.md rule 7). The owner's rule "depth decides" (decision 2026-11-27, option b): the registered hit
    /// shapes stay disjoint and at least 44 pt, and a tap on overlapping, layout-owned body envelopes (<see cref="FactoryWorldLayout.MachineRectOf"/>, independent of the art)
    /// selects the front row (the highest <see cref="FactoryWorldLayout.SortKeyOf"/>), gated per profile through <see cref="LayoutPitch.DepthSelectsOverlap"/>. On the dense layout
    /// (the 12 shipped locations at the F007 dense pitch, with and without bays) for each required screen class at 100 % and 200 % text, through the real slot view and the integer
    /// camera model at the scale the model chooses, the class proves:
    /// <list type="bullet">
    /// <item><description>the real rule-7 test: a tap on any point of a machine's body (through the screen-pixel round trip of the camera) selects the front-most machine whose
    /// envelope holds it, checked against an independent brute-force oracle over all locations, and the strip where an envelope overlaps the neighbour behind selects the
    /// front machine;</description></item>
    /// <item><description>every machine keeps at least one pitch of vertical hit extent, and that extent is at least 44 pt at <c>n_min</c>;</description></item>
    /// <item><description>the gate: the same dense layout without the flag still resolves that strip to the neighbour behind, and the F006 layout resolves every tap exactly as
    /// <see cref="FactoryWorldLayout.TryHit"/> does; a marker icon still beats the machine, and the resolve path allocates nothing;</description></item>
    /// <item><description>the selection frame draws above every machine and stays inside the visible rectangle (above the open card on phoneP-card);</description></item>
    /// <item><description>the registered hit shapes are disjoint, their separation measured in points at <c>n_min</c> is not negative, and each is at least 44 pt;</description></item>
    /// <item><description>the <b>badge</b> anchor of each machine, also inside a bay, maps back to its owner and never to a neighbour. The F006 marker anchors are not
    /// claimed: at the dense pitch they leave the own cell (see the extent log), and T611 owns the indicator anchors.</description></item>
    /// </list>
    /// The depth of the overhang over a neighbour's hit shape, and the extents of the badge and the markers against the own cell, are measured in points at
    /// <c>n_min</c> and written to the test log (the last two tests).
    /// </summary>
    public sealed class OverhangTapTests
    {
        private const int Art = SlotGridLayout.Density;

        // The screen classes of research R09 (FR-011, FR-011a). The unobstructed rectangle is modelled from the HUD bands and the card in points, scaled with the text
        // scale; the real shell geometry is the F006 BaselineMatrixTests' subject, and this test needs only the rectangle the camera model fits into.
        public readonly struct ScreenClass
        {
            public ScreenClass(string name, int width, int height, float pixelsPerPoint, bool card)
            {
                Name = name;
                Width = width;
                Height = height;
                PixelsPerPoint = pixelsPerPoint;
                Card = card;
            }

            public string Name { get; }
            public int Width { get; }
            public int Height { get; }
            public float PixelsPerPoint { get; }
            public bool Card { get; }
            public bool Landscape => Width > Height;

            public override string ToString() => Name;
        }

        private static readonly ScreenClass[] Classes =
        {
            new ScreenClass("emuP", 1080, 2400, 2.625f, false),
            new ScreenClass("emuL", 2400, 1080, 2.625f, false),
            new ScreenClass("tabL", 2560, 1600, 2f, false),
            new ScreenClass("phoneP-card", 720, 1280, 2f, true),
            new ScreenClass("phoneL640", 640, 360, 1f, false),
        };

        public static IEnumerable<TestCaseData> Cases()
        {
            foreach (var screen in Classes)
            {
                foreach (var text in new[] { 100, 200 })
                {
                    yield return new TestCaseData(screen, text, false).SetName($"{screen.Name}_text{text}_dense");
                    yield return new TestCaseData(screen, text, true).SetName($"{screen.Name}_text{text}_dense_bays");
                }
            }
        }

        private readonly DeckTestRig rig = new DeckTestRig();

        [TearDown]
        public void TearDown() => rig.Dispose();

        // The dense pitch of the F007 prototype profile with the depth flag set (T645); DenseLayouts.Dense / DenseBays are the same pitches without it.
        private static readonly LayoutPitch DenseDepth = new LayoutPitch(DenseLayouts.Dense.PitchWorld, string.Empty, LayoutPitch.HitPointsFloor, true);
        private static readonly LayoutPitch DenseBaysDepth = new LayoutPitch(DenseLayouts.Dense.PitchWorld, LayoutPitch.BaysRule, LayoutPitch.HitPointsFloor, true);

        private static FactoryWorldLayout DenseLayout(ScreenClass screen, bool bays) =>
            DenseLayouts.Shipped(screen.Landscape ? 4 : 3, bays ? DenseBaysDepth : DenseDepth);

        private static float TopBand(ScreenClass screen, int text) => Mathf.Round(48f * (text / 100f) * screen.PixelsPerPoint);

        // The rectangle the world may use (between the HUD bands, or above the open card), bottom-left origin, in physical pixels.
        private static Rect Visible(ScreenClass screen, int text)
        {
            var bottom = screen.Card
                ? Mathf.Min(screen.Height * 0.5f, Mathf.Round(280f * (text / 100f) * screen.PixelsPerPoint))
                : Mathf.Round(56f * (text / 100f) * screen.PixelsPerPoint);
            return new Rect(0f, bottom, screen.Width, Mathf.Max(1f, screen.Height - TopBand(screen, text) - bottom));
        }

        // The camera of a class: fit-all into the rectangle between the HUD bands. With a card the fit is made for the closed card (the card then opens over it).
        private static CameraScaleModel Fitted(ScreenClass screen, int text, FactoryWorldLayout layout, out Rect fitRect)
        {
            fitRect = screen.Card
                ? new Rect(0f, 0f, screen.Width, screen.Height - TopBand(screen, text))
                : Visible(screen, text);
            var model = new CameraScaleModel(new RunZoomSettings().ToScaleSettings());
            model.Fit(ScaleLayout.WithView(screen.Width, screen.Height, screen.PixelsPerPoint, fitRect, layout));
            return model;
        }

        private static bool OnScreen(Vector2 screen, ScreenClass c) => screen.x >= 0f && screen.y >= 0f && screen.x <= c.Width && screen.y <= c.Height;

        // The world point that a finger lands on: the world point rounded to a whole device pixel and back through the camera, as the input path does.
        private static Vector2 Tapped(CameraScaleModel model, Vector2 world, ScreenClass c, out bool onScreen)
        {
            var screen = model.WorldToScreen(world, model.Position, model.Scale);
            onScreen = OnScreen(screen, c);
            return model.ScreenToWorld(new Vector2(Mathf.Round(screen.x), Mathf.Round(screen.y)), model.Position, model.Scale);
        }

        private static float Points(float world, int scale, int pixelsPerUnit, float pixelsPerPoint) => world * scale * pixelsPerUnit / pixelsPerPoint;

        // The independent oracle of the rule: of every location whose body envelope holds the point, the one in the front-most row. Deliberately a loop over all locations.
        private static bool FrontMostEnvelope(FactoryWorldLayout layout, Vector2 point, out BuildingLocationId front)
        {
            front = default;
            var bestKey = -1;
            for (var i = 0; i < layout.LocationCount; i++)
            {
                var id = new BuildingLocationId(i);
                if (layout.MachineRectOf(id).Contains(point) && layout.SortKeyOf(id) > bestKey)
                {
                    bestKey = layout.SortKeyOf(id);
                    front = id;
                }
            }

            return bestKey >= 0;
        }

        // ---------------------------------------------------------------------------------------------- the tap

        // T645: the real rule-7 test. Points across the whole body envelope of every machine (three columns of x, one row of y per art pixel, 1 art px inside the edge), tapped
        // through the camera's screen-pixel round trip. The tap selects the front-most machine whose envelope holds the tapped point; where an envelope reaches over the neighbour behind
        // it, that is the front machine and not the neighbour that owns the hit shape.
        [TestCaseSource(nameof(Cases))]
        public void ATapOnTheBodyOfAMachineSelectsTheFrontMostMachineAtThatPoint(ScreenClass screen, int text, bool bays)
        {
            var layout = DenseLayout(screen, bays);
            Assert.That(layout.DepthSelectsOverlap, Is.True, "the dense profile sets the depth flag");
            var model = Fitted(screen, text, layout, out _);
            var tested = 0;
            var contested = 0;
            for (var i = 0; i < layout.LocationCount; i++)
            {
                var id = new BuildingLocationId(i);
                var body = layout.MachineRectOf(id);
                var inset = 1f / Art;
                foreach (var fx in new[] { 0f, 0.5f, 1f })
                {
                    var x = Mathf.Lerp(body.xMin + inset, body.xMax - inset, fx);
                    for (var y = body.yMin + inset; y <= body.yMax - inset + 1e-4f; y += inset)
                    {
                        var tap = Tapped(model, new Vector2(x, y), screen, out var onScreen);
                        if (!onScreen)
                        {
                            Assert.That(model.BelowFloor, Is.True, $"{screen.Name} {text} %: location {i} is off screen although the camera is not below its readable floor");
                            continue;
                        }

                        if (!FrontMostEnvelope(layout, tap, out var expected))
                        {
                            continue; // the pixel round trip moved the point out of every body: not a body tap
                        }

                        var source = WorldTapResolver.Resolve(layout, null, tap, out var target);
                        Assert.That(source, Is.EqualTo(WorldTapSource.Machine), $"{screen.Name} {text} %: tap on the body of {i} at {tap}");
                        Assert.That(target, Is.EqualTo(expected), $"{screen.Name} {text} %: the tap on the body of {i} at {tap} selects the front-most machine {expected}");
                        tested++;
                        if (expected != id)
                        {
                            contested++;
                            Assert.That(layout.SortKeyOf(expected), Is.GreaterThan(layout.SortKeyOf(id)), "the winner of an overlap is in the row in front");
                        }
                    }
                }
            }

            Assert.That(tested, Is.GreaterThan(0), screen.Name + ": at least one machine body was on screen");
            if (!model.BelowFloor)
            {
                // At the dense pitch the envelopes overlap by 8 art px between rows (54 px body, 46 px pitch): every machine behind another has such a strip.
                Assert.That(contested, Is.GreaterThanOrEqualTo(layout.LocationCount - layout.ColumnCount), "every machine that has one in front of it loses its overlap strip to it");
            }

            // Outside every body envelope and every hit shape nothing is selected: the margin right of the lattice.
            var outside = new Vector2(layout.Bounds.xMax + 1f, layout.Bounds.center.y);
            var outsideTap = Tapped(model, outside, screen, out _);
            Assert.That(WorldTapResolver.Resolve(layout, null, outsideTap, out _), Is.EqualTo(WorldTapSource.None), "the margin selects nothing");
        }

        // T645: the strip where a front machine's envelope overlaps the neighbour behind selects the front machine; the same layout without the depth flag still selects
        // the neighbour behind (the gate), and F006 (flag off, envelopes that only touch) resolves every tap exactly as TryHit does.
        [TestCaseSource(nameof(Cases))]
        public void TheDepthFlagDecidesTheOverlapAndALayoutWithoutItKeepsTheHitShapeRule(ScreenClass screen, int text, bool bays)
        {
            var columns = screen.Landscape ? 4 : 3;
            var flagged = DenseLayout(screen, bays);
            var plain = DenseLayouts.Shipped(columns, bays ? DenseLayouts.DenseBays : DenseLayouts.Dense);
            Assert.That(plain.DepthSelectsOverlap, Is.False);
            var contestedStrips = 0;
            for (var i = 0; i < flagged.LocationCount; i++)
            {
                for (var j = 0; j < flagged.LocationCount; j++)
                {
                    var a = new BuildingLocationId(i);
                    var b = new BuildingLocationId(j);
                    var ra = flagged.MachineRectOf(a);
                    var rb = flagged.MachineRectOf(b);
                    var strip = Rect.MinMaxRect(Mathf.Max(ra.xMin, rb.xMin), Mathf.Max(ra.yMin, rb.yMin), Mathf.Min(ra.xMax, rb.xMax), Mathf.Min(ra.yMax, rb.yMax));
                    if (i == j || strip.width <= 1e-3f || strip.height <= 1e-3f)
                    {
                        continue;
                    }

                    var winner = flagged.SortKeyOf(a) > flagged.SortKeyOf(b) ? a : b;
                    var loser = winner == a ? b : a;
                    var point = strip.center;
                    Assert.That(WorldTapResolver.Resolve(flagged, null, point, out var picked), Is.EqualTo(WorldTapSource.Machine));
                    Assert.That(picked, Is.EqualTo(winner), $"{screen.Name}: the overlap strip of {a} and {b} selects the front machine");
                    if (plain.TryHit(point, out var byShape))
                    {
                        // Without the flag the hit shape rule applies: the strip lies in the hit shape of the machine behind.
                        Assert.That(WorldTapResolver.Resolve(plain, null, point, out var plainPick), Is.EqualTo(WorldTapSource.Machine));
                        Assert.That(plainPick, Is.EqualTo(byShape));
                        Assert.That(plainPick, Is.EqualTo(loser), $"{screen.Name}: without the depth flag the strip stays with the machine behind");
                        contestedStrips++;
                    }
                }
            }

            Assert.That(contestedStrips, Is.GreaterThan(0), "the dense layout has overlap strips inside a neighbour's hit shape");

            // F006: no flag, no overlap; every point resolves as TryHit.
            var f006 = DenseLayouts.Shipped(columns, LayoutPitch.F006);
            Assert.That(f006.DepthSelectsOverlap, Is.False);
            for (var x = f006.Bounds.xMin - 1f; x <= f006.Bounds.xMax + 1f; x += 0.37f)
            {
                for (var y = f006.Bounds.yMin - 1f; y <= f006.Bounds.yMax + 1f; y += 0.29f)
                {
                    var point = new Vector2(x, y);
                    var hit = f006.TryHit(point, out var expected);
                    var source = WorldTapResolver.Resolve(f006, null, point, out var target);
                    Assert.That(source == WorldTapSource.Machine, Is.EqualTo(hit), $"F006 tap at {point}");
                    if (hit)
                    {
                        Assert.That(target, Is.EqualTo(expected));
                    }
                }
            }
        }

        // T645: a visible marker icon still beats everything under it, a machine body is still a machine with the marker view bound, and the depth resolve allocates nothing.
        [Test]
        public void AMarkerIconStillWinsTheMachineBodyIsAMachineAndTheDepthResolveAllocatesNothing()
        {
            var layout = DenseLayouts.Shipped(3, DenseDepth);
            var catalog = RunPlayerFixtures.IronCatalog();
            var permanent = new PermanentState(catalog);
            var start = NextRunStart.Compute(catalog, permanent);
            var unlocked = new List<string>(catalog.RunStart.InitialUnlocks);
            unlocked.AddRange(catalog.Machines.Keys);
            unlocked.AddRange(catalog.Resources.Keys);
            var state = new RunState(catalog, Guid.NewGuid(), 1, null, 1_000_000_000_000L, 0, start.StorageLevel, 5, unlocked.Distinct());
            Assert.That(new RunSimulator(catalog).Advance(state, permanent, 0, RunPlayerFixtures.StartUtcMs, null), Is.EqualTo(RunAdvanceResult.Ok));
            var session = new RunSession(catalog, state, permanent, RunPlayerFixtures.StartUtcMs, null);
            var commands = new RunCommands(session);
            Assert.That(commands.Build(0, "machine.smelter").IsSuccess, Is.True);
            Assert.That(commands.Build(4, "machine.press").IsSuccess, Is.True);
            Assert.That(session.Advance(2_000_000).IsSuccess, Is.True);

            var grid = rig.NewGrid(rig.Catalog(), layout);
            var keys = catalog.Resources.Values.Select(r => r.PresentationKey).Concat(new[] { SlotGridModel.BadgeStorageFullKey }).Distinct().ToArray();
            var host = new GameObject("overhang-marker-view");
            rig.Owned.Add(host);
            var markers = host.AddComponent<AttentionMarkerView>();
            markers.Configure(rig.IconCatalog(keys), id => catalog.Resources[id].PresentationKey);
            markers.Bind(grid);
            markers.SetProjectedPixelsPerCell(24f);
            var model = new AttentionModel();
            Assert.That(model.Refresh(layout, RunSnapshots.Rates(session)), Is.True);
            markers.Render(model);
            Assert.That(markers.VisibleMarkerCount, Is.GreaterThan(0), "the smelter and the press lack input: shortage markers draw");
            var marker = model.GetMarker(0);

            // The icon wins at its own position; a machine body, which the marker view does not hold, is a machine.
            Assert.That(WorldTapResolver.Resolve(layout, markers, marker.Position, out var viaIcon), Is.EqualTo(WorldTapSource.MarkerIcon));
            Assert.That(viaIcon, Is.EqualTo(marker.FirstAffected));
            var front = new BuildingLocationId(layout.LocationCount - 1);
            var behind = new BuildingLocationId(layout.LocationCount - 1 - layout.ColumnCount);
            var bodyPoint = layout.MachineRectOf(front).center;
            Assert.That(markers.TryHitIcon(bodyPoint, out _), Is.False);
            Assert.That(WorldTapResolver.Resolve(layout, markers, bodyPoint, out var viaBody), Is.EqualTo(WorldTapSource.Machine));
            Assert.That(viaBody, Is.EqualTo(front));

            // The overlap strip between the front machine and the one behind it selects the front machine with the marker view bound.
            var strip = new Vector2(layout.MachineRectOf(front).center.x, (layout.MachineRectOf(behind).yMin + layout.MachineRectOf(front).yMax) * 0.5f);
            Assert.That(markers.TryHitIcon(strip, out _), Is.False);
            Assert.That(WorldTapResolver.Resolve(layout, markers, strip, out var inStrip), Is.EqualTo(WorldTapSource.Machine));
            Assert.That(inStrip, Is.EqualTo(front), "the overlap strip selects the front machine");

            var probe = new Vector2(-1000f, -1000f);
            for (var i = 0; i < 50; i++)
            {
                WorldTapResolver.Resolve(layout, markers, strip, out _);
                WorldTapResolver.Resolve(layout, markers, marker.Position, out _);
                WorldTapResolver.Resolve(layout, markers, probe, out _);
            }

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 5000; i++)
            {
                WorldTapResolver.Resolve(layout, markers, strip, out _);
                WorldTapResolver.Resolve(layout, markers, marker.Position, out _);
                WorldTapResolver.Resolve(layout, markers, probe, out _);
            }

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero, "the depth resolve allocates nothing");
        }

        // T645: every machine keeps at least one pitch of vertical hit extent, and at n_min that is at least 44 pt. Measured down the centre line of the body through the real resolver.
        [TestCaseSource(nameof(Cases))]
        public void EveryMachineKeepsAtLeastOnePitchOfVerticalHitExtentAndAtLeast44PointsAtNMin(ScreenClass screen, int text, bool bays)
        {
            var layout = DenseLayout(screen, bays);
            var settings = new RunZoomSettings().ToScaleSettings();
            var nMin = CameraScaleModel.MinScale(settings, screen.PixelsPerPoint);
            const float step = 0.25f / Art;
            var smallest = float.MaxValue;
            for (var i = 0; i < layout.LocationCount; i++)
            {
                var id = new BuildingLocationId(i);
                var body = layout.MachineRectOf(id);
                var x = body.center.x;
                var count = 0;
                for (var y = body.yMin - layout.CellHeight; y <= body.yMax + layout.CellHeight; y += step)
                {
                    if (WorldTapResolver.Resolve(layout, null, new Vector2(x, y), out var target) == WorldTapSource.Machine && target == id)
                    {
                        count++;
                    }
                }

                var extent = count * step;
                Assert.That(extent, Is.GreaterThanOrEqualTo(layout.CellHeight - 2f * step), $"{screen.Name} {text} %: machine {i} keeps one pitch of vertical hit extent");
                var points = Points(extent, nMin, settings.ArtPixelsPerCell, screen.PixelsPerPoint);
                Assert.That(points, Is.GreaterThanOrEqualTo(layout.Pitch.MinHitPoints - 0.5f), $"{screen.Name} {text} %: machine {i} has {points:0.0} pt of vertical hit extent at n_min {nMin}");
                smallest = Mathf.Min(smallest, points);
            }

            TestContext.WriteLine($"{screen.Name} text {text} % {(bays ? "bays" : "plain")}: n_min {nMin}, smallest vertical hit extent {smallest:0.0} pt");
        }

        // ---------------------------------------------------------------------------------------------- the selection frame

        private static SlotVisual[] Visuals(int count, int selected)
        {
            var visuals = new SlotVisual[count];
            for (var i = 0; i < count; i++)
            {
                visuals[i] = new SlotVisual(
                    i, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, DeckTestRig.MinerKey, SlotGridModel.BadgeKeyOf(MachineVisualState.Running),
                    MachineVisualState.Running.ToString(), false, false, i == selected, 0, "Slot " + (i + 1));
            }

            return visuals;
        }

        [TestCaseSource(nameof(Cases))]
        public void TheSelectionFrameStaysVisibleAboveEveryMachineAndInsideTheVisibleRectangle(ScreenClass screen, int text, bool bays)
        {
            var layout = DenseLayout(screen, bays);
            var model = Fitted(screen, text, layout, out var fitRect);
            var cardBand = Visible(screen, text);
            var grid = rig.NewGrid(rig.Catalog(), layout);
            for (var i = 0; i < layout.LocationCount; i++)
            {
                var id = new BuildingLocationId(i);
                if (screen.Card)
                {
                    // The card opens: the camera keeps the selected machine inside the band above it.
                    model.OpenSheet(cardBand, layout.FootprintOf(id));
                }

                grid.SetProjectedPixelsPerCell(model.Scale * (float)Art);
                grid.Render(Visuals(layout.LocationCount, i));
                var frame = grid.RendererOf(i, SlotGridView.SlotRendererRole.Frame);
                Assert.That(frame, Is.Not.Null, $"location {i} has a frame renderer");
                Assert.That(frame.enabled && frame.sprite != null, Is.True, $"{screen.Name} {text} %: the frame of the selected location {i} is drawn");
                for (var j = 0; j < layout.LocationCount; j++)
                {
                    var machine = grid.RendererOf(j, SlotGridView.SlotRendererRole.Machine);
                    Assert.That(machine.sortingOrder, Is.LessThan(frame.sortingOrder), $"the frame of {i} draws above the machine art of {j}");
                }

                // Its footprint lies inside the visible rectangle at the camera's scale. Below the readable floor the factory itself does not fit: nothing to claim there.
                if (screen.Card || !model.BelowFloor)
                {
                    var footprint = layout.FootprintOf(id);
                    var low = model.WorldToScreen(footprint.min, model.Position, model.Scale);
                    var high = model.WorldToScreen(footprint.max, model.Position, model.Scale);
                    var area = screen.Card ? cardBand : fitRect;
                    Assert.That(low.x, Is.GreaterThanOrEqualTo(area.xMin - 1.1f), $"{screen.Name} {text} %: footprint {i} left");
                    Assert.That(high.x, Is.LessThanOrEqualTo(area.xMax + 1.1f), $"{screen.Name} {text} %: footprint {i} right");
                    Assert.That(low.y, Is.GreaterThanOrEqualTo(area.yMin - 1.1f), $"{screen.Name} {text} %: footprint {i} bottom");
                    Assert.That(high.y, Is.LessThanOrEqualTo(area.yMax + 1.1f), $"{screen.Name} {text} %: footprint {i} top");
                }

                if (screen.Card)
                {
                    model.CloseSheet(fitRect);
                }
            }
        }

        // ---------------------------------------------------------------------------------------------- separation in points at n_min

        [TestCaseSource(nameof(Cases))]
        public void TheHitShapesAreDisjointAndTheirSeparationAtNMinIsMeasuredInPoints(ScreenClass screen, int text, bool bays)
        {
            var layout = DenseLayout(screen, bays);
            var settings = new RunZoomSettings().ToScaleSettings();
            var nMin = CameraScaleModel.MinScale(settings, screen.PixelsPerPoint);
            var ppu = settings.ArtPixelsPerCell;

            var heightPoints = Points(layout.HitHeightWorld, nMin, ppu, screen.PixelsPerPoint);
            Assert.That(heightPoints, Is.GreaterThanOrEqualTo(layout.Pitch.MinHitPoints), $"{screen.Name}: the hit height at n_min = {nMin} is {heightPoints:0.0} pt");
            var widthPoints = Points(Mathf.Min(layout.CellWidth, SlotGridLayout.HitWidthPixels / (float)Art), nMin, ppu, screen.PixelsPerPoint);
            Assert.That(widthPoints, Is.GreaterThanOrEqualTo(layout.Pitch.MinHitPoints), $"{screen.Name}: the hit width at n_min is {widthPoints:0.0} pt");

            var smallest = float.MaxValue;
            for (var i = 0; i < layout.LocationCount; i++)
            {
                var a = layout.HitShapeOf(new BuildingLocationId(i));
                for (var j = i + 1; j < layout.LocationCount; j++)
                {
                    var b = layout.HitShapeOf(new BuildingLocationId(j));
                    Assert.That(FactoryWorldLayout.Overlaps(a.Cell, b.Cell), Is.False, $"{screen.Name}: the cells of {i} and {j} overlap");

                    // The separation of two diamonds clipped to disjoint cells, along the axis of their neighbourhood: the gap between the clipped extents.
                    var dx = Mathf.Abs(a.Centre.x - b.Centre.x);
                    var dy = Mathf.Abs(a.Centre.y - b.Centre.y);
                    float gap;
                    if (dx < 1e-4f)
                    {
                        gap = dy - 2f * Mathf.Min(a.HalfHeight, layout.CellHeight * 0.5f);
                    }
                    else if (dy < 1e-4f)
                    {
                        gap = dx - 2f * Mathf.Min(a.HalfWidth, layout.CellWidth * 0.5f);
                    }
                    else
                    {
                        continue;
                    }

                    Assert.That(gap, Is.GreaterThanOrEqualTo(-1e-4f), $"{screen.Name}: the hit shapes of {i} and {j} overlap");
                    smallest = Mathf.Min(smallest, Points(gap, nMin, ppu, screen.PixelsPerPoint));
                }
            }

            TestContext.WriteLine($"{screen.Name} text {text} % {(bays ? "bays" : "plain")}: n_min {nMin}, hit {widthPoints:0.0} x {heightPoints:0.0} pt, smallest hit-shape separation {smallest:0.00} pt");
            Assert.That(smallest, Is.GreaterThanOrEqualTo(-1e-3f), "touching shapes have a separation of 0 pt (float rounding aside), never a negative one");
        }

        // ---------------------------------------------------------------------------------------------- cue anchors

        [TestCaseSource(nameof(Cases))]
        public void TheBadgeAnchorOfEveryMachineMapsToItsOwnerAlsoInsideABay(ScreenClass screen, int text, bool bays)
        {
            var layout = DenseLayout(screen, bays);
            var model = Fitted(screen, text, layout, out _);
            var groups = new HashSet<int>();
            for (var i = 0; i < layout.LocationCount; i++)
            {
                var id = new BuildingLocationId(i);
                var anchor = layout.AnchorOf(id) + StateCueGeometry.BadgeAnchorOffset;
                Assert.That(layout.TryCellOwner(anchor, out var owner) && owner == id, Is.True, $"{screen.Name}: the badge anchor of {i} maps to {i}");
                var tapped = Tapped(model, anchor, screen, out var onScreen);
                if (onScreen)
                {
                    Assert.That(layout.TryCellOwner(tapped, out owner) && owner == id, Is.True, $"{screen.Name}: also after the pixel round trip of the camera");
                }

                groups.Add(layout.GroupOf(id));
            }

            Assert.That(groups.Count, Is.EqualTo(bays ? (layout.ColumnCount == 3 ? 8 : 6) : layout.LocationCount), "bays pair side-by-side machines; each keeps its own anchor");
        }

        // ---------------------------------------------------------------------------------------------- the overhang measurement

        [Test]
        public void TheDepthOfAFrontMachinesArtOverANeighboursHitShapeIsMeasuredInPointsAtNMin()
        {
            // The overhang the contract allows: the machine canvas reaches 49 art px above its pivot. At the F006 pitch the machine behind already starts its hit diamond
            // 34 px above the front pivot; at the dense pitch 26 px. That art is drawn over the neighbour's hit shape, and a tap there selects the neighbour (art above the
            // footprint never captures a tap). The numbers are the input of the owner decision on overhang art; the test fails only when the measurement is not finite.
            const int CanvasTopAbovePivotPixels = 49;
            var lines = new List<string>();
            foreach (var pitch in new[] { LayoutPitch.F006, DenseLayouts.Dense })
            {
                var layout = DenseLayouts.Shipped(3, pitch);
                var front = new BuildingLocationId(layout.LocationCount - 1);
                var behind = new BuildingLocationId(layout.LocationCount - 1 - layout.ColumnCount);
                var frontTop = layout.AnchorOf(front).y + CanvasTopAbovePivotPixels / (float)Art;
                var behindShape = layout.HitShapeOf(behind);
                var behindBottom = Mathf.Max(behindShape.Centre.y - behindShape.HalfHeight, behindShape.Cell.yMin);
                var depthWorld = frontTop - behindBottom;
                Assert.That(float.IsNaN(depthWorld) || float.IsInfinity(depthWorld), Is.False);
                foreach (var screen in Classes)
                {
                    var settings = new RunZoomSettings().ToScaleSettings();
                    var nMin = CameraScaleModel.MinScale(settings, screen.PixelsPerPoint);
                    lines.Add($"pitch {pitch.PitchWorld.y * Art:0} px, {screen.Name}: overhang over the neighbour's hit shape {depthWorld * Art:0.0} art px = {Points(depthWorld, nMin, settings.ArtPixelsPerCell, screen.PixelsPerPoint):0.0} pt at n_min {nMin}");
                }
            }

            TestContext.WriteLine(string.Join("\n", lines));
            Assert.That(lines, Is.Not.Empty);
        }

        // T610 review F3: where the F006 cue boxes sit against the own lattice cell. The badge anchor stays in its own cell at the dense pitch; the marker and upgrade
        // anchors (28 px above the pivot) do not. T611 owns the indicator anchors; the numbers below are its input.
        [Test]
        public void TheExtentsOfTheBadgeAndTheMarkersAgainstTheOwnCellAreLoggedAtTheDensePitch()
        {
            var lines = new List<string>();
            var markerCentresInCell = new Dictionary<float, bool>();
            foreach (var pitch in new[] { LayoutPitch.F006, DenseLayouts.Dense })
            {
                var layout = DenseLayouts.Shipped(3, pitch);
                var id = new BuildingLocationId(layout.LocationCount - 1);
                var pivot = layout.AnchorOf(id);
                var cell = layout.LocationCellRectOf(id);
                var cellLow = (cell.yMin - pivot.y) * Art;
                var cellHigh = (cell.yMax - pivot.y) * Art;
                var markerSize = StateCueGeometry.MarkerSizeWorld;
                var boxes = new[]
                {
                    ("badge (box + tail)", StateCueGeometry.BadgeExtentBox(), StateCueGeometry.BadgeAnchorOffset),
                    ("marker M1", StateCueGeometry.MarkerBox(0), StateCueGeometry.Marker1Offset),
                    ("marker M2", StateCueGeometry.MarkerBox(1), StateCueGeometry.Marker2Offset),
                    ("upgrade marker (11 px box)", new Rect(StateCueGeometry.UpgradeMarkerOffset - new Vector2(markerSize, markerSize) * 0.5f, new Vector2(markerSize, markerSize)), StateCueGeometry.UpgradeMarkerOffset),
                };

                foreach (var (name, box, anchor) in boxes)
                {
                    var low = box.yMin * Art;
                    var high = box.yMax * Art;
                    var anchorInCell = anchor.y * Art >= cellLow && anchor.y * Art < cellHigh;
                    lines.Add($"pitch {pitch.PitchWorld.y * Art:0} px, {name}: y {low:0.0}..{high:0.0} px above the pivot, own cell {cellLow:0.0}..{cellHigh:0.0}; reaches {Mathf.Max(0f, high - cellHigh):0.0} px into the cell behind; anchor at {anchor.y * Art:0.0} px is {(anchorInCell ? "inside" : "OUTSIDE")} the own cell");
                    if (name.StartsWith("marker M1"))
                    {
                        markerCentresInCell[pitch.PitchWorld.y] = anchorInCell;
                    }

                    if (name.StartsWith("badge"))
                    {
                        Assert.That(anchorInCell, Is.True, $"pitch {pitch.PitchWorld.y * Art:0} px: the badge anchor stays in its own cell");
                    }
                }
            }

            TestContext.WriteLine(string.Join("\n", lines));
            Assert.That(markerCentresInCell[LayoutPitch.F006.PitchWorld.y], Is.True, "at the F006 pitch the marker anchors lie inside the own cell (29.5 px above the pivot)");
        }
    }
}
