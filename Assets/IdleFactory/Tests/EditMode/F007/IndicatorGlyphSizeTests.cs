using System;
using System.Collections.Generic;
using System.IO;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEngine;

namespace IdleFactory.Tests.EditMode.F007
{
    /// <summary>
    /// T611 (F007, UX-1, UX-3, AD-1): the size of the plated indicator glyph family in points on every required screen class, at <c>n_min</c>, measured with the
    /// real scale rule of the camera model, and the committed pipeline sprites (<c>art-source/f007/prototype/indicators/</c>) against the constants the view uses.
    /// The contrast and stroke rules are pipeline tests (<c>tools/art-pipeline/tests/test_f007_indicators.py</c>), because they read the palette and the pixels.
    /// </summary>
    public sealed class IndicatorGlyphSizeTests
    {
        /// <summary>The screen classes of research R09 (FR-011): name and pixels per point. 720 x 1280 is the portrait phone with the card open; 640 x 360 is the smallest.</summary>
        public static readonly (string Name, float PixelsPerPoint)[] Classes =
        {
            ("emuP", 2.625f),
            ("emuL", 2.625f),
            ("tabL", 2f),
            ("phoneP-card 720x1280", 2f),
            ("phoneL 640x360", 1f),
            ("phone 2.0046 px/pt", 2.0046f),
        };

        public static IEnumerable<TestCaseData> ClassCases()
        {
            foreach (var (name, ppp) in Classes)
            {
                yield return new TestCaseData(ppp).SetName("PlatedGlyphIsAtLeast24PtAtNMin_" + name.Replace(' ', '_'));
            }
        }

        private static string FamilyDirectory() =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "art-source", "f007", "prototype", "indicators"));

        [TestCaseSource(nameof(ClassCases))]
        public void ThePlatedGlyphIsAtLeast24PtAtNMinOnEveryClass(float pixelsPerPoint)
        {
            var settings = new RunZoomSettings().ToScaleSettings();
            var nMin = CameraScaleModel.MinScale(settings, pixelsPerPoint);
            var points = IndicatorGlyphs.PointsAt(nMin, pixelsPerPoint);
            Assert.That(points, Is.GreaterThanOrEqualTo(IndicatorGlyphs.MinimumPoints), $"n_min {nMin} at {pixelsPerPoint} px/pt: {points:0.00} pt");
            TestContext.WriteLine($"{pixelsPerPoint} px/pt: n_min {nMin}, plated glyph {points:0.0} pt (the 23 px F006 badge: {23f * nMin / pixelsPerPoint:0.0} pt)");
        }

        [Test]
        public void TheGlyphStaysAtLeast24PtAtEveryLargerScale()
        {
            // A larger integer scale only enlarges the glyph (the authored size is final, so the view never scales it down).
            foreach (var (_, ppp) in Classes)
            {
                var nMin = CameraScaleModel.MinScale(new RunZoomSettings().ToScaleSettings(), ppp);
                for (var n = nMin; n <= nMin + 6; n++)
                {
                    Assert.That(IndicatorGlyphs.PointsAt(n, ppp), Is.GreaterThanOrEqualTo(IndicatorGlyphs.MinimumPoints), $"{ppp} px/pt at n = {n}");
                }
            }
        }

        [Test]
        public void TheFamilyIsTheFiveNonRunningStatesAndTheUpgradeGlyph()
        {
            Assert.That(IndicatorGlyphs.AllKeys, Has.Length.EqualTo(6));
            Assert.That(IndicatorGlyphs.AllKeys, Is.Unique);
            Assert.That(IndicatorGlyphs.KeyOf(MachineVisualState.Running), Is.Null, "a running machine has no indicator (FR-027b)");
            var seen = new HashSet<string>();
            foreach (MachineVisualState state in Enum.GetValues(typeof(MachineVisualState)))
            {
                if (state == MachineVisualState.Running)
                {
                    continue;
                }

                var key = IndicatorGlyphs.KeyOf(state);
                Assert.That(key, Is.Not.Null.And.Not.Empty, state.ToString());
                Assert.That(IndicatorGlyphs.AllKeys, Does.Contain(key));
                Assert.That(seen.Add(key), Is.True, "one glyph per state");
            }

            Assert.That(seen, Has.Count.EqualTo(5));
            Assert.That(IndicatorGlyphs.AllKeys, Does.Contain(IndicatorGlyphs.UpgradeKey));
            Assert.That(seen, Does.Not.Contain(IndicatorGlyphs.UpgradeKey));
        }

        [Test]
        public void TheCommittedSpritesAreThePlateSizeAndFullyUsedByThePlate()
        {
            var directory = FamilyDirectory();
            Assert.That(Directory.Exists(directory), Is.True, "run python -m art_pipeline.indicators_f007 in tools/art-pipeline: " + directory);
            foreach (var key in IndicatorGlyphs.AllKeys)
            {
                var id = key.ToLowerInvariant();
                var path = Path.Combine(directory, id, id + "_00.png");
                Assert.That(File.Exists(path), Is.True, path);
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    Assert.That(ImageConversion.LoadImage(texture, File.ReadAllBytes(path)), Is.True, key);
                    Assert.That(texture.width, Is.EqualTo(IndicatorGlyphs.PlateSizePixels), key + " width");
                    Assert.That(texture.height, Is.EqualTo(IndicatorGlyphs.PlateSizePixels), key + " height");
                    var pixels = texture.GetPixels32();
                    int xMin = int.MaxValue, yMin = int.MaxValue, xMax = -1, yMax = -1;
                    for (var i = 0; i < pixels.Length; i++)
                    {
                        if (pixels[i].a == 0)
                        {
                            continue;
                        }

                        Assert.That(pixels[i].a, Is.EqualTo(255), key + ": alpha is 0 or 255 only");
                        xMin = Math.Min(xMin, i % texture.width);
                        xMax = Math.Max(xMax, i % texture.width);
                        yMin = Math.Min(yMin, i / texture.width);
                        yMax = Math.Max(yMax, i / texture.width);
                    }

                    Assert.That((xMin, yMin, xMax, yMax), Is.EqualTo((0, 0, IndicatorGlyphs.PlateSizePixels - 1, IndicatorGlyphs.PlateSizePixels - 1)), key + ": the plate with its outline fills the sprite");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(texture);
                }
            }
        }

        [Test]
        public void TheManifestListsEveryGlyphKey()
        {
            var manifest = File.ReadAllText(Path.Combine(FamilyDirectory(), "manifest.json"));
            foreach (var key in IndicatorGlyphs.AllKeys)
            {
                Assert.That(manifest, Does.Contain("\"key\": \"" + key + "\""), key);
            }
        }
    }
}
