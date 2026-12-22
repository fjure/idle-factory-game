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
    /// T656 (F007 R1, FR-029, decision condition 1): under a look with a fixed screen size the plate is 24 pt on screen (the chevron too, FR-029) at every camera scale,
    /// pixels-per-point and zoom, integer or not. The size is a pure function of the camera's points per world unit (<c>RunCameraFraming.PixelsPerCell</c>), so the tests
    /// drive it with the camera model's own formulas.
    /// <para>
    /// T611 (F007, UX-1, UX-3, AD-1): the size of the plated indicator glyph family in points on every required screen class, at <c>n_min</c>, measured with the
    /// real scale rule of the camera model, and the committed pipeline sprites (<c>art-source/f007/prototype/indicators/</c>) against the constants the view uses.
    /// The contrast and stroke rules are pipeline tests (<c>tools/art-pipeline/tests/test_f007_indicators.py</c>), because they read the palette and the pixels.
    /// </para>
    /// </summary>
    public sealed class IndicatorGlyphSizeTests
    {
        /// <summary>The screen classes of research R09 (FR-011): name and pixels per point. 720 x 1280 is the portrait phone with the card open; 360 x 640 is the smallest (portrait only, T700).</summary>
        public static readonly (string Name, float PixelsPerPoint)[] Classes =
        {
            ("emuP", 2.625f),
            ("emuL", 2.625f),
            ("tabL", 2f),
            ("phoneP-card 720x1280", 2f),
            ("phoneP 360x640", 1f),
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

        // ---------------------------------------------------------------------------------------------- T656: a fixed screen size

        /// <summary>The camera of the factory view at integer scale n: orthographic size pixelHeight / (2 n D), so one world unit spans n * D / pixelsPerPoint points.</summary>
        private static float PointsPerWorldUnit(int pixelHeight, float scale, float pixelsPerPoint)
        {
            var ortho = CameraScaleModel.OrthographicSize(pixelHeight, 1, SlotGridLayout.Density) / scale;
            return pixelHeight / pixelsPerPoint / (2f * ortho);
        }

        public static IEnumerable<TestCaseData> ZoomCases()
        {
            foreach (var (name, ppp) in Classes)
            {
                var nMin = CameraScaleModel.MinScale(new RunZoomSettings().ToScaleSettings(), ppp);
                // The integer stops, a pinch preview between them, and a zoom far below n_min (T659 may allow continuous zoom): the rule does not depend on the stops.
                foreach (var scale in new[] { 0.5f, nMin * 0.7f, nMin, nMin + 0.37f, nMin + 1f, nMin + 2f, nMin + 5f, 12f })
                {
                    yield return new TestCaseData(ppp, scale).SetName($"GlyphIsFixedAt24Pt_{name.Replace(' ', '_')}_scale_{scale:0.##}");
                }
            }
        }

        [TestCaseSource(nameof(ZoomCases))]
        public void ThePlateStaysAt24PtAndTheChevronAt0Point78OfItAtEveryZoom(float pixelsPerPoint, float scale)
        {
            foreach (var pixelHeight in new[] { 360, 1920, 2400 })
            {
                var pointsPerUnit = PointsPerWorldUnit(pixelHeight, scale, pixelsPerPoint);
                var stateScale = IndicatorGlyphs.WorldScaleFor(IndicatorGlyphs.ScreenPointsOf(IndicatorGlyphs.WaitingKey), pointsPerUnit);
                var upgradeScale = IndicatorGlyphs.WorldScaleFor(IndicatorGlyphs.ScreenPointsOf(IndicatorGlyphs.UpgradeKey), pointsPerUnit);
                Assert.That(IndicatorGlyphs.ScreenPointsAt(stateScale, pointsPerUnit), Is.EqualTo(24f).Within(1e-3f), $"{pixelHeight} px high");
                Assert.That(IndicatorGlyphs.ScreenPointsAt(upgradeScale, pointsPerUnit), Is.EqualTo(24f).Within(1e-3f));
                Assert.That(upgradeScale / stateScale, Is.EqualTo(IndicatorGlyphs.UpgradeSizeRatio).Within(1e-5f));
            }
        }

        [Test]
        public void ThePlateDoesNotGrowWithZoom()
        {
            // The world size of the plate shrinks as the camera zooms in, in exact proportion, so its size on screen is constant: the screen size is the one invariant.
            foreach (var (_, ppp) in Classes)
            {
                var previousWorld = float.MaxValue;
                for (var n = 1; n <= 12; n++)
                {
                    var pointsPerUnit = PointsPerWorldUnit(1920, n, ppp);
                    var scale = IndicatorGlyphs.WorldScaleFor(IndicatorGlyphs.TargetPoints, pointsPerUnit);
                    var world = scale * IndicatorGlyphs.PlateSizePixels / (float)SlotGridLayout.Density;
                    Assert.That(world, Is.LessThan(previousWorld), $"{ppp} px/pt n = {n}: the world size falls as the camera zooms in");
                    Assert.That(world * pointsPerUnit, Is.EqualTo(24f).Within(1e-3f));
                    previousWorld = world;
                }
            }
        }

        [Test]
        public void TheFitViewPlateIsNoLargerThanTheAuthoredBoxAtOrAboveNMinOnEveryClass()
        {
            // The anchors reserve a 26 art px box (CueAnchors.IndicatorBox). At and above n_min the 24 pt plate is smaller than that box, so every non-overlap and in-cell proof of the anchors still holds.
            foreach (var (name, ppp) in Classes)
            {
                var nMin = CameraScaleModel.MinScale(new RunZoomSettings().ToScaleSettings(), ppp);
                for (var n = nMin; n <= nMin + 8; n++)
                {
                    var scale = IndicatorGlyphs.WorldScaleFor(IndicatorGlyphs.TargetPoints, PointsPerWorldUnit(1920, n, ppp));
                    Assert.That(scale, Is.LessThanOrEqualTo(1f), $"{name} at n = {n}");
                }
            }
        }

        [Test]
        public void WithoutAScreenSizeTheViewKeepsTheAuthoredSize()
        {
            Assert.That(IndicatorGlyphs.WorldScaleFor(24f, 0f), Is.EqualTo(1f), "no camera facts: the authored size");
            Assert.That(IndicatorGlyphs.WorldScaleFor(24f, -3f), Is.EqualTo(1f));
        }

        [Test]
        public void TheChevronIsAsLargeAsAStatePlateAndKeepsTheFloor()
        {
            Assert.That(IndicatorGlyphs.UpgradeSizeRatio, Is.EqualTo(1f).Within(1e-6f));
            foreach (var key in IndicatorGlyphs.AllKeys)
            {
                var points = IndicatorGlyphs.ScreenPointsOf(key);
                if (key == IndicatorGlyphs.UpgradeKey)
                {
                    Assert.That(points, Is.EqualTo(IndicatorGlyphs.TargetPoints).Within(1e-3f));
                }
                else
                {
                    Assert.That(points, Is.EqualTo(IndicatorGlyphs.TargetPoints), key);
                }
            }
        }

        [System.Serializable]
        private sealed class ManifestRow
        {
            public string key;
            public float screenPoints;
        }

        [System.Serializable]
        private sealed class Manifest
        {
            public ManifestRow[] sprites;
        }

        [Test]
        public void TheManifestRecordsTheSameFixedScreenSizeThatTheViewUses()
        {
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(Path.Combine(FamilyDirectory(), "manifest.json")));
            Assert.That(manifest.sprites, Has.Length.EqualTo(IndicatorGlyphs.AllKeys.Length));
            foreach (var row in manifest.sprites)
            {
                Assert.That(row.screenPoints, Is.EqualTo(IndicatorGlyphs.ScreenPointsOf(row.key)).Within(0.01f), row.key);
            }
        }

        [Test]
        public void TheF006LookKeepsTheAuthoredIndicatorSize()
        {
            var f006 = LookProfile.CreateF006();
            try
            {
                Assert.That(f006.IndicatorScreenPoints, Is.EqualTo(0f), "the F006 look keeps the authored size");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(f006);
            }
        }
    }
}
