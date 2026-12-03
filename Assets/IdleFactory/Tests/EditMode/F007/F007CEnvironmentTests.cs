using System;
using System.Collections.Generic;
using System.IO;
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
    /// T628 (F007-C, FR-008, FR-023, FR-030, SC-007): the proposed pitch of look C, the C art set (<see cref="SiteArtSet.C"/>) against the catalog and the pipeline manifests, the plan of stages 0 to 2 with the wall corner,
    /// the profile that owns the site, the fail-closed rules, the sprite-material policy and the mesh mapping of the real world (carry-over b), and proof that the site-owned profile never reaches the F006 deck pitch path (carry-over e).
    /// </summary>
    [TestFixture]
    public sealed class F007CEnvironmentTests
    {
        private static LookProfile profile;
        private static readonly SiteArtSet C = SiteArtSet.C;

        [OneTimeSetUp]
        public void LoadProfile()
        {
            profile = AssetDatabase.LoadAssetAtPath<LookProfile>(F007CArtIntegration.ProfilePath);
            Assert.That(profile, Is.Not.Null, F007CArtIntegration.ProfilePath);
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

            return new FactoryWorldLayout("c-site-12x" + columns, cells, orientation, WorldCompositionSettings.DefaultComposition(orientation).WithPitch(profile.LayoutPitch));
        }

        private static SiteEnvironmentPlan Plan(FactoryWorldLayout layout, int stage, int tier) => SiteEnvironmentPlan.Build(layout, stage, tier, C);

        [Test]
        public void TheProposedPitchIs70By54F006PixelsAndTheProfileOwnsTheSiteThroughTheCFamily()
        {
            var pitch = profile.LayoutPitch;
            Assert.That(pitch.PitchWorld.x * SlotGridLayout.Density, Is.EqualTo(70f).Within(1e-2f));
            Assert.That(pitch.PitchWorld.y * SlotGridLayout.Density, Is.EqualTo(54f).Within(1e-2f));
            Assert.That(pitch.Problems(), Is.Empty);
            Assert.That(profile.UsesSiteEnvironment, Is.True);
            Assert.That(profile.EnvironmentFamily, Is.EqualTo(LookProfile.SiteEnvironmentFamilyC));
            Assert.That(profile.SiteArt, Is.SameAs(C));
            Assert.That(LookProfile.IsSiteFamily(LookProfile.SiteEnvironmentFamilyC), Is.True);
            Assert.That(SiteArtSet.ForFamily(LookProfile.SiteEnvironmentFamilyC), Is.SameAs(C));
            Assert.That(profile.FirstProblem(), Is.Null);
            Assert.That(profile.DrawsMeshes, Is.True);
            Assert.That(profile.SpriteMaterial, Is.Not.Null);
            Assert.That(profile.FloorKeyMaterial, Is.Not.Null);
            Assert.That(profile.FloorLampMaterial, Is.Not.Null);
        }

        [Test]
        public void EveryPieceOfTheCSetHasItsCatalogEntryWithTheSizeAndPivotAt96Ppu()
        {
            var catalog = profile.SpriteCatalog;
            catalog.UseRequirementTable(profile.RequirementTable);
            Assert.That(catalog.Validate(), Is.True, catalog.Error);
            Assert.That(C.AllArt.Count, Is.EqualTo(SiteArtSet.B.AllArt.Count + 1), "the B set plus the wall corner");
            Assert.That(C.HasWallCorner, Is.True);
            foreach (var art in C.AllArt)
            {
                Assert.That(catalog.TryGetEntry(art.Key, out var entry), Is.True, art.Key);
                var rect = entry.Sprite.rect;
                Assert.That((int)rect.width, Is.EqualTo(art.WidthPixels), art.Key);
                Assert.That((int)rect.height, Is.EqualTo(art.HeightPixels), art.Key);
                Assert.That(entry.Sprite.pivot.x / rect.width, Is.EqualTo(art.PivotX).Within(1e-3f), art.Key);
                Assert.That(entry.Sprite.pivot.y / rect.height, Is.EqualTo(art.PivotY).Within(1e-3f), art.Key);
                Assert.That(entry.Sprite.pixelsPerUnit, Is.EqualTo(96f), art.Key);
                Assert.That(entry.Sprite.texture.filterMode, Is.EqualTo(FilterMode.Bilinear), art.Key);
            }
        }

        [Test]
        public void TheCSetEqualsThePipelineManifestsInCanvasAndPivotAndEveryCanvasFitsTheAtlasCap()
        {
            foreach (var art in C.AllArt)
            {
                var row = F007CArtIntegration.EnvironmentRowOf(art.Key);
                Assert.That(row.HasValue, Is.True, art.Key);
                Assert.That(row.Value.Canvas[0], Is.EqualTo(art.WidthPixels), art.Key);
                Assert.That(row.Value.Canvas[1], Is.EqualTo(art.HeightPixels), art.Key);
                Assert.That(row.Value.Pivot[0], Is.EqualTo(art.PivotX).Within(1e-4f), art.Key);
                Assert.That(row.Value.Pivot[1], Is.EqualTo(art.PivotY).Within(1e-4f), art.Key);
                Assert.That(art.WidthPixels, Is.LessThanOrEqualTo(508), art.Key);
                Assert.That(art.HeightPixels, Is.LessThanOrEqualTo(508), art.Key);
            }
        }

        [Test]
        public void EveryFamilyReportIsGreenAndStatesTheAtlasCap()
        {
            var root = F007CArtIntegration.EnvironmentSource;
            foreach (var family in F007CArtIntegration.EnvironmentFolders)
            {
                var text = File.ReadAllText(root + "/" + family.Source + "/check-report.json");
                var report = JsonUtility.FromJson<CheckReport>(text);
                Assert.That(report.passed, Is.True, family.Source);
                Assert.That(text, Does.Contain("\"maxCanvas\""), family.Source);
            }

            var boundary = File.ReadAllText(root + "/boundary/check-report.json");
            Assert.That(boundary, Does.Contain("f007-c-env-wall-corner"));
            // The value steps (deck over ground 1.25, wall face over ground 1.3, wall top over sky 1.3) are asserted by tools/art-pipeline/tests/test_f007_c_environment.py on the committed pixels.
        }

        [Serializable]
        private sealed class CheckReport
        {
            public bool passed;
        }

        [Test]
        public void EveryInfrastructureElementHasOnePurposeLineAndTheCornerIsOneOfThem()
        {
            foreach (var art in C.Infrastructure)
            {
                Assert.That(art.Purpose, Is.Not.Null.And.Not.Empty, art.Key);
                Assert.That(art.TraceTest, Does.StartWith("No"), art.Key);
            }

            var corner = C.AllArt.Single(a => a.Kind == SiteElementKind.WallCorner);
            Assert.That(corner.IsInfrastructure, Is.True);
            var manifests = File.ReadAllText(F007CArtIntegration.EnvironmentSource + "/boundary/manifest.json") + File.ReadAllText(F007CArtIntegration.EnvironmentSource + "/infra/manifest.json");
            foreach (var art in C.Infrastructure)
            {
                Assert.That(manifests, Does.Contain(art.Purpose), art.Key);
            }
        }

        [Test]
        public void TheStagesAddTheWallTheCornersAndTheGantryAndTheCornersStandWhereTheWallsMeet()
        {
            var layout = Layout();
            var open = Plan(layout, 0, 0);
            var walled = Plan(layout, 1, 0);
            var gantry = Plan(layout, 2, 0);
            Assert.That(open.CountOf(SiteElementKind.WallCorner), Is.EqualTo(0));
            Assert.That(walled.CountOf(SiteElementKind.WallBack), Is.EqualTo(1));
            Assert.That(walled.CountOf(SiteElementKind.WallCorner), Is.EqualTo(2));
            Assert.That(gantry.CountOf(SiteElementKind.GantryUpright), Is.EqualTo(2));
            foreach (var corner in walled.Of(SiteElementKind.WallCorner))
            {
                Assert.That(corner.Rect.center.x, Is.EqualTo(walled.Deck.xMin).Within(layout.CellWidth * 0.6f).Or.EqualTo(walled.Deck.xMax).Within(layout.CellWidth * 0.6f));
                Assert.That(FactoryWorldLayout.Overlaps(corner.Rect, layout.DepotRect), Is.False);
            }

            foreach (var plan in new[] { open, walled, gantry })
            {
                foreach (var element in plan.Elements)
                {
                    Assert.That(element.SortingLayer, Is.EqualTo(SiteEnvironmentPlan.BaseLayer).Or.EqualTo(SiteEnvironmentPlan.DeckLayer), element.Art.Key);
                }
            }
        }

        [Test]
        public void TheSitePatchOfFinishTierOneIsOneCellNextToTheDepotAndNoInfrastructureLiesOnAPlate()
        {
            var layout = Layout();
            Assert.That(Plan(layout, 0, 0).CountOf(SiteElementKind.SitePatch), Is.EqualTo(0));
            var plan = Plan(layout, 0, 1);
            var patch = plan.Of(SiteElementKind.SitePatch).Single();
            Assert.That(patch.Rect.width, Is.EqualTo(layout.CellWidth).Within(1e-3f));
            Assert.That(plan.PatchCell, Is.Not.EqualTo(layout.DepotCell));
            var full = Plan(layout, 2, 3);
            for (var location = 0; location < layout.LocationCount; location++)
            {
                var footprint = layout.FootprintOf(new BuildingLocationId(location));
                foreach (var element in full.Elements.Where(e => e.Art.IsInfrastructure))
                {
                    Assert.That(FactoryWorldLayout.Overlaps(footprint, element.Rect), Is.False, element.Art.Key + " lies on location " + location);
                }
            }
        }

        [Test]
        public void ASiteOwningProfileWithoutASiteArtSetThrowsAndAFlagAndFamilyThatDisagreeFailClosed()
        {
            var host = new GameObject("c-grid");
            try
            {
                var views = new LookProfileWorldViews(host.AddComponent<SlotGridView>(), null, null, null, null, null, null, null, null);
                Assert.Throws<ArgumentException>(() => views.Apply(profile.SpriteCatalog, CueAnchors.F006, true, null, null));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }

            var copy = UnityEngine.Object.Instantiate(profile);
            try
            {
                var serialized = new SerializedObject(copy);
                serialized.FindProperty("ownsSiteEnvironment").boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(copy.FirstProblem(), Does.Contain("disagree"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }

        [Test]
        public void TheMeshSetIsDerivedFromTheBindingsAndAnUnboundKeyFailsClosed()
        {
            Assert.That(profile.MeshMachines.Length, Is.EqualTo(F007CArtIntegration.Machines.Length));
            Assert.That(profile.MeshSet.Length, Is.EqualTo(profile.MeshMachines.Length), "the legacy duplicate is retired: one store");
            foreach (var key in new[] { "F003-MACHINE-MINER", "F003-MACHINE-SMELTER", "F003-MACHINE-PRESS", "F003-MACHINE-ASSEMBLER" })
            {
                Assert.That(profile.MeshPrefabFor(key), Is.Not.Null, key);
            }

            Assert.That(profile.MeshPrefabFor("F003-MACHINE-NOT-BOUND"), Is.Null);
            Assert.That(profile.MeshPrefabFor(null), Is.Null);
        }

        [Test]
        public void TheDepotFillStatesMapToTheFourDepotMeshKeysAndTheStoppedLampIsDark()
        {
            Assert.That(DepotLinkView.MeshKeyOf(DepotFillState.Empty), Is.EqualTo(MeshMachineCatalog.DepotEmptyKey));
            Assert.That(DepotLinkView.MeshKeyOf(DepotFillState.Low), Is.EqualTo(MeshMachineCatalog.DepotLowKey));
            Assert.That(DepotLinkView.MeshKeyOf(DepotFillState.High), Is.EqualTo(MeshMachineCatalog.DepotHighKey));
            Assert.That(DepotLinkView.MeshKeyOf(DepotFillState.Full), Is.EqualTo(MeshMachineCatalog.DepotFullKey));
            foreach (var key in new[] { MeshMachineCatalog.DepotEmptyKey, MeshMachineCatalog.DepotLowKey, MeshMachineCatalog.DepotHighKey, MeshMachineCatalog.DepotFullKey })
            {
                Assert.That(profile.MeshPrefabFor(key), Is.Not.Null, key);
            }
        }

        [Test]
        public void ASiteOwnedCProfileNeverReachesTheF006DeckPitchPathAndTheFrontRowAndSortKeysFollowTheLayout()
        {
            // Carry-over e (T626 F2): the deck view reads the F006 cell size only when the site view does not own the floor (UseSiteEnvironment(true) turns the F006 floor off). The C profile owns the site,
            // so its pitch is the layout pitch of the profile, never FactoryDeckView.CellSize (here the two are equal: 70 x 54 F006 px).
            Assert.That(profile.UsesSiteEnvironment, Is.True);
            var layout = Layout();
            Assert.That(layout.CellWidth, Is.EqualTo(profile.LayoutPitch.PitchWorld.x).Within(1e-4f));
            Assert.That(layout.CellHeight, Is.EqualTo(profile.LayoutPitch.PitchWorld.y).Within(1e-4f));
            Assert.That(layout.CellWidth, Is.EqualTo(SlotGridLayout.PitchX).Within(1e-4f), "the proposed C pitch is the F006 lattice pitch: the F006 cell size and the layout pitch agree, so the F2 migration changes no number");
            Assert.That(layout.CellHeight, Is.EqualTo(SlotGridLayout.PitchY).Within(1e-4f));
            Assert.That(layout.IsF006Lattice, Is.True);
            for (var i = 0; i < layout.LocationCount; i++)
            {
                var id = new BuildingLocationId(i);
                Assert.That(layout.SortKeyOf(id), Is.EqualTo(layout.SortKeyOfCell(layout.CellOf(id))));
                Assert.That(layout.PlateCentreOf(id).y, Is.GreaterThanOrEqualTo(layout.FrontRowPlateY - 1e-4f));
            }
        }

        [Test]
        public void TheImportRulesGiveTheCEnvironmentFullRectTilesAt96Ppu()
        {
            var floor = AssetImporter.GetAtPath(F007CArtIntegration.EnvFolder("Floor") + "/f007-c-env-floor_00.png") as TextureImporter;
            Assert.That(floor, Is.Not.Null);
            var settings = new TextureImporterSettings();
            floor.ReadTextureSettings(settings);
            Assert.That(settings.spriteMeshType, Is.EqualTo(SpriteMeshType.FullRect));
            Assert.That(floor.spritePixelsPerUnit, Is.EqualTo(96f));
            Assert.That(floor.filterMode, Is.EqualTo(FilterMode.Bilinear));
        }

        [Test]
        public void TheSortOrderTableRequiresARowStrideOfAtLeastFourSoTheOverlayOffsetsStayInTheirRowBand()
        {
            var table = SortOrderTable.ForPrototypeC();
            Assert.That(table.FirstProblem(), Is.Null);
            Assert.That(table.RowStride, Is.GreaterThanOrEqualTo(4));
            var field = typeof(SortOrderTable).GetField("rowStride", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.That(field, Is.Not.Null);
            field.SetValue(table, 3);
            Assert.That(table.FirstProblem(), Does.Contain("rowStride must be at least 4"));
        }
    }
}
