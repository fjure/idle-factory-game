using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using IdleFactory.Editor.Art;
using IdleFactory.Unity.Bootstrap;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace IdleFactory.Tests.EditMode.F007
{
    /// <summary>
    /// T617 (F007 direction A; FR-008, FR-020, FR-021): the first machine of look A (Miner, stage 0, an 8-frame run loop at 8 fps and a lamps-off still) and the T611
    /// indicator glyphs, imported through the T613 postprocessor and wired into the <c>F007-A</c> prototype profile. The requirement table lists exactly the A keys that
    /// exist, so these tests state what "present" means: the profile resolves over them, fails closed without one, and the imported sprites have the size, pivot, PPU and
    /// filter the table and the brief require. The flash rule is checked on the imported frames as well as in the pipeline (<c>test_f007_a_miner.py</c>).
    /// </summary>
    public sealed class F007AFirstMachineTests
    {
        private const string ProfilePath = F007AArtIntegration.ProfilePath;

        // The Miner of T617, the machines and stages of T618 (see LookProfileResolutionTests for the key table written out) and the six glyphs.
        private static readonly string[] PresentKeys =
        {
            "F003-MACHINE-MINER", "F007-A-MACHINE-MINER-STILL",
            "F003-MACHINE-SMELTER", "F007-A-MACHINE-SMELTER-STILL", "F003-MACHINE-PRESS", "F007-A-MACHINE-PRESS-STILL",
            "F003-MACHINE-ASSEMBLER", "F007-A-MACHINE-ASSEMBLER-STILL",
            "F007-A-MACHINE-MINER-S1", "F007-A-MACHINE-MINER-S1-STILL", "F007-A-MACHINE-MINER-T1", "F007-A-MACHINE-MINER-T1-STILL",
            "F006-DEPOT-S1-EMPTY", "F006-DEPOT-S1-LOW", "F006-DEPOT-S1-HIGH", "F006-DEPOT-S1-FULL",
            "F007-IND-WAITING", "F007-IND-MISSING-INPUT", "F007-IND-STORAGE-FULL", "F007-IND-PAUSED", "F007-IND-INACTIVE", "F007-IND-UPGRADE",
        };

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
            Assert.That(asset, Is.Not.Null, "the F007-A profile is created through Unity tooling (F007AArtIntegration) at " + ProfilePath);
            return asset;
        }

        // The catalog of the saved asset, validated against the asset's own table as the resolver does (the table is not serialized into the catalog).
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
        public void TheAProfileIsAPrototypeAt48PixelsPerUnitWithPointFilteringAndThePlatedIndicators()
        {
            var profile = Asset();
            Assert.That(profile.Id, Is.EqualTo(LookProfile.PrototypeAId));
            Assert.That(profile.IsPrototype, Is.True);
            Assert.That(profile.UsesShippedSceneCatalog, Is.False);
            Assert.That(profile.PixelsPerUnit, Is.EqualTo(48));
            Assert.That(profile.Filtering, Is.EqualTo(LookFiltering.Point));
            Assert.That(profile.CameraPolicy, Is.EqualTo(LookCameraPolicy.IntegerScale));
            Assert.That(profile.WorldRenderer, Is.EqualTo(LookWorldRenderer.Renderer2D));
            Assert.That(profile.UsesPlatedIndicators, Is.True);
            Assert.That(profile.FirstProblem(), Is.Null);
            Assert.That(F007AArtIntegration.ProfileProblem(), Is.Null);
        }

        [Test]
        public void TheAProfileResolvesOverItsOwnRequirementTableForTheKeysPresent()
        {
            var profile = Asset();
            var resolver = ResolverFor(profile);
            Assert.That(resolver.Resolve(), Is.True, resolver.Error);
            Assert.That(resolver.Active, Is.SameAs(profile));
            Assert.That(resolver.ActiveCatalog.IsValid, Is.True, resolver.ActiveCatalog.Error);
            Assert.That(profile.RequirementTable.Source, Is.EqualTo(LookRequirementSource.Authored));
            Assert.That(profile.RequirementTable.Rows.Select(r => r.Key), Is.SupersetOf(PresentKeys), "the table lists every key that exists (T619 adds the environment and the shared look-independent keys; F007AEnvironmentTests pins those)");
            foreach (var key in PresentKeys)
            {
                Assert.That(profile.RequirementTable.TryGet(key, out var row), Is.True, key);
                Assert.That(row.Required, Is.True, key);
                Assert.That(resolver.TryGetSprite(key, out var sprite), Is.True, key);
                Assert.That(sprite, Is.Not.Null, key);
            }

            Assert.That(log, Is.Empty);
        }

        [Test]
        public void TheMinerBodyIsAnEightFrameLoopAt8FpsOnTheD48CanvasWithTheScaledF006Pivot()
        {
            var catalog = ValidatedCatalog();
            Assert.That(catalog.TryGetEntry(F007AArtIntegration.MinerKey, out var run), Is.True);
            Assert.That(run.FrameCount, Is.EqualTo(8));
            Assert.That(run.FramesPerSecond, Is.EqualTo(8f));
            Assert.That(run.ResolvedPlacement, Is.EqualTo(SpritePlacement.Canvas), "a full canvas layer with the footprint anchor baked into its pixels");
            for (var i = 0; i < run.FrameCount; i++)
            {
                var sprite = run.GetFrame(i);
                Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(160f, 128f)), "frame " + i);
                Assert.That(sprite.pixelsPerUnit, Is.EqualTo(48f), "frame " + i);
                Assert.That(sprite.pivot, Is.EqualTo(new Vector2(80f, 30f)), "frame " + i + ": the F006 pivot (40, 15) at twice the density");
                Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Point), "frame " + i);
                Assert.That(sprite.texture.mipmapCount, Is.EqualTo(1), "frame " + i + ": mips off in M2");
            }

            // The world size equals the F006 canvas (80 x 64 px at 24 per unit), so the lattice and the anchors of a look are unchanged.
            Assert.That(run.Sprite.bounds.size.x, Is.EqualTo(80f / 24f).Within(1e-4f));
            Assert.That(run.Sprite.bounds.size.y, Is.EqualTo(64f / 24f).Within(1e-4f));
            Assert.That(catalog.TryGetEntry(F007AArtIntegration.MinerStillKey, out var still), Is.True);
            Assert.That(still.FrameCount, Is.EqualTo(1));
            Assert.That(still.Sprite.rect.size, Is.EqualTo(new Vector2(160f, 128f)));
            Assert.That(still.Sprite.pivot, Is.EqualTo(new Vector2(80f, 30f)));
        }

        [Test]
        public void TheGlyphsAreImportedAt24PixelsPerUnitSoAPlateSpans26Over24WorldUnitsUnderEveryLook()
        {
            var catalog = ValidatedCatalog();
            foreach (var key in IndicatorGlyphs.AllKeys)
            {
                Assert.That(catalog.TryGetEntry(key, out var entry), Is.True, key);
                var sprite = entry.Sprite;
                Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(26f, 26f)), key);
                Assert.That(sprite.pixelsPerUnit, Is.EqualTo(24f), key);
                Assert.That(sprite.pivot, Is.EqualTo(new Vector2(13f, 13f)), key);
                Assert.That(sprite.bounds.size.x, Is.EqualTo(IndicatorGlyphs.PlateSizePixels / 24f).Within(1e-4f), key);
                Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Point), key);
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
                var broken = kit.Profile(LookProfile.PrototypeAId, true, missing, table, 48);
                var resolver = ResolverFor(broken);
                Assert.That(resolver.Resolve(), Is.False, "without " + key);
                Assert.That(resolver.IsValid, Is.False, key);
                Assert.That(resolver.Error, Does.Contain(key).Or.Contain("presentation").IgnoreCase, key);
            }

            // The Miner body at the F006 size (80 x 64 at 24 per unit) is a wrong size for look A (160 x 128 at 48 per unit is the same world size, so use a half-size canvas).
            var wrong = kit.CatalogFor(table, true, null, row => kit.MadeSprite(80, 64, row.PivotX, row.PivotY, 48f));
            var wrongProfile = kit.Profile(LookProfile.PrototypeAId, true, wrong, table, 48);
            Assert.That(ResolverFor(wrongProfile).Resolve(), Is.False);
            log.Clear();
        }

        // ---------------------------------------------------------------------------------------------- the import rules

        [Test]
        public void TheIndicatorFolderImportsAtItsOwnScaleAndTheMachineFrameFindsTheManifestOfItsFrameSet()
        {
            Assert.That(F007ImportRules.IsIndicatorPath(F007AArtIntegration.GlyphPath("f007-ind-paused")), Is.True);
            Assert.That(F007ImportRules.IsIndicatorPath(F007AArtIntegration.RunFramePath(0)), Is.False);
            Assert.That(F007ImportRules.TryGetLook(F007AArtIntegration.RunFramePath(0), out var look), Is.True);
            Assert.That(look, Is.EqualTo(F007Look.A));
            Assert.That(F007ImportRules.TryGetLook(F007AArtIntegration.GlyphPath("f007-ind-paused"), out _), Is.False, "the glyphs belong to no look");
            var rules = F007ImportRules.IndicatorImport();
            Assert.That(rules.Ppu, Is.EqualTo(24));
            Assert.That(rules.Filter, Is.EqualTo(FilterMode.Point));
            Assert.That(rules.MipLevels, Is.EqualTo(0));
            Assert.That(rules.AndroidFormat, Is.EqualTo(TextureImporterFormat.RGBA32));
            Assert.That(F007ImportRules.ManifestCandidates(F007AArtIntegration.RunFramePath(3)),
                Is.EqualTo(new[]
                {
                    F007AArtIntegration.MachineFolder + "/f007-a-miner-run_03.manifest.json",
                    F007AArtIntegration.MachineFolder + "/f007-a-miner-run.manifest.json",
                }));
            Assert.That(F007ImportRules.ManifestCandidates("Assets/x/plain.png"), Is.EqualTo(new[] { "Assets/x/plain.manifest.json" }));
        }

        [Test]
        public void TheImportersCarryTheLookRulesAndTheManifestPivot()
        {
            var frame = (TextureImporter)AssetImporter.GetAtPath(F007AArtIntegration.RunFramePath(0));
            Assert.That(frame.spritePixelsPerUnit, Is.EqualTo(48f));
            Assert.That(frame.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(frame.mipmapEnabled, Is.False);
            Assert.That(frame.spritePivot, Is.EqualTo(new Vector2(0.5f, 0.234375f)));
            Assert.That(frame.GetPlatformTextureSettings("Android").format, Is.EqualTo(TextureImporterFormat.RGBA32));
            Assert.That(frame.GetPlatformTextureSettings("Standalone").format, Is.EqualTo(TextureImporterFormat.RGBA32));
            var glyph = (TextureImporter)AssetImporter.GetAtPath(F007AArtIntegration.GlyphPath("f007-ind-waiting"));
            Assert.That(glyph.spritePixelsPerUnit, Is.EqualTo(24f));
            Assert.That(glyph.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(glyph.mipmapEnabled, Is.False);
            Assert.That(glyph.spritePivot, Is.EqualTo(new Vector2(0.5f, 0.5f)));
        }

        [Test]
        public void TheMinerFamilyAtlasKeepsNineFramesOnOnePageUnderOneMebibyte()
        {
            var path = F007SpriteAtlasSettings.AtlasPath(F007Look.A, F007AArtIntegration.MinerAtlasFamily, F007ImportRules.PrototypeRoot);
            var importer = AssetImporter.GetAtPath(path) as UnityEditor.U2D.SpriteAtlasImporter;
            Assert.That(importer, Is.Not.Null, "the atlas is created by F007AArtIntegration");
            Assert.That(F007SpriteAtlasSettings.Validate(importer, F007Look.A), Is.Empty);
            // Brief section 6: 3 columns x 3 rows of 160 x 128 frames with 2 px padding need 488 x 392 px, inside one 512 x 512 page (1 MiB as RGBA32).
            const int Padding = 2;
            Assert.That(importer.packingSettings.padding, Is.GreaterThanOrEqualTo(Padding));
            var width = 3 * 160 + 4 * Padding;
            var height = 3 * 128 + 4 * Padding;
            Assert.That(width, Is.LessThanOrEqualTo(F007SpriteAtlasSettings.MaxPageSize));
            Assert.That(height, Is.LessThanOrEqualTo(F007SpriteAtlasSettings.MaxPageSize));
            Assert.That(4 * 128 + 5 * Padding, Is.GreaterThan(F007SpriteAtlasSettings.MaxPageSize), "a fourth row does not fit: nine is the capacity");
            Assert.That(F007SpriteAtlasSettings.PageBytes(F007SpriteAtlasSettings.MaxPageSize), Is.LessThanOrEqualTo(F007SpriteAtlasSettings.MaxPageBytes));
            Assert.That(F007SpriteAtlasSettings.PageBytes(F007SpriteAtlasSettings.MaxPageSize), Is.EqualTo(1024 * 1024));
        }

        // ---------------------------------------------------------------------------------------------- the flash rule (FR-020, photosensitivity)

        [Test]
        public void TheRunLoopFlashesAtMostThreeTimesPerSecondAndTheLampStaysConstant()
        {
            var frames = Enumerable.Range(0, 8).Select(i => ReadPixels(F007AArtIntegration.RunFramePath(i))).ToList();
            var flashes = 0;
            var worst = 0f;
            for (var i = 0; i < frames.Count; i++)
            {
                var change = MeanLuminanceChange(frames[i], frames[(i + 1) % frames.Count]);
                worst = Mathf.Max(worst, change);
                flashes += change > 0.10f ? 1 : 0;
            }

            // One second is the whole 8-frame loop at 8 fps, so every transition counts toward one window.
            Assert.That(flashes, Is.LessThanOrEqualTo(3), "flashes per second");
            Assert.That(worst, Is.LessThan(0.05f), "the loop moves well below the 0.10 mean-luminance flash delta, so the Light2D accent on the constant lamp adds no flash");
            TestContext.WriteLine("worst mean relative-luminance change between loop frames: " + worst.ToString("0.00000", System.Globalization.CultureInfo.InvariantCulture));
        }

        // Mean |relative luminance change| over the pixels opaque in both frames (WCAG luminance of the encoded sRGB values), as the pipeline's flash check measures it.
        private static float MeanLuminanceChange(Color32[] a, Color32[] b)
        {
            double total = 0;
            var count = 0;
            for (var i = 0; i < a.Length; i++)
            {
                if (a[i].a == 255 && b[i].a == 255)
                {
                    total += Math.Abs(Luminance(a[i]) - Luminance(b[i]));
                    count++;
                }
            }

            return count == 0 ? 0f : (float)(total / count);
        }

        private static double Luminance(Color32 c) => 0.2126 * Linear(c.r) + 0.7152 * Linear(c.g) + 0.0722 * Linear(c.b);

        private static double Linear(byte value)
        {
            var c = value / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        private static Color32[] ReadPixels(string assetPath)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.That(ImageConversion.LoadImage(texture, File.ReadAllBytes(assetPath)), Is.True, assetPath);
                return texture.GetPixels32();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        // ---------------------------------------------------------------------------------------------- the wiring

        [Test]
        public void TheBootstrapBuildsTheIndicatorViewOnlyForALookThatDrawsThePlatedFamilyAndHandsItTheLooksCueAnchors()
        {
            var root = Directory.GetParent(Application.dataPath).FullName;
            var bootstrap = File.ReadAllText(Path.Combine(root, "Assets/IdleFactory/Unity/Bootstrap/CoreGameFoundationBootstrap.cs"));
            Assert.That(bootstrap, Does.Contain("EnsureIndicatorView(grid, worldCatalog, lookResolver.Active.CueAnchors)"));
            Assert.That(bootstrap, Does.Contain("lookViews.Apply(lookResolver.ActiveCatalog, profile.CueAnchors, profile.UsesSiteEnvironment)"));
            Assert.That(bootstrap, Does.Contain("UsesPlatedIndicators"));
            Assert.That(typeof(CoreGameFoundationBootstrap).GetField("indicatorView", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic), Is.Not.Null);
        }
    }
}
