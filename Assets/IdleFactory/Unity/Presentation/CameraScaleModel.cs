using System;
using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>The Art Bible inputs of the integer camera scale (contracts/camera-scale.md, data-model CameraScaleSettings).</summary>
    public readonly struct ArtScaleSettings
    {
        public ArtScaleSettings(int artPixelsPerCell, int readableCellPoints, int maxScale, ContinuousZoomSettings? continuous = null)
        {
            ArtPixelsPerCell = Math.Max(1, artPixelsPerCell);
            ReadableCellPoints = Math.Max(1, readableCellPoints);
            MaxScale = Math.Max(1, maxScale);
            IsContinuous = continuous.HasValue;
            Continuous = continuous ?? default;
        }

        /// <summary>T659 (R1, R15): true when the camera zooms continuously between the whole-loop fit and <see cref="ContinuousZoomSettings.MaxZoom"/> instead of in whole steps.</summary>
        public bool IsContinuous { get; }

        /// <summary>The continuous-zoom inputs; meaningful only when <see cref="IsContinuous"/>.</summary>
        public ContinuousZoomSettings Continuous { get; }

        /// <summary>True when both carry the same camera inputs (the bootstrap rebuilds the camera model when they differ).</summary>
        public bool SameInputs(ArtScaleSettings other) =>
            ArtPixelsPerCell == other.ArtPixelsPerCell && ReadableCellPoints == other.ReadableCellPoints && MaxScale == other.MaxScale &&
            IsContinuous == other.IsContinuous && (!IsContinuous || Continuous.Equals(other.Continuous));

        /// <summary>D: art pixels per cell (the sprite pixels per unit).</summary>
        public int ArtPixelsPerCell { get; }

        /// <summary>The smallest cell size in UI points at which machines stay identifiable (initial 24, F003 Z24).</summary>
        public int ReadableCellPoints { get; }

        /// <summary>The largest allowed integer scale (initial 6).</summary>
        public int MaxScale { get; }
    }

    /// <summary>
    /// T659 (R1, R15, brief s5): the inputs of the continuous camera of the mesh look. The zoom range is [whole loop fits, <see cref="MaxZoom"/>]; zoom is in the unit of the integer
    /// scale (device pixels per art pixel, so device pixels per world unit = zoom x D). The maximum is capped for overdraw (brief s3.5: C peaks at 26 layers at the top zoom).
    /// </summary>
    public readonly struct ContinuousZoomSettings : IEquatable<ContinuousZoomSettings>
    {
        public const float DefaultMaxZoom = 2f;
        public const float DefaultStepFactor = 1.3f;
        public const float DefaultFitMarginWorld = 0.1f;

        public ContinuousZoomSettings(float maxZoom, float stepFactor, float fitMarginWorld)
        {
            MaxZoom = maxZoom > 0f && !float.IsNaN(maxZoom) && !float.IsInfinity(maxZoom) ? maxZoom : DefaultMaxZoom;
            StepFactor = stepFactor > 1.001f && !float.IsNaN(stepFactor) && !float.IsInfinity(stepFactor) ? stepFactor : DefaultStepFactor;
            FitMarginWorld = fitMarginWorld >= 0f && !float.IsNaN(fitMarginWorld) && !float.IsInfinity(fitMarginWorld) ? fitMarginWorld : DefaultFitMarginWorld;
        }

        /// <summary>The largest zoom (the capped maximum): 2 means 2 x D device pixels per world unit.</summary>
        public float MaxZoom { get; }

        /// <summary>The factor of one wheel notch or button press.</summary>
        public float StepFactor { get; }

        /// <summary>The fit margin in world units around the whole loop (the model uses the smaller of this and the layout margin).</summary>
        public float FitMarginWorld { get; }

        public bool Equals(ContinuousZoomSettings other) => MaxZoom.Equals(other.MaxZoom) && StepFactor.Equals(other.StepFactor) && FitMarginWorld.Equals(other.FitMarginWorld);

        public override bool Equals(object obj) => obj is ContinuousZoomSettings other && Equals(other);

        public override int GetHashCode() => MaxZoom.GetHashCode() ^ (StepFactor.GetHashCode() * 31) ^ (FitMarginWorld.GetHashCode() * 17);
    }

    /// <summary>The screen facts a fit needs. All pixel values are physical pixels; the rectangle has a bottom-left origin.</summary>
    public readonly struct ScaleLayout
    {
        /// <summary>
        /// The screen facts plus the identity, content extent and fit margin of the world layout (<see cref="FactoryWorldLayout.LayoutId"/>,
        /// <see cref="FactoryWorldLayout.Bounds"/>, <see cref="FactoryWorldLayout.Margin"/>). The extent excludes the margin; the model adds it.
        /// </summary>
        public ScaleLayout(int pixelWidth, int pixelHeight, float pixelsPerPoint, Rect unobstructedRect, FactoryWorldLayout layout)
            : this(pixelWidth, pixelHeight, pixelsPerPoint, unobstructedRect,
                  (layout ?? throw new ArgumentNullException(nameof(layout))).LayoutId, layout.Bounds, layout.Margin)
        {
        }

        /// <summary>
        /// As the layout constructor, and the pan and fit extent also covers the depot and the deposit when they fit
        /// (<see cref="FactoryWorldLayout.ViewBounds"/>, P1-F2). The run shell uses this one.
        /// </summary>
        public static ScaleLayout WithView(int pixelWidth, int pixelHeight, float pixelsPerPoint, Rect unobstructedRect, FactoryWorldLayout layout)
        {
            if (layout == null) throw new ArgumentNullException(nameof(layout));
            return new ScaleLayout(pixelWidth, pixelHeight, pixelsPerPoint, unobstructedRect, layout.LayoutId, layout.Bounds, layout.Margin, layout.ViewBounds, layout.FitBounds);
        }

        public ScaleLayout(int pixelWidth, int pixelHeight, float pixelsPerPoint, Rect unobstructedRect, string layoutId, Rect bounds, float margin = SlotGridLayout.HalfCellMargin, Rect? viewBounds = null, Rect? fitBounds = null)
        {
            PixelWidth = pixelWidth;
            PixelHeight = pixelHeight;
            PixelsPerPoint = pixelsPerPoint > 0f && !float.IsNaN(pixelsPerPoint) && !float.IsInfinity(pixelsPerPoint) ? pixelsPerPoint : 1f;
            UnobstructedRect = unobstructedRect;
            LayoutId = layoutId ?? string.Empty;
            Bounds = bounds;
            Margin = margin;
            ViewBounds = viewBounds ?? bounds;
            FitBounds = fitBounds ?? ViewBounds;
        }

        public int PixelWidth { get; }
        public int PixelHeight { get; }
        public float PixelsPerPoint { get; }
        public Rect UnobstructedRect { get; }
        /// <summary>The identity of the world layout (once-per-layout log, change detection).</summary>
        public string LayoutId { get; }

        /// <summary>The content extent (plates plus the badge band) that fit-all and the pan limits use; the margin is not included.</summary>
        public Rect Bounds { get; }

        /// <summary>The fit margin in world units added around <see cref="Bounds"/>.</summary>
        public float Margin { get; }

        /// <summary>
        /// The second extent (P1-F2): <see cref="Bounds"/> plus the depot and the deposit. Defaults to <see cref="Bounds"/>. The model fits and pans over
        /// it for the pan limits always, and for the fit while the depot column fits at or above the readable floor (T558, see <see cref="CameraScaleModel.ExtentFor"/>).
        /// </summary>
        public Rect ViewBounds { get; }

        /// <summary>
        /// T558 (U-C1): the extent between <see cref="Bounds"/> and <see cref="ViewBounds"/>: the content plus the depot column (the depot sprite, the collector and the marker boxes) but
        /// not the vein. Fit-all frames it, stepping down an integer scale if needed, as long as the readable floor holds (see <see cref="CameraScaleModel.ExtentFor"/>). Defaults to <see cref="ViewBounds"/>.
        /// </summary>
        public Rect FitBounds { get; }

        /// <summary>The identity of a layout for the once-per-layout log: the rectangle changes with a sheet, the screen does not.</summary>
        internal string Key => $"{PixelWidth}x{PixelHeight}@{PixelsPerPoint:0.####}/{LayoutId}";

        internal ScaleLayout WithRect(Rect rect) => new ScaleLayout(PixelWidth, PixelHeight, PixelsPerPoint, rect, LayoutId, Bounds, Margin, ViewBounds, FitBounds);
    }

    /// <summary>What the model did when a bottom sheet opened (rule 7).</summary>
    public enum SheetOutcome
    {
        Unchanged = 0,
        Panned = 1,
        SteppedDown = 2,
        TopAligned = 3,
    }

    /// <summary>The state of a zoom button (rule 4).</summary>
    public enum ZoomButtonState
    {
        Hidden = 0,
        Enabled = 1,
        DisabledAtLimit = 2,
    }

    /// <summary>
    /// The integer camera scale of Feature 004 as pure arithmetic: no camera, scene or MonoBehaviour. The controller reads
    /// <see cref="Scale"/> and <see cref="Position"/> and writes them to the camera (T427). Scale n is device pixels per
    /// art pixel; the camera maps world point P to screen pixel C + (P - cam) * n * D with C the screen centre.
    /// <para>
    /// T659 (R15): with <see cref="ArtScaleSettings.IsContinuous"/> the zoom is any value in [the whole loop fits, a capped maximum] instead of a whole number; the arithmetic is the same
    /// (n is then a float) and the profile-aware hit-size formula (<see cref="FootprintPoints(FactoryWorldLayout, float, int, float)"/>) measures it. The integer policy only ever holds whole numbers,
    /// so F006, A and B are bit for bit what they were. The camera stays the single writer (<see cref="FactoryCameraController"/>).
    /// </para>
    /// </summary>
    public sealed class CameraScaleModel
    {
        public const string BelowFloorCode = "presentation.scale.belowFloor";
        private const float Epsilon = 1e-4f;
        private const float ContinuousEpsilon = Epsilon;

        /// <summary>
        /// Owner decision 2026-10-28: a floor miss under one percent is not a violation. n_min = ceil(exact - 0.01), so a
        /// 1280x720 phone at 320 dpi (2.0046 px/pt, exact 2.0046 at D = 24) keeps n_min 2 instead of 3.
        /// </summary>
        public const float MinScaleTolerance = 0.01f;

        /// <summary>
        /// One cell of pan slack added to the relaxed pan limits while a sheet is open: the half-cell margin on each side of
        /// the slot footprint, so the footprint itself (not its margin) can reach the band edge.
        /// </summary>
        private const float SheetRelaxSlackWorld = 2f * SlotGridLayout.HalfCellMargin;

        private readonly Action<string> log;
        private ScaleLayout layout;
        private bool hasLayout;
        private string loggedLayoutKey;
        // T659: the zoom is a float so the continuous mesh look can hold any value; with integer settings it only ever holds whole numbers, so every F006 result is unchanged.
        private float scale = 1f;
        private Vector2 position;
        private float lowerBound = 1f;
        private float fitScale = 1f;
        private float upperBound;
        private Rect extent;
        private Rect panExtent;
        private bool belowFloor;

        // Gesture (rules 4 and 5).
        private bool gestureActive;
        private float previewScale;
        private Vector2 gestureStartPosition;
        private float gestureStartScale;
        private Vector2 gestureAnchorScreen;
        private Vector2 gestureAnchorWorld;

        // Sheet (rule 7).
        private bool sheetOpen;
        private float sheetPriorScale;
        private Vector2 sheetPriorPosition;
        private bool sheetTouchedByPlayer;
        private float sheetRelaxWorld;
        private float sheetFullHeight;

        public CameraScaleModel(ArtScaleSettings settings, Action<string> log = null)
        {
            Settings = settings;
            this.log = log;
        }

        public ArtScaleSettings Settings { get; }

        public bool HasLayout => hasLayout;
        public ScaleLayout Layout => layout;

        /// <summary>The scale at rest (device pixels per art pixel), rounded to a whole number. Under the continuous policy read <see cref="ZoomScale"/>.</summary>
        public int Scale => (int)Math.Round(scale);

        /// <summary>T659: the zoom at rest as it is (whole numbers under the integer policy, any value in range under the continuous one). The camera writes this.</summary>
        public float ZoomScale => scale;

        /// <summary>True under the continuous policy (the mesh look).</summary>
        public bool IsContinuous => Settings.IsContinuous;

        /// <summary>Device pixels per world unit at rest.</summary>
        public float PixelsPerWorldUnit => K(scale);

        /// <summary>UI points per world unit at rest (the cell size the readable floor and the 44 pt hit area are measured against); 0 before the first fit.</summary>
        public float PointsPerWorldUnit => hasLayout ? K(scale) / layout.PixelsPerPoint : 0f;

        /// <summary>The smallest zoom now: the integer n_min, or under the continuous policy the zoom at which the whole loop just fits.</summary>
        public float MinZoom => lowerBound;

        /// <summary>The largest zoom: <see cref="ArtScaleSettings.MaxScale"/>, or under the continuous policy the capped maximum (never below the fit).</summary>
        public float MaxZoom => Settings.IsContinuous ? upperBound : Settings.MaxScale;

        /// <summary>The fit zoom without rounding.</summary>
        public float FitZoom => fitScale;

        /// <summary>The camera position in world units at rest, on the device pixel grid.</summary>
        public Vector2 Position => position;

        /// <summary>n_fit of the last fit: the largest scale in the allowed range at which the factory fits the rectangle.</summary>
        public int FitScale => (int)Math.Round(fitScale);

        /// <summary>The extent the fit scale and the centring use now: <see cref="ScaleLayout.ViewBounds"/> when it fits at the same integer scale, else <see cref="ScaleLayout.Bounds"/>.</summary>
        public Rect Extent => extent;

        /// <summary>The extent the pan limits use: always <see cref="ScaleLayout.ViewBounds"/>, so the player can pan to the depot and the vein even where fit-all does not show them (P1-F2).</summary>
        public Rect PanExtent => panExtent;

        /// <summary>
        /// P1-F2, T558 (U-C1): the extent for a rectangle, in three tiers. (1) The view extent (content, depot column and vein) when it fits at the scale the content alone gives.
        /// (2) Otherwise the fit extent (content plus the depot sprite, the collector and the marker boxes, no vein) when the content itself fits at least once and the fit extent fits
        /// at a scale that is at least the readable floor <paramref name="minScale"/> (and at least 1): fit-all steps down to the next integer scale that frames the depot column
        /// instead of clipping it. (3) Only when even that would fall below the floor, the content extent: the depot column may be out of view until the player pans.
        /// </summary>
        public static Rect ExtentFor(ScaleLayout layout, Rect rect, int artPixelsPerCell, int minScale = 1)
        {
            if (layout.ViewBounds == layout.Bounds && layout.FitBounds == layout.Bounds)
            {
                return layout.Bounds;
            }

            var content = LargestFittingScale(rect, layout.Bounds, artPixelsPerCell, layout.Margin);
            if (content < 1)
            {
                return layout.Bounds;
            }

            if (LargestFittingScale(rect, layout.ViewBounds, artPixelsPerCell, layout.Margin) >= content)
            {
                return layout.ViewBounds;
            }

            var depotColumn = LargestFittingScale(rect, layout.FitBounds, artPixelsPerCell, layout.Margin);
            return depotColumn >= Math.Max(1, Math.Min(content, minScale)) ? layout.FitBounds : layout.Bounds;
        }

        /// <summary>True when the runtime degrade is active: the floor could not be met and n is the largest that fits.</summary>
        public bool BelowFloor => belowFloor;

        /// <summary>The smallest allowed scale for the current layout (n_min, or the degraded fit).</summary>
        public int LowerBound => (int)Math.Round(lowerBound);

        public int UpperBound => Settings.IsContinuous ? (int)Math.Round(upperBound) : Settings.MaxScale;
        public int LevelCount => Math.Max(1, UpperBound - LowerBound + 1);
        public bool IsSingleLevel => Settings.IsContinuous ? upperBound - lowerBound <= ContinuousEpsilon : LevelCount <= 1;
        public bool GestureActive => gestureActive;
        public bool SheetOpen => sheetOpen;

        // ---------------------------------------------------------------- pure functions (rules 1-3)

        /// <summary>Rule 2: n_min = ceil(readableCellPoints * pxPerPoint / D - 0.01), at least 1 (1 % tolerance, owner decision 2026-10-28).</summary>
        public static int MinScale(ArtScaleSettings settings, float pixelsPerPoint)
        {
            var exact = settings.ReadableCellPoints * pixelsPerPoint / settings.ArtPixelsPerCell;
            return Math.Max(1, (int)Math.Ceiling(exact - MinScaleTolerance));
        }

        /// <summary>Rule 1: orthographicSize = pixelHeight / (2 * n * D).</summary>
        public static float OrthographicSize(int pixelHeight, float scale, int artPixelsPerCell) =>
            pixelHeight / (2f * scale * artPixelsPerCell);

        /// <summary>
        /// Rules 1 and 2: snaps a camera coordinate to the device pixel grid (a multiple of 1 / (n * D)). An odd pixel extent
        /// puts the screen centre on a pixel centre, so the grid is offset by half a device pixel; that keeps every art pixel edge
        /// on a device pixel edge (the contract words this as half an art pixel, which is the same for n = 1).
        /// </summary>
        public static float SnapCoordinate(float value, int pixelExtent, float scale, int artPixelsPerCell)
        {
            var k = (double)scale * artPixelsPerCell;
            var half = (pixelExtent & 1) == 1 ? 0.5 : 0.0;
            return (float)((Math.Round(value * k - half, MidpointRounding.AwayFromZero) + half) / k);
        }

        /// <summary>Whether a camera coordinate is on the pixel grid of <see cref="SnapCoordinate"/>.</summary>
        public static bool IsOnPixelGrid(float value, int pixelExtent, float scale, int artPixelsPerCell)
        {
            var k = (double)scale * artPixelsPerCell;
            var half = (pixelExtent & 1) == 1 ? 0.5 : 0.0;
            var units = value * k - half;
            return Math.Abs(units - Math.Round(units)) < 2e-2;
        }

        /// <summary>Rule 3: the largest n at which the factory extent plus a half-cell margin fits the rectangle (0 when not even n = 1 fits).</summary>
        public static int LargestFittingScale(Rect rect, Rect bounds, int artPixelsPerCell, float margin = SlotGridLayout.HalfCellMargin)
        {
            var widthCells = bounds.width + 2f * margin;
            var heightCells = bounds.height + 2f * margin;
            var byWidth = rect.width / (widthCells * artPixelsPerCell);
            var byHeight = rect.height / (heightCells * artPixelsPerCell);
            return (int)Math.Floor(Math.Min(byWidth, byHeight) + Epsilon);
        }

        /// <summary>
        /// T659: the largest zoom, not rounded, at which the extent plus the margin fits the rectangle (device pixels per world unit over D). Never negative; 0 for an empty rectangle.
        /// </summary>
        public static float FittingZoom(Rect rect, Rect bounds, int artPixelsPerCell, float margin)
        {
            var widthCells = bounds.width + 2f * margin;
            var heightCells = bounds.height + 2f * margin;
            if (widthCells <= 0f || heightCells <= 0f)
            {
                return 0f;
            }

            return Math.Max(0f, Math.Min(rect.width / (widthCells * artPixelsPerCell), rect.height / (heightCells * artPixelsPerCell)));
        }

        /// <summary>T659: the zoom at which one world unit spans the readable floor in points, less the 1 % tolerance of <see cref="MinScale"/> (not rounded up to a whole scale).</summary>
        public static float ReadableFloorZoom(ArtScaleSettings settings, float pixelsPerPoint) =>
            settings.ReadableCellPoints * pixelsPerPoint / settings.ArtPixelsPerCell * (1f - MinScaleTolerance);

        /// <summary>The share of the rectangle not covered by the factory extent at a scale: the tighter of the two axes (0..1).</summary>
        public static float MarginFraction(Rect rect, Rect extent, float scale, int artPixelsPerCell)
        {
            var k = scale * artPixelsPerCell;
            var width = rect.width <= 0f ? 0f : 1f - extent.width * k / rect.width;
            var height = rect.height <= 0f ? 0f : 1f - extent.height * k / rect.height;
            return Math.Min(width, height);
        }

        /// <summary>The height in UI points of a slot tap target (the 90 x 45 art px hit diamond, T456) at a scale; the hit area must be at least 44 points.</summary>
        public static float FootprintPoints(float scale, int artPixelsPerCell, float pixelsPerPoint) =>
            FootprintPoints(SlotGridLayout.HitHeightPixels / (float)SlotGridLayout.Density, scale, artPixelsPerCell, pixelsPerPoint);

        /// <summary>
        /// The height in UI points of the tap target of a layout (T610, ARCH-10): its hit height in world units (the hit diamond clipped to the layout's lattice
        /// cell, so a denser pitch is measured, not assumed) times the scale and the profile's pixels per unit, over the pixels per point. The camera stays the
        /// single writer: this reads, it positions nothing. For the F006 pitch it equals the former value bit for bit.
        /// </summary>
        public static float FootprintPoints(FactoryWorldLayout layout, float scale, int artPixelsPerCell, float pixelsPerPoint) =>
            FootprintPoints(layout.HitHeightWorld, scale, artPixelsPerCell, pixelsPerPoint);

        private static float FootprintPoints(float hitHeightWorld, float scale, int artPixelsPerCell, float pixelsPerPoint) =>
            hitHeightWorld * scale * artPixelsPerCell / pixelsPerPoint;

        // ---------------------------------------------------------------- layout and fit (rules 2, 3, 5)

        /// <summary>
        /// Fits the factory for a layout: computes the allowed range, picks n_fit (or the runtime degrade), and centres the
        /// factory in the rectangle. Call it once for the first resolved layout. A fit ends an open sheet without restoring its
        /// prior view: the fit replaces that view (the caller re-opens the sheet when its slot is still selected).
        /// </summary>
        public void Fit(ScaleLayout newLayout)
        {
            CancelGesture();
            sheetOpen = false;
            ApplyLayout(newLayout);
            scale = fitScale;
            position = Constrain(CenteredPosition(scale), scale);
            LogBelowFloorOnce();
        }

        /// <summary>
        /// A rotation, resize or HUD change: re-fits only when the current scale no longer fits (it left the allowed range, or it
        /// was a fit-all view and the factory no longer fits the rectangle); otherwise the scale stays and the position is only
        /// re-clamped. Returns true when the scale changed.
        /// </summary>
        public bool OnLayoutChanged(ScaleLayout newLayout)
        {
            if (!hasLayout)
            {
                Fit(newLayout);
                return true;
            }

            CancelGesture();
            var previousScale = scale;
            var wasFitAll = scale <= fitScale + (Settings.IsContinuous ? ContinuousEpsilon : 0f);
            ApplyLayout(newLayout);
            if (Settings.IsContinuous)
            {
                // A fit-all view stays the whole-loop fit of the new rectangle; a zoomed view keeps its zoom, clamped into the new range.
                if (wasFitAll)
                {
                    if (Math.Abs(scale - fitScale) > 1e-6f)
                    {
                        scale = fitScale;
                        position = CenteredPosition(scale);
                    }
                }
                else if (scale < lowerBound || scale > upperBound)
                {
                    scale = Math.Min(Math.Max(scale, lowerBound), upperBound);
                    position = CenteredPosition(scale);
                }

                position = Constrain(position, scale);
                LogBelowFloorOnce();
                return Math.Abs(scale - previousScale) > 1e-6f;
            }

            var largest = Math.Max(1, LargestFittingScale(newLayout.UnobstructedRect, extent, Settings.ArtPixelsPerCell, newLayout.Margin));
            var outOfRange = scale < lowerBound || scale > UpperBound;
            if (outOfRange || (wasFitAll && scale > largest))
            {
                scale = fitScale;
                position = CenteredPosition(scale);
            }

            position = Constrain(position, scale);
            LogBelowFloorOnce();
            return scale != previousScale;
        }

        private void ApplyLayout(ScaleLayout newLayout)
        {
            layout = newLayout;
            hasLayout = true;
            if (Settings.IsContinuous)
            {
                ApplyContinuousLayout(newLayout);
                return;
            }

            extent = ExtentFor(newLayout, newLayout.UnobstructedRect, Settings.ArtPixelsPerCell, MinScale(Settings, newLayout.PixelsPerPoint));
            panExtent = newLayout.ViewBounds;
            var minimum = MinScale(Settings, newLayout.PixelsPerPoint);
            var largest = LargestFittingScale(newLayout.UnobstructedRect, extent, Settings.ArtPixelsPerCell, newLayout.Margin);
            if (largest >= minimum && minimum <= Settings.MaxScale)
            {
                belowFloor = false;
                lowerBound = minimum;
                fitScale = Math.Min(largest, Settings.MaxScale);
            }
            else
            {
                // Runtime degrade: the largest n >= 1 that fits, the floor ignored, never a fractional scale.
                belowFloor = true;
                fitScale = Math.Max(1, Math.Min(largest, Settings.MaxScale));
                lowerBound = fitScale;
            }
        }

        /// <summary>
        /// T659 (R15, brief s5, decision condition 6): under the continuous policy the default view is always the whole loop, the vein, every location and the depot
        /// (<see cref="ScaleLayout.ViewBounds"/>), at the largest zoom at which it fits the HUD-aware rectangle, never stepped down to a smaller extent. The range is
        /// [that zoom, the capped maximum]. When the whole loop would need a cell under the readable floor (only 640 x 360 at 200 % text), the loop still wins and
        /// <see cref="BelowFloor"/> is set and logged, so the hit-area shortfall is reported instead of silently cropping the loop.
        /// </summary>
        private void ApplyContinuousLayout(ScaleLayout newLayout)
        {
            var settings = Settings.Continuous;
            extent = newLayout.ViewBounds;
            panExtent = newLayout.ViewBounds;
            var raw = FittingZoom(newLayout.UnobstructedRect, extent, Settings.ArtPixelsPerCell, EffectiveMargin);
            upperBound = settings.MaxZoom;
            fitScale = Math.Max(Math.Min(raw, upperBound), 1e-3f);
            lowerBound = fitScale;
            belowFloor = fitScale < ReadableFloorZoom(Settings, newLayout.PixelsPerPoint) - 1e-4f;
        }

        /// <summary>The fit margin: the layout margin, or under the continuous policy the smaller of it and the policy margin.</summary>
        private float EffectiveMargin => Settings.IsContinuous ? Math.Min(layout.Margin, Settings.Continuous.FitMarginWorld) : layout.Margin;

        private void LogBelowFloorOnce()
        {
            if (!belowFloor)
            {
                loggedLayoutKey = null;
                return;
            }

            if (loggedLayoutKey == layout.Key)
            {
                return;
            }

            loggedLayoutKey = layout.Key;
            if (Settings.IsContinuous)
            {
                log?.Invoke($"{BelowFloorCode}: whole-loop zoom={fitScale:0.###} ({K(fitScale) / layout.PixelsPerPoint:0.##} pt per world unit) below the readable floor zoom={ReadableFloorZoom(Settings, layout.PixelsPerPoint):0.###} at {layout.PixelWidth}x{layout.PixelHeight} px, {layout.PixelsPerPoint:0.###} px/pt");
                return;
            }

            log?.Invoke($"{BelowFloorCode}: n={fitScale} below n_min={MinScale(Settings, layout.PixelsPerPoint)} at {layout.PixelWidth}x{layout.PixelHeight} px, {layout.PixelsPerPoint:0.###} px/pt");
        }

        // ---------------------------------------------------------------- geometry helpers

        private float K(float n) => n * (float)Settings.ArtPixelsPerCell;

        private Vector2 ScreenCentre => new Vector2(layout.PixelWidth * 0.5f, layout.PixelHeight * 0.5f);

        /// <summary>The camera position that centres the factory extent in the rectangle at scale n (not yet snapped).</summary>
        private Vector2 CenteredPosition(float n)
        {
            var offset = (layout.UnobstructedRect.center - ScreenCentre) / K(n);
            return extent.center - offset;
        }

        /// <summary>The world point under a screen pixel for a camera position and a (possibly fractional) scale.</summary>
        public Vector2 ScreenToWorld(Vector2 screen, Vector2 camera, float n) =>
            camera + (screen - ScreenCentre) / (n * Settings.ArtPixelsPerCell);

        public Vector2 WorldToScreen(Vector2 world, Vector2 camera, float n) =>
            ScreenCentre + (world - camera) * (n * Settings.ArtPixelsPerCell);

        /// <summary>Rule 6: clamps a camera position so the rectangle never shows more than a half-cell margin beyond the extent, then snaps it.</summary>
        private Vector2 Constrain(Vector2 camera, float n)
        {
            var rect = layout.UnobstructedRect;
            var relax = sheetOpen ? sheetRelaxWorld : 0f;
            var extent = panExtent;
            var fitCentre = this.extent.center;
            var k = K(n);
            var rectCentreOffset = (rect.center - ScreenCentre) / k;
            var halfSpan = new Vector2(rect.width, rect.height) / (2f * k);
            var margin = EffectiveMargin + relax;
            var centre = camera + rectCentreOffset;
            // An axis on which the rectangle is larger than the pan extent stays centred on the fit extent, as before the view extent existed.
            centre.x = ClampAxis(centre.x, extent.xMin - margin + halfSpan.x, extent.xMax + margin - halfSpan.x, fitCentre.x);
            centre.y = ClampAxis(centre.y, extent.yMin - margin + halfSpan.y, extent.yMax + margin - halfSpan.y, fitCentre.y);
            var result = centre - rectCentreOffset;
            return new Vector2(
                SnapCoordinate(result.x, layout.PixelWidth, n, Settings.ArtPixelsPerCell),
                SnapCoordinate(result.y, layout.PixelHeight, n, Settings.ArtPixelsPerCell));
        }

        private static float ClampAxis(float value, float low, float high, float centre) =>
            low > high ? centre : Math.Min(Math.Max(value, low), high);

        // ---------------------------------------------------------------- pan (rule 6)

        /// <summary>Pans by a world delta; the result is clamped to the pan limits and snapped. Returns true when the position changed.</summary>
        public bool Pan(Vector2 worldDelta)
        {
            if (!hasLayout || gestureActive)
            {
                return false;
            }

            var next = Constrain(position + worldDelta, scale);
            var changed = next != position;
            position = next;
            if (changed && sheetOpen)
            {
                sheetTouchedByPlayer = true;
            }

            return changed;
        }

        // ---------------------------------------------------------------- single-shot zoom (rule 4)

        public ZoomButtonState ZoomInState => IsSingleLevel ? ZoomButtonState.Hidden : scale < MaxZoom - Epsilon ? ZoomButtonState.Enabled : ZoomButtonState.DisabledAtLimit;

        public ZoomButtonState ZoomOutState => IsSingleLevel ? ZoomButtonState.Hidden : scale > lowerBound + Epsilon ? ZoomButtonState.Enabled : ZoomButtonState.DisabledAtLimit;

        /// <summary>One wheel notch or one button press: steps one level about a screen anchor, with no preview. Returns true when the scale changed.</summary>
        public bool StepZoom(int direction, Vector2 anchorScreen)
        {
            if (!hasLayout || direction == 0 || gestureActive)
            {
                return false;
            }

            var target = Settings.IsContinuous
                ? scale * (float)Math.Pow(Settings.Continuous.StepFactor, Math.Sign(direction))
                : scale + Math.Sign(direction);
            target = Math.Min(Math.Max(target, lowerBound), MaxZoom);
            return SetScaleAboutAnchor(target, anchorScreen);
        }

        /// <summary>Zooms to the nearest allowed scale with the anchor held. Used by a pinch that snaps directly (T427 until T454).</summary>
        public bool SnapZoomTo(float continuousScale, Vector2 anchorScreen)
        {
            if (!hasLayout || IsSingleLevel)
            {
                return false;
            }

            return SetScaleAboutAnchor(AllowedZoom(continuousScale), anchorScreen);
        }

        private bool SetScaleAboutAnchor(float target, Vector2 anchorScreen)
        {
            if (Math.Abs(target - scale) <= 1e-6f)
            {
                return false;
            }

            var world = ScreenToWorld(anchorScreen, position, scale);
            var camera = world - (anchorScreen - ScreenCentre) / K(target);
            scale = target;
            position = Constrain(camera, scale);
            if (sheetOpen)
            {
                sheetTouchedByPlayer = true;
            }

            return true;
        }

        /// <summary>Rule 4: the nearest allowed scale to a continuous value; a tie goes to the larger.</summary>
        public int NearestAllowed(float continuousScale)
        {
            var rounded = (int)Math.Floor(continuousScale + 0.5f);
            return Math.Min(Math.Max(rounded, LowerBound), UpperBound);
        }

        /// <summary>The zoom a gesture settles on: the nearest whole scale under the integer policy, the value itself clamped into [fit, maximum] under the continuous one.</summary>
        private float AllowedZoom(float continuousScale) =>
            Settings.IsContinuous ? Math.Min(Math.Max(continuousScale, lowerBound), upperBound) : NearestAllowed(continuousScale);

        // ---------------------------------------------------------------- pinch (rules 4 and 5)

        /// <summary>Starts or continues a pinch with a continuous preview. Has no effect in a single-level range.</summary>
        public void PreviewZoom(float continuousScale, Vector2 anchorScreen)
        {
            if (!hasLayout || IsSingleLevel)
            {
                return;
            }

            if (!gestureActive)
            {
                gestureActive = true;
                gestureStartScale = scale;
                gestureStartPosition = position;
                gestureAnchorScreen = anchorScreen;
                gestureAnchorWorld = ScreenToWorld(anchorScreen, position, scale);
            }

            previewScale = Math.Min(Math.Max(continuousScale, lowerBound), MaxZoom);
        }

        /// <summary>The continuous preview scale while a pinch runs; otherwise the rest scale.</summary>
        public float DisplayScale => gestureActive ? previewScale : scale;

        /// <summary>The unsnapped camera position of the preview (anchor held); the controller shows it while the gesture runs.</summary>
        public Vector2 PreviewPosition =>
            gestureActive ? gestureAnchorWorld - (gestureAnchorScreen - ScreenCentre) / (previewScale * Settings.ArtPixelsPerCell) : position;

        /// <summary>Gesture end: snaps instantly to the nearest allowed scale (tie toward the larger) with the anchor held. The preview never persists.</summary>
        public bool EndGesture()
        {
            if (!gestureActive)
            {
                return false;
            }

            gestureActive = false;
            var target = AllowedZoom(previewScale);
            var camera = gestureAnchorWorld - (gestureAnchorScreen - ScreenCentre) / K(target);
            var changed = Math.Abs(target - gestureStartScale) > 1e-6f;
            scale = target;
            position = Constrain(camera, scale);
            if (sheetOpen)
            {
                sheetTouchedByPlayer = true;
            }

            return changed;
        }

        /// <summary>Rule 5: a second world touch, rotation or layout change cancels the gesture and restores the pre-gesture state.</summary>
        public void CancelGesture()
        {
            if (!gestureActive)
            {
                return;
            }

            gestureActive = false;
            scale = gestureStartScale;
            position = gestureStartPosition;
        }

        // ---------------------------------------------------------------- bottom sheet (rule 7)

        /// <summary>
        /// A sheet opened: bandRect is the world band it leaves (screen pixels). The selected slot is first panned into the band
        /// (limits relaxed by the covered height), then the scale steps down to the largest n at or above n_min at which it fits.
        /// In a single-level range, or when no level fits, the slot footprint is aligned to the band top edge.
        /// </summary>
        public SheetOutcome OpenSheet(Rect bandRect, Rect slotWorldRect)
        {
            if (!hasLayout)
            {
                return SheetOutcome.Unchanged;
            }

            CancelGesture();
            var fullHeight = layout.UnobstructedRect.height;
            if (!sheetOpen)
            {
                sheetPriorScale = scale;
                sheetPriorPosition = position;
                sheetTouchedByPlayer = false;
                sheetFullHeight = fullHeight;
            }
            else
            {
                // The rectangle now holds a band; the unobstructed height is the one the first open saw.
                fullHeight = Math.Max(sheetFullHeight, bandRect.height);
            }

            sheetOpen = true;
            layout = layout.WithRect(bandRect);
            sheetRelaxWorld = Math.Max(0f, fullHeight - bandRect.height) / K(Settings.IsContinuous ? lowerBound : Math.Max(1f, lowerBound)) + SheetRelaxSlackWorld;

            // Step 1: pan into the band at the current scale.
            if (FitsBand(slotWorldRect, scale, bandRect))
            {
                var panned = PanSlotIntoBand(slotWorldRect, bandRect, false);
                if (!panned)
                {
                    KeepCurrentViewLegal();
                }

                return panned ? SheetOutcome.Panned : SheetOutcome.Unchanged;
            }

            // Step 2 (continuous policy): the largest zoom at or above the whole-loop fit at which the machine fits the band, so it stays fully visible (FR-025).
            if (Settings.IsContinuous)
            {
                var zoomFits = Math.Min(
                    bandRect.width / (Math.Max(slotWorldRect.width, 1e-4f) * Settings.ArtPixelsPerCell),
                    bandRect.height / (Math.Max(slotWorldRect.height, 1e-4f) * Settings.ArtPixelsPerCell));
                if (zoomFits >= lowerBound - 1e-4f)
                {
                    scale = Math.Max(lowerBound, Math.Min(scale, zoomFits));
                    PanSlotIntoBand(slotWorldRect, bandRect, true);
                    return SheetOutcome.SteppedDown;
                }

                scale = lowerBound;
                AlignTop(slotWorldRect, bandRect);
                return SheetOutcome.TopAligned;
            }

            // Step 2: the largest n at or above n_min at which the slot fits the band.
            for (var n = scale - 1; n >= lowerBound; n--)
            {
                if (FitsBand(slotWorldRect, n, bandRect))
                {
                    scale = n;
                    // The scale changed: the position must be clamped and snapped for the new scale on every path (OD-9b C1), even when no pan is needed.
                    PanSlotIntoBand(slotWorldRect, bandRect, true);
                    return SheetOutcome.SteppedDown;
                }
            }

            // Step 3 (single level, or no level fits): the footprint top edge on the band top edge, centred horizontally.
            scale = Math.Max(lowerBound, 1);
            AlignTop(slotWorldRect, bandRect);
            return SheetOutcome.TopAligned;
        }

        /// <summary>The sheet closed: the prior scale and position return unless the player zoomed or panned meanwhile.</summary>
        public void CloseSheet(Rect fullRect)
        {
            if (!sheetOpen)
            {
                return;
            }

            sheetOpen = false;
            layout = layout.WithRect(fullRect);
            if (Settings.IsContinuous)
            {
                // The range follows the full rectangle again; the prior view returns unless the player moved, always inside [fit, maximum].
                ApplyContinuousLayout(layout);
                var wasFitAll = sheetPriorScale <= fitScale + ContinuousEpsilon;
                if (!sheetTouchedByPlayer && !wasFitAll)
                {
                    scale = Math.Min(Math.Max(sheetPriorScale, lowerBound), upperBound);
                    position = Constrain(sheetPriorPosition, scale);
                }
                else if (!sheetTouchedByPlayer || scale <= fitScale + ContinuousEpsilon || scale < lowerBound)
                {
                    scale = fitScale;
                    position = Constrain(CenteredPosition(scale), scale);
                }
                else
                {
                    scale = Math.Min(scale, upperBound);
                    position = Constrain(position, scale);
                }

                return;
            }

            extent = ExtentFor(layout, fullRect, Settings.ArtPixelsPerCell, MinScale(Settings, layout.PixelsPerPoint));
            panExtent = layout.ViewBounds;
            if (!sheetTouchedByPlayer)
            {
                // The layout may have changed while the sheet was open: the restored scale stays inside the allowed range and
                // at or below the largest scale that fits (#520 follow-up 1).
                var restoredLargest = Math.Max(1, LargestFittingScale(fullRect, extent, Settings.ArtPixelsPerCell, layout.Margin));
                var restored = Math.Min(Math.Max(sheetPriorScale, lowerBound), UpperBound);
                restored = Math.Min(restored, Math.Max(restoredLargest, lowerBound));
                if (restored == sheetPriorScale)
                {
                    scale = restored;
                    position = Constrain(sheetPriorPosition, scale);
                }
                else
                {
                    scale = restored;
                    position = Constrain(CenteredPosition(scale), scale);
                }

                return;
            }

            var largest = Math.Max(1, LargestFittingScale(fullRect, extent, Settings.ArtPixelsPerCell, layout.Margin));
            if (scale <= fitScale && scale > largest)
            {
                scale = fitScale;
                position = CenteredPosition(scale);
            }

            position = Constrain(position, scale);
        }

        private bool FitsBand(Rect slotWorld, float n, Rect band)
        {
            var k = K(n);
            return slotWorld.width * k <= band.width + Epsilon && slotWorld.height * k <= band.height + Epsilon;
        }

        /// <summary>
        /// T561 (C-60, C-80, D7): the sheet stays open while its band changes (the build card hands over to the machine card). The pan limits follow the band rectangle,
        /// so a larger band made the same view illegal and the old code clamped it by up to the band growth (105 px measured at 1080x2400), although the slot was in view.
        /// Visibility first: the view stays where it is and the sheet relaxation grows by exactly the overrun, so the limits contain the current position and the next pan
        /// or layout change does not jump it. The relaxation ends with the sheet (<see cref="CloseSheet"/>), the clamp and the art-pixel snap hold on every other path.
        /// </summary>
        private void KeepCurrentViewLegal() => sheetRelaxWorld += OverrunWorld(position, scale);

        // How far (world units) a camera position lies outside the pan limits of <see cref="Constrain"/>, 0 when it is inside them. The same limits, without the snap.
        private float OverrunWorld(Vector2 camera, float n)
        {
            var rect = layout.UnobstructedRect;
            var relax = sheetOpen ? sheetRelaxWorld : 0f;
            var k = K(n);
            var rectCentreOffset = (rect.center - ScreenCentre) / k;
            var halfSpan = new Vector2(rect.width, rect.height) / (2f * k);
            var margin = EffectiveMargin + relax;
            var centre = camera + rectCentreOffset;
            var overrun = 0f;
            var lowX = panExtent.xMin - margin + halfSpan.x;
            var highX = panExtent.xMax + margin - halfSpan.x;
            if (lowX <= highX)
            {
                overrun = Math.Max(overrun, Math.Max(lowX - centre.x, centre.x - highX));
            }

            var lowY = panExtent.yMin - margin + halfSpan.y;
            var highY = panExtent.yMax + margin - halfSpan.y;
            if (lowY <= highY)
            {
                overrun = Math.Max(overrun, Math.Max(lowY - centre.y, centre.y - highY));
            }

            return Math.Max(0f, overrun);
        }

        private bool PanSlotIntoBand(Rect slotWorld, Rect band, bool scaleChanged)
        {
            var before = position;
            var low = WorldToScreen(slotWorld.min, position, scale);
            var high = WorldToScreen(slotWorld.max, position, scale);
            var dx = 0f;
            var dy = 0f;
            if (low.x < band.xMin)
            {
                dx = band.xMin - low.x;
            }
            else if (high.x > band.xMax)
            {
                dx = band.xMax - high.x;
            }

            if (low.y < band.yMin)
            {
                dy = band.yMin - low.y;
            }
            else if (high.y > band.yMax)
            {
                dy = band.yMax - high.y;
            }

            if (dx == 0f && dy == 0f && !scaleChanged)
            {
                // The slot already lies inside the band at the same scale: no pan (see KeepCurrentViewLegal for why the view is not clamped here).
                return false;
            }

            // Moving the camera by -d / k moves the content by +d on screen.
            position = Constrain(position - new Vector2(dx, dy) / K(scale), scale);
            return position != before;
        }

        private void AlignTop(Rect slotWorld, Rect band)
        {
            var k = K(scale);
            var target = new Vector2(band.center.x, band.yMax - slotWorld.height * k * 0.5f);
            position = Constrain(slotWorld.center - (target - ScreenCentre) / k, scale);
        }
    }
}
