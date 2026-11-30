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
    /// T647 (F007, owner checkpoint 2): the data of the dev-only first-machine showcase per direction. A and B are ready from their real profile assets and manifest-derived layouts, C has no
    /// first machine yet (its message says so), and a profile or layout that fails validation shows its coded problem and never another direction's art (look-profile rule 3). The state
    /// cycle reaches the six machine states through the existing badge precedence, the integer camera scale follows the profile's PPU (rule 8), and every control is a touch target of at
    /// least 44 points on phone screens.
    /// </summary>
    public sealed class FirstMachineShowcaseModelTests
    {
        private LookProfileTestKit kit;

        [SetUp]
        public void SetUp() => kit = new LookProfileTestKit();

        [TearDown]
        public void TearDown() => kit.Dispose();

        private static LookProfile Asset(string path)
        {
            var profile = AssetDatabase.LoadAssetAtPath<LookProfile>(path);
            Assert.That(profile, Is.Not.Null, path);
            return profile;
        }

        [Test]
        public void DirectionsAAndBAreReadyFromTheirProfileAssets()
        {
            var a = FirstMachineShowcaseModel.Describe("A", Asset(F007AArtIntegration.ProfilePath), F007FirstMachineLayouts.LayoutForA());
            var b = FirstMachineShowcaseModel.Describe("B", Asset(F007BArtIntegration.ProfilePath), F007FirstMachineLayouts.LayoutForB());
            foreach (var entry in new[] { a, b })
            {
                Assert.That(entry.Status, Is.EqualTo(FirstMachineStatus.Ready), entry.Message);
                Assert.That(entry.IsReady, Is.True);
                Assert.That(entry.Message, Is.Empty);
                Assert.That(entry.Catalog, Is.Not.Null);
                Assert.That(entry.Catalog.IsValid, Is.True);
                foreach (var key in IndicatorGlyphs.AllKeys)
                {
                    Assert.That(entry.Catalog.TryGetEntry(key, out _), Is.True, entry.DirectionId + " has the glyph " + key);
                }
            }

            Assert.That(a.Profile.Id, Is.EqualTo(FirstMachineShowcaseModel.ProfileIdOf("A")));
            Assert.That(b.Profile.Id, Is.EqualTo(FirstMachineShowcaseModel.ProfileIdOf("B")));
            Assert.That(a.Layout.IsSingleKey, Is.True, "A is one animated key");
            Assert.That(b.Layout.IsSingleKey, Is.False, "B is four layers");
        }

        [Test]
        public void ADirectionWithoutAProfileHasNoFirstMachineAndSaysSo()
        {
            var c = FirstMachineShowcaseModel.Describe("C", null, null);
            Assert.That(c.Status, Is.EqualTo(FirstMachineStatus.NoFirstMachine));
            Assert.That(c.IsReady, Is.False);
            Assert.That(c.Message, Is.EqualTo("Direction C has no first machine yet."));
            Assert.That(c.Catalog, Is.Null);
            Assert.That(FirstMachineShowcaseModel.DirectionIds, Is.EqualTo(new[] { "A", "B", "C" }), "C is in the switch, so it joins through the same seam");
            Assert.That(FirstMachineShowcaseModel.Describe("C", Asset(F007BArtIntegration.ProfilePath), null).Status, Is.EqualTo(FirstMachineStatus.NoFirstMachine));
        }

        [Test]
        public void AProfileThatFailsItsOwnChecksIsInvalidWithTheCodedProblem()
        {
            var table = LookProfileTestKit.SmallTable();
            var catalog = kit.CatalogFor(table, true);
            var profile = kit.Profile("F006-NOT-KNOWN", true, catalog, table);
            var entry = FirstMachineShowcaseModel.Describe("X", profile, LayeredMachineLayout.SingleKey("miner", "T-MACHINE"));
            Assert.That(entry.Status, Is.EqualTo(FirstMachineStatus.Invalid));
            Assert.That(entry.Message, Does.Contain("profile failed validation"));
            Assert.That(entry.Message, Does.Contain(LookProfileResolver.InvalidProfileCode));
            Assert.That(entry.Catalog, Is.Null, "an invalid direction exposes no catalog to draw from");
        }

        [Test]
        public void ACatalogThatMissesARequiredKeyIsInvalidAndNamesTheMissingKey()
        {
            var table = LookProfileTestKit.SmallTable();
            var catalog = kit.CatalogFor(table, false, skip: new[] { "T-DEPOT" });
            var profile = kit.Profile(LookProfile.PrototypeAId, true, catalog, table);
            var entry = FirstMachineShowcaseModel.Describe("A", profile, LayeredMachineLayout.SingleKey("miner", "T-MACHINE"));
            Assert.That(entry.Status, Is.EqualTo(FirstMachineStatus.Invalid));
            Assert.That(entry.Message, Does.Contain("profile failed validation"));
            Assert.That(entry.Message, Does.Contain("Missing required presentation mapping 'T-DEPOT'"), "the catalog fails closed on its own table (rule 3)");
        }

        [Test]
        public void ALayoutKeyThatTheValidCatalogLacksIsInvalidAndNamesTheKey()
        {
            var profile = Asset(F007BArtIntegration.ProfilePath);
            var layout = new LayeredMachineLayout("miner", F007BArtIntegration.BaseKey, "F007-B-NO-SUCH-OVERLAY", string.Empty, string.Empty, Vector2Int.zero, new Color32(255, 255, 255, 255), 1f);
            var entry = FirstMachineShowcaseModel.Describe("B", profile, layout);
            Assert.That(entry.Status, Is.EqualTo(FirstMachineStatus.Invalid));
            Assert.That(entry.Message, Does.Contain("presentation.key.unresolved: F007-B-NO-SUCH-OVERLAY"));
        }

        // ---------------------------------------------------------------------------------------------- the state cycle

        [Test]
        public void TheCycleVisitsTheSixMachineStatesInOrderAndWraps()
        {
            var seen = new System.Collections.Generic.List<MachineVisualState>();
            var state = MachineVisualState.Running;
            for (var i = 0; i < 12; i++)
            {
                seen.Add(state);
                state = FirstMachineShowcaseModel.NextState(state);
            }

            Assert.That(seen.Take(6), Is.EqualTo(FirstMachineShowcaseModel.StateOrder));
            Assert.That(seen.Skip(6), Is.EqualTo(FirstMachineShowcaseModel.StateOrder), "it wraps from Inactive to Running");
            Assert.That(FirstMachineShowcaseModel.StateOrder.Distinct().Count(), Is.EqualTo(6));
            Assert.That(System.Enum.GetValues(typeof(MachineVisualState)).Length, Is.EqualTo(6), "all machine states are in the cycle");
        }

        [Test]
        public void EachStateMapsToItsGlyphThroughTheExistingBadgePrecedenceAndRunningShowsNone()
        {
            foreach (var state in FirstMachineShowcaseModel.StateOrder)
            {
                var visual = FirstMachineShowcaseModel.VisualFor(state, false);
                var glyph = MachineIndicatorView.GlyphKeyFor(visual, StateCueSet.Default);
                Assert.That(glyph, Is.EqualTo(IndicatorGlyphs.KeyOf(state)), state.ToString());
                Assert.That(visual.Condition, Is.EqualTo(SlotCondition.Occupied));
                Assert.That(FirstMachineShowcaseModel.StateLabel(state), Is.Not.Empty);
            }

            Assert.That(IndicatorGlyphs.KeyOf(MachineVisualState.Running), Is.Null);
            Assert.That(MachineIndicatorView.ShowsUpgradeGlyph(FirstMachineShowcaseModel.VisualFor(MachineVisualState.Running, true)), Is.True);
            Assert.That(MachineIndicatorView.ShowsUpgradeGlyph(FirstMachineShowcaseModel.VisualFor(MachineVisualState.Running, false)), Is.False);
        }

        // ---------------------------------------------------------------------------------------------- the integer camera

        [TestCase(1080f, 1700f, 48, 3.5f, 2.6f, 6)]
        [TestCase(1080f, 1700f, 128, 3.5f, 2.6f, 2)]
        [TestCase(1080f, 1700f, 128, 40f, 40f, 1)]
        [TestCase(640f, 360f, 128, 3.5f, 2.6f, 1)]
        public void TheFitScaleIsTheLargestWholeNumberThatFitsAndNeverBelowOne(float width, float height, int ppu, float contentW, float contentH, int expected)
        {
            Assert.That(FirstMachineShowcaseModel.FitScale(width, height, ppu, contentW, contentH), Is.EqualTo(expected));
        }

        [Test]
        public void TheOrthographicSizeShowsWholeScreenPixelsPerArtPixel()
        {
            // One art pixel is 1/ppu world units; at integer scale n it spans n screen pixels, so the screen height in world units is height / (n * ppu).
            var size = FirstMachineShowcaseModel.OrthographicSize(2410f, 2, 128);
            Assert.That(size * 2f, Is.EqualTo(2410f / (2f * 128f)).Within(1e-5f));
            Assert.That(FirstMachineShowcaseModel.OrthographicSize(1000f, 0, 0), Is.EqualTo(500f), "a bad scale or ppu reads as 1");
        }

        // ---------------------------------------------------------------------------------------------- touch targets

        [TestCase(360f, 800f, 0f, 0f, 24f)]
        [TestCase(385f, 860f, 0f, 0f, 20f)]
        [TestCase(800f, 360f, 44f, 44f, 0f)]
        [TestCase(1024f, 768f, 0f, 0f, 0f)]
        public void EveryControlIsAtLeast44PointsInsideTheSafeAreaAndOnScreen(float width, float height, float left, float right, float bottom)
        {
            var rects = FirstMachineShowcaseModel.Layout(width, height, left, right, bottom);
            var screen = new Rect(left, 0f, width - left - right, height - bottom);
            var count = 0;
            foreach (var rect in rects.Buttons())
            {
                count++;
                Assert.That(rect.width, Is.GreaterThanOrEqualTo(FirstMachineShowcaseModel.MinimumTargetPoints), "width of a button");
                Assert.That(rect.height, Is.GreaterThanOrEqualTo(FirstMachineShowcaseModel.MinimumTargetPoints), "height of a button");
                Assert.That(screen.Contains(rect.min) && screen.Contains(rect.max - new Vector2(0.01f, 0.01f)), Is.True, "inside the safe area: " + rect);
            }

            Assert.That(count, Is.EqualTo(FirstMachineShowcaseModel.DirectionIds.Length + 1 + 2 + 4));
            Assert.That(rects.Info.yMin, Is.GreaterThanOrEqualTo(0f));
            Assert.That(rects.PanelHeight, Is.GreaterThan(0f).And.LessThan(height));
        }

        [Test]
        public void TheButtonsOfOneRowDoNotOverlapEachOther()
        {
            var rects = FirstMachineShowcaseModel.Layout(360f, 800f, 0f, 0f, 0f);
            var buttons = rects.Buttons().ToArray();
            for (var i = 0; i < buttons.Length; i++)
            {
                for (var j = i + 1; j < buttons.Length; j++)
                {
                    Assert.That(buttons[i].Overlaps(buttons[j]), Is.False, buttons[i] + " and " + buttons[j]);
                }
            }

            Assert.That(rects.Info.Overlaps(rects.Directions[0]), Is.False);
        }

        [TestCase(0f, 1f)]
        [TestCase(160f, 1f)]
        [TestCase(450f, 2.8125f)]
        public void PointsPerPixelFollowTheScreenDensityAndNeverBelowOne(float dpi, float expected)
        {
            Assert.That(FirstMachineShowcaseModel.PixelsPerPoint(dpi), Is.EqualTo(expected).Within(1e-4f));
        }
    }
}
