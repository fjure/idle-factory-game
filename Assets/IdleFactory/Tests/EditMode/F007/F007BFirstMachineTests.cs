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
    /// T621 (F007 direction B; FR-008, FR-020, FR-021): the first machine of look B (Miner, stage 0) as four layers (static base, a 14-frame overlay strip at 8 fps, a
    /// half-resolution emissive mask and a half-resolution shadow), imported through the T613 postprocessor and wired into the <c>F007-B</c> prototype profile. The
    /// expected sizes and pivots come from the pipeline manifest, so the tests state what "present" means without typing the numbers twice.
    /// </summary>
    public sealed class F007BFirstMachineTests
    {
        private const string ProfilePath = F007BArtIntegration.ProfilePath;

        // The Miner layers of T621 and the six glyphs, written out here; the T622 families are listed key by key in F007BMachinesTests and LookProfileResolutionTests.
        private static readonly string[] MinerAndGlyphKeys =
        {
            F007BArtIntegration.BaseKey, F007BArtIntegration.OverlayKey, F007BArtIntegration.EmissiveKey, F007BArtIntegration.ShadowKey,
            "F007-IND-WAITING", "F007-IND-MISSING-INPUT", "F007-IND-STORAGE-FULL", "F007-IND-PAUSED", "F007-IND-INACTIVE", "F007-IND-UPGRADE",
        };

        private static string[] PresentKeys => MinerAndGlyphKeys.Concat(F007BArtIntegration.MachineKeys()).Append(F007BArtIntegration.Ppu192Key).Distinct().ToArray();

        private LookProfileTestKit kit;
        private List<string> log;

        [SetUp]
        public void SetUp()
        {
            kit = new LookProfileTestKit();
            log = new List<string>();
        }

        [TearDown]
        public void TearDown() => kit.Dispose();

        private static LookProfile Asset()
        {
            var asset = AssetDatabase.LoadAssetAtPath<LookProfile>(ProfilePath);
            Assert.That(asset, Is.Not.Null, "the F007-B profile is created through Unity tooling (F007BArtIntegration) at " + ProfilePath);
            return asset;
        }

        private static PresentationSpriteCatalog ValidatedCatalog()
        {
            var profile = Asset();
            profile.SpriteCatalog.UseRequirementTable(profile.RequirementTable);
            Assert.That(profile.SpriteCatalog.Validate(), Is.True, profile.SpriteCatalog.Error);
            return profile.SpriteCatalog;
        }

        private LookProfileResolver ResolverFor(LookProfile prototype)
        {
            var source = new FakeLookProfileSource().Hold(prototype);
            source.Selected = prototype.Id;
            return new LookProfileResolver(kit.F006(), null, source, true, log.Add);
        }

        // ---------------------------------------------------------------------------------------------- the profile

        [Test]
        public void TheBProfileIsAPrototypeAt128PixelsPerUnitWithBilinearFilteringAndThePlatedIndicators()
        {
            var profile = Asset();
            Assert.That(profile.Id, Is.EqualTo(LookProfile.PrototypeBId));
            Assert.That(profile.IsPrototype, Is.True);
            Assert.That(profile.UsesShippedSceneCatalog, Is.False);
            Assert.That(profile.PixelsPerUnit, Is.EqualTo(128));
            Assert.That(profile.Filtering, Is.EqualTo(LookFiltering.Bilinear));
            Assert.That(profile.CameraPolicy, Is.EqualTo(LookCameraPolicy.IntegerScale));
            Assert.That(profile.WorldRenderer, Is.EqualTo(LookWorldRenderer.Renderer2D));
            Assert.That(profile.UsesPlatedIndicators, Is.True);
            Assert.That(profile.FirstProblem(), Is.Null);
            Assert.That(F007BArtIntegration.ProfileProblem(), Is.Null);
        }

        [Test]
        public void TheBProfileResolvesOverItsOwnRequirementTableForTheKeysPresent()
        {
            var profile = Asset();
            var resolver = ResolverFor(profile);
            Assert.That(resolver.Resolve(), Is.True, resolver.Error);
            Assert.That(resolver.Active, Is.SameAs(profile));
            Assert.That(resolver.ActiveCatalog.IsValid, Is.True, resolver.ActiveCatalog.Error);
            Assert.That(profile.RequirementTable.Source, Is.EqualTo(LookRequirementSource.Authored));
            Assert.That(profile.RequirementTable.Rows.Select(r => r.Key), Is.EquivalentTo(PresentKeys.Concat(F007BArtIntegration.EnvironmentKeys()).Concat(IdleFactory.Editor.Art.F007AArtIntegration.SharedKeys()).Distinct()), "the table lists exactly the keys that exist (T623: plus the environment, slot, deposit and effect keys and the keys shared with look A)");
            foreach (var key in PresentKeys)
            {
                Assert.That(profile.RequirementTable.TryGet(key, out var row), Is.True, key);
                Assert.That(row.Required, Is.True, key);
                Assert.That(resolver.TryGetSprite(key, out var sprite), Is.True, key);
                Assert.That(sprite, Is.Not.Null, key);
            }

            Assert.That(log, Is.Empty);
        }

        // ---------------------------------------------------------------------------------------------- the four layers

        [Test]
        public void TheBaseIsOneBilinearSpriteOnTheManifestCanvasWithTheManifestPivotAndCompressedPerPlatform()
        {
            var manifest = F007BArtIntegration.ReadManifest();
            var entry = F007BArtIntegration.EntryOf(manifest, "base");
            var catalog = ValidatedCatalog();
            Assert.That(catalog.TryGetEntry(F007BArtIntegration.BaseKey, out var body), Is.True);
            Assert.That(body.FrameCount, Is.EqualTo(1));
            Assert.That(body.Sprite.rect.size, Is.EqualTo(new Vector2(entry.canvas[0], entry.canvas[1])));
            Assert.That(body.Sprite.pixelsPerUnit, Is.EqualTo(128f));
            Assert.That(body.Sprite.pivot.x / entry.canvas[0], Is.EqualTo(entry.pivot[0]).Within(1e-3f));
            Assert.That(body.Sprite.pivot.y / entry.canvas[1], Is.EqualTo(entry.pivot[1]).Within(1e-3f));
            Assert.That(body.Sprite.texture.filterMode, Is.EqualTo(FilterMode.Bilinear));
            Assert.That(body.Sprite.texture.mipmapCount, Is.EqualTo(1), "mips off in M2 (README-v2 N4)");
            var importer = (TextureImporter)AssetImporter.GetAtPath(F007BArtIntegration.BasePath);
            Assert.That(importer.GetPlatformTextureSettings("Android").format, Is.EqualTo(TextureImporterFormat.ASTC_6x6));
            Assert.That(importer.GetPlatformTextureSettings("Standalone").format, Is.EqualTo(TextureImporterFormat.BC7));
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            Assert.That(settings.spriteMeshType, Is.EqualTo(SpriteMeshType.Tight));
        }

        [Test]
        public void TheOverlayIsAFourteenFrameLoopAt8FpsOnOneSmallCanvasWithACentrePivot()
        {
            var manifest = F007BArtIntegration.ReadManifest();
            var entry = F007BArtIntegration.EntryOf(manifest, "overlay");
            var catalog = ValidatedCatalog();
            Assert.That(catalog.TryGetEntry(F007BArtIntegration.OverlayKey, out var overlay), Is.True);
            Assert.That(overlay.FrameCount, Is.EqualTo(14));
            Assert.That(overlay.FramesPerSecond, Is.EqualTo(8f));
            for (var i = 0; i < overlay.FrameCount; i++)
            {
                var sprite = overlay.GetFrame(i);
                Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(entry.canvas[0], entry.canvas[1])), "frame " + i);
                Assert.That(sprite.pixelsPerUnit, Is.EqualTo(128f), "frame " + i);
                Assert.That(sprite.pivot, Is.EqualTo(new Vector2(entry.canvas[0] / 2f, entry.canvas[1] / 2f)), "frame " + i);
            }

            var baseEntry = F007BArtIntegration.EntryOf(manifest, "base");
            Assert.That(entry.canvas[0] * entry.canvas[1], Is.LessThan(baseEntry.canvas[0] * baseEntry.canvas[1]), "the strip is a small canvas, not 14 full frames");
        }

        [Test]
        public void TheEmissiveMaskAndTheShadowAreHalfResolutionLayersOnTheBaseRectangleWithItsPivot()
        {
            var manifest = F007BArtIntegration.ReadManifest();
            var body = F007BArtIntegration.EntryOf(manifest, "base");
            var catalog = ValidatedCatalog();
            foreach (var layer in new[] { "emissive", "shadow" })
            {
                var entry = F007BArtIntegration.EntryOf(manifest, layer);
                Assert.That(catalog.TryGetEntry(entry.key, out var sprite), Is.True, layer);
                Assert.That(sprite.Sprite.pixelsPerUnit, Is.EqualTo(64f), layer);
                Assert.That(sprite.Sprite.rect.size * 2f, Is.EqualTo(new Vector2(body.canvas[0], body.canvas[1])), layer + ": half of the base canvas");
                Assert.That(sprite.Sprite.bounds.size.x, Is.EqualTo(body.canvas[0] / 128f).Within(1e-3f), layer + ": the same world rectangle as the base");
                Assert.That(sprite.Sprite.pivot.x / sprite.Sprite.rect.width, Is.EqualTo(body.pivot[0]).Within(1e-3f), layer);
                Assert.That(sprite.Sprite.pivot.y / sprite.Sprite.rect.height, Is.EqualTo(body.pivot[1]).Within(1e-3f), layer);
            }

            var emissive = (TextureImporter)AssetImporter.GetAtPath(F007BArtIntegration.EmissivePath);
            Assert.That(emissive.GetPlatformTextureSettings("Android").format, Is.EqualTo(TextureImporterFormat.ASTC_4x4), "soft glow bands at 6x6 (TA-5)");
            Assert.That(emissive.GetPlatformTextureSettings("Standalone").format, Is.EqualTo(TextureImporterFormat.BC7));
            var shadow = (TextureImporter)AssetImporter.GetAtPath(F007BArtIntegration.ShadowPath);
            Assert.That(shadow.GetPlatformTextureSettings("Android").format, Is.EqualTo(TextureImporterFormat.Alpha8));
            Assert.That(shadow.GetPlatformTextureSettings("Standalone").format, Is.EqualTo(TextureImporterFormat.Alpha8));
        }

        [Test]
        public void TheGlyphsAreTheSharedLookIndependentFamilyAt24PixelsPerUnit()
        {
            var catalog = ValidatedCatalog();
            foreach (var key in IndicatorGlyphs.AllKeys)
            {
                Assert.That(catalog.TryGetEntry(key, out var entry), Is.True, key);
                Assert.That(entry.Sprite.rect.size, Is.EqualTo(new Vector2(26f, 26f)), key);
                Assert.That(entry.Sprite.pixelsPerUnit, Is.EqualTo(24f), key);
            }
        }

        [Test]
        public void ALookWithoutOneOfTheKeysOrWithAWrongSizeFailsClosedAndNeverFallsBackToAnotherProfile()
        {
            var profile = Asset();
            var table = profile.RequirementTable;
            foreach (var key in PresentKeys)
            {
                var missing = kit.CatalogFor(table, true, new[] { key });
                var broken = kit.Profile(LookProfile.PrototypeBId, true, missing, table, 128);
                var resolver = ResolverFor(broken);
                Assert.That(resolver.Resolve(), Is.False, "without " + key);
                Assert.That(resolver.IsValid, Is.False, key);
            }

            var wrong = kit.CatalogFor(table, true, null, row => kit.MadeSprite(80, 64, row.PivotX, row.PivotY, 128f));
            Assert.That(ResolverFor(kit.Profile(LookProfile.PrototypeBId, true, wrong, table, 128)).Resolve(), Is.False);
            log.Clear();
        }

        // ---------------------------------------------------------------------------------------------- the import rules and the atlas

        [Test]
        public void OnlyTheShadowAndEmissiveLayersOfLookBImportAtHalfThePpu()
        {
            var b = F007ImportRules.For(F007Look.B);
            Assert.That(b.HalfResolutionLayers, Is.True);
            Assert.That(F007ImportRules.PpuOf(b, "Assets/x/f007-b-miner.base.png"), Is.EqualTo(128));
            Assert.That(F007ImportRules.PpuOf(b, "Assets/x/f007-b-miner-overlay_03.png"), Is.EqualTo(128));
            Assert.That(F007ImportRules.PpuOf(b, "Assets/x/f007-b-miner.emissive.png"), Is.EqualTo(64));
            Assert.That(F007ImportRules.PpuOf(b, "Assets/x/f007-b-miner.shadow.png"), Is.EqualTo(64));
            Assert.That(F007ImportRules.IsEmissivePass("Assets/x/a.emissive.png"), Is.True);
            Assert.That(F007ImportRules.For(F007Look.A).HalfResolutionLayers, Is.False);
            Assert.That(F007ImportRules.For(F007Look.C).HalfResolutionLayers, Is.False);
            Assert.That(F007ImportRules.PpuOf(F007ImportRules.For(F007Look.A), "Assets/x/a.shadow.png"), Is.EqualTo(48), "look A is untouched");
            Assert.That(F007ImportRules.ManifestCandidates(F007BArtIntegration.OverlayPath(3)),
                Is.EqualTo(new[]
                {
                    F007BArtIntegration.MachineFolder + "/f007-b-miner-overlay_03.manifest.json",
                    F007BArtIntegration.MachineFolder + "/f007-b-miner-overlay.manifest.json",
                }));
            Assert.That(F007ImportRules.ManifestCandidates(F007BArtIntegration.EmissivePath)[0], Is.EqualTo(F007BArtIntegration.MachineFolder + "/f007-b-miner.manifest.json"));
        }

        [Test]
        public void TheBeautyFamilyAtlasKeepsEveryPageWithinOneMebibyte()
        {
            var path = F007SpriteAtlasSettings.AtlasPath(F007Look.B, F007BArtIntegration.MinerAtlasFamily, F007ImportRules.PrototypeRoot);
            var importer = AssetImporter.GetAtPath(path) as UnityEditor.U2D.SpriteAtlasImporter;
            Assert.That(importer, Is.Not.Null, "the atlas is created by F007BArtIntegration");
            Assert.That(F007SpriteAtlasSettings.Validate(importer, F007Look.B), Is.Empty);
            Assert.That(importer.packingSettings.padding, Is.GreaterThanOrEqualTo(2));
            Assert.That(F007SpriteAtlasSettings.PageBytes(F007SpriteAtlasSettings.MaxPageSize), Is.LessThanOrEqualTo(F007SpriteAtlasSettings.MaxPageBytes));
            var entry = F007BArtIntegration.EntryOf(F007BArtIntegration.ReadManifest(), "base");
            Assert.That(entry.canvas[0] + 4, Is.LessThanOrEqualTo(F007SpriteAtlasSettings.MaxPageSize), "the base canvas fits a page with its padding");
            Assert.That(entry.canvas[1] + 4, Is.LessThanOrEqualTo(F007SpriteAtlasSettings.MaxPageSize));
        }
    }
}
