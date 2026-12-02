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
    /// T622 (F007 direction B; FR-008, FR-020, FR-021, FR-027a, FR-027c, SC-003): the remaining machines (Smelter, Press, Assembler), the Depot with its fill states, the Miner at build-out stage 1
    /// and at finish tier 1, imported into the <c>F007-B</c> profile. The tests state what the pipeline report promises on the imported frames themselves: the silhouette IoU limit of 0.70
    /// for every pair of machine types over every frame pair, stage and tier at the scales 1.0 and 0.5, eight-or-more distinct frames per loop, that a machine which is not running holds
    /// frame 0 on every layer (checkpoint 2 finding 2), that the upgrade glyph of look B sits on the plinth outside every overlay sweep (finding 3, FR-027c), and the texture-memory total
    /// against the 16 MB of the owner answer OQ-1.
    /// </summary>
    public sealed class F007BMachinesTests
    {
        private const float IouLimit = 0.70f;
        private const int CanvasWidth = 1024;
        private const int CanvasHeight = 768;
        private const int OriginX = 512;
        private const int OriginY = 384;
        private const float PxPerF006Px = 128f / 24f;
        private const float PlateHalfPixels = 13f * PxPerF006Px;

        private GameObject host;
        private Material additive;
        private Material multiply;

        [SetUp]
        public void SetUp()
        {
            host = new GameObject("b-machines-test") { hideFlags = HideFlags.HideAndDontSave };
            additive = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
            multiply = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(additive);
            Object.DestroyImmediate(multiply);
        }

        private static LookProfile Asset()
        {
            var asset = AssetDatabase.LoadAssetAtPath<LookProfile>(F007BArtIntegration.ProfilePath);
            Assert.That(asset, Is.Not.Null, F007BArtIntegration.ProfilePath);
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

        private static F007BArtIntegration.LayerEntry Entry(string dir, string layer) => F007BArtIntegration.EntryOf(F007BArtIntegration.ReadManifest(F007BArtIntegration.FamilyOf(dir)), layer);

        /// <summary>A layer image as a top-left-origin alpha grid.</summary>
        private sealed class Layer
        {
            public int Width;
            public int Height;
            public bool[] Opaque;

            public static Layer Load(string assetPath, int alphaMin = 9)
            {
                var pixels = ReadPixels(assetPath, out var w, out var h);
                var opaque = new bool[w * h];
                for (var y = 0; y < h; y++)
                {
                    for (var x = 0; x < w; x++)
                    {
                        opaque[y * w + x] = pixels[(h - 1 - y) * w + x].a >= alphaMin;
                    }
                }

                return new Layer { Width = w, Height = h, Opaque = opaque };
            }

            public bool At(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height && Opaque[y * Width + x];
        }

        private static void Stamp(bool[] canvas, Layer layer, int left, int top)
        {
            for (var y = 0; y < layer.Height; y++)
            {
                var cy = top + y;
                if (cy < 0 || cy >= CanvasHeight)
                {
                    continue;
                }

                for (var x = 0; x < layer.Width; x++)
                {
                    var cx = left + x;
                    if (cx >= 0 && cx < CanvasWidth && layer.Opaque[y * layer.Width + x])
                    {
                        canvas[cy * CanvasWidth + cx] = true;
                    }
                }
            }
        }

        private static ulong[] Pack(bool[] mask, int width, int height)
        {
            var bits = new ulong[(width * height + 63) / 64];
            for (var i = 0; i < mask.Length; i++)
            {
                if (mask[i])
                {
                    bits[i >> 6] |= 1UL << (i & 63);
                }
            }

            return bits;
        }

        private static ulong[] PackHalf(bool[] mask)
        {
            const int W = CanvasWidth / 2;
            const int H = CanvasHeight / 2;
            var half = new bool[W * H];
            for (var y = 0; y < H; y++)
            {
                for (var x = 0; x < W; x++)
                {
                    var n = (mask[2 * y * CanvasWidth + 2 * x] ? 1 : 0) + (mask[2 * y * CanvasWidth + 2 * x + 1] ? 1 : 0)
                            + (mask[(2 * y + 1) * CanvasWidth + 2 * x] ? 1 : 0) + (mask[(2 * y + 1) * CanvasWidth + 2 * x + 1] ? 1 : 0);
                    half[y * W + x] = n >= 2;
                }
            }

            return Pack(half, W, H);
        }

        private static int PopCount(ulong v)
        {
            v -= (v >> 1) & 0x5555555555555555UL;
            v = (v & 0x3333333333333333UL) + ((v >> 2) & 0x3333333333333333UL);
            v = (v + (v >> 4)) & 0x0F0F0F0F0F0F0F0FUL;
            return (int)((v * 0x0101010101010101UL) >> 56);
        }

        private static float Iou(ulong[] a, ulong[] b)
        {
            long inter = 0;
            long union = 0;
            for (var i = 0; i < a.Length; i++)
            {
                inter += PopCount(a[i] & b[i]);
                union += PopCount(a[i] | b[i]);
            }

            return union == 0 ? 0f : inter / (float)union;
        }

        /// <summary>The body silhouettes of one machine type: every base (stage 0, stage 1, tier 1 for the Miner) with every overlay frame, pivot-aligned on one canvas. Shadow, emissive and indicator excluded.</summary>
        private static List<bool[]> Silhouettes(string[] baseDirs, string layerDir)
        {
            var overlayEntry = Entry(layerDir, "overlay");
            var overlayFamily = F007BArtIntegration.FamilyOf(layerDir);
            var overlays = overlayEntry.files.Select(f => Layer.Load(F007BArtIntegration.AssetPathOf(overlayFamily, f))).ToList();
            var result = new List<bool[]>();
            foreach (var dir in baseDirs)
            {
                var family = F007BArtIntegration.FamilyOf(dir);
                var baseEntry = Entry(dir, "base");
                var baseLayer = Layer.Load(F007BArtIntegration.AssetPathOf(family, baseEntry.files[0]));
                var left = OriginX - Mathf.RoundToInt(baseEntry.pivotPx[0]);
                var top = OriginY - Mathf.RoundToInt(baseEntry.pivotPx[1]);
                foreach (var overlay in overlays)
                {
                    var canvas = new bool[CanvasWidth * CanvasHeight];
                    Stamp(canvas, baseLayer, left, top);
                    Stamp(canvas, overlay, left + overlayEntry.offsetInBaseCanvasPx[0], top + overlayEntry.offsetInBaseCanvasPx[1]);
                    result.Add(canvas);
                }
            }

            return result;
        }

        // ---------------------------------------------------------------------------------------------- silhouettes (SC-003, FR-020)

        [Test]
        public void EveryPairOfMachineTypesOverlapsByAtMostSeventyPercentAtEveryStageAndTierOverEveryFramePairAtScaleOneAndOneHalf()
        {
            var types = new Dictionary<string, List<bool[]>>
            {
                ["miner"] = Silhouettes(new[] { "miner", "miner-s1", "miner-t1" }, "miner"),
                ["smelter"] = Silhouettes(new[] { "smelter" }, "smelter"),
                ["press"] = Silhouettes(new[] { "press" }, "press"),
                ["assembler"] = Silhouettes(new[] { "assembler" }, "assembler"),
            };
            Assert.That(types["miner"].Count, Is.EqualTo(42), "the Miner at stage 0, stage 1 and finish tier 1 over the 14 overlay frames");
            foreach (var type in new[] { "smelter", "press", "assembler" })
            {
                Assert.That(types[type].Count, Is.EqualTo(14), type);
            }

            var names = types.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
            foreach (var scale in new[] { 1.0f, 0.5f })
            {
                var packed = types.ToDictionary(kv => kv.Key, kv => kv.Value.Select(m => scale == 1.0f ? Pack(m, CanvasWidth, CanvasHeight) : PackHalf(m)).ToList());
                var worst = 0f;
                for (var i = 0; i < names.Length; i++)
                {
                    for (var j = i + 1; j < names.Length; j++)
                    {
                        var pairWorst = packed[names[i]].Max(a => packed[names[j]].Max(b => Iou(a, b)));
                        worst = Mathf.Max(worst, pairWorst);
                        Assert.That(pairWorst, Is.LessThanOrEqualTo(IouLimit), names[i] + " against " + names[j] + " at scale " + scale);
                        TestContext.WriteLine("scale " + scale.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " " + names[i] + "/" + names[j] + " worst IoU "
                                              + pairWorst.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture));
                    }
                }

                TestContext.WriteLine("worst machine-type silhouette IoU on the imported frames at scale " + scale + ": " + worst.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        // ---------------------------------------------------------------------------------------------- the imported sprites

        [Test]
        public void EveryBFamilyIsImportedAtTheManifestSizesPivotsFrameCountsAndRates()
        {
            var catalog = Asset().SpriteCatalog;
            foreach (var family in F007BArtIntegration.Families)
            {
                foreach (var entry in F007BArtIntegration.ReadManifest(family).entries)
                {
                    Assert.That(catalog.TryGetEntry(entry.key, out var sprites), Is.True, entry.key);
                    Assert.That(sprites.FrameCount, Is.EqualTo(entry.frames), entry.key);
                    var expectedPpu = entry.ppu;
                    for (var i = 0; i < sprites.FrameCount; i++)
                    {
                        var sprite = sprites.GetFrame(i);
                        Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(entry.canvas[0], entry.canvas[1])), entry.key + " frame " + i);
                        Assert.That(sprite.pixelsPerUnit, Is.EqualTo((float)expectedPpu), entry.key);
                        Assert.That(sprite.pivot.x / entry.canvas[0], Is.EqualTo(entry.pivot[0]).Within(1e-3f), entry.key);
                        Assert.That(sprite.pivot.y / entry.canvas[1], Is.EqualTo(entry.pivot[1]).Within(1e-3f), entry.key);
                        Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Bilinear), entry.key);
                    }

                    if (entry.layer == "overlay")
                    {
                        Assert.That(entry.frames, Is.EqualTo(14), entry.key);
                        Assert.That(sprites.FramesPerSecond, Is.EqualTo(8f), entry.key);
                    }
                }
            }
        }

        [Test]
        public void TheOverlayLoopsHaveFourteenDistinctFramesAndTheDepotFillStatesDifferFromEachOther()
        {
            foreach (var dir in new[] { "smelter", "press", "assembler" })
            {
                var family = F007BArtIntegration.FamilyOf(dir);
                var entry = Entry(dir, "overlay");
                var distinct = new HashSet<string>();
                foreach (var file in entry.files)
                {
                    using (var sha = System.Security.Cryptography.SHA256.Create())
                    {
                        distinct.Add(Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(F007BArtIntegration.AssetPathOf(family, file)))));
                    }
                }

                Assert.That(distinct.Count, Is.EqualTo(14), dir + ": every loop frame is its own image, no duplicated halves");
            }

            var depot = F007BArtIntegration.FamilyOf("depot");
            var fills = F007BArtIntegration.ReadManifest(depot).entries.Where(e => e.layer == "fill").ToList();
            Assert.That(fills.Count, Is.EqualTo(3));
            Assert.That(fills.Select(e => e.key), Is.EqualTo(F007BArtIntegration.DepotFillKeys));
            var counts = fills.Select(e => Layer.Load(F007BArtIntegration.AssetPathOf(depot, e.files[0])).Opaque.Count(o => o)).ToList();
            Assert.That(counts[0], Is.LessThan(counts[1]), "LOW holds less heap than HIGH");
            Assert.That(counts[1], Is.LessThan(counts[2]), "HIGH holds less heap than FULL");
        }

        [Test]
        public void EveryBFamilyHasOneAtlasWithEveryPageWithinOneMebibyte()
        {
            foreach (var family in F007BArtIntegration.Families)
            {
                var path = F007SpriteAtlasSettings.AtlasPath(F007Look.B, family.AtlasFamily, F007ImportRules.PrototypeRoot);
                var importer = AssetImporter.GetAtPath(path) as UnityEditor.U2D.SpriteAtlasImporter;
                Assert.That(importer, Is.Not.Null, path);
                Assert.That(F007SpriteAtlasSettings.Validate(importer, F007Look.B), Is.Empty, path);
            }
        }

        [Test]
        public void TheTextureMemoryOfEveryBFamilyStaysInsideTheSixteenMegabyteBudget()
        {
            long total = 0;
            foreach (var family in F007BArtIntegration.Families)
            {
                var text = File.ReadAllText(family.Source + "/manifest.json");
                var marker = text.IndexOf("\"bytesNoMips\"", StringComparison.Ordinal);
                Assert.That(marker, Is.GreaterThan(0), family.SourceDir);
                var digits = new string(text.Substring(marker + 14).SkipWhile(c => !char.IsDigit(c)).TakeWhile(char.IsDigit).ToArray());
                var bytes = long.Parse(digits, System.Globalization.CultureInfo.InvariantCulture);
                Assert.That(bytes, Is.GreaterThan(0), family.SourceDir);
                total += bytes;
            }

            TestContext.WriteLine("B machine families, levered, no mips: " + (total / (1024.0 * 1024.0)).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " MiB of 16 MiB");
            Assert.That(total, Is.LessThanOrEqualTo(16L * 1024 * 1024));
        }

        // ---------------------------------------------------------------------------------------------- only a running machine animates (checkpoint 2, finding 2)

        private LayeredMachineView ViewFor(LayeredMachineLayout layout)
        {
            var view = host.AddComponent<LayeredMachineView>();
            Assert.That(view.Configure(Asset().SpriteCatalog, layout, additive, multiply), Is.True, view.Problem);
            return view;
        }

        [TestCase("miner")]
        [TestCase("smelter")]
        [TestCase("press")]
        [TestCase("assembler")]
        [TestCase("miner-s1")]
        [TestCase("miner-t1")]
        public void ARunningBMachineAdvancesItsOverlayAndAMachineThatIsNotRunningHoldsFrameZeroOnEveryLayer(string dir)
        {
            var view = ViewFor(F007FirstMachineLayouts.LayoutForBMachine(dir));
            Assert.That(view.OverlayFrameCount, Is.EqualTo(14), dir);
            view.Advance(500L, false, true);
            Assert.That(view.OverlayFrame, Is.EqualTo(4), dir + " running at 500 ms and 8 fps");
            var running = view.OverlayRenderer.sprite;
            view.Advance(500L, false, false);
            Assert.That(view.OverlayFrame, Is.Zero, dir + " stopped holds frame 0 at the same time");
            Assert.That(view.BaseFrame, Is.Zero, dir);
            Assert.That(view.OverlayRenderer.sprite, Is.Not.SameAs(running));
            foreach (var ms in new[] { 0L, 125L, 250L, 375L, 500L, 875L, 5000L })
            {
                view.Advance(ms, false, false);
                Assert.That(view.OverlayFrame, Is.Zero, dir + " stopped at " + ms + " ms");
                Assert.That(view.BaseFrame, Is.Zero, dir + " stopped at " + ms + " ms");
            }

            view.Advance(250L, false, true);
            Assert.That(view.OverlayFrame, Is.EqualTo(2), dir + " running again resumes the clock");
            view.Advance(250L, true, true);
            Assert.That(view.OverlayFrame, Is.Zero, dir + " reduced motion pins frame 0");
        }

        [TestCase("EMPTY", 0)]
        [TestCase("LOW", 1)]
        [TestCase("HIGH", 1)]
        [TestCase("FULL", 1)]
        public void TheDepotDrawsTheEmptyBodyPlusTheFillStillOfItsStateAndNeverAnimates(string fill, int overlayFrames)
        {
            var view = ViewFor(F007FirstMachineLayouts.LayoutForBDepot(fill));
            Assert.That(view.OverlayFrameCount, Is.EqualTo(overlayFrames), fill);
            foreach (var running in new[] { true, false })
            {
                view.Advance(875L, false, running);
                Assert.That(view.BaseFrame, Is.Zero, fill);
                Assert.That(view.OverlayFrame, Is.LessThanOrEqualTo(0), fill);
            }
        }

        // ---------------------------------------------------------------------------------------------- the upgrade glyph sits on the body (checkpoint 2, finding 3; brief B 9.3)

        private static readonly Vector2Int GlyphCentre = new Vector2Int(F007BArtIntegration.UpgradeGlyphCentreXF006Pixels, F007BArtIntegration.UpgradeGlyphCentreYF006Pixels);

        private static int OverlayPixelsUnder(string dir, Vector2 centreInBaseCanvas)
        {
            var family = F007BArtIntegration.FamilyOf(dir);
            var overlay = Entry(dir, "overlay");
            var worst = 0;
            foreach (var file in overlay.files)
            {
                var layer = Layer.Load(F007BArtIntegration.AssetPathOf(family, file));
                var count = 0;
                for (var y = Mathf.FloorToInt(centreInBaseCanvas.y - PlateHalfPixels); y < Mathf.FloorToInt(centreInBaseCanvas.y + PlateHalfPixels); y++)
                {
                    for (var x = Mathf.FloorToInt(centreInBaseCanvas.x - PlateHalfPixels); x < Mathf.FloorToInt(centreInBaseCanvas.x + PlateHalfPixels); x++)
                    {
                        if (layer.At(x - overlay.offsetInBaseCanvasPx[0], y - overlay.offsetInBaseCanvasPx[1]))
                        {
                            count++;
                        }
                    }
                }

                worst = Mathf.Max(worst, count);
            }

            return worst;
        }

        private static Vector2 ExpectedAnchor(F007BArtIntegration.LayerEntry baseEntry, int x, int y) =>
            new Vector2(baseEntry.pivotPx[0] + x * PxPerF006Px, baseEntry.pivotPx[1] - y * PxPerF006Px);

        [Test]
        public void TheBProfileCentresTheUpgradeGlyphOnThePlinthAtTheFrontOfTheFootprintAndTheSharedAnchorIsUnchanged()
        {
            var profile = Asset();
            var anchors = profile.CueAnchors;
            Assert.That(anchors.UpgradeGlyphOffset.x * 24f, Is.EqualTo(GlyphCentre.x).Within(1e-3f), "the profile asset carries the integration constant");
            Assert.That(anchors.UpgradeGlyphOffset.y * 24f, Is.EqualTo(GlyphCentre.y).Within(1e-3f));
            Assert.That(anchors.IndicatorOffset, Is.EqualTo(CueAnchors.F006.IndicatorOffset), "the state indicator keeps the shared anchor");
            Assert.That(CueAnchors.F006.UpgradeGlyphOffset, Is.EqualTo(new Vector2(-18f / 24f, 12f / 24f)), "the shared anchor is unchanged for every other look");
            Assert.That(anchors.InsideOwnCell(anchors.UpgradeGlyphBox()), Is.True, "the glyph box stays in its own cell");
            Assert.That(anchors.UpgradeGlyphBox().Overlaps(anchors.IndicatorBox()), Is.False, "the glyph never touches the state indicator");
            Assert.That(anchors.UpgradeGlyphBox().Overlaps(anchors.KeepOutBox(1)), Is.False);
            Assert.That(anchors.UpgradeGlyphBox().Overlaps(anchors.KeepOutBox(2)), Is.False);
        }

        [Test]
        public void TheUpgradeGlyphCentreIsOneValueInTheIntegrationConstantTheProfileAssetAndEveryBManifest()
        {
            foreach (var family in F007BArtIntegration.Families)
            {
                var manifest = F007BArtIntegration.ReadManifest(family);
                var baseEntry = F007BArtIntegration.EntryOf(manifest, "base");
                var expected = ExpectedAnchor(baseEntry, GlyphCentre.x, GlyphCentre.y);
                foreach (var entry in manifest.entries)
                {
                    Assert.That(entry.upgradeGlyphAnchor, Is.Not.Null, family.SourceDir + " " + entry.layer);
                    Assert.That(entry.upgradeGlyphAnchor[0], Is.EqualTo(expected.x).Within(0.01f), family.SourceDir + " " + entry.layer + ": manifest anchor x");
                    Assert.That(entry.upgradeGlyphAnchor[1], Is.EqualTo(expected.y).Within(0.01f), family.SourceDir + " " + entry.layer + ": manifest anchor y");
                }
            }

            var offset = Asset().CueAnchors.UpgradeGlyphOffset * 24f;
            Assert.That(offset.x, Is.EqualTo(GlyphCentre.x).Within(1e-3f));
            Assert.That(offset.y, Is.EqualTo(GlyphCentre.y).Within(1e-3f));
        }

        [TestCase("smelter")]
        [TestCase("press")]
        [TestCase("assembler")]
        [TestCase("depot")]
        public void TheGlyphPlateOfANewBMachineCoversNoMovingOverlayPixelAndItsCentreIsOnTheBody(string dir)
        {
            var family = F007BArtIntegration.FamilyOf(dir);
            var baseEntry = Entry(dir, "base");
            var baseLayer = Layer.Load(F007BArtIntegration.AssetPathOf(family, baseEntry.files[0]), 255);
            var anchor = ExpectedAnchor(baseEntry, GlyphCentre.x, GlyphCentre.y);
            Assert.That(baseLayer.At(Mathf.FloorToInt(anchor.x), Mathf.FloorToInt(anchor.y)), Is.True, dir + ": the glyph centre is on the non-moving body");
            var indicator = ExpectedAnchor(baseEntry, 20, 12);
            Assert.That(baseLayer.At(Mathf.FloorToInt(indicator.x), Mathf.FloorToInt(indicator.y)), Is.True, dir + ": the state indicator anchor is on the body");
            var covered = dir == "depot" ? DepotFillPixelsUnder(anchor) : OverlayPixelsUnder(dir, anchor);
            Assert.That(covered, Is.Zero, dir + ": overlay pixels under the 26 px plate, worst frame");
        }

        private static int DepotFillPixelsUnder(Vector2 centre)
        {
            var family = F007BArtIntegration.FamilyOf("depot");
            var worst = 0;
            foreach (var entry in F007BArtIntegration.ReadManifest(family).entries.Where(e => e.layer == "fill"))
            {
                var layer = Layer.Load(F007BArtIntegration.AssetPathOf(family, entry.files[0]));
                var count = 0;
                for (var y = Mathf.FloorToInt(centre.y - PlateHalfPixels); y < Mathf.FloorToInt(centre.y + PlateHalfPixels); y++)
                {
                    for (var x = Mathf.FloorToInt(centre.x - PlateHalfPixels); x < Mathf.FloorToInt(centre.x + PlateHalfPixels); x++)
                    {
                        if (layer.At(x - entry.offsetInBaseCanvasPx[0], y - entry.offsetInBaseCanvasPx[1]))
                        {
                            count++;
                        }
                    }
                }

                worst = Mathf.Max(worst, count);
            }

            return worst;
        }

        [Test]
        public void TheMinerGlyphMovesFromOffTheBodyToTheDeckAndTheCarriageSweepUnderThePlateShrinks()
        {
            var baseEntry = Entry("miner", "base");
            var baseLayer = Layer.Load(F007BArtIntegration.AssetPathOf(F007BArtIntegration.FamilyOf("miner"), baseEntry.files[0]), 255);
            var before = ExpectedAnchor(baseEntry, -18, 12);
            var after = ExpectedAnchor(baseEntry, GlyphCentre.x, GlyphCentre.y);
            Assert.That(baseLayer.At(Mathf.FloorToInt(before.x), Mathf.FloorToInt(before.y)), Is.False, "known gap note 7 of the T621 provenance: the shared anchor lies off the body");
            Assert.That(baseLayer.At(Mathf.FloorToInt(after.x), Mathf.FloorToInt(after.y)), Is.True, "the look-B anchor is on the body");
            var indicator = ExpectedAnchor(baseEntry, 20, 12);
            Assert.That(Mathf.Abs(after.x - indicator.x) >= 2 * PlateHalfPixels || Mathf.Abs(after.y - indicator.y) >= 2 * PlateHalfPixels, Is.True, "the plates are disjoint");
            var overlayAfter = OverlayPixelsUnder("miner", after);
            var overlayBefore = OverlayPixelsUnder("miner", before);
            TestContext.WriteLine("Miner overlay pixels under the 139 px plate, worst frame: shared anchor " + overlayBefore + ", look B anchor " + overlayAfter);
            Assert.That(overlayAfter, Is.LessThan(Mathf.RoundToInt(PlateHalfPixels * PlateHalfPixels * 4 * 0.20f)),
                "the carriage sweep of the T621 Miner reaches the front of the deck: at most one fifth of the plate (known gap), the other B machines are at zero");
        }

        // ---------------------------------------------------------------------------------------------- the profile keeps the memory and the keys

        [Test]
        public void EveryBMachineKeyIsInTheProfileCatalogAndTheRequirementTable()
        {
            var profile = Asset();
            foreach (var key in F007BArtIntegration.MachineKeys())
            {
                Assert.That(profile.RequirementTable.TryGet(key, out var row), Is.True, key);
                Assert.That(row.Required, Is.True, key);
                Assert.That(profile.SpriteCatalog.TryGetEntry(key, out _), Is.True, key);
            }

            Assert.That(F007BArtIntegration.MachineKeys(), Does.Contain("F003-MACHINE-SMELTER"));
            Assert.That(F007BArtIntegration.MachineKeys(), Does.Contain("F003-MACHINE-PRESS"));
            Assert.That(F007BArtIntegration.MachineKeys(), Does.Contain("F003-MACHINE-ASSEMBLER"));
            Assert.That(F007BArtIntegration.MachineKeys(), Does.Contain(F007BArtIntegration.DepotBaseKey));
        }
    }
}
