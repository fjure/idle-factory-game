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
using Object = UnityEngine.Object;

namespace IdleFactory.Tests.EditMode.F007
{
    /// <summary>
    /// T618 (F007 direction A; FR-008, FR-020, FR-021, FR-027a, FR-027c, SC-003): the remaining machines (Smelter, Press, Assembler), the Miner at build-out stage 1 and at finish tier 1
    /// and the Depot fill states, imported into the <c>F007-A</c> profile. The tests state what the pipeline report promises on the imported frames themselves: the silhouette IoU limit of
    /// 0.70 for every pair of machine types over every frame pair, the sizes and counts of the imported sprites, that a machine which is not running holds frame 0 (checkpoint 2 finding 2),
    /// and that the upgrade glyph of look A no longer covers the boom (finding 3).
    /// </summary>
    public sealed class F007AMachinesTests
    {
        private const float IouLimit = 0.70f;

        private GameObject host;

        [SetUp]
        public void SetUp() => host = new GameObject("a-machines-test") { hideFlags = HideFlags.HideAndDontSave };

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(host);

        private static LookProfile Asset()
        {
            var asset = AssetDatabase.LoadAssetAtPath<LookProfile>(F007AArtIntegration.ProfilePath);
            Assert.That(asset, Is.Not.Null, F007AArtIntegration.ProfilePath);
            asset.SpriteCatalog.UseRequirementTable(asset.RequirementTable);
            Assert.That(asset.SpriteCatalog.Validate(), Is.True, asset.SpriteCatalog.Error);
            return asset;
        }

        private static Color32[] ReadPixels(string assetPath, out int width, out int height)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.That(ImageConversion.LoadImage(texture, File.ReadAllBytes(assetPath)), Is.True, assetPath);
                width = texture.width;
                height = texture.height;
                return texture.GetPixels32();
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        private static List<bool[]> Masks(F007AArtIntegration.Family family, string assetIdPrefix)
        {
            var masks = new List<bool[]>();
            var folder = family.Folder;
            foreach (var path in Directory.GetFiles(folder, "*.png").OrderBy(p => p, StringComparer.Ordinal))
            {
                if (!Path.GetFileName(path).StartsWith(assetIdPrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                var pixels = ReadPixels(path.Replace('\\', '/'), out var width, out var height);
                Assert.That((width, height), Is.EqualTo((160, 128)), path);
                masks.Add(pixels.Select(p => p.a > 0).ToArray());
            }

            return masks;
        }

        private static float Iou(bool[] a, bool[] b)
        {
            var inter = 0;
            var union = 0;
            for (var i = 0; i < a.Length; i++)
            {
                inter += a[i] && b[i] ? 1 : 0;
                union += a[i] || b[i] ? 1 : 0;
            }

            return union == 0 ? 0f : inter / (float)union;
        }

        private static F007AArtIntegration.Family FamilyOf(string folder) => F007AArtIntegration.Families.First(f => f.UnityFolder == folder);

        // ---------------------------------------------------------------------------------------------- silhouettes (SC-003, FR-020)

        [Test]
        public void EveryPairOfMachineTypesOverlapsByAtMostSeventyPercentAtEveryStageAndTierOverEveryFramePair()
        {
            var types = new Dictionary<string, List<bool[]>>
            {
                ["miner"] = Masks(FamilyOf("Miner"), "f007-a-miner-").Concat(Masks(FamilyOf("MinerStage1"), "f007-a-miner-s1-")).Concat(Masks(FamilyOf("MinerTier1"), "f007-a-miner-t1-")).ToList(),
                ["smelter"] = Masks(FamilyOf("Smelter"), "f007-a-smelter-"),
                ["press"] = Masks(FamilyOf("Press"), "f007-a-press-"),
                ["assembler"] = Masks(FamilyOf("Assembler"), "f007-a-assembler-"),
            };
            Assert.That(types["miner"].Count, Is.EqualTo(27), "the Miner at stage 0, stage 1 and finish tier 1: eight loop frames and a still each");
            foreach (var type in new[] { "smelter", "press", "assembler" })
            {
                Assert.That(types[type].Count, Is.EqualTo(9), type);
            }

            var names = types.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
            var worst = 0f;
            for (var i = 0; i < names.Length; i++)
            {
                for (var j = i + 1; j < names.Length; j++)
                {
                    var pairWorst = types[names[i]].Max(a => types[names[j]].Max(b => Iou(a, b)));
                    worst = Mathf.Max(worst, pairWorst);
                    Assert.That(pairWorst, Is.LessThanOrEqualTo(IouLimit), names[i] + " against " + names[j]);
                }
            }

            TestContext.WriteLine("worst machine-type silhouette IoU on the imported frames: " + worst.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture));
        }

        // ---------------------------------------------------------------------------------------------- the imported sprites

        [Test]
        public void TheMachinesAreEightFrameLoopsAt8FpsAndTheDepotStatesAreSingleSprites()
        {
            var catalog = Asset().SpriteCatalog;
            foreach (var key in new[]
                     {
                         F007AArtIntegration.MinerKey, F007AArtIntegration.SmelterKey, F007AArtIntegration.PressKey, F007AArtIntegration.AssemblerKey,
                         F007AArtIntegration.MinerStage1Key, F007AArtIntegration.MinerTier1Key,
                     })
            {
                Assert.That(catalog.TryGetEntry(key, out var run), Is.True, key);
                Assert.That(run.FrameCount, Is.EqualTo(8), key);
                Assert.That(run.FramesPerSecond, Is.EqualTo(8f), key);
                for (var i = 0; i < run.FrameCount; i++)
                {
                    var sprite = run.GetFrame(i);
                    Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(160f, 128f)), key + " frame " + i);
                    Assert.That(sprite.pivot, Is.EqualTo(new Vector2(80f, 30f)), key + " frame " + i);
                    Assert.That(sprite.pixelsPerUnit, Is.EqualTo(48f), key);
                    Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Point), key);
                }

