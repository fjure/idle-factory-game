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
    /// T619 (F007-A, FR-008, FR-023, FR-024, FR-025, FR-030, FR-031, SC-007): the proposed dense pitch, the site environment plan (floors, ground, boundary, infrastructure, background, finish tier
    /// patch), the keys and sizes of the A art in the profile, and the rules every cosmetic infrastructure element answers to.
    /// </summary>
    [TestFixture]
    public sealed class F007AEnvironmentTests
    {
        private static LookProfile profile;

        [OneTimeSetUp]
        public void LoadProfile()
        {
            profile = AssetDatabase.LoadAssetAtPath<LookProfile>(F007AArtIntegration.ProfilePath);
            Assert.That(profile, Is.Not.Null, F007AArtIntegration.ProfilePath);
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

            var pitch = LayoutPitchSettings.F007A().ToPitch();
            return new FactoryWorldLayout("a-site-12x" + columns, cells, orientation, WorldCompositionSettings.DefaultComposition(orientation).WithPitch(pitch));
        }

        // ---- the pitch ----------------------------------------------------------------------------------------------------------------------------

        [Test]
        public void TheProposedPitchIs70By46ArtPixelsAndSaysThatDepthDecidesTheTap()
        {
            var pitch = LayoutPitchSettings.F007A().ToPitch();
            Assert.That(pitch.PitchWorld.x * SlotGridLayout.Density, Is.EqualTo(70f).Within(1e-3f));
            Assert.That(pitch.PitchWorld.y * SlotGridLayout.Density, Is.EqualTo(46f).Within(1e-3f));
            Assert.That(pitch.DepthSelectsOverlap, Is.True, "a pitch below the 54 px envelope must set the flag (rule 7)");
            Assert.That(pitch.MinHitPoints, Is.EqualTo(LayoutPitch.HitPointsFloor));
            Assert.That(pitch.Problems(), Is.Empty);
            Assert.That(pitch.PitchWorld.y * SlotGridLayout.Density, Is.LessThan(LayoutPitch.F006RowPitchPixels), "this is the denser pitch");
        }

        [Test]
        public void TheProfileAssetCarriesTheProposedPitchAndOwnsTheSite()
        {
            Assert.That(profile.LayoutPitch, Is.EqualTo(LayoutPitchSettings.F007A().ToPitch()));
            Assert.That(profile.UsesSiteEnvironment, Is.True);
            Assert.That(profile.FirstProblem(), Is.Null);
            Assert.That(F007AArtIntegration.ProfileProblem(), Is.Null, "every key of the A art resolves with its size, pivot and frame count");
        }

        [Test]
        public void APitchBelowTheEnvelopeWithoutTheFlagIsAProblemAndWithTheFlagIsNot()
        {
            var unflagged = new LayoutPitch(new Vector2(70f / SlotGridLayout.Density, 46f / SlotGridLayout.Density), string.Empty, LayoutPitch.HitPointsFloor);
            Assert.That(unflagged.Problems().Any(p => p.Contains("depthSelectsOverlap")), Is.True);
            var flagged = new LayoutPitch(unflagged.PitchWorld, string.Empty, LayoutPitch.HitPointsFloor, true);
            Assert.That(flagged.Problems(), Is.Empty);
            Assert.That(LayoutPitch.F006.Problems(), Is.Empty, "the F006 pitch is exactly the envelope height and needs no flag");
        }

        // ---- the art of the profile ------------------------------------------------------------------------------------------------------------------

        [Test]
        public void EveryPieceOfTheSiteTableHasItsCatalogEntryWithTheSizeAndPivotOfTheTable()
        {
            var catalog = profile.SpriteCatalog;
            catalog.UseRequirementTable(profile.RequirementTable);
            Assert.That(catalog.Validate(), Is.True, catalog.Error);
            foreach (var art in SiteEnvironmentPlan.AllArt)
            {
                Assert.That(catalog.TryGetEntry(art.Key, out var entry), Is.True, art.Key);
                var rect = entry.Sprite.rect;
                Assert.That((int)rect.width, Is.EqualTo(art.WidthPixels), art.Key);
                Assert.That((int)rect.height, Is.EqualTo(art.HeightPixels), art.Key);
                Assert.That(entry.Sprite.pivot.x / rect.width, Is.EqualTo(art.PivotX).Within(1e-3f), art.Key);
                Assert.That(entry.Sprite.pivot.y / rect.height, Is.EqualTo(art.PivotY).Within(1e-3f), art.Key);
                Assert.That(entry.Sprite.pixelsPerUnit, Is.EqualTo(SiteEnvironmentPlan.PixelsPerUnit), art.Key);
            }
        }

        [Test]
        public void TheProfileHasTheFoundationsTheAccentsTheEffectsTheDepositAndTheDepotAtEveryStage()
        {
            var catalog = profile.SpriteCatalog;
            var keys = new List<string>
            {
                "F003-SLOT-EMPTY", "F003-SLOT-OCCUPIED-BASE", "F003-SLOT-SELECTED-FRAME", "F003-SLOT-LOCKED-L2", "F003-SLOT-LOCKED-L3", "F003-SLOT-LOCKED-L4", "F003-SLOT-LOCKED-L5",
                "F004-LABEL-LOCK-L2", "F004-LABEL-LOCK-L3", "F004-LABEL-LOCK-L4", "F004-LABEL-LOCK-L5",
                "F004-ACCENT-MINER", "F004-ACCENT-SMELTER", "F004-ACCENT-PRESS", "F004-ACCENT-ASSEMBLER",
                "F006-FX-COMPLETION-POP", "F006-FX-UPGRADE-GLINT", "F006-FX-SPARK", "F006-FX-STEAM", "F006-FX-BUILD-DUST", "F006-FX-COMPLETION-HIGHLIGHT", "F006-FX-VEIN-CHIP",
                "F006-DEPOSIT-REST-S1", "F006-DEPOSIT-REST-S2", "F006-DEPOSIT-REST-S3", "F006-DEPOSIT-HIGHLIGHT",
            };
            foreach (var stage in new[] { "S1", "S2", "S3" })
            {
                foreach (var fill in new[] { "EMPTY", "LOW", "HIGH", "FULL" })
                {
                    keys.Add("F006-DEPOT-" + stage + "-" + fill);
                }
            }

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

            foreach (var key in new[] { "F006-GROUND-DECK", "F006-LINK-TRUNK", "F006-PROP-CRATE-SMALL", "F006-EDGE-WALL-FL", "F003-BADGE-WAITING", "F003-MARKER-BOOSTED", "F003-MARKER-OVERDRIVE" })
            {
                Assert.That(catalog.TryGetEntry(key, out _), Is.False, key + " is world art or a cue of the F006 look and must not be listed (rule 3)");
            }

            Assert.That(F007AArtIntegration.SharedKeys().Any(k => k.StartsWith("F003-BADGE") || k.StartsWith("F003-MARKER") || k.StartsWith("F006-GROUND")), Is.False);
        }

        // ---- the plan --------------------------------------------------------------------------------------------------------------------------------

        [Test]
        public void EveryInfrastructureElementHasOnePurposeLineAndTheTraceTestAnswersNo()
        {
            var infrastructure = SiteEnvironmentPlan.Infrastructure.ToList();
            Assert.That(infrastructure.Count, Is.EqualTo(15), "one entry per drawn infrastructure sprite of the brief's twelve elements (the gantry, kerb and wall have several sprites)");
            foreach (var art in infrastructure)
            {
                Assert.That(art.Purpose, Is.Not.Null.And.Not.Empty, art.Key);
                Assert.That(art.TraceTest, Does.StartWith("No"), art.Key);
                var text = (art.Purpose + " " + art.TraceTest).ToLowerInvariant();
                foreach (var banned in new[] { "arrow", "chevron", "flow", "trunk", "feeds", "connects", "pylon", "power line", "sign", "road", "gate", "vehicle" })
                {
                    Assert.That(text, Does.Not.Contain(banned), art.Key);
                }
            }

            Assert.That(SiteEnvironmentPlan.AllArt.Where(a => !a.IsInfrastructure).Select(a => a.Kind),
                Is.EquivalentTo(new[] { SiteElementKind.SkyZenith, SiteElementKind.SkyBand, SiteElementKind.Silhouette, SiteElementKind.Ground, SiteElementKind.Floor, SiteElementKind.SitePatch }));
        }

        [Test]
        public void ThePlanHasTheSameInfrastructureAsThePipelineManifestPurposeTable()
        {
            var manifest = System.IO.File.ReadAllText("art-source/f007/prototype/A/environment/infra/manifest.json");
            foreach (var art in SiteEnvironmentPlan.Infrastructure.Where(a => a.Kind == SiteElementKind.Conduit || a.Kind == SiteElementKind.Tank || a.Kind == SiteElementKind.Walkway || a.Kind == SiteElementKind.Rail
                                                                           || a.Kind == SiteElementKind.Drain || a.Kind == SiteElementKind.Containers))
            {
                Assert.That(manifest, Does.Contain(art.Key));
                Assert.That(manifest, Does.Contain(art.Purpose), art.Key);
            }
        }

        [Test]
        public void TheFloorCoversEveryDeckCellAndTheGroundSurroundsItAtTheDensePitch()
        {
            var layout = Layout();
            var plan = SiteEnvironmentPlan.Build(layout, 0, 0);
            var floor = plan.Of(SiteElementKind.Floor).Single();
            Assert.That(floor.Tiled, Is.True);
            foreach (var cell in layout.DeckCells)
            {
                var centre = layout.PlateCentreAt(cell);
                Assert.That(floor.Rect.Contains(centre), Is.True, "deck cell " + cell);
            }

            Assert.That(floor.Rect.width, Is.EqualTo(Mathf.Round(layout.DeckBounds.width / layout.CellWidth) * layout.CellWidth).Within(1e-3f));
            var ground = plan.Of(SiteElementKind.Ground).Single();
            Assert.That(ground.Rect.xMin, Is.LessThan(floor.Rect.xMin - 5f * layout.CellWidth));
            Assert.That(ground.Rect.xMax, Is.GreaterThan(floor.Rect.xMax + 5f * layout.CellWidth));
            Assert.That(ground.Rect.yMin, Is.LessThan(floor.Rect.yMin - 4f * layout.CellHeight));
            Assert.That(ground.Rect.yMax, Is.EqualTo(plan.HorizonY).Within(1e-4f));
            Assert.That(plan.Of(SiteElementKind.Silhouette).Single().Rect.yMin, Is.EqualTo(plan.HorizonY).Within(1e-4f), "the far silhouette stands on the horizon");
        }

        [Test]
        public void TheStagesAddTheWallAndTheGantryAndNothingElseChangesTheBoundary()
        {
            var layout = Layout();
            var open = SiteEnvironmentPlan.Build(layout, 0, 0);
            var walled = SiteEnvironmentPlan.Build(layout, 1, 0);
            var gantry = SiteEnvironmentPlan.Build(layout, 2, 0);
            Assert.That(open.CountOf(SiteElementKind.WallBack) + open.CountOf(SiteElementKind.Conduit) + open.CountOf(SiteElementKind.Walkway) + open.CountOf(SiteElementKind.Buttress), Is.EqualTo(0));
            Assert.That(open.CountOf(SiteElementKind.KerbBack), Is.EqualTo(1), "the open deck has its back lip");
            Assert.That(open.CountOf(SiteElementKind.GantryUpright), Is.EqualTo(0));
            Assert.That(walled.CountOf(SiteElementKind.WallBack), Is.EqualTo(1));
            Assert.That(walled.CountOf(SiteElementKind.WallSide), Is.EqualTo(2 * Mathf.RoundToInt(walled.Deck.height / layout.CellHeight)), "one piece per row on each side");
            Assert.That(walled.CountOf(SiteElementKind.KerbBack), Is.EqualTo(0), "the wall replaces the back lip");
            Assert.That(walled.CountOf(SiteElementKind.Buttress), Is.GreaterThan(0));
            Assert.That(walled.CountOf(SiteElementKind.GantryUpright), Is.EqualTo(0));
            Assert.That(gantry.CountOf(SiteElementKind.GantryUpright), Is.EqualTo(2));
            Assert.That(gantry.CountOf(SiteElementKind.GantryTruss), Is.EqualTo(1));
            Assert.That(gantry.CountOf(SiteElementKind.GantryLamp), Is.InRange(1, 2), "lamps are few and local (WB section 9)");
            Assert.That(gantry.CountOf(SiteElementKind.WallBack), Is.EqualTo(1), "the gantry stands over the wall");
            foreach (var kind in new[] { SiteElementKind.Floor, SiteElementKind.Ground, SiteElementKind.SkyBand, SiteElementKind.Silhouette, SiteElementKind.KerbFront, SiteElementKind.Tank, SiteElementKind.Containers })
            {
                Assert.That(open.CountOf(kind), Is.EqualTo(walled.CountOf(kind)), kind.ToString());
                Assert.That(open.CountOf(kind), Is.EqualTo(gantry.CountOf(kind)), kind.ToString());
            }
        }

        [Test]
        public void TheSitePatchOfFinishTierOneAppearsFromTierOneInTheBandCellNextToTheDepot()
        {
            var layout = Layout();
            Assert.That(SiteEnvironmentPlan.Build(layout, 0, 0).CountOf(SiteElementKind.SitePatch), Is.EqualTo(0));
            foreach (var tier in new[] { 1, 2, 3 })
            {
                var plan = SiteEnvironmentPlan.Build(layout, 0, tier);
                var patch = plan.Of(SiteElementKind.SitePatch).Single();
                Assert.That(plan.PatchCell, Is.Not.EqualTo(layout.DepotCell));
                Assert.That(plan.PatchCell, Is.Not.EqualTo(layout.DepositCell));
                Assert.That(layout.DeckCells.Contains(plan.PatchCell), Is.True, "the patch lies on the deck band");
                Assert.That(Mathf.Abs(plan.PatchCell.x - layout.DepotCell.x) + Mathf.Abs(plan.PatchCell.y - layout.DepotCell.y), Is.EqualTo(1), "next to the depot");
                Assert.That(patch.Rect.center.x, Is.EqualTo(layout.PlateCentreAt(plan.PatchCell).x).Within(1e-4f));
            }

            Assert.That(SiteEnvironmentPlan.Build(layout, 0, 99).FinishTier, Is.EqualTo(3), "clamped");
            Assert.That(SiteEnvironmentPlan.Build(layout, 9, 0).Stage, Is.EqualTo(2), "clamped");
        }

        [Test]
        public void NothingOfTheSiteDrawsAboveTheMachinesAndNoInfrastructureLiesOnAPlateFootprint()
        {
            foreach (var columns in new[] { 3, 4 })
            {
                var layout = Layout(columns);
                var plan = SiteEnvironmentPlan.Build(layout, 2, 3);
                foreach (var element in plan.Elements)
                {
                    Assert.That(element.SortingLayer, Is.EqualTo(SiteEnvironmentPlan.BaseLayer).Or.EqualTo(SiteEnvironmentPlan.DeckLayer), element.Art.Key + ": below the links layer, the machines and the cues");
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
        public void TheInfrastructureNeverCoversTheDepotOrTheVeinAndStaysOutsideTheLatticeRows()
        {
            var layout = Layout();
            var plan = SiteEnvironmentPlan.Build(layout, 2, 3);
            foreach (var element in plan.Elements.Where(e => e.Kind == SiteElementKind.Tank || e.Kind == SiteElementKind.Buttress || e.Kind == SiteElementKind.Containers))
            {
                Assert.That(FactoryWorldLayout.Overlaps(element.Rect, layout.DepotRect), Is.False, element.Art.Key + " covers the depot");
                Assert.That(FactoryWorldLayout.Overlaps(element.Rect, layout.DepositRect), Is.False, element.Art.Key + " covers the vein");
            }

            foreach (var element in plan.Elements.Where(e => e.Kind == SiteElementKind.Conduit || e.Kind == SiteElementKind.Walkway || e.Kind == SiteElementKind.WallBack))
            {
                Assert.That(element.Rect.yMin, Is.GreaterThanOrEqualTo(plan.Deck.yMax - 1e-3f), element.Art.Key + " is on the wall behind the deck");
            }
        }

        [Test]
        public void ThePlanIsDeterministicAndDependsOnlyOnLayoutStageAndTier()
        {
            var layout = Layout();
            var a = SiteEnvironmentPlan.Build(layout, 1, 2);
            var b = SiteEnvironmentPlan.Build(layout, 1, 2);
            Assert.That(a.Elements.Count, Is.EqualTo(b.Elements.Count));
            for (var i = 0; i < a.Elements.Count; i++)
            {
                Assert.That(a.Elements[i].Art.Key, Is.EqualTo(b.Elements[i].Art.Key));
                Assert.That(a.Elements[i].Rect, Is.EqualTo(b.Elements[i].Rect));
                Assert.That(a.Elements[i].Order, Is.EqualTo(b.Elements[i].Order));
            }
        }

        // ---- ownership of the site (S7, S8) and the finish tier source (S9) ------------------------------------------------------------------------

        [Test]
        public void TheAProfileOwnsTheSiteByAnExplicitFlagThatAgreesWithItsFamilyAndNoOtherLookDoes()
        {
            Assert.That(profile.UsesSiteEnvironment, Is.True, "the F007-A asset is pinned to own the site");
            Assert.That(profile.EnvironmentFamily, Is.EqualTo(LookProfile.SiteEnvironmentFamily));
            Assert.That(profile.FirstProblem(), Is.Null);
            foreach (var path in new[] { "Assets/IdleFactory/Art/F007/Profiles/F006.asset", "Assets/IdleFactory/Art/F007/Profiles/F007-C.asset" })
            {
                var other = AssetDatabase.LoadAssetAtPath<LookProfile>(path);
                Assert.That(other, Is.Not.Null, path);
                Assert.That(other.UsesSiteEnvironment, Is.False, path);
                Assert.That(other.EnvironmentFamily, Is.Not.EqualTo(LookProfile.SiteEnvironmentFamily), path);
            }

            // T623: look B owns its own site now, under its own family; it never draws the A set.
            var b = AssetDatabase.LoadAssetAtPath<LookProfile>("Assets/IdleFactory/Art/F007/Profiles/F007-B.asset");
            Assert.That(b.UsesSiteEnvironment, Is.True);
            Assert.That(b.EnvironmentFamily, Is.EqualTo(LookProfile.SiteEnvironmentFamilyB));
            Assert.That(b.SiteArt, Is.Not.SameAs(SiteArtSet.A));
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
                Assert.That(copy.FirstProblem(), Does.Contain("disagree"), "the family says site, the flag says no");
                serialized.FindProperty("ownsSiteEnvironment").boolValue = true;
                serialized.FindProperty("environmentFamily").stringValue = "f006-deck";
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(copy.FirstProblem(), Does.Contain("disagree"), "the flag says site, the family says F006");
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }

        [Test]
        public void TheAuthoredFinishTierThresholdsEqualTheDefaultsTheBootstrapUsesUntilTheSettingsAreInjected()
        {
            var settings = AssetDatabase.LoadAssetAtPath<FacilityFinishTierSettings>(FacilityFinishTierSettings.AssetPath);
            Assert.That(settings, Is.Not.Null, FacilityFinishTierSettings.AssetPath);
            Assert.That(settings.TryCreate(out var authored, out var problem), Is.True, problem);
            var fallback = FacilityFinishTiers.Default;
            Assert.That(authored.ThresholdCount, Is.EqualTo(fallback.ThresholdCount));
            for (var i = 0; i < fallback.ThresholdCount; i++)
            {
                Assert.That(authored.ThresholdAt(i), Is.EqualTo(fallback.ThresholdAt(i)), "threshold " + i);
            }
        }

        [Test]
        public void TheSideWallsRunToTheCornersOnEveryRowAndTheSparesStandOutsideTheLeftWall()
        {
            var layout = Layout();
            var plan = SiteEnvironmentPlan.Build(layout, 1, 0);
            var deck = plan.Deck;
            var rows = Mathf.RoundToInt(deck.height / layout.CellHeight);
            var walls = plan.Elements.Where(e => e.Kind == SiteElementKind.WallSide).ToList();
            Assert.That(walls.Count, Is.EqualTo(2 * rows), "one piece per row on each side");
            Assert.That(walls.Min(w => w.Rect.yMin), Is.EqualTo(deck.yMin).Within(1e-4f));
            Assert.That(walls.Max(w => w.Rect.yMax), Is.EqualTo(deck.yMax).Within(1e-4f), "to the back corner");
            foreach (var wall in walls)
            {
                Assert.That(wall.Tiled, Is.False);
                Assert.That(wall.Rect.xMax <= deck.xMin + 1e-4f || wall.Rect.xMin >= deck.xMax - 1e-4f, Is.True, "flush against the kerb, outside the deck");
            }

            var spares = plan.Elements.Single(e => e.Kind == SiteElementKind.Containers);
            Assert.That(spares.Rect.xMax, Is.LessThan(deck.xMin), "left of the wall, away from the depot");
        }
    }
}
