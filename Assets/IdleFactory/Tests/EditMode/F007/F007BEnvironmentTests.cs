using System.Collections.Generic;
using System.Linq;
using IdleFactory.Editor.Art;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace IdleFactory.Tests.EditMode.F007
{
    /// <summary>
    /// T623 (F007-B, FR-008, FR-023, FR-024, FR-025, FR-030, FR-031, SC-007, SC-010): the proposed pitch of look B, the site environment plan of the B art set (the planner is the one of look A), the keys
    /// and sizes of the B art in the profile, the layered machines the profile binds, and the rules every cosmetic infrastructure element answers to.
    /// </summary>
    [TestFixture]
    public sealed class F007BEnvironmentTests
    {
        private static LookProfile profile;
        private static readonly SiteArtSet B = SiteArtSet.B;

        [OneTimeSetUp]
        public void LoadProfile()
        {
            profile = AssetDatabase.LoadAssetAtPath<LookProfile>(F007BArtIntegration.ProfilePath);
            Assert.That(profile, Is.Not.Null, F007BArtIntegration.ProfilePath);
        }

        private static FactoryWorldLayout Layout(int columns = 3)
        {
            var orientation = columns == 4 ? WorldOrientation.Landscape : WorldOrientation.Portrait;
            var rows = (LatticeLayoutBuilder.ShippedLocationCount + columns - 1) / columns;
            var cells = new List<Vector2Int>();
            for (var i = 0; i < LatticeLayoutBuilder.ShippedLocationCount; i++)
            {
                cells.Add(new Vector2Int(i % columns, rows - 1 - i / columns));
            }

            var pitch = LayoutPitchSettings.F007B().ToPitch();
            return new FactoryWorldLayout("b-site-12x" + columns, cells, orientation, WorldCompositionSettings.DefaultComposition(orientation).WithPitch(pitch));
        }

        private static SiteEnvironmentPlan Plan(FactoryWorldLayout layout, int stage, int tier) => SiteEnvironmentPlan.Build(layout, stage, tier, B);

        // ---- the pitch ----------------------------------------------------------------------------------------------------------------------------

        [Test]
        public void TheProposedPitchIs72By48ArtPixelsWholePixelsAtTheLookDensityAndSaysThatDepthDecidesTheTap()
        {
            var pitch = LayoutPitchSettings.F007B().ToPitch();
            Assert.That(pitch.PitchWorld.x * SlotGridLayout.Density, Is.EqualTo(72f).Within(1e-3f));
            Assert.That(pitch.PitchWorld.y * SlotGridLayout.Density, Is.EqualTo(48f).Within(1e-3f));
            Assert.That(pitch.PitchWorld.x * 128f, Is.EqualTo(384f).Within(1e-3f), "one cell is 384 px wide at 128 PPU");
            Assert.That(pitch.PitchWorld.y * 128f, Is.EqualTo(256f).Within(1e-3f), "and 256 px high");
            Assert.That(pitch.DepthSelectsOverlap, Is.True);
            Assert.That(pitch.MinHitPoints, Is.EqualTo(LayoutPitch.HitPointsFloor));
            Assert.That(pitch.Problems(), Is.Empty);
            Assert.That(pitch.PitchWorld.y * SlotGridLayout.Density, Is.LessThan(LayoutPitch.F006RowPitchPixels), "this is the denser pitch");
        }

        [Test]
        public void TheProfileAssetCarriesThePitchOwnsTheSiteAndResolvesEveryKeyAndLayer()
        {
            Assert.That(profile.LayoutPitch, Is.EqualTo(LayoutPitchSettings.F007B().ToPitch()));
            Assert.That(profile.UsesSiteEnvironment, Is.True);
            Assert.That(profile.EnvironmentFamily, Is.EqualTo(LookProfile.SiteEnvironmentFamilyB));
            Assert.That(profile.SiteArt, Is.SameAs(B));
            Assert.That(profile.FirstProblem(), Is.Null);
            Assert.That(F007BArtIntegration.ProfileProblem(), Is.Null, "every key of the B art resolves with its size, pivot and frame count, and every layer of every layered machine is in the catalog");
        }

        // ---- the art of the profile ------------------------------------------------------------------------------------------------------------------

        [Test]
        public void EveryPieceOfTheSiteTableHasItsCatalogEntryWithTheSizeAndPivotOfTheTable()
        {
            var catalog = profile.SpriteCatalog;
            catalog.UseRequirementTable(profile.RequirementTable);
            Assert.That(catalog.Validate(), Is.True, catalog.Error);
            Assert.That(B.AllArt.Count, Is.EqualTo(20), "the A set has 21 pieces; B has no containers (not in the B purpose list)");
            foreach (var art in B.AllArt)
            {
                Assert.That(catalog.TryGetEntry(art.Key, out var entry), Is.True, art.Key);
                var rect = entry.Sprite.rect;
                Assert.That((int)rect.width, Is.EqualTo(art.WidthPixels), art.Key);
                Assert.That((int)rect.height, Is.EqualTo(art.HeightPixels), art.Key);
                Assert.That(entry.Sprite.pivot.x / rect.width, Is.EqualTo(art.PivotX).Within(1e-3f), art.Key);
                Assert.That(entry.Sprite.pivot.y / rect.height, Is.EqualTo(art.PivotY).Within(1e-3f), art.Key);
                Assert.That(entry.Sprite.pixelsPerUnit, Is.EqualTo(B.PixelsPerUnit), art.Key);
                Assert.That(entry.Sprite.pixelsPerUnit, Is.EqualTo(128f), art.Key);
                Assert.That(entry.Sprite.texture.filterMode, Is.EqualTo(FilterMode.Bilinear), art.Key);
            }
        }

        [Test]
        public void TheSiteTableEqualsThePipelineManifestsInCanvasAndPivot()
        {
            foreach (var art in B.AllArt)
            {
                var row = F007BArtIntegration.EnvironmentRowOf(art.Key);
                Assert.That(row.HasValue, Is.True, art.Key);
                Assert.That(row.Value.Canvas[0], Is.EqualTo(art.WidthPixels), art.Key);
                Assert.That(row.Value.Canvas[1], Is.EqualTo(art.HeightPixels), art.Key);
                Assert.That(row.Value.Pivot[0], Is.EqualTo(art.PivotX).Within(1e-4f), art.Key);
                Assert.That(row.Value.Pivot[1], Is.EqualTo(art.PivotY).Within(1e-4f), art.Key);
                Assert.That(art.WidthPixels, Is.LessThanOrEqualTo(508), art.Key + ": a canvas must fit the 512 px atlas page with its padding");
                Assert.That(art.HeightPixels, Is.LessThanOrEqualTo(508), art.Key);
            }
        }

        [Test]
        public void TheProfileHasTheFoundationsTheEffectsTheDepositAndTheLayersOfTheDepotAndTheMachines()
        {
            var catalog = profile.SpriteCatalog;
            var keys = new List<string>
            {
                "F003-SLOT-EMPTY", "F003-SLOT-OCCUPIED-BASE", "F003-SLOT-SELECTED-FRAME", "F003-SLOT-LOCKED-L2", "F003-SLOT-LOCKED-L3", "F003-SLOT-LOCKED-L4", "F003-SLOT-LOCKED-L5",
                "F004-LABEL-LOCK-L2", "F004-LABEL-LOCK-L3", "F004-LABEL-LOCK-L4", "F004-LABEL-LOCK-L5",
                "F006-FX-COMPLETION-POP", "F006-FX-UPGRADE-GLINT", "F006-FX-SPARK", "F006-FX-STEAM", "F006-FX-BUILD-DUST", "F006-FX-COMPLETION-HIGHLIGHT", "F006-FX-VEIN-CHIP",
                "F006-DEPOSIT-REST-S1", "F006-DEPOSIT-REST-S2", "F006-DEPOSIT-REST-S3", "F006-DEPOSIT-HIGHLIGHT",
                "F003-MACHINE-MINER", "F003-MACHINE-SMELTER", "F003-MACHINE-PRESS", "F003-MACHINE-ASSEMBLER", "F006-DEPOT-S1-EMPTY",
            };
            keys.AddRange(F007BArtIntegration.DepotFillKeys);
            foreach (var key in keys)
            {
                Assert.That(catalog.TryGetEntry(key, out _), Is.True, key);
            }
        }

        [Test]
        public void TheLookIndependentKeysAreListedByReferenceAndNoWorldArtOfAnotherLookIsListed()
        {
            var catalog = profile.SpriteCatalog;
            foreach (var key in F007AArtIntegration.SharedKeys())
            {
                Assert.That(catalog.TryGetEntry(key, out _), Is.True, key);
            }

            foreach (var key in new[] { "F006-GROUND-DECK", "F006-LINK-TRUNK", "F006-PROP-CRATE-SMALL", "F006-EDGE-WALL-FL", "F003-BADGE-WAITING", "F003-MARKER-BOOSTED", "F003-MARKER-OVERDRIVE", "F007-A-ENV-FLOOR" })
            {
                Assert.That(catalog.TryGetEntry(key, out _), Is.False, key + " is world art or a cue of another look and must not be listed (rule 3)");
            }
        }

        // ---- the layered machines of the profile -----------------------------------------------------------------------------------------------------

        [Test]
        public void TheProfileBindsEveryMachineKeyAndEveryDepotKeyOfEveryStageToItsLayers()
        {
            var layered = profile.LayeredMachines;
            Assert.That(layered, Is.Not.Null);
            Assert.That(layered.FirstProblem(), Is.Null);
            Assert.That(layered.CatalogProblem(profile.SpriteCatalog), Is.Null, "every layer of every binding is in the catalog");
            Assert.That(layered.AdditiveMaterial, Is.Not.Null);
            Assert.That(layered.MultiplyMaterial, Is.Not.Null);
            foreach (var key in new[] { "F003-MACHINE-MINER", "F003-MACHINE-SMELTER", "F003-MACHINE-PRESS", "F003-MACHINE-ASSEMBLER" })
            {
                Assert.That(layered.TryGet(key, out var layout), Is.True, key);
                Assert.That(layout.HasOverlay && layout.HasEmissive && layout.HasShadow, Is.True, key + " is drawn from four layers");
                Assert.That(layout.BaseKey, Is.EqualTo(key));
            }

            foreach (var stage in new[] { 1, 2, 3 })
            {
                foreach (var fill in F007BArtIntegration.DepotFills)
                {
                    Assert.That(layered.TryGet("F006-DEPOT-S" + stage + "-" + fill, out var layout), Is.True, "stage " + stage + " " + fill);
                    Assert.That(layout.BaseKey, Is.EqualTo("F006-DEPOT-S1-EMPTY"));
                    Assert.That(layout.HasOverlay, Is.EqualTo(fill != "EMPTY"), "a filled depot adds its fill still");
                }
            }

            Assert.That(layered.TryGet("F006-DEPOT-S9-FULL", out _), Is.False);
            Assert.That(layered.TryGet(null, out _), Is.False);
        }

        [Test]
        public void ALayeredBindingWithAMissingLayerOrNoMaterialsFailsClosed()
        {
            var copy = Object.Instantiate(profile);
            try
            {
                var good = profile.LayeredMachines;
                var layout = good.Bindings[0].layout;
                copy.ConfigureLayeredMachines(new[] { new LayeredMachineBinding("F003-MACHINE-MINER", layout) }, null, good.MultiplyMaterial);
                Assert.That(copy.FirstProblem(), Does.Contain("blend materials"));
                copy.ConfigureLayeredMachines(
                    new[] { new LayeredMachineBinding("F003-MACHINE-MINER", new LayeredMachineLayout("x", "F003-NOT-A-KEY", string.Empty, string.Empty, string.Empty, Vector2Int.zero, new Color32(255, 255, 255, 255), 1f)) },
                    good.AdditiveMaterial, good.MultiplyMaterial);
                Assert.That(copy.LayeredMachines.CatalogProblem(profile.SpriteCatalog), Does.Contain("F003-NOT-A-KEY"));
                copy.ConfigureLayeredMachines(new[] { new LayeredMachineBinding("F003-MACHINE-MINER", layout), new LayeredMachineBinding("F003-MACHINE-MINER", layout) }, good.AdditiveMaterial, good.MultiplyMaterial);
                Assert.That(copy.FirstProblem(), Does.Contain("bound twice"));
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }

        // ---- the plan --------------------------------------------------------------------------------------------------------------------------------

        [Test]
        public void EveryInfrastructureElementHasOnePurposeLineAndTheTraceTestAnswersNo()
        {
            var infrastructure = B.Infrastructure.ToList();
            Assert.That(infrastructure.Count, Is.EqualTo(14), "one entry per drawn infrastructure sprite (no containers in B)");
            foreach (var art in infrastructure)
            {
                Assert.That(art.Purpose, Is.Not.Null.And.Not.Empty, art.Key);
                Assert.That(art.TraceTest, Does.StartWith("No"), art.Key);
                var text = (art.Purpose + " " + art.TraceTest).ToLowerInvariant();
                foreach (var banned in new[] { "arrow", "chevron", "flow", "trunk", "feeds", "connects", "pylon", "power line", "sign", "road", "gate", "exit", "vehicle" })
                {
                    Assert.That(text, Does.Not.Contain(banned), art.Key);
                }
            }

            Assert.That(B.AllArt.Where(a => !a.IsInfrastructure).Select(a => a.Kind),
                Is.EquivalentTo(new[] { SiteElementKind.SkyZenith, SiteElementKind.SkyBand, SiteElementKind.Silhouette, SiteElementKind.Ground, SiteElementKind.Floor, SiteElementKind.SitePatch }));
        }

        [Test]
        public void ThePlanHasTheSamePurposeLinesAsThePipelineManifests()
        {
            var manifests = string.Concat(new[] { "infra", "boundary" }.Select(f => System.IO.File.ReadAllText("art-source/f007/prototype/B/environment/" + f + "/manifest.json")));
            foreach (var art in B.Infrastructure)
            {
                Assert.That(manifests, Does.Contain(art.Key));
                Assert.That(manifests, Does.Contain(art.Purpose), art.Key);
            }
        }

        [Test]
        public void ThePurposeLinesMatchWhereThePlanPlacesTheElement()
        {
            // The purpose lines say what the placement does (the T619 review): the tank stands on ground at the boundary, the conduit and the walkway are on the wall, the rail on the deck rim,
            // the drain along the front boundary, the gantry over the wall.
            var layout = Layout();
            var plan = Plan(layout, 2, 0);
            var deck = plan.Deck;
            Assert.That(plan.Of(SiteElementKind.Tank).Single().Rect.yMin, Is.EqualTo(deck.yMax).Within(1e-4f), "the tank stands at the back boundary");
            foreach (var kind in new[] { SiteElementKind.Conduit, SiteElementKind.Walkway })
            {
                var element = plan.Of(kind).Single();
                Assert.That(element.Rect.yMin, Is.GreaterThanOrEqualTo(deck.yMax - 1e-3f), kind + " is on the wall");
                Assert.That(element.Rect.yMax, Is.LessThanOrEqualTo(plan.Of(SiteElementKind.WallBack).Single().Rect.yMax + 1e-3f), kind + " stays within the height of the wall");
            }

            Assert.That(plan.Of(SiteElementKind.Rail).Single().Rect.yMin, Is.GreaterThanOrEqualTo(deck.yMin - 1e-3f), "the rail stands on the deck rim");
            Assert.That(plan.Of(SiteElementKind.Drain).Single().Rect.yMax, Is.LessThanOrEqualTo(deck.yMin), "the drain lies in the ground in front of the kerb");
            foreach (var upright in plan.Of(SiteElementKind.GantryUpright))
            {
                Assert.That(upright.Rect.yMin, Is.EqualTo(deck.yMax).Within(1e-4f), "an upright stands on the boundary ground");
            }
        }

        [Test]
        public void TheFloorCoversEveryDeckCellAndTheGroundSurroundsItAtTheDensePitch()
        {
            var layout = Layout();
            var plan = Plan(layout, 0, 0);
            var floor = plan.Of(SiteElementKind.Floor).Single();
            Assert.That(floor.Tiled, Is.True);
            foreach (var cell in layout.DeckCells)
            {
                Assert.That(floor.Rect.Contains(layout.PlateCentreAt(cell)), Is.True, "deck cell " + cell);
            }

            Assert.That(layout.CellWidth * 128f, Is.EqualTo(384f).Within(1e-2f), "the tile period equals the lattice pitch");
            Assert.That(layout.CellHeight * 128f, Is.EqualTo(256f).Within(1e-2f));
            Assert.That(floor.Rect.width, Is.EqualTo(Mathf.Round(layout.DeckBounds.width / layout.CellWidth) * layout.CellWidth).Within(1e-3f));
            var ground = plan.Of(SiteElementKind.Ground).Single();
            Assert.That(ground.Rect.xMin, Is.LessThan(floor.Rect.xMin - 5f * layout.CellWidth));
            Assert.That(ground.Rect.yMax, Is.EqualTo(plan.HorizonY).Within(1e-4f));
            Assert.That(plan.Of(SiteElementKind.Silhouette).Single().Rect.yMin, Is.EqualTo(plan.HorizonY).Within(1e-4f), "the far silhouette stands on the horizon");
        }

        [Test]
        public void TheStagesAddTheWallAndTheGantryAndNothingElseChangesTheBoundary()
        {
            var layout = Layout();
            var open = Plan(layout, 0, 0);
            var walled = Plan(layout, 1, 0);
            var gantry = Plan(layout, 2, 0);
            Assert.That(open.CountOf(SiteElementKind.WallBack) + open.CountOf(SiteElementKind.Conduit) + open.CountOf(SiteElementKind.Walkway) + open.CountOf(SiteElementKind.Buttress), Is.EqualTo(0));
            Assert.That(open.CountOf(SiteElementKind.KerbBack), Is.EqualTo(1));
            Assert.That(open.CountOf(SiteElementKind.GantryUpright), Is.EqualTo(0));
            Assert.That(walled.CountOf(SiteElementKind.WallBack), Is.EqualTo(1));
            Assert.That(walled.CountOf(SiteElementKind.WallSide), Is.EqualTo(2 * Mathf.RoundToInt(walled.Deck.height / layout.CellHeight)));
            Assert.That(walled.CountOf(SiteElementKind.KerbBack), Is.EqualTo(0));
            Assert.That(walled.CountOf(SiteElementKind.Buttress), Is.GreaterThan(0));
            Assert.That(gantry.CountOf(SiteElementKind.GantryUpright), Is.EqualTo(2));
            Assert.That(gantry.CountOf(SiteElementKind.GantryTruss), Is.EqualTo(1));
            Assert.That(gantry.CountOf(SiteElementKind.GantryLamp), Is.InRange(1, 2));
            foreach (var plan in new[] { open, walled, gantry })
            {
                Assert.That(plan.CountOf(SiteElementKind.Containers), Is.EqualTo(0), "the B set has no containers");
            }

            foreach (var kind in new[] { SiteElementKind.Floor, SiteElementKind.Ground, SiteElementKind.SkyBand, SiteElementKind.Silhouette, SiteElementKind.KerbFront, SiteElementKind.Tank })
            {
                Assert.That(open.CountOf(kind), Is.EqualTo(walled.CountOf(kind)), kind.ToString());
                Assert.That(open.CountOf(kind), Is.EqualTo(gantry.CountOf(kind)), kind.ToString());
            }
        }

        [Test]
        public void TheSideWallsRunFlushToTheCornersOnEveryRowAndTheRowsDrawFrontToBack()
        {
            var layout = Layout();
            var plan = Plan(layout, 1, 0);
            var deck = plan.Deck;
            var rows = Mathf.RoundToInt(deck.height / layout.CellHeight);
            var walls = plan.Elements.Where(e => e.Kind == SiteElementKind.WallSide).ToList();
            Assert.That(walls.Count, Is.EqualTo(2 * rows));
            foreach (var wall in walls)
            {
                Assert.That(wall.Tiled, Is.False);
                Assert.That(wall.Rect.xMax <= deck.xMin + 1e-4f || wall.Rect.xMin >= deck.xMax - 1e-4f, Is.True, "flush against the kerb, outside the deck");
            }

            // The footprint of every segment (the pivot of the art) is one lattice row: the first starts at the front corner and the last ends at the back corner, so the wall has no gap.
            var anchors = walls.Where(w => !w.FlipX).Select(w => w.Anchor.y).OrderBy(y => y).ToList();
            for (var row = 0; row < rows; row++)
            {
                Assert.That(anchors[row], Is.EqualTo(deck.yMin + (row + 0.5f) * layout.CellHeight).Within(1e-3f), "row " + row);
            }

            var orders = walls.Where(w => !w.FlipX).OrderBy(w => w.Anchor.y).Select(w => w.Order).ToList();
            for (var i = 1; i < orders.Count; i++)
            {
                Assert.That(orders[i], Is.LessThan(orders[i - 1]), "a row further back draws before the row in front of it, so the front row covers the foot of the segment behind");
            }

            var spares = plan.Elements.Where(e => e.Kind == SiteElementKind.Containers);
            Assert.That(spares, Is.Empty);
        }

        [Test]
        public void TheSitePatchOfFinishTierOneAppearsFromTierOneInTheBandCellNextToTheDepot()
        {
            var layout = Layout();
            Assert.That(Plan(layout, 0, 0).CountOf(SiteElementKind.SitePatch), Is.EqualTo(0));
            foreach (var tier in new[] { 1, 2, 3 })
            {
                var plan = Plan(layout, 0, tier);
                var patch = plan.Of(SiteElementKind.SitePatch).Single();
                Assert.That(plan.PatchCell, Is.Not.EqualTo(layout.DepotCell));
                Assert.That(plan.PatchCell, Is.Not.EqualTo(layout.DepositCell));
                Assert.That(layout.DeckCells.Contains(plan.PatchCell), Is.True);
                Assert.That(patch.Rect.center.x, Is.EqualTo(layout.PlateCentreAt(plan.PatchCell).x).Within(1e-4f));
                Assert.That(patch.Rect.width, Is.EqualTo(layout.CellWidth).Within(1e-3f), "the patch is one cell");
            }
        }

        [Test]
        public void NothingOfTheSiteDrawsAboveTheMachinesAndNoInfrastructureLiesOnAPlateFootprint()
        {
            foreach (var columns in new[] { 3, 4 })
            {
                var layout = Layout(columns);
                var plan = Plan(layout, 2, 3);
                foreach (var element in plan.Elements)
                {
                    Assert.That(element.SortingLayer, Is.EqualTo(SiteEnvironmentPlan.BaseLayer).Or.EqualTo(SiteEnvironmentPlan.DeckLayer), element.Art.Key);
                }

                for (var location = 0; location < layout.LocationCount; location++)
                {
                    var footprint = layout.FootprintOf(new BuildingLocationId(location));
                    foreach (var element in plan.Elements.Where(e => e.Art.IsInfrastructure))
                    {
                        Assert.That(FactoryWorldLayout.Overlaps(footprint, element.Rect), Is.False, element.Art.Key + " lies on the footprint of location " + location + " (" + columns + " columns)");
                    }
                }
            }
        }

        [Test]
        public void TheInfrastructureNeverCoversTheDepotOrTheVein()
        {
            var layout = Layout();
            var plan = Plan(layout, 2, 3);
            foreach (var element in plan.Elements.Where(e => e.Kind == SiteElementKind.Tank || e.Kind == SiteElementKind.Buttress))
            {
                Assert.That(FactoryWorldLayout.Overlaps(element.Rect, layout.DepotRect), Is.False, element.Art.Key + " covers the depot");
                Assert.That(FactoryWorldLayout.Overlaps(element.Rect, layout.DepositRect), Is.False, element.Art.Key + " covers the vein");
            }
        }

        [Test]
        public void ThePlanIsDeterministicAndTheASetStillBuildsTheSamePlanAsBefore()
        {
            var layout = Layout();
            var a = Plan(layout, 1, 2);
            var b = Plan(layout, 1, 2);
            Assert.That(a.Elements.Count, Is.EqualTo(b.Elements.Count));
            for (var i = 0; i < a.Elements.Count; i++)
            {
                Assert.That(a.Elements[i].Art.Key, Is.EqualTo(b.Elements[i].Art.Key));
                Assert.That(a.Elements[i].Rect, Is.EqualTo(b.Elements[i].Rect));
            }

            Assert.That(SiteEnvironmentPlan.Build(layout, 1, 2).ArtSet, Is.SameAs(SiteArtSet.A), "the three-argument overload keeps the A set");
            Assert.That(SiteEnvironmentPlan.Build(layout, 1, 2, null).ArtSet, Is.SameAs(SiteArtSet.A));
        }

        // ---- ownership of the site ----------------------------------------------------------------------------------------------------------------

        [Test]
        public void TheBProfileOwnsTheSiteByAnExplicitFlagThatAgreesWithItsFamilyAndTheOtherLooksKeepTheirs()
        {
            Assert.That(LookProfile.IsSiteFamily(LookProfile.SiteEnvironmentFamily), Is.True);
            Assert.That(LookProfile.IsSiteFamily(LookProfile.SiteEnvironmentFamilyB), Is.True);
            Assert.That(LookProfile.IsSiteFamily("f006-deck"), Is.False);
            Assert.That(SiteArtSet.ForFamily(LookProfile.SiteEnvironmentFamily), Is.SameAs(SiteArtSet.A));
            Assert.That(SiteArtSet.ForFamily(LookProfile.SiteEnvironmentFamilyB), Is.SameAs(SiteArtSet.B));
            Assert.That(SiteArtSet.ForFamily("f006-deck"), Is.Null);
            var a = AssetDatabase.LoadAssetAtPath<LookProfile>(F007AArtIntegration.ProfilePath);
            Assert.That(a.SiteArt, Is.SameAs(SiteArtSet.A), "look A is unchanged");
            Assert.That(a.HasLayeredMachines, Is.False);
            foreach (var path in new[] { "Assets/IdleFactory/Art/F007/Profiles/F006.asset", "Assets/IdleFactory/Art/F007/Profiles/F007-C.asset" })
            {
                var other = AssetDatabase.LoadAssetAtPath<LookProfile>(path);
                Assert.That(other, Is.Not.Null, path);
                Assert.That(other.UsesSiteEnvironment, Is.False, path);
                Assert.That(other.SiteArt, Is.Null, path);
                Assert.That(other.HasLayeredMachines, Is.False, path + " draws every machine as one sprite or mesh");
            }
        }

        [Test]
        public void AFlagAndAFamilyThatDisagreeFailValidationClosedInBothDirections()
        {
            var copy = Object.Instantiate(profile);
            try
            {
                var serialized = new SerializedObject(copy);
                serialized.FindProperty("ownsSiteEnvironment").boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(copy.FirstProblem(), Does.Contain("disagree"));
                serialized.FindProperty("ownsSiteEnvironment").boolValue = true;
                serialized.FindProperty("environmentFamily").stringValue = "f006-deck";
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(copy.FirstProblem(), Does.Contain("disagree"));
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }

        // ---- the importer ---------------------------------------------------------------------------------------------------------------------------

        [Test]
        public void TheEnvironmentPiecesImportFullRectForTilingAndTheMachineLayersKeepTheTightMesh()
        {
            Assert.That(F007ImportRules.UsesFullRectMesh(F007BArtIntegration.EnvironmentRoot + "/Floor/f007-b-env-floor_00.png"), Is.True);
            Assert.That(F007ImportRules.UsesFullRectMesh(F007BArtIntegration.MachinesRoot + "/Miner/f007-b-miner.base.png"), Is.False);
            foreach (var folder in new[] { "Floor", "Boundary", "Infrastructure", "Background" })
            {
                Assert.That(F007ImportRules.UsesFullRectMesh(F007BArtIntegration.EnvironmentRoot + "/" + folder + "/x_00.png"), Is.True, folder + " is tiled");
                Assert.That(F007ImportRules.UsesFullRectMesh("Assets/IdleFactory/Art/F007/Prototype/A/Environment/" + folder + "/x_00.png"), Is.True, "A " + folder + " (same tiled names; T628 reuses them for C)");
            }

            foreach (var folder in new[] { "Slots", "Marks", "Deposits", "Effects" })
            {
                Assert.That(F007ImportRules.UsesFullRectMesh(F007BArtIntegration.EnvironmentRoot + "/" + folder + "/x_00.png"), Is.False, folder + " keeps the look's mesh type");
            }
            var floor = AssetImporter.GetAtPath(F007BArtIntegration.EnvironmentRoot + "/Floor/f007-b-env-floor_00.png") as TextureImporter;
            Assert.That(floor, Is.Not.Null);
            var settings = new TextureImporterSettings();
            floor.ReadTextureSettings(settings);
            Assert.That(settings.spriteMeshType, Is.EqualTo(SpriteMeshType.FullRect));
            Assert.That(floor.filterMode, Is.EqualTo(FilterMode.Bilinear));
            Assert.That(floor.spritePixelsPerUnit, Is.EqualTo(128f));
            var machine = AssetImporter.GetAtPath(F007BArtIntegration.BasePath) as TextureImporter;
            machine.ReadTextureSettings(settings);
            Assert.That(settings.spriteMeshType, Is.EqualTo(SpriteMeshType.Tight));
        }
    }
}