                Assert.That(catalog.TryGetEntry(key + "-STILL", out var still) || catalog.TryGetEntry(StillKeyOf(key), out still), Is.True, key + " still");
                Assert.That(still.FrameCount, Is.EqualTo(1), key);
            }

            foreach (var key in F007AArtIntegration.DepotKeys)
            {
                Assert.That(catalog.TryGetEntry(key, out var depot), Is.True, key);
                var sprite = depot.Sprite;
                Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(224f, 160f)), key);
                Assert.That(sprite.pivot, Is.EqualTo(new Vector2(112f, 48f)), key);
                Assert.That(sprite.pixelsPerUnit, Is.EqualTo(48f), key);
                Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Point), key);
            }
        }

        private static string StillKeyOf(string key) => key.StartsWith("F003-MACHINE-", StringComparison.Ordinal) ? "F007-A-MACHINE-" + key.Substring("F003-MACHINE-".Length) + "-STILL" : key + "-STILL";

        [Test]
        public void EveryMachineFamilyHasOneAtlasOnOnePageUnderOneMebibyte()
        {
            foreach (var family in F007AArtIntegration.Families)
            {
                var path = F007SpriteAtlasSettings.AtlasPath(F007Look.A, family.AtlasFamily, F007ImportRules.PrototypeRoot);
                var importer = AssetImporter.GetAtPath(path) as UnityEditor.U2D.SpriteAtlasImporter;
                Assert.That(importer, Is.Not.Null, path);
                Assert.That(F007SpriteAtlasSettings.Validate(importer, F007Look.A), Is.Empty, path);
            }
        }

        // ---------------------------------------------------------------------------------------------- only a running machine animates (checkpoint 2, finding 2)

        private LayeredMachineView ViewFor(string key)
        {
            var catalog = Asset().SpriteCatalog;
            var view = host.AddComponent<LayeredMachineView>();
            Assert.That(view.Configure(catalog, LayeredMachineLayout.SingleKey("test", key), null, null), Is.True, view.Problem);
            return view;
        }

        [TestCase("F003-MACHINE-MINER")]
        [TestCase("F003-MACHINE-SMELTER")]
        [TestCase("F003-MACHINE-PRESS")]
        [TestCase("F003-MACHINE-ASSEMBLER")]
        [TestCase("F007-A-MACHINE-MINER-S1")]
        [TestCase("F007-A-MACHINE-MINER-T1")]
        public void ARunningMachineAdvancesItsFramesAndAMachineThatIsNotRunningHoldsFrameZero(string key)
        {
            var view = ViewFor(key);
            view.Advance(500L, false, true);
            Assert.That(view.BaseFrame, Is.EqualTo(4), key + " running at 500 ms and 8 fps");
            var running = view.BaseRenderer.sprite;
            view.Advance(500L, false, false);
            Assert.That(view.BaseFrame, Is.Zero, key + " stopped holds frame 0 at the same time");
            Assert.That(view.BaseRenderer.sprite, Is.Not.SameAs(running));
            foreach (var ms in new[] { 0L, 125L, 250L, 375L, 500L, 875L, 5000L })
            {
                view.Advance(ms, false, false);
                Assert.That(view.BaseFrame, Is.Zero, key + " stopped at " + ms + " ms");
            }

            view.Advance(250L, false, true);
            Assert.That(view.BaseFrame, Is.EqualTo(2), key + " running again resumes the clock");
        }

        [Test]
        public void TheTwoArgumentAdvanceKeepsMeaningRunning()
        {
            var view = ViewFor("F003-MACHINE-SMELTER");
            view.Advance(375L, false);
            Assert.That(view.BaseFrame, Is.EqualTo(3));
            view.Advance(375L, true);
            Assert.That(view.BaseFrame, Is.Zero, "reduced motion still pins frame 0");
        }

        // ---------------------------------------------------------------------------------------------- the upgrade glyph clears the boom (checkpoint 2, finding 3)

        private static readonly string[] CopperRamp = { "#5e3a2c", "#7b4833", "#9a5b3a", "#b57346", "#d08a52", "#ecb27c" };

        private static int CopperPixelsUnder(string framePath, Vector2Int anchorFromTopLeft)
        {
            var copper = new HashSet<Color32>(CopperRamp.Select(h =>
            {
                ColorUtility.TryParseHtmlString(h, out var c);
                return (Color32)c;
            }));
            var pixels = ReadPixels(framePath, out var width, out var height);
            var count = 0;
            for (var y = anchorFromTopLeft.y - 26; y < anchorFromTopLeft.y + 26; y++)
            {
                for (var x = anchorFromTopLeft.x - 26; x < anchorFromTopLeft.x + 26; x++)
                {
                    if (x < 0 || y < 0 || x >= width || y >= height)
                    {
                        continue;
                    }

                    var p = pixels[(height - 1 - y) * width + x];
                    if (p.a == 255 && copper.Contains(new Color32(p.r, p.g, p.b, 255)))
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        [Test]
        public void TheAUpgradeGlyphSitsAtTheFrontOfTheFootprintAndCoversNoBoomWhileTheSharedAnchorDid()
        {
            var profile = Asset();
            var anchors = profile.CueAnchors;
            Assert.That(profile.UsesPlatedIndicators, Is.True);
            Assert.That(anchors.UpgradeGlyphOffset, Is.EqualTo(new Vector2(-8f / 24f, -7f / 24f)).Using(Vector2EqualityComparer.Instance));
            Assert.That(anchors.IndicatorOffset, Is.EqualTo(CueAnchors.F006.IndicatorOffset).Using(Vector2EqualityComparer.Instance), "the state indicator keeps the shared anchor");
            Assert.That(CueAnchors.F006.UpgradeGlyphOffset, Is.EqualTo(new Vector2(-18f / 24f, 12f / 24f)).Using(Vector2EqualityComparer.Instance), "the shared anchor is unchanged for every other look");
            Assert.That(anchors.InsideOwnCell(anchors.UpgradeGlyphBox()), Is.True, "the glyph box stays in its own cell");
            Assert.That(anchors.UpgradeGlyphBox().Overlaps(anchors.IndicatorBox()), Is.False, "the glyph never touches the state indicator");
            Assert.That(anchors.UpgradeGlyphBox().Overlaps(anchors.KeepOutBox(1)), Is.False);
            Assert.That(anchors.UpgradeGlyphBox().Overlaps(anchors.KeepOutBox(2)), Is.False);

            // Pixel check on the imported Miner frames: art box 52 x 52 centred at (80 - 16, 128 - 30 + 14) from the top left, against the shared anchor (80 - 36, 128 - 30 - 24).
            var oldAnchor = new Vector2Int(44, 74);
            var newAnchor = new Vector2Int(64, 112);
            var worstNew = 0;
            var bestOld = int.MaxValue;
            for (var i = 0; i < F007AArtIntegration.RunFrames; i++)
            {
                worstNew = Mathf.Max(worstNew, CopperPixelsUnder(F007AArtIntegration.RunFramePath(i), newAnchor));
                bestOld = Mathf.Min(bestOld, CopperPixelsUnder(F007AArtIntegration.RunFramePath(i), oldAnchor));
            }

            Assert.That(bestOld, Is.GreaterThan(400), "the shared anchor hid a large part of the copper boom in every frame");
            Assert.That(worstNew, Is.LessThan(100), "the new anchor leaves the boom visible in every frame");
            TestContext.WriteLine("copper (boom) pixels under the glyph plate, worst frame: shared anchor min " + bestOld + ", look A anchor max " + worstNew);
        }

        [Test]
        public void TheUpgradeGlyphCentreIsOneValueInTheIntegrationConstantTheProfileAssetAndThePipelineAnchor()
        {
            // F006 art px with y up (the constants) -> D48 art px of the 160 x 128 canvas with y down from the top: anchor = pivot + 2 * (x, -y), pivot = (80, 128 - 30).
            var expected = new Vector2Int(80 + 2 * F007AArtIntegration.UpgradeGlyphCentreXF006Pixels, 98 - 2 * F007AArtIntegration.UpgradeGlyphCentreYF006Pixels);
            Assert.That(expected, Is.EqualTo(new Vector2Int(64, 112)));
            var offset = Asset().CueAnchors.UpgradeGlyphOffset * 24f;
            Assert.That(offset.x, Is.EqualTo(F007AArtIntegration.UpgradeGlyphCentreXF006Pixels).Within(1e-3f), "the profile asset carries the integration constant");
            Assert.That(offset.y, Is.EqualTo(F007AArtIntegration.UpgradeGlyphCentreYF006Pixels).Within(1e-3f));
            foreach (var family in F007AArtIntegration.Families.Where(f => f.UnityFolder != "Depot"))
            {
                var text = System.Text.RegularExpressions.Regex.Replace(File.ReadAllText(family.Source + "/manifest.json"), "\\s+", string.Empty);
                Assert.That(text, Does.Contain("\"upgradeGlyphAnchor\":[" + expected.x + "," + expected.y + "]"), family.UnityFolder + ": the pipeline manifest anchor is the same point");
            }
        }

        private sealed class Vector2EqualityComparer : IEqualityComparer<Vector2>
        {
            public static readonly Vector2EqualityComparer Instance = new Vector2EqualityComparer();

            public bool Equals(Vector2 a, Vector2 b) => Vector2.Distance(a, b) < 1e-5f;

            public int GetHashCode(Vector2 v) => v.GetHashCode();
        }
    }
}
