using System;
using System.Collections.Generic;
using IdleFactory.Tests.PlayMode.F006;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEngine;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// T611 (F007, FR-027b, R10, AD-7, AD-8, T610 review F3). The cue anchors are per-look instance data (<see cref="CueAnchors"/>) derived from the layout pitch:
    /// <list type="bullet">
    /// <item><description>at the F006 pitch they are the <see cref="StateCueGeometry"/> constants bit for bit (the F006 look is unchanged);</description></item>
    /// <item><description>the indicator anchor lies inside the body and inside the hit area of its own machine, on the F006 lattice and on the dense one, with and without bays;</description></item>
    /// <item><description>no indicator, upgrade glyph, marker or badge extent overlaps a neighbour's indicator on any layout, and at the dense pitch every extent lies inside the own cell
    /// (the F006 marker and badge boxes left it by up to 13.5 px, finding F3);</description></item>
    /// <item><description>the view draws the glyph of the existing badge precedence only, none on a running machine, at the anchor, without steady-state allocation;</description></item>
    /// <item><description>T656 (R1, FR-029): a view given a fixed screen size draws the plate at 24 pt (the chevron at 0.78 of that) at any camera scale and pixels-per-point, keeps it on its
    /// anchor, and never overlaps a neighbour or leaves its own cell at the fit view of every screen class.</description></item>
    /// </list>
    /// </summary>
    public sealed class IndicatorAnchorTests
    {
        private const float Px = 1f / SlotGridLayout.Density;

        private readonly DeckTestRig rig = new DeckTestRig();

        [TearDown]
        public void TearDown() => rig.Dispose();

        public static readonly string[] LayoutNames = { "f006-portrait", "f006-landscape", "dense-3", "dense-4", "dense-bays-3", "dense-bays-4" };

        public static IEnumerable<TestCaseData> LayoutCases()
        {
            foreach (var name in LayoutNames)
            {
                yield return new TestCaseData(name).SetName("layout_" + name.Replace('-', '_'));
            }
        }

        public static IEnumerable<TestCaseData> DenseCases()
        {
            foreach (var name in LayoutNames)
            {
                if (name.StartsWith("dense", StringComparison.Ordinal))
                {
                    yield return new TestCaseData(name).SetName("layout_" + name.Replace('-', '_'));
                }
            }
        }

        private static FactoryWorldLayout Layout(string name)
        {
            switch (name)
            {
                case "f006-portrait": return LatticeLayoutBuilder.Shipped(WorldOrientation.Portrait);
                case "f006-landscape": return LatticeLayoutBuilder.Shipped(WorldOrientation.Landscape);
                case "dense-3": return DenseLayouts.Shipped(3, DenseLayouts.Dense);
                case "dense-4": return DenseLayouts.Shipped(4, DenseLayouts.Dense);
                case "dense-bays-3": return DenseLayouts.Shipped(3, DenseLayouts.DenseBays);
                case "dense-bays-4": return DenseLayouts.Shipped(4, DenseLayouts.DenseBays);
                default: throw new ArgumentException(name);
            }
        }

        private static Rect At(Rect relative, Vector2 pivot) => new Rect(pivot + relative.position, relative.size);

        private static bool Inside(Rect inner, Rect outer, float tolerance = 1e-3f) =>
            inner.xMin >= outer.xMin - tolerance && inner.xMax <= outer.xMax + tolerance && inner.yMin >= outer.yMin - tolerance && inner.yMax <= outer.yMax + tolerance;

        // ---------------------------------------------------------------------------------------------- F006 identity

        [Test]
        public void TheF006AnchorsAreTheStateCueGeometryConstantsBitForBit()
        {
            foreach (var anchors in new[] { CueAnchors.F006, CueAnchors.For(LayoutPitch.F006), CueAnchors.For(default), CueAnchors.For(new LayoutPitch(LayoutPitch.F006.PitchWorld, LayoutPitch.BaysRule, LayoutPitch.HitPointsFloor)) })
            {
                Assert.That(anchors.IsF006, Is.True);
                Assert.That(anchors.BadgeAnchorOffset, Is.EqualTo(StateCueGeometry.BadgeAnchorOffset));
                Assert.That(anchors.Marker1Offset, Is.EqualTo(StateCueGeometry.Marker1Offset));
                Assert.That(anchors.Marker2Offset, Is.EqualTo(StateCueGeometry.Marker2Offset));
                Assert.That(anchors.UpgradeMarkerOffset, Is.EqualTo(StateCueGeometry.UpgradeMarkerOffset));
                Assert.That(anchors.BadgeBox(), Is.EqualTo(StateCueGeometry.BadgeBox()));
                Assert.That(anchors.BadgeExtentBox(), Is.EqualTo(StateCueGeometry.BadgeExtentBox()));
                Assert.That(anchors.MarkerBox(0), Is.EqualTo(StateCueGeometry.MarkerBox(0)));
                Assert.That(anchors.MarkerBox(1), Is.EqualTo(StateCueGeometry.MarkerBox(1)));
                for (var k = 0; k < FactoryWorldLayout.KeepOutCount; k++)
                {
                    Assert.That(anchors.KeepOutBox(k), Is.EqualTo(k == 0 ? StateCueGeometry.BadgeExtentBox() : StateCueGeometry.MarkerBox(k - 1)), "keep-out " + k);
                }
            }

            Assert.That(CueAnchors.For(LayoutPitch.F006), Is.EqualTo(CueAnchors.F006));
            Assert.That(CueAnchors.For(DenseLayouts.Dense), Is.Not.EqualTo(CueAnchors.F006));
        }

        [TestCase(WorldOrientation.Portrait)]
        [TestCase(WorldOrientation.Landscape)]
        public void TheKeepOutsOfAnF006LayoutAreTheF006BoxesAroundTheAnchor(WorldOrientation orientation)
        {
            var layout = LatticeLayoutBuilder.Shipped(orientation);
            for (var i = 0; i < layout.LocationCount; i++)
            {
                var id = new BuildingLocationId(i);
                var pivot = layout.AnchorOf(id);
                for (var k = 0; k < FactoryWorldLayout.KeepOutCount; k++)
                {
                    var box = k == 0 ? StateCueGeometry.BadgeExtentBox() : StateCueGeometry.MarkerBox(k - 1);
                    Assert.That(layout.KeepOutOf(id, k), Is.EqualTo(new Rect(pivot + box.position, box.size)), $"location {i} keep-out {k}");
                }
            }
        }

        [Test]
        public void TheLookProfileDerivesItsAnchorsFromItsOwnPitch()
        {
            var f006 = LookProfile.CreateF006();
            var prototype = LookProfile.Create(LookProfile.PrototypeAId, true, new PresentationSpriteCatalog(), LookProfileRequirementTable.F006());
            rig.Owned.Add(f006);
            rig.Owned.Add(prototype);
            Assert.That(f006.CueAnchors, Is.EqualTo(CueAnchors.F006));
            Assert.That(prototype.CueAnchors, Is.EqualTo(CueAnchors.F006), "a prototype at the F006 pitch has the F006 anchors");
            prototype.ConfigureLayoutPitch(new LayoutPitchSettings { pitchWorld = DenseLayouts.Dense.PitchWorld, depthSelectsOverlap = true });
            Assert.That(prototype.CueAnchors, Is.EqualTo(CueAnchors.For(DenseLayouts.Dense)));
            Assert.That(prototype.CueAnchors, Is.Not.EqualTo(f006.CueAnchors));
            Assert.That(f006.UsesPlatedIndicators, Is.False);
        }

        // ---------------------------------------------------------------------------------------------- inside the body and the hit area

        [TestCaseSource(nameof(LayoutCases))]
        public void TheIndicatorAnchorIsInsideTheBodyAndTheHitAreaOfItsOwnMachine(string name)
        {
            var layout = Layout(name);
            var anchors = layout.CueAnchors;
            for (var i = 0; i < layout.LocationCount; i++)
            {
                var id = new BuildingLocationId(i);
                var pivot = layout.AnchorOf(id);
                var body = At(CueAnchors.BodyBox(), pivot);
                foreach (var (what, offset) in new[] { ("indicator", anchors.IndicatorOffset), ("upgrade glyph", anchors.UpgradeGlyphOffset) })
                {
                    var anchor = pivot + offset;
                    Assert.That(body.Contains(anchor), Is.True, $"{name}: the {what} anchor of {i} is inside the body {body}");
                    Assert.That(layout.TryHit(anchor, out var hit) && hit == id, Is.True, $"{name}: the {what} anchor of {i} is inside the hit area of {i}");
                    Assert.That(layout.TryCellOwner(anchor, out var owner) && owner == id, Is.True, $"{name}: the {what} anchor of {i} belongs to the cell of {i}");
                }
            }
        }

        // ---------------------------------------------------------------------------------------------- no overlap, inside the own cell

        [TestCaseSource(nameof(LayoutCases))]
        public void NoIndicatorOverlapsANeighboursIndicatorOrAnyOfItsCues(string name)
        {
            var layout = Layout(name);
            var anchors = layout.CueAnchors;
            var count = layout.LocationCount;
            for (var i = 0; i < count; i++)
            {
                var a = layout.AnchorOf(new BuildingLocationId(i));
                var mine = new[] { ("indicator", At(anchors.IndicatorBox(), a)), ("upgrade glyph", At(anchors.UpgradeGlyphBox(), a)) };

                // Own cues: the indicator clears both markers and the upgrade glyph; the upgrade glyph clears M2 (it is drawn only while M1 is free, so M1 is not claimed).
                Assert.That(FactoryWorldLayout.Overlaps(mine[0].Item2, At(anchors.MarkerBox(0), a)), Is.False, $"{name}: indicator of {i} against M1");
                Assert.That(FactoryWorldLayout.Overlaps(mine[0].Item2, At(anchors.MarkerBox(1), a)), Is.False, $"{name}: indicator of {i} against M2");
                Assert.That(FactoryWorldLayout.Overlaps(mine[0].Item2, mine[1].Item2), Is.False, $"{name}: indicator of {i} against its upgrade glyph");
                Assert.That(FactoryWorldLayout.Overlaps(mine[1].Item2, At(anchors.MarkerBox(1), a)), Is.False, $"{name}: upgrade glyph of {i} against M2");

                for (var j = 0; j < count; j++)
                {
                    if (i == j)
                    {
                        continue;
                    }

                    var b = layout.AnchorOf(new BuildingLocationId(j));
                    var others = new[]
                    {
                        ("indicator", At(anchors.IndicatorBox(), b)), ("upgrade glyph", At(anchors.UpgradeGlyphBox(), b)), ("badge extent", At(anchors.BadgeExtentBox(), b)),
                        ("marker M1", At(anchors.MarkerBox(0), b)), ("marker M2", At(anchors.MarkerBox(1), b)),
                    };
                    foreach (var (myName, myBox) in mine)
                    {
                        foreach (var (otherName, otherBox) in others)
                        {
                            Assert.That(FactoryWorldLayout.Overlaps(myBox, otherBox), Is.False, $"{name}: the {myName} of {i} overlaps the {otherName} of {j}");
                        }
                    }
                }
            }
        }

        [TestCaseSource(nameof(LayoutCases))]
        public void TheIndicatorAndTheUpgradeGlyphStayInsideTheirOwnCell(string name)
        {
            var layout = Layout(name);
            var anchors = layout.CueAnchors;
            for (var i = 0; i < layout.LocationCount; i++)
            {
                var id = new BuildingLocationId(i);
                var pivot = layout.AnchorOf(id);
                var cell = layout.LocationCellRectOf(id);
                Assert.That(Inside(At(anchors.IndicatorBox(), pivot), cell), Is.True, $"{name}: the indicator box of {i} lies in its cell {cell}");
                Assert.That(Inside(At(anchors.UpgradeGlyphBox(), pivot), cell), Is.True, $"{name}: the upgrade glyph box of {i} lies in its cell {cell}");
                Assert.That(anchors.InsideOwnCell(anchors.IndicatorBox()), Is.True, name + ": InsideOwnCell agrees for the indicator");
            }
        }

        // F3 of the T610 review: at the dense pitch the F006 marker, upgrade-marker and badge boxes left their own cell (markers by 8 px, the badge with its tail by 13.5 px, into the
        // cell behind). Derived per look, every extent now lies inside the own cell, so a neighbour's cell never holds any of them.
        [TestCaseSource(nameof(DenseCases))]
        public void TheMarkerAndBadgeExtentsLieInsideTheOwnCellAtTheDensePitch(string name)
        {
            var layout = Layout(name);
            var anchors = layout.CueAnchors;
            Assert.That(anchors.IsF006, Is.False, "the dense pitch derives its own anchors");
            var lines = new List<string>();
            for (var i = 0; i < layout.LocationCount; i++)
            {
                var id = new BuildingLocationId(i);
                var pivot = layout.AnchorOf(id);
                var cell = layout.LocationCellRectOf(id);
                var boxes = new[]
                {
                    ("badge extent", anchors.BadgeExtentBox()), ("marker M1", anchors.MarkerBox(0)), ("marker M2", anchors.MarkerBox(1)),
                    ("upgrade marker", anchors.UpgradeMarkerBox()),
                };
                foreach (var (what, box) in boxes)
                {
                    var world = At(box, pivot);
                    Assert.That(Inside(world, cell), Is.True, $"{name}: the {what} of {i} lies in its own cell (box {box.yMin / Px:0.0}..{box.yMax / Px:0.0} px, cell {(cell.yMin - pivot.y) / Px:0.0}..{(cell.yMax - pivot.y) / Px:0.0} px)");
                    Assert.That(Mathf.Max(0f, world.yMax - cell.yMax) / Px, Is.EqualTo(0f).Within(1e-2f), $"{name}: the {what} of {i} reaches into the cell behind");
                    if (i == 0)
                    {
                        lines.Add($"{name}: {what} {box.yMin / Px:0.0}..{box.yMax / Px:0.0} px above the pivot, cell {(cell.yMin - pivot.y) / Px:0.0}..{(cell.yMax - pivot.y) / Px:0.0}");
                    }
                }

                // The anchors themselves, in whole art pixels (P3).
                foreach (var offset in new[] { anchors.BadgeAnchorOffset, anchors.Marker1Offset, anchors.Marker2Offset, anchors.UpgradeMarkerOffset, anchors.IndicatorOffset, anchors.UpgradeGlyphOffset })
                {
                    Assert.That(offset.y / Px, Is.EqualTo(Mathf.Round(offset.y / Px)).Within(1e-3f), name + ": whole art pixels");
                }

                // The layout's keep-outs are these boxes.
                for (var k = 0; k < FactoryWorldLayout.KeepOutCount; k++)
                {
                    Assert.That(Inside(layout.KeepOutOf(id, k), cell), Is.True, $"{name}: keep-out {k} of {i} lies in its own cell");
                    for (var j = 0; j < layout.LocationCount; j++)
                    {
                        if (i == j)
                        {
                            continue;
                        }

                        for (var m = 0; m < FactoryWorldLayout.KeepOutCount; m++)
                        {
                            Assert.That(FactoryWorldLayout.Overlaps(layout.KeepOutOf(id, k), layout.KeepOutOf(new BuildingLocationId(j), m)), Is.False, $"{name}: keep-out {k} of {i} against keep-out {m} of {j}");
                        }
                    }
                }
            }

            TestContext.WriteLine(string.Join("\n", lines));
        }

        [Test]
        public void TheDenseShiftsAreTheLeastWholePixelsThatFit()
        {
            // 46 px cell: top edge 25.5 px above the pivot. Badge extent top 39, marker top 33.5, glyph top 25: shifts 14, 8 and 0.
            var anchors = CueAnchors.For(DenseLayouts.Dense);
            Assert.That((StateCueGeometry.BadgeAnchorOffset.y - anchors.BadgeAnchorOffset.y) / Px, Is.EqualTo(14f).Within(1e-3f));
            Assert.That((StateCueGeometry.Marker1Offset.y - anchors.Marker1Offset.y) / Px, Is.EqualTo(8f).Within(1e-3f));
            Assert.That((StateCueGeometry.UpgradeMarkerOffset.y - anchors.UpgradeMarkerOffset.y) / Px, Is.EqualTo(8f).Within(1e-3f));
            Assert.That(anchors.IndicatorOffset.y / Px, Is.EqualTo(CueAnchors.IndicatorCentreYPixels).Within(1e-3f), "the 26 px glyph box already fits: no shift");
            Assert.That(anchors.CellTop / Px, Is.EqualTo(25.5f).Within(1e-3f));
            Assert.That(anchors.BadgeExtentBox().yMax / Px, Is.LessThanOrEqualTo(25.5f + 1e-3f));
        }

        // ---------------------------------------------------------------------------------------------- the view

        private PresentationSpriteCatalog GlyphCatalog(Vector2 pivotPixels)
        {
            var entries = new List<PresentationSpriteEntry>();
            var requirements = new List<PresentationSpriteRequirement>();
            var size = IndicatorGlyphs.PlateSizePixels;
            foreach (var key in IndicatorGlyphs.AllKeys)
            {
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, false) { filterMode = FilterMode.Point, name = key };
                var pixels = new Color32[size * size];
                for (var p = 0; p < pixels.Length; p++)
                {
                    pixels[p] = new Color32(200, 200, 60, 255);
                }

                texture.SetPixels32(pixels);
                texture.Apply(false, false);
                var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), pivotPixels / size, SlotGridLayout.Density, 0, SpriteMeshType.FullRect);
                sprite.name = key;
                rig.Owned.Add(texture);
                rig.Owned.Add(sprite);
                entries.Add(new PresentationSpriteEntry(key, sprite));
                requirements.Add(new PresentationSpriteRequirement(key, size * Px, size * Px, pivotPixels.x / size, pivotPixels.y / size, 1, 1, false));
            }

            var catalog = new PresentationSpriteCatalog();
            catalog.Configure(entries, requirements);
            if (!catalog.IsValid)
            {
                throw new InvalidOperationException(catalog.Error);
            }

            return catalog;
        }

        private MachineIndicatorView NewView(SlotGridView grid, PresentationSpriteCatalog catalog, CueAnchors anchors)
        {
            var host = new GameObject("indicator-view");
            rig.Owned.Add(host);
            var view = host.AddComponent<MachineIndicatorView>();
            view.Configure(catalog, anchors);
            view.Bind(grid);
            return view;
        }

        // Slot i: state i % 6 of the badge precedence result (running first), a boost on every third slot, the upgrade flag on every second; slots 10 and 11 are empty and locked.
        private static SlotVisual[] Mixed(int count)
        {
            var visuals = new SlotVisual[count];
            for (var i = 0; i < count; i++)
            {
                if (i == count - 2)
                {
                    visuals[i] = new SlotVisual(i, SlotCondition.Empty, SlotGridModel.SlotEmptyKey, null, null, null, false, false, false, 0, "Slot " + (i + 1));
                }
                else if (i == count - 1)
                {
                    visuals[i] = new SlotVisual(i, SlotCondition.Locked, SlotGridModel.LockedKey(2), null, null, null, false, false, false, 2, "Slot " + (i + 1));
                }
                else
                {
                    var state = (MachineVisualState)(i % 6);
                    visuals[i] = new SlotVisual(
                        i, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, DeckTestRig.MinerKey, SlotGridModel.BadgeKeyOf(state), state.ToString(),
                        i % 3 == 0, false, false, 0, "Slot " + (i + 1), upgradeMarker: i % 2 == 0);
                }
            }

            return visuals;
        }

        [TestCaseSource(nameof(LayoutCases))]
        public void TheViewDrawsTheGlyphOfTheBadgePrecedenceAtTheAnchorAndNothingOnARunningMachine(string name)
        {
            var layout = Layout(name);
            var grid = rig.NewGrid(rig.Catalog(), layout);
            var view = NewView(grid, GlyphCatalog(new Vector2(IndicatorGlyphs.PlateSizePixels * 0.5f, IndicatorGlyphs.PlateSizePixels * 0.5f)), layout.CueAnchors);
            var visuals = Mixed(layout.LocationCount);
            grid.Render(visuals);

            var shown = 0;
            for (var i = 0; i < layout.LocationCount; i++)
            {
                var id = new BuildingLocationId(i);
                var pivot = layout.AnchorOf(id);
                var visual = visuals[i];
                var expectedKey = visual.Condition == SlotCondition.Occupied ? IndicatorGlyphs.KeyOf((MachineVisualState)(i % 6)) : null;
                Assert.That(view.IndicatorKeyOf(i), Is.EqualTo(expectedKey), $"{name}: slot {i}");
                Assert.That(MachineIndicatorView.GlyphKeyFor(visual, StateCueSet.Default), Is.EqualTo(expectedKey));
                var indicator = view.IndicatorRendererOf(i);
                Assert.That(indicator.enabled, Is.EqualTo(expectedKey != null), $"{name}: slot {i} indicator enabled");
                if (expectedKey != null)
                {
                    shown++;
                    Assert.That(indicator.sprite.name, Is.EqualTo(expectedKey));
                    var centre = (Vector2)indicator.transform.position + (Vector2)indicator.sprite.bounds.center;
                    var expected = pivot + layout.CueAnchors.IndicatorOffset;
                    Assert.That(Vector2.Distance(centre, expected), Is.LessThan(1e-4f), $"{name}: slot {i} indicator centre");
                    Assert.That(Inside(Rect.MinMaxRect(indicator.bounds.min.x, indicator.bounds.min.y, indicator.bounds.max.x, indicator.bounds.max.y), layout.LocationCellRectOf(id)), Is.True, $"{name}: slot {i} drawn bounds lie in its cell");
                }

                var showUpgrade = MachineIndicatorView.ShowsUpgradeGlyph(visual);
                var upgrade = view.UpgradeRendererOf(i);
                Assert.That(upgrade.enabled, Is.EqualTo(showUpgrade), $"{name}: slot {i} upgrade glyph");
                if (showUpgrade)
                {
                    var centre = (Vector2)upgrade.transform.position + (Vector2)upgrade.sprite.bounds.center;
                    Assert.That(Vector2.Distance(centre, pivot + layout.CueAnchors.UpgradeGlyphOffset), Is.LessThan(1e-4f), $"{name}: slot {i} upgrade glyph centre");
                    Assert.That(upgrade.sprite.name, Is.EqualTo(IndicatorGlyphs.UpgradeKey));
                }
            }

            Assert.That(view.VisibleIndicatorCount, Is.EqualTo(shown));
            // 12 slots: 10 occupied with the states 0..5, 0..3: running appears twice (slots 0 and 6) and draws nothing.
            Assert.That(shown, Is.EqualTo(8));
            Assert.That(view.IndicatorKeyOf(0), Is.Null, "slot 0 runs");
            Assert.That(view.IndicatorKeyOf(6), Is.Null, "slot 6 runs");
        }

        [Test]
        public void AViewWithAnOffCentrePivotSpriteStillCentresTheGlyphOnTheAnchor()
        {
            var layout = Layout("dense-3");
            var grid = rig.NewGrid(rig.Catalog(), layout);
            var view = NewView(grid, GlyphCatalog(Vector2.zero), layout.CueAnchors);
            grid.Render(Mixed(layout.LocationCount));
            var indicator = view.IndicatorRendererOf(1);
            Assert.That(indicator.enabled, Is.True);
            var centre = (Vector2)indicator.transform.position + (Vector2)indicator.sprite.bounds.center;
            Assert.That(Vector2.Distance(centre, layout.AnchorOf(new BuildingLocationId(1)) + layout.CueAnchors.IndicatorOffset), Is.LessThan(1e-4f));
        }

        [Test]
        public void TheF006CatalogHasNoGlyphKeysSoTheBoundViewDrawsNothing()
        {
            var layout = Layout("f006-portrait");
            var grid = rig.NewGrid(rig.Catalog(), layout);
            var view = NewView(grid, rig.Catalog(), CueAnchors.F006);
            grid.Render(Mixed(layout.LocationCount));
            Assert.That(view.VisibleIndicatorCount, Is.EqualTo(0));
            for (var i = 0; i < layout.LocationCount; i++)
            {
                Assert.That(view.UpgradeRendererOf(i).enabled, Is.False);
            }
        }

        [Test]
        public void TheViewFollowsALayoutChangeAndAnchorsOfTheNewLook()
        {
            var f006 = Layout("f006-portrait");
            var dense = Layout("dense-3");
            var grid = rig.NewGrid(rig.Catalog(), f006);
            var view = NewView(grid, GlyphCatalog(new Vector2(13, 13)), f006.CueAnchors);
            grid.Render(Mixed(12));
            view.Configure(GlyphCatalog(new Vector2(13, 13)), dense.CueAnchors);
            grid.SetLayout(dense);
            var indicator = view.IndicatorRendererOf(1);
            Assert.That(indicator.enabled, Is.True);
            var centre = (Vector2)indicator.transform.position + (Vector2)indicator.sprite.bounds.center;
            Assert.That(Vector2.Distance(centre, dense.AnchorOf(new BuildingLocationId(1)) + dense.CueAnchors.IndicatorOffset), Is.LessThan(1e-4f), "the glyph moved with the new layout and its anchors");
        }

        [Test]
        public void TheGlyphIsStaticSoReducedMotionAndTheSharedClockDoNotChangeIt()
        {
            var layout = Layout("dense-3");
            var grid = rig.NewGrid(rig.Catalog(), layout);
            var view = NewView(grid, GlyphCatalog(new Vector2(13, 13)), layout.CueAnchors);
            grid.Render(Mixed(layout.LocationCount));
            var before = new List<(string, Vector3, bool)>();
            for (var i = 0; i < layout.LocationCount; i++)
            {
                before.Add((view.IndicatorRendererOf(i).sprite == null ? null : view.IndicatorRendererOf(i).sprite.name, view.IndicatorRendererOf(i).transform.position, view.IndicatorRendererOf(i).enabled));
            }

            foreach (var frozen in new[] { true, false, true })
            {
                grid.AdvanceFrames(12345, frozen);
            }

            for (var i = 0; i < layout.LocationCount; i++)
            {
                var r = view.IndicatorRendererOf(i);
                Assert.That((r.sprite == null ? null : r.sprite.name, r.transform.position, r.enabled), Is.EqualTo(before[i]), "slot " + i);
            }
        }

        [Test]
        public void TheRefreshAllocatesNothingOnceWarm()
        {
            var layout = Layout("dense-3");
            var grid = rig.NewGrid(rig.Catalog(), layout);
            var view = NewView(grid, GlyphCatalog(new Vector2(13, 13)), layout.CueAnchors);
            var frames = new[] { Mixed(layout.LocationCount), Mixed(layout.LocationCount) };
            for (var i = 0; i < 4; i++)
            {
                view.Refresh(frames[i % 2]);
            }

            var allocations = GcAllocationCounter.Count(() =>
            {
                for (var i = 0; i < 100; i++)
                {
                    view.Refresh(frames[i % 2]);
                }
            });
            Assert.That(allocations, Is.EqualTo(0));
        }

        // ---------------------------------------------------------------------------------------------- T656: a fixed screen size

        // (name, pixels per point, pixel height): the classes of research R09 at the integer fit scale n_min.
        private static readonly (string Name, float PixelsPerPoint, int PixelHeight)[] ScreenClasses =
        {
            ("emuP", 2.625f, 2400), ("tabL", 2f, 1200), ("phoneL640x360", 1f, 360), ("phone2.0046", 2.0046f, 1920),
        };

        public static IEnumerable<TestCaseData> ScreenClassCases()
        {
            foreach (var (name, ppp, height) in ScreenClasses)
            {
                yield return new TestCaseData(ppp, height).SetName("class_" + name);
            }
        }

        private Camera NewCamera(int pixelHeight, float scale)
        {
            var host = new GameObject("indicator-camera");
            rig.Owned.Add(host);
            var camera = host.AddComponent<Camera>();
            var target = new RenderTexture(Mathf.Max(64, pixelHeight * 16 / 9), pixelHeight, 0);
            rig.Owned.Add(target);
            camera.targetTexture = target;
            camera.orthographic = true;
            camera.orthographicSize = CameraScaleModel.OrthographicSize(pixelHeight, 1, SlotGridLayout.Density) / scale;
            return camera;
        }

        private static float PlateSizePoints(SpriteRenderer renderer, Camera camera, float pixelsPerPoint) =>
            renderer.bounds.size.x * RunCameraFraming.PixelsPerCell(camera, pixelsPerPoint);

        [TestCaseSource(nameof(ScreenClassCases))]
        public void AFixedScreenSizeViewDrawsThePlateAt24PtAndTheChevronAtItsShareAtEveryZoom(float pixelsPerPoint, int pixelHeight)
        {
            var layout = Layout("dense-3");
            var grid = rig.NewGrid(rig.Catalog(), layout);
            var view = NewView(grid, GlyphCatalog(new Vector2(13, 13)), layout.CueAnchors);
            grid.Render(Mixed(layout.LocationCount));
            Assert.That(view.HasFixedScreenSize, Is.False);
            Assert.That(view.IndicatorWorldScale, Is.EqualTo(1f), "without a screen size the authored size is kept");

            var nMin = CameraScaleModel.MinScale(new RunZoomSettings().ToScaleSettings(), pixelsPerPoint);
            var camera = NewCamera(pixelHeight, nMin);
            view.UseFixedScreenSize(camera, () => pixelsPerPoint, IndicatorGlyphs.TargetPoints);
            Assert.That(view.HasFixedScreenSize, Is.True);

            foreach (var scale in new[] { nMin * 0.7f, nMin, nMin + 0.37f, nMin + 1f, nMin + 4f })
            {
                camera.orthographicSize = CameraScaleModel.OrthographicSize(pixelHeight, 1, SlotGridLayout.Density) / scale;
                view.RefreshScale();
                var shown = 0;
                var upgrades = 0;
                for (var i = 0; i < layout.LocationCount; i++)
                {
                    var anchorCentre = layout.AnchorOf(new BuildingLocationId(i)) + layout.CueAnchors.IndicatorOffset;
                    var indicator = view.IndicatorRendererOf(i);
                    if (indicator.enabled)
                    {
                        shown++;
                        Assert.That(PlateSizePoints(indicator, camera, pixelsPerPoint), Is.EqualTo(24f).Within(0.02f), $"{pixelsPerPoint} px/pt at scale {scale}: indicator {i}");
                        Assert.That(Vector2.Distance(indicator.bounds.center, anchorCentre), Is.LessThan(1e-4f), "the plate stays centred on its anchor");
                    }

                    var upgrade = view.UpgradeRendererOf(i);
                    if (upgrade.enabled)
                    {
                        upgrades++;
                        Assert.That(PlateSizePoints(upgrade, camera, pixelsPerPoint), Is.EqualTo(24f * IndicatorGlyphs.UpgradeSizeRatio).Within(0.02f), $"{pixelsPerPoint} px/pt at scale {scale}: chevron {i}");
                        Assert.That(Vector2.Distance(upgrade.bounds.center, layout.AnchorOf(new BuildingLocationId(i)) + layout.CueAnchors.UpgradeGlyphOffset), Is.LessThan(1e-4f));
                    }
                }

                Assert.That(shown, Is.EqualTo(8));
                Assert.That(upgrades, Is.GreaterThan(0));
            }

            // Back to the authored size (every look but R1).
            view.UseFixedScreenSize(null, null, 0f);
            Assert.That(view.HasFixedScreenSize, Is.False);
            Assert.That(view.IndicatorWorldScale, Is.EqualTo(1f));
            Assert.That(view.IndicatorRendererOf(1).transform.localScale, Is.EqualTo(Vector3.one));
        }

        [Test]
        public void TheFixedSizeFollowsACameraChange()
        {
            var layout = Layout("dense-3");
            var grid = rig.NewGrid(rig.Catalog(), layout);
            var view = NewView(grid, GlyphCatalog(new Vector2(13, 13)), layout.CueAnchors);
            grid.Render(Mixed(layout.LocationCount));
            var camera = NewCamera(360, 1f);
            view.UseFixedScreenSize(camera, () => 1f, IndicatorGlyphs.TargetPoints);
            var before = view.IndicatorWorldScale;
            camera.orthographicSize *= 0.5f; // zoom in by two
            // LateUpdate calls the same method every frame; calling it directly keeps the test deterministic.
            view.RefreshScale();
            Assert.That(view.IndicatorWorldScale, Is.EqualTo(before * 0.5f).Within(1e-4f), "zooming in by 2 halves the world size of the plate: its size on screen stays 24 pt");
        }

        // The R1 UI/UX note: at 640 x 360 (and on every class) the drawn plates and chevrons do not overlap a neighbour's and stay inside their own cell at the fit view.
        [TestCaseSource(nameof(ScreenClassCases))]
        public void TheFixedSizePlatesNeverOverlapANeighbourOrLeaveTheirCellAtTheFitView(float pixelsPerPoint, int pixelHeight)
        {
            var nMin = CameraScaleModel.MinScale(new RunZoomSettings().ToScaleSettings(), pixelsPerPoint);
            foreach (var name in LayoutNames)
            {
                var layout = Layout(name);
                var grid = rig.NewGrid(rig.Catalog(), layout);
                var view = NewView(grid, GlyphCatalog(new Vector2(13, 13)), layout.CueAnchors);
                var camera = NewCamera(pixelHeight, nMin);
                view.UseFixedScreenSize(camera, () => pixelsPerPoint, IndicatorGlyphs.TargetPoints);
                var visuals = Mixed(layout.LocationCount);
                for (var i = 0; i < visuals.Length; i++)
                {
                    if (visuals[i].Condition == SlotCondition.Occupied)
                    {
                        // Every occupied slot shows a plate and a chevron here: the worst case for overlap (the view still follows the badge precedence for the state).
                        visuals[i] = new SlotVisual(i, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, DeckTestRig.MinerKey, SlotGridModel.BadgeKeyOf(MachineVisualState.MissingInput), "MissingInput", false, false, false, 0, "Slot " + (i + 1), upgradeMarker: true);
                    }
                }

                grid.Render(visuals);
                var drawn = new List<(string, Rect)>();
                for (var i = 0; i < layout.LocationCount; i++)
                {
                    var cell = layout.LocationCellRectOf(new BuildingLocationId(i));
                    foreach (var (what, renderer) in new[] { ("indicator", view.IndicatorRendererOf(i)), ("chevron", view.UpgradeRendererOf(i)) })
                    {
                        if (!renderer.enabled)
                        {
                            continue;
                        }

                        var box = Rect.MinMaxRect(renderer.bounds.min.x, renderer.bounds.min.y, renderer.bounds.max.x, renderer.bounds.max.y);
                        Assert.That(Inside(box, cell), Is.True, $"{name} {pixelsPerPoint} px/pt: the {what} of {i} lies in its own cell");
                        drawn.Add(($"{what} {i}", box));
                    }
                }

                Assert.That(drawn.Count, Is.GreaterThan(layout.LocationCount));
                for (var a = 0; a < drawn.Count; a++)
                {
                    for (var b = a + 1; b < drawn.Count; b++)
                    {
                        Assert.That(FactoryWorldLayout.Overlaps(drawn[a].Item2, drawn[b].Item2), Is.False, $"{name} {pixelsPerPoint} px/pt: {drawn[a].Item1} overlaps {drawn[b].Item1}");
                    }
                }
            }
        }

        [Test]
        public void TheFixedSizeRefreshAllocatesNothingOnceWarm()
        {
            var layout = Layout("dense-3");
            var grid = rig.NewGrid(rig.Catalog(), layout);
            var view = NewView(grid, GlyphCatalog(new Vector2(13, 13)), layout.CueAnchors);
            var camera = NewCamera(360, 1f);
            view.UseFixedScreenSize(camera, () => 1f, IndicatorGlyphs.TargetPoints);
            var frames = new[] { Mixed(layout.LocationCount), Mixed(layout.LocationCount) };
            for (var i = 0; i < 4; i++)
            {
                view.Refresh(frames[i % 2]);
            }

            var allocations = GcAllocationCounter.Count(() =>
            {
                for (var i = 0; i < 100; i++)
                {
                    camera.orthographicSize = 7.5f + (i % 5) * 0.1f;
                    view.RefreshScale();
                    view.Refresh(frames[i % 2]);
                }
            });
            Assert.That(allocations, Is.EqualTo(0));
        }

        // ---------------------------------------------------------------------------------------------- T656 remediation: one upgrade cue per slot

        private static int UpgradeCues(SlotGridView grid, MachineIndicatorView view, int slot)
        {
            var legacy = grid.RendererOf(slot, SlotGridView.SlotRendererRole.UpgradeMarker);
            return (legacy != null && legacy.enabled ? 1 : 0) + (view.UpgradeRendererOf(slot).enabled ? 1 : 0);
        }

        [Test]
        public void ThePlatedLookDrawsExactlyOneUpgradeCuePerUpgradableSlotAndNoF006Marker()
        {
            var layout = Layout("dense-3");
            var grid = rig.NewGrid(rig.Catalog(), layout);
            var view = NewView(grid, GlyphCatalog(new Vector2(13, 13)), layout.CueAnchors);
            var visuals = Mixed(layout.LocationCount);

            // What the old wiring did: both the F006 marker and the plated chevron on one upgradable slot.
            grid.Render(visuals);
            var doubled = 0;
            for (var i = 0; i < layout.LocationCount; i++)
            {
                doubled += MachineIndicatorView.ShowsUpgradeGlyph(visuals[i]) && UpgradeCues(grid, view, i) == 2 ? 1 : 0;
            }

            Assert.That(doubled, Is.GreaterThan(0), "precondition: with the F006 marker on, the plated look would draw two cues");

            // The plated look (the profile switch sets this): the chevron is the plated glyph only.
            grid.LegacyUpgradeMarker = false;
            var upgradable = 0;
            for (var i = 0; i < layout.LocationCount; i++)
            {
                var expected = MachineIndicatorView.ShowsUpgradeGlyph(visuals[i]) ? 1 : 0;
                upgradable += expected;
                Assert.That(UpgradeCues(grid, view, i), Is.EqualTo(expected), "slot " + i);
                Assert.That(grid.RendererOf(i, SlotGridView.SlotRendererRole.UpgradeMarker).enabled, Is.False, "the F006 marker is off under a plated look: slot " + i);
            }

            Assert.That(upgradable, Is.GreaterThan(0));

            // Later renders keep it off.
            grid.Render(visuals);
            for (var i = 0; i < layout.LocationCount; i++)
            {
                Assert.That(grid.RendererOf(i, SlotGridView.SlotRendererRole.UpgradeMarker).enabled, Is.False, "after a render, slot " + i);
            }
        }

        [Test]
        public void TheF006LookStillDrawsItsOwnUpgradeMarkerAndNoPlatedChevron()
        {
            var layout = Layout("f006-portrait");
            var grid = rig.NewGrid(rig.Catalog(), layout);
            var view = NewView(grid, rig.Catalog(), CueAnchors.F006); // an F006 catalog has no glyph keys: the view draws nothing
            Assert.That(grid.LegacyUpgradeMarker, Is.True, "the default is the F006 behaviour");
            var visuals = Mixed(layout.LocationCount);
            grid.Render(visuals);
            var upgradable = 0;
            for (var i = 0; i < layout.LocationCount; i++)
            {
                var expected = MachineIndicatorView.ShowsUpgradeGlyph(visuals[i]) ? 1 : 0;
                upgradable += expected;
                Assert.That(grid.RendererOf(i, SlotGridView.SlotRendererRole.UpgradeMarker).enabled, Is.EqualTo(expected == 1), "the F006 marker, slot " + i);
                Assert.That(view.UpgradeRendererOf(i).enabled, Is.False, "no plated chevron under the F006 catalog, slot " + i);
                Assert.That(UpgradeCues(grid, view, i), Is.EqualTo(expected), "exactly one cue, slot " + i);
            }

            Assert.That(upgradable, Is.GreaterThan(0));

            // Leaving a plated look returns the marker without a new render.
            grid.LegacyUpgradeMarker = false;
            grid.LegacyUpgradeMarker = true;
            for (var i = 0; i < layout.LocationCount; i++)
            {
                Assert.That(grid.RendererOf(i, SlotGridView.SlotRendererRole.UpgradeMarker).enabled, Is.EqualTo(MachineIndicatorView.ShowsUpgradeGlyph(visuals[i])), "restored, slot " + i);
            }
        }
    }
}
