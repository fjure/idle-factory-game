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
    /// T617 (F007 direction A): <see cref="MachineIndicatorView"/> and <see cref="LookProfile.CueAnchors"/> are wired into the world views for a prototype look. The one switch path
    /// (<see cref="LookProfileWorldViews"/>) hands the indicator view the catalog and the cue anchors of the active look; a look whose catalog has no glyph (F006) draws none, so the
    /// shipped look is unchanged. The bootstrap builds the view only for a look that draws the plated family (<c>CoreGameFoundationBootstrap.EnsureIndicatorView</c>).
    /// </summary>
    public sealed class F007AWorldWiringTests
    {
        private readonly DeckTestRig rig = new DeckTestRig();

        [TearDown]
        public void TearDown() => rig.Dispose();

        private PresentationSpriteCatalog GlyphCatalog()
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
                var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 24f, 0, SpriteMeshType.FullRect);
                sprite.name = key;
                rig.Owned.Add(texture);
                rig.Owned.Add(sprite);
                entries.Add(new PresentationSpriteEntry(key, sprite));
                requirements.Add(new PresentationSpriteRequirement(key, size / 24f, size / 24f, 0.5f, 0.5f, 1, 1, false));
            }

            var catalog = new PresentationSpriteCatalog();
            catalog.Configure(entries, requirements);
            Assert.That(catalog.IsValid, Is.True, catalog.Error);
            return catalog;
        }

        // Every occupied slot in a stopped state (waiting, missing input, storage full, paused, inactive in turn), so each one shows a glyph.
        private static SlotVisual[] Stopped(int count)
        {
            var visuals = new SlotVisual[count];
            for (var i = 0; i < count; i++)
            {
                var state = (MachineVisualState)(1 + i % 5);
                visuals[i] = new SlotVisual(
                    i, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, DeckTestRig.MinerKey, SlotGridModel.BadgeKeyOf(state), state.ToString(),
                    false, false, false, 0, "Slot " + (i + 1), upgradeMarker: false);
            }

            return visuals;
        }

        [Test]
        public void TheLookViewsGiveTheIndicatorViewTheCatalogAndTheCueAnchorsOfTheActiveLookAndAnF006ApplyDrawsNothing()
        {
            var layout = LatticeLayoutBuilder.Shipped(WorldOrientation.Portrait);
            var grid = rig.NewGrid(rig.Catalog(), layout);
            var host = new GameObject("indicator-view");
            rig.Owned.Add(host);
            var view = host.AddComponent<MachineIndicatorView>();
            var views = new LookProfileWorldViews(grid, null, null, null, null, null, null, null, null);
            Assert.That(views.IndicatorView, Is.Null, "no indicator view until a look that draws the plated family asks for one");
            views.UseIndicatorView(view);
            Assert.That(views.IndicatorView, Is.SameAs(view));

            // The prototype look: the glyph catalog, anchors derived from its own pitch (the F006 pitch here, so the F006 values).
            var prototype = LookProfile.Create(LookProfile.PrototypeAId, true, new PresentationSpriteCatalog(), LookProfileRequirementTable.F006(), 48);
            rig.Owned.Add(prototype);
            views.Apply(GlyphCatalog(), prototype.CueAnchors, false);
            grid.Render(Stopped(layout.LocationCount));
            Assert.That(view.Anchors, Is.EqualTo(prototype.CueAnchors));
            Assert.That(view.VisibleIndicatorCount, Is.EqualTo(layout.LocationCount), "every stopped machine shows its state glyph");
            var first = view.IndicatorRendererOf(0);
            var centre = (Vector2)first.transform.position + (Vector2)first.sprite.bounds.center;
            Assert.That(Vector2.Distance(centre, layout.AnchorOf(new BuildingLocationId(0)) + prototype.CueAnchors.IndicatorOffset), Is.LessThan(1e-4f),
                "the glyph is centred on the per-look indicator anchor");

            // Back to F006: the catalog has no glyph key, so the bound view draws nothing; the F006 look is unchanged by the wiring.
            views.Apply(rig.Catalog(), CueAnchors.F006, false);
            grid.Render(Stopped(layout.LocationCount));
            Assert.That(view.VisibleIndicatorCount, Is.EqualTo(0));
        }

        [Test]
        public void ALookViewsWithoutAnIndicatorViewAppliesExactlyAsBefore()
        {
            var layout = LatticeLayoutBuilder.Shipped(WorldOrientation.Portrait);
            var grid = rig.NewGrid(rig.Catalog(), layout);
            var views = new LookProfileWorldViews(grid, null, null, null, null, null, null, null, null);
            Assert.DoesNotThrow(() => views.Apply(rig.Catalog(), CueAnchors.F006, false));
            Assert.DoesNotThrow(() => views.Apply(rig.Catalog()));
            Assert.That(views.IndicatorView, Is.Null);
        }
    }
}
