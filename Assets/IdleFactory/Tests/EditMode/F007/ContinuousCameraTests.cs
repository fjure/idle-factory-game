using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace IdleFactory.Tests.EditMode.F007
{
    /// <summary>
    /// T659 (F007 R1, R15, brief s5, decision conditions "geometry" and "machineAreaFactor"; FR-005, FR-011a, FR-022, FR-025; SC-004, SC-006): the continuous camera of the mesh look as pure arithmetic.
    /// <list type="bullet">
    /// <item><description>the default fit view shows the vein, all 12 locations and the depot in full on every required class, 640 x 360 at 100 % text included, with each hit area at least 44 pt;
    /// the one class where both cannot hold (640 x 360 at 200 % text) keeps the whole loop, sets <see cref="CameraScaleModel.BelowFloor"/> and its numbers go to the log;</description></item>
    /// <item><description>the zoom range is [whole loop fits, capped maximum]; wheel, button and pinch move inside it, with the anchor held, instantly (no animated move, so reduced motion needs no fallback);</description></item>
    /// <item><description>the machine-area factor against F006 on emuP and tabL, computed from the measured sidecars and the fit zoom of this model, is written to the log;</description></item>
    /// <item><description>the selected machine, mesh overhang included, stays inside the band that an open card leaves (FR-025);</description></item>
    /// <item><description>the integer policy (F006, A and B) is unchanged; one writer sizes the camera (ARCH-10).</description></item>
    /// </list>
    /// The classes use the unobstructed rectangles recorded in the M2 comparison sidecars (<c>reviews/comparison/*.json</c>, field <c>framingRect</c>).
    /// </summary>
    public sealed class ContinuousCameraTests
    {
        private const int Ppu = 96;
        private const float HitFloorPoints = 44f;

        private readonly List<Object> objects = new List<Object>();

        public readonly struct ScreenClass
        {
            public ScreenClass(string name, int width, int height, float pixelsPerPoint, Rect area)
            {
                Name = name;
                Width = width;
                Height = height;
                PixelsPerPoint = pixelsPerPoint;
                Area = area;
            }

            public string Name { get; }
            public int Width { get; }
            public int Height { get; }
            public float PixelsPerPoint { get; }
            public Rect Area { get; }
            public bool Landscape => Width > Height;
            public override string ToString() => Name;
        }

        // Rectangles are in screen pixels with a bottom-left origin. The first five are the recorded M2 classes of the sidecars; "phoneP-360pt" is the narrowest phone portrait (360 pt wide, full width).
        public static readonly ScreenClass[] Classes =
        {
            new ScreenClass("emuP", 1080, 2400, 2.6309f, new Rect(0f, 129f, 1080f, 1960f)),
            new ScreenClass("emuL", 2400, 1080, 2.6309f, new Rect(197f, 0f, 1728f, 1080f)),
            new ScreenClass("tabL", 2560, 1600, 2.1111f, new Rect(0f, 111f, 1800f, 1354f)),
            new ScreenClass("phoneP-card-t100", 720, 1280, 2.0045f, new Rect(0f, 98f, 720f, 745f)),
            new ScreenClass("phoneP-card-t200", 720, 1280, 2.0045f, new Rect(0f, 102f, 720f, 674f)),
            new ScreenClass("phoneP-360pt", 720, 1280, 2.0045f, new Rect(0f, 98f, 720f, 1100f)),
            new ScreenClass("phoneL640-t100", 640, 360, 1.0022f, new Rect(76f, 0f, 474f, 294f)),
            new ScreenClass("phoneL640-t200", 640, 360, 1.0022f, new Rect(121f, 0f, 376f, 263f)),
        };

        /// <summary>The one class where the whole loop and the 44 pt hit area cannot both hold: 640 x 360 at 200 % text (the side column leaves 376 px).</summary>
        private const string KnownConflictClass = "phoneL640-t200";

        public static IEnumerable<ScreenClass> AllClasses() => Classes;

        private static ArtScaleSettings Continuous() => new RunZoomSettings { artPixelsPerCell = Ppu, continuousZoom = true }.ToScaleSettings();

        private static FactoryWorldLayout LayoutFor(ScreenClass screen) =>
            new LatticeLayoutBuilder(LatticeLayoutBuilder.ShippedLocationCount, screen.Landscape ? WorldOrientation.Landscape : WorldOrientation.Portrait).Build();

        private static ScaleLayout Screen(ScreenClass screen, FactoryWorldLayout layout) =>
            ScaleLayout.WithView(screen.Width, screen.Height, screen.PixelsPerPoint, screen.Area, layout);

        private static CameraScaleModel Fitted(ScreenClass screen, out FactoryWorldLayout layout, out List<string> log)
        {
            layout = LayoutFor(screen);
            var messages = new List<string>();
            log = messages;
            var model = new CameraScaleModel(Continuous(), messages.Add);
            model.Fit(Screen(screen, layout));
            return model;
        }

        private static Rect OnScreen(CameraScaleModel model, Rect world)
        {
            var low = model.WorldToScreen(world.min, model.Position, model.ZoomScale);
            var high = model.WorldToScreen(world.max, model.Position, model.ZoomScale);
            return Rect.MinMaxRect(Mathf.Min(low.x, high.x), Mathf.Min(low.y, high.y), Mathf.Max(low.x, high.x), Mathf.Max(low.y, high.y));
        }

        private static bool Inside(Rect area, Rect screen, float tolerance = 1.5f) =>
            screen.xMin >= area.xMin - tolerance && screen.yMin >= area.yMin - tolerance && screen.xMax <= area.xMax + tolerance && screen.yMax <= area.yMax + tolerance;

        [TearDown]
        public void TearDown()
        {
            foreach (var item in objects)
            {
                Object.DestroyImmediate(item);
            }

            objects.Clear();
        }

        // ------------------------------------------------------------------ geometry: whole loop and the hit floor

        [Test]
        public void TheDefaultFitViewShowsTheVeinEveryLocationAndTheDepotInFullWithHitAreasAtLeast44PointsAndTheTableIsLogged([ValueSource(nameof(AllClasses))] ScreenClass screen)
        {
            var model = Fitted(screen, out var layout, out var messages);
            Assert.That(model.IsContinuous);
            Assert.That(model.ZoomScale, Is.EqualTo(model.FitZoom).Within(1e-6f), "the default view is the fit view");
            Assert.That(model.Extent, Is.EqualTo(layout.ViewBounds), "the whole loop: vein, locations and depot, never a smaller extent");

            var onScreen = OnScreen(model, layout.ViewBounds);
            Assert.That(Inside(screen.Area, onScreen), Is.True, $"{screen.Name}: the whole loop {onScreen} lies inside the unobstructed rectangle {screen.Area}");
            for (var i = 0; i < layout.LocationCount; i++)
            {
                var id = new BuildingLocationId(i);
                Assert.That(Inside(screen.Area, OnScreen(model, layout.MachineRectOf(id))), Is.True, $"{screen.Name}: location {i} in full");
                Assert.That(Inside(screen.Area, OnScreen(model, layout.FootprintOf(id))), Is.True, $"{screen.Name}: footprint {i}");
            }

            Assert.That(Inside(screen.Area, OnScreen(model, layout.DepotRect)), Is.True, $"{screen.Name}: the depot in full");
            Assert.That(Inside(screen.Area, OnScreen(model, layout.DepositRect)), Is.True, $"{screen.Name}: the vein in full");

            var hitHeight = CameraScaleModel.FootprintPoints(layout, model.ZoomScale, Ppu, screen.PixelsPerPoint);
            var hitWidth = layout.Pitch.HitWidthWorld * model.PointsPerWorldUnit;
            var line = string.Format(
                CultureInfo.InvariantCulture,
                "T659 fit {0}: {1}x{2} px, {3:0.####} px/pt, rect {4}, zoom {5:0.####} (min {6:0.####}, max {7:0.####}), {8:0.##} pt per world unit, hit height {9:0.##} pt, hit width {10:0.##} pt, belowFloor {11}",
                screen.Name, screen.Width, screen.Height, screen.PixelsPerPoint, screen.Area, model.ZoomScale, model.MinZoom, model.MaxZoom, model.PointsPerWorldUnit, hitHeight, hitWidth, model.BelowFloor);
            TestContext.Out.WriteLine(line);

            if (screen.Name == KnownConflictClass)
            {
                // The loop wins and the shortfall is reported: the runtime degrade flag and the coded log line, never a silent cut.
                if (hitHeight < HitFloorPoints)
                {
                    Assert.That(model.BelowFloor, Is.True, "the hit-area shortfall is flagged");
                    Assert.That(messages.Exists(m => m.Contains(CameraScaleModel.BelowFloorCode)), Is.True, "and logged");
                }
            }
            else
            {
                Assert.That(hitHeight, Is.GreaterThanOrEqualTo(HitFloorPoints), $"{screen.Name}: hit height");
                Assert.That(hitWidth, Is.GreaterThanOrEqualTo(HitFloorPoints), $"{screen.Name}: hit width");
                Assert.That(model.BelowFloor, Is.False, $"{screen.Name}: the readable floor holds");
            }
        }

        [Test]
        public void TheRangeIsTheWholeLoopFitToTheCappedMaximumAndAFittedViewIsNeverBelowTheFit([ValueSource(nameof(AllClasses))] ScreenClass screen)
        {
            var model = Fitted(screen, out var layout, out _);
            Assert.That(model.MinZoom, Is.EqualTo(model.FitZoom).Within(1e-6f));
            Assert.That(model.MaxZoom, Is.EqualTo(ContinuousZoomSettings.DefaultMaxZoom).Within(1e-6f).Or.EqualTo(model.FitZoom).Within(1e-6f));
            Assert.That(model.MaxZoom, Is.GreaterThanOrEqualTo(model.MinZoom));
            var margin = System.Math.Min(layout.Margin, ContinuousZoomSettings.DefaultFitMarginWorld);
            var raw = CameraScaleModel.FittingZoom(screen.Area, layout.ViewBounds, Ppu, margin);
            Assert.That(model.FitZoom, Is.EqualTo(System.Math.Min(raw, model.MaxZoom)).Within(1e-5f), "the largest zoom at which the whole loop fits, capped");
            Assert.That(model.ZoomScale * Ppu, Is.EqualTo(model.PixelsPerWorldUnit).Within(1e-3f));
        }

        [Test]
        public void ThePhoneLandscape640At100PercentKeepsTheWholeLoopAndAHitAreaOver44PointsAndAt200PercentTheNumbersAreReported()
        {
            var t100 = Fitted(Classes[6], out var layout100, out _);
            var t200 = Fitted(Classes[7], out var layout200, out var messages200);
            var hit100 = CameraScaleModel.FootprintPoints(layout100, t100.ZoomScale, Ppu, Classes[6].PixelsPerPoint);
            var hit200 = CameraScaleModel.FootprintPoints(layout200, t200.ZoomScale, Ppu, Classes[7].PixelsPerPoint);
            var needed = HitFloorPoints / layout200.HitHeightWorld;
            var report = string.Format(
                CultureInfo.InvariantCulture,
                "T659 640x360: 100 % text fits at {0:0.##} pt per world unit, hit height {1:0.##} pt (floor {2:0.##} pt per unit needed); 200 % text fits the loop at {3:0.##} pt per world unit, hit height {4:0.##} pt, {5} pt short; the loop needs {6:0.##} pt of width for 44 pt and has {7:0.##} pt",
                t100.PointsPerWorldUnit, hit100, needed, t200.PointsPerWorldUnit, hit200, HitFloorPoints - hit200,
                needed * (layout200.ViewBounds.width + 2f * ContinuousZoomSettings.DefaultFitMarginWorld), Classes[7].Area.width / Classes[7].PixelsPerPoint);
            TestContext.Out.WriteLine(report);
            Assert.That(hit100, Is.GreaterThanOrEqualTo(HitFloorPoints), "100 % text: the whole loop and 44 pt both hold");
            Assert.That(t200.Extent, Is.EqualTo(layout200.ViewBounds), "200 % text: the loop is not cropped");
            Assert.That(hit200 >= HitFloorPoints || (t200.BelowFloor && messages200.Count > 0), Is.True, "200 % text: either both hold or the shortfall is flagged and logged");
        }

        // ------------------------------------------------------------------ zoom: steps, pinch, anchors, pan

        [Test]
        public void WheelAndButtonStepsAreMultiplicativeStayInTheRangeHoldTheAnchorAndDisableAtTheLimits()
        {
            var screen = Classes[0];
            var model = Fitted(screen, out _, out _);
            Assert.That(model.ZoomOutState, Is.EqualTo(ZoomButtonState.DisabledAtLimit), "at the fit there is nothing to zoom out to");
            Assert.That(model.ZoomInState, Is.EqualTo(ZoomButtonState.Enabled));

            var anchor = screen.Area.center;
            var start = model.ZoomScale;
            var before = model.ScreenToWorld(anchor, model.Position, start);
            Assert.That(model.StepZoom(1, anchor), Is.True);
            Assert.That(model.ZoomScale, Is.EqualTo(start * ContinuousZoomSettings.DefaultStepFactor).Within(1e-5f), "one step is the step factor");
            var after = model.WorldToScreen(before, model.Position, model.ZoomScale);
            Assert.That(Vector2.Distance(after, anchor), Is.LessThan(1.5f), "the anchor stays under the pointer (device pixel snap only)");
            Assert.That(CameraScaleModel.IsOnPixelGrid(model.Position.x, screen.Width, model.ZoomScale, Ppu), Is.True);
            Assert.That(CameraScaleModel.IsOnPixelGrid(model.Position.y, screen.Height, model.ZoomScale, Ppu), Is.True);

            for (var i = 0; i < 12; i++)
            {
                model.StepZoom(1, anchor);
            }

            Assert.That(model.ZoomScale, Is.EqualTo(model.MaxZoom).Within(1e-6f), "capped at the maximum, overdraw");
            Assert.That(model.ZoomInState, Is.EqualTo(ZoomButtonState.DisabledAtLimit));
            Assert.That(model.StepZoom(1, anchor), Is.False);

            for (var i = 0; i < 12; i++)
            {
                model.StepZoom(-1, anchor);
            }

            Assert.That(model.ZoomScale, Is.EqualTo(model.MinZoom).Within(1e-6f), "and back to the whole-loop fit, never below it");
            Assert.That(model.ZoomOutState, Is.EqualTo(ZoomButtonState.DisabledAtLimit));
            Assert.That(OnScreen(model, model.Layout.ViewBounds).width, Is.LessThanOrEqualTo(screen.Area.width + 1.5f));
        }

        [Test]
        public void APinchPreviewIsContinuousAndEndsOnTheValueItself()
        {
            var screen = Classes[0];
            var model = Fitted(screen, out _, out _);
            var anchor = screen.Area.center + new Vector2(120f, 80f);
            var target = model.FitZoom * 1.47f;
            var worldBefore = model.ScreenToWorld(anchor, model.Position, model.ZoomScale);
            model.PreviewZoom(target, anchor);
            Assert.That(model.GestureActive);
            Assert.That(model.DisplayScale, Is.EqualTo(target).Within(1e-5f));
            Assert.That(model.ZoomScale, Is.EqualTo(model.FitZoom).Within(1e-6f), "the rest zoom does not change during the preview");
            var previewWorld = model.ScreenToWorld(anchor, model.PreviewPosition, model.DisplayScale);
            Assert.That(Vector2.Distance(previewWorld, worldBefore), Is.LessThan(1e-3f), "the anchor is held in the preview");

            Assert.That(model.EndGesture(), Is.True);
            Assert.That(model.ZoomScale, Is.EqualTo(target).Within(1e-5f), "no rounding to a whole scale");
            Assert.That(model.DisplayScale, Is.EqualTo(target).Within(1e-5f));

            model.PreviewZoom(model.MaxZoom * 3f, anchor);
            Assert.That(model.DisplayScale, Is.EqualTo(model.MaxZoom).Within(1e-5f), "the preview is clamped to the maximum");
            model.PreviewZoom(0.001f, anchor);
            Assert.That(model.DisplayScale, Is.EqualTo(model.MinZoom).Within(1e-5f), "and to the fit");
            model.CancelGesture();
            Assert.That(model.ZoomScale, Is.EqualTo(target).Within(1e-5f), "a cancel restores the view before the pinch");
        }

        [Test]
        public void AScreenWhereTheLoopFitsAboveTheMaximumIsASingleLevelAndTheZoomButtonsHide()
        {
            var layout = new LatticeLayoutBuilder(12, WorldOrientation.Landscape).Build();
            var model = new CameraScaleModel(Continuous());
            model.Fit(ScaleLayout.WithView(3840, 2160, 1f, new Rect(0f, 0f, 3840f, 2160f), layout));
            Assert.That(model.FitZoom, Is.EqualTo(ContinuousZoomSettings.DefaultMaxZoom).Within(1e-6f), "capped: the loop sits smaller than the screen");
            Assert.That(model.IsSingleLevel);
            Assert.That(model.ZoomInState, Is.EqualTo(ZoomButtonState.Hidden));
            Assert.That(model.ZoomOutState, Is.EqualTo(ZoomButtonState.Hidden));
        }

        [Test]
        public void AFitBetweenOnePointFiveAndTwoStaysAMultiLevelRangeWhoseZoomButtonsShowAndWhosePinchPreviewWorks()
        {
            // T659 remediation: the rounded whole bounds of a 1.7 .. 2.0 range are both 2, so LevelCount reads 1 although the range is continuous. The state and the pinch must follow IsSingleLevel.
            var layout = new LatticeLayoutBuilder(12, WorldOrientation.Portrait).Build();
            Rect area = default;
            var found = false;
            for (var width = 1500f; width >= 300f && !found; width -= 5f)
            {
                var candidate = new Rect(0f, 0f, width, width * 2f);
                var probe = new CameraScaleModel(Continuous());
                probe.Fit(ScaleLayout.WithView(1080, 2400, 2.6309f, candidate, layout));
                if (probe.FitZoom >= 1.6f && probe.FitZoom <= 1.9f)
                {
                    area = candidate;
                    found = true;
                }
            }

            Assert.That(found, "a rectangle with a fit between 1.6 and 1.9 exists");
            var model = new CameraScaleModel(Continuous());
            model.Fit(ScaleLayout.WithView(1080, 2400, 2.6309f, area, layout));
            Assert.That(model.LevelCount, Is.LessThanOrEqualTo(1), "the rounded whole bounds collapse (the bug's precondition)");
            Assert.That(model.IsSingleLevel, Is.False, "but the continuous range has room to zoom");
            Assert.That(model.ZoomInState, Is.EqualTo(ZoomButtonState.Enabled));
            Assert.That(model.MaxZoom - model.MinZoom, Is.GreaterThan(0.05f));

            var host = new GameObject("t659-pinch-camera");
            objects.Add(host);
            host.transform.position = new Vector3(0f, 0f, -10f);
            var camera = host.AddComponent<Camera>();
            camera.orthographic = true;
            var target = new RenderTexture(1080, 2400, 16);
            objects.Add(target);
            camera.targetTexture = target;
            var controller = host.AddComponent<FactoryCameraController>();
            controller.Configure(camera, Continuous(), _ => { });
            controller.Fit(ScaleLayout.WithView(1080, 2400, 2.6309f, area, layout));
            var rest = controller.ZoomScale;
            var sizeBefore = camera.orthographicSize;
            controller.PreviewPinch(0.5f, area.center);
            Assert.That(controller.DisplayScale, Is.GreaterThan(rest), "the pinch preview moves");
            Assert.That(camera.orthographicSize, Is.LessThan(sizeBefore), "and is written to the camera");
            controller.EndPinch();
            Assert.That(controller.ZoomScale, Is.GreaterThan(rest).And.LessThanOrEqualTo(controller.Model.MaxZoom + 1e-5f));
        }

        [Test]
        public void ATabletWhereTheLoopFitsAtOrAboveTheMaximumIsASingleLevelByDesignAndOneWhereItFitsBelowIsNot()
        {
            // Item 4 of the T659 remediation: when the fit reaches the cap the camera has one level and the zoom buttons hide (there is nothing to zoom to; the loop already sits as large as the cap allows).
            var tablet = Classes.First(c => c.Name == "tabL");
            var model = Fitted(tablet, out _, out _);
            Assert.That(model.IsSingleLevel, Is.EqualTo(model.FitZoom >= model.MaxZoom - 1e-3f), "single level exactly when the fit reaches the cap");
            Assert.That(model.ZoomInState == ZoomButtonState.Hidden, Is.EqualTo(model.IsSingleLevel));
            Assert.That(model.FitZoom, Is.LessThan(model.MaxZoom), "the shipped tablet fits below the cap, so it can zoom in to the cap");
        }

        [Test]
        public void PanningStaysInsideTheViewLimitsOnThePixelGridAtEveryZoom()
        {
            var screen = Classes[0];
            var model = Fitted(screen, out var layout, out _);
            model.StepZoom(1, screen.Area.center);
            model.StepZoom(1, screen.Area.center);
            for (var i = 0; i < 40; i++)
            {
                model.Pan(new Vector2(-1f, -1f));
            }

            Assert.That(CameraScaleModel.IsOnPixelGrid(model.Position.x, screen.Width, model.ZoomScale, Ppu), Is.True);
            Assert.That(CameraScaleModel.IsOnPixelGrid(model.Position.y, screen.Height, model.ZoomScale, Ppu), Is.True);
            Assert.That(screen.Area.Overlaps(OnScreen(model, layout.ViewBounds)), Is.True, "the pan limits keep the loop in view");
        }

        // ------------------------------------------------------------------ rotation and layout changes

        [Test]
        public void AFitAllViewStaysTheWholeLoopWhenTheRectangleChangesAndAZoomedViewKeepsItsZoom()
        {
            var screen = Classes[0];
            var layout = LayoutFor(screen);
            var model = new CameraScaleModel(Continuous());
            model.Fit(Screen(screen, layout));
            var smaller = new Rect(screen.Area.x, screen.Area.y, screen.Area.width * 0.9f, screen.Area.height);
            Assert.That(model.OnLayoutChanged(ScaleLayout.WithView(screen.Width, screen.Height, screen.PixelsPerPoint, smaller, layout)), Is.True);
            Assert.That(model.ZoomScale, Is.EqualTo(CameraScaleModel.FittingZoom(smaller, layout.ViewBounds, Ppu, ContinuousZoomSettings.DefaultFitMarginWorld)).Within(1e-5f), "a fit-all view refits");

            model.StepZoom(1, smaller.center);
            model.StepZoom(1, smaller.center);
            var zoomed = model.ZoomScale;
            model.OnLayoutChanged(ScaleLayout.WithView(screen.Width, screen.Height, screen.PixelsPerPoint, screen.Area, layout));
            Assert.That(model.ZoomScale, Is.EqualTo(zoomed).Within(1e-6f), "a zoomed view is not a fit-all view, so a resize keeps the zoom");
        }

        // ------------------------------------------------------------------ the selected machine stays visible with the card open (FR-025)

        [Test]
        public void TheSelectedMachineOverhangIncludedStaysInTheBandAnOpenCardLeaves([Values(false, true)] bool text200)
        {
            var screen = text200 ? Classes[4] : Classes[3];
            var closed = Classes[5];
            var layout = LayoutFor(screen);
            var depth = MeshDepthSettings.ForPrototypeC();
            var overhang = depth.MaxMeshHeight * Mathf.Cos(depth.ElevationDegrees * Mathf.Deg2Rad) - SlotGridLayout.ContentAbovePivotPixels / (float)SlotGridLayout.Density;
            var framing = new RunCameraFraming(new RunZoomSettings { artPixelsPerCell = Ppu, continuousZoom = true }) { MachineOverhangWorld = overhang };
            Assert.That(overhang, Is.GreaterThan(1f), "the tallest mesh reaches well above the layout envelope");
            TestContext.Out.WriteLine($"T659 card {screen.Name}: overhang {overhang:0.###} world units above the envelope");

            for (var slot = 0; slot < layout.LocationCount; slot++)
            {
                var model = new CameraScaleModel(Continuous());
                model.Fit(ScaleLayout.WithView(closed.Width, closed.Height, closed.PixelsPerPoint, closed.Area, layout));
                var machine = framing.FrameMachine(slot, layout);
                Assert.That(machine.height, Is.EqualTo(layout.MachineRectOf(new BuildingLocationId(slot)).height + overhang).Within(1e-5f));
                model.OpenSheet(screen.Area, machine);
                Assert.That(Inside(screen.Area, OnScreen(model, machine)), Is.True, $"{screen.Name} slot {slot}: the whole machine in the band, got {OnScreen(model, machine)} in {screen.Area}");
                Assert.That(model.ZoomScale, Is.GreaterThanOrEqualTo(model.MinZoom - 1e-5f));
                model.CloseSheet(closed.Area);
                Assert.That(Inside(closed.Area, OnScreen(model, layout.ViewBounds)), Is.True, "closing the card brings the whole loop back");
            }
        }

        [Test]
        public void TheMachineFrameIsUnchangedWithoutAnOverhang()
        {
            var layout = LatticeLayoutBuilder.ShippedForColumns(3);
            var framing = new RunCameraFraming(new RunZoomSettings());
            for (var slot = 0; slot < layout.LocationCount; slot++)
            {
                Assert.That(framing.FrameMachine(slot, layout), Is.EqualTo(layout.MachineRectOf(new BuildingLocationId(slot))));
            }
        }

        // ------------------------------------------------------------------ machine-area factor against F006 (SC-004)

        // Measured median body areas in px at the default framing (reviews/comparison sidecars, field medianMachineAreaPx, dense state). The look-C captures were taken with the
        // integer camera at n = 1 (96 px per world unit): the model is asked below to confirm that premise, so the world body area follows from the measurement.
        private static readonly (ScreenClass Screen, float F006Px, float CPrototypePx)[] AreaBaselines =
        {
            (Classes[0], 4111.5f, 19868.5f),
            (Classes[2], 8448f, 20685.5f),
        };

        [Test]
        public void TheMachineAreaFactorAgainstF006OnPhonePortraitAndTabletMeetsTheTargetAndIsLogged()
        {
            var text = new StringBuilder();
            text.AppendLine("T659 machineAreaFactor (median body area at the default framing, C blend against F006; sidecar baselines, fit zoom of the continuous model)");
            foreach (var row in AreaBaselines)
            {
                var layout = LayoutFor(row.Screen);
                var prototype = new CameraScaleModel(new ArtScaleSettings(Ppu, 24, 6));
                prototype.Fit(Screen(row.Screen, layout));
                Assert.That(prototype.Scale, Is.EqualTo(1), $"{row.Screen.Name}: the prototype capture was taken at n = 1");

                var model = new CameraScaleModel(Continuous());
                model.Fit(Screen(row.Screen, layout));
                var pxPerUnitPrototype = prototype.PixelsPerWorldUnit;
                var bodyWorld = row.CPrototypePx / (pxPerUnitPrototype * pxPerUnitPrototype);
                var areaNow = bodyWorld * model.PixelsPerWorldUnit * model.PixelsPerWorldUnit;
                var factor = areaNow / row.F006Px;
                var ofPrototype = row.CPrototypePx / row.F006Px;
                text.AppendLine(string.Format(
                    CultureInfo.InvariantCulture,
                    "  {0}: F006 {1:0.#} px; C at the old framing {2:0.#} px ({3:0.##}x); C now {4:0.#} px at {5:0.##} px per world unit = {6:0.##}x F006 (target 2.0, floor 1.5)",
                    row.Screen.Name, row.F006Px, row.CPrototypePx, ofPrototype, areaNow, model.PixelsPerWorldUnit, factor));
                Assert.That(factor, Is.GreaterThanOrEqualTo(1.5f), $"{row.Screen.Name}: SC-004 floor");
                Assert.That(factor, Is.GreaterThanOrEqualTo(2.0f), $"{row.Screen.Name}: the direction decision's target 2.0; if this fails between 1.5 and 2.0 the M4 record reports it and the loop is not cropped");
            }

            TestContext.Out.WriteLine(text.ToString());
        }

        // ------------------------------------------------------------------ the integer policy is untouched, the settings and the profile

        [Test]
        public void TheIntegerPolicyStaysWholeNumbersWithTheFormerFitAndSteps()
        {
            var screen = Classes[0];
            var layout = LatticeLayoutBuilder.ShippedForColumns(3);
            var model = new CameraScaleModel(new ArtScaleSettings(24, 24, 6));
            model.Fit(ScaleLayout.WithView(screen.Width, screen.Height, screen.PixelsPerPoint, screen.Area, layout));
            Assert.That(model.IsContinuous, Is.False);
            Assert.That(model.ZoomScale, Is.EqualTo((float)model.Scale));
            Assert.That(model.ZoomScale, Is.EqualTo(model.FitZoom));
            var fit = model.Scale;
            model.StepZoom(1, screen.Area.center);
            Assert.That(model.ZoomScale, Is.EqualTo(fit + 1f), "an integer step is exactly one level");
            Assert.That(model.MaxZoom, Is.EqualTo(6f));
            Assert.That(CameraScaleModel.FootprintPoints(layout, 3, 24, 2f), Is.EqualTo(layout.HitHeightWorld * 3 * 24 / 2f));
        }

        [Test]
        public void TheHitFormulaIsProfileAwareAndTheCameraStaysTheSingleWriter()
        {
            var screen = Classes[0];
            var layout = LayoutFor(screen);
            var model = Fitted(screen, out _, out _);
            var expected = layout.HitHeightWorld * model.ZoomScale * Ppu / screen.PixelsPerPoint;
            Assert.That(CameraScaleModel.FootprintPoints(layout, model.ZoomScale, Ppu, screen.PixelsPerPoint), Is.EqualTo(expected).Within(1e-4f));

            var host = new GameObject("t659-camera");
            objects.Add(host);
            host.transform.position = new Vector3(0f, 0f, -10f);
            var camera = host.AddComponent<Camera>();
            camera.orthographic = true;
            // A bare Camera in the editor reports the Game view's height, not the screen's; the device camera renders to the screen, so give this one a target of the class size.
            var target = new RenderTexture(screen.Width, screen.Height, 16);
            objects.Add(target);
            camera.targetTexture = target;
            var controller = host.AddComponent<FactoryCameraController>();
            controller.Configure(camera, Continuous(), _ => { });
            var changes = 0;
            controller.ScaleChanged += () => changes++;
            controller.Fit(Screen(screen, layout));
            Assert.That(camera.orthographicSize, Is.EqualTo(CameraScaleModel.OrthographicSize(screen.Height, controller.ZoomScale, Ppu)).Within(1e-5f));
            Assert.That(RunCameraFraming.PixelsPerCell(camera, screen.PixelsPerPoint), Is.EqualTo(controller.Model.PointsPerWorldUnit).Within(1e-3f), "the fixed-size indicator reads the same points per world unit");

            var sizeBefore = camera.orthographicSize;
            controller.ZoomFromVisibleControl(1);
            Assert.That(camera.orthographicSize, Is.LessThan(sizeBefore), "the change is on the camera in the same call: nothing animates");
            Assert.That(camera.orthographicSize, Is.EqualTo(CameraScaleModel.OrthographicSize(screen.Height, controller.ZoomScale, Ppu)).Within(1e-5f));
            Assert.That(controller.DisplayScale, Is.EqualTo(controller.ZoomScale));
            Assert.That(changes, Is.EqualTo(2), "the fit and the step each raised ScaleChanged once");
        }

        [Test]
        public void TheProfileSettingsReachTheCameraThroughTheOneZoomSettingsPath()
        {
            var settings = Continuous();
            Assert.That(settings.IsContinuous);
            Assert.That(settings.ArtPixelsPerCell, Is.EqualTo(Ppu));
            Assert.That(settings.Continuous.MaxZoom, Is.EqualTo(ContinuousZoomSettings.DefaultMaxZoom));
            Assert.That(settings.SameInputs(Continuous()));
            Assert.That(settings.SameInputs(new RunZoomSettings { artPixelsPerCell = Ppu }.ToScaleSettings()), Is.False, "the policy is part of the camera inputs");
            Assert.That(new RunZoomSettings().ToScaleSettings().IsContinuous, Is.False, "the authored scene settings stay integer");

            var asset = AssetDatabase.LoadAssetAtPath<LookProfile>("Assets/IdleFactory/Art/F007/Profiles/F007-C.asset");
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CameraPolicy, Is.EqualTo(LookCameraPolicy.Continuous), "rule 8 from R1 (T659, R15): the mesh look zooms continuously");
            Assert.That(asset.ContinuousZoom.FirstProblem(), Is.Null);
            Assert.That(asset.ContinuousZoom.ToSettings(), Is.EqualTo(settings.Continuous));
            foreach (var path in new[] { "F006", "F007-A", "F007-B" })
            {
                var other = AssetDatabase.LoadAssetAtPath<LookProfile>($"Assets/IdleFactory/Art/F007/Profiles/{path}.asset");
                Assert.That(other, Is.Not.Null, path);
                Assert.That(other.CameraPolicy, Is.EqualTo(LookCameraPolicy.IntegerScale), path + " keeps the integer camera");
            }
        }
    }
}
