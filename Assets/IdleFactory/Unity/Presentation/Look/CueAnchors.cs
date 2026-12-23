using System;
using UnityEngine;

namespace IdleFactory.Unity.Presentation.Look
{
    /// <summary>
    /// The plated indicator glyph family of the F007 look (T611, FR-027b, research R10): its keys, the sprite size and the pt rules the family keeps.
    /// The five non-running machine states and the upgrade-available glyph share one plate family (AD-1); the running state has no glyph (the machine's
    /// own motion and lights carry it, FR-027b). The glyph is the normative state carrier (UX-2), so it is never hidden by the marker scale rule.
    /// </summary>
    public static class IndicatorGlyphs
    {
        /// <summary>The sprite edge in art pixels: the 24 px plate interior plus the 1 px ink outline. A plated glyph of at least 24 pt at the smallest scale on every class (UX-1).</summary>
        public const int PlateSizePixels = 26;

        public const int InnerSizePixels = 24;

        /// <summary>The thinnest stroke of a glyph in art pixels (UX-1); the pipeline test measures it.</summary>
        public const int MinimumStrokePixels = 2;

        /// <summary>The glyph floor of UX-1 in points at <c>n_min</c>.</summary>
        public const float MinimumPoints = 24f;

        /// <summary>The luminance-contrast floor of the glyph against its plate (UX-3); the pipeline test checks it per direction.</summary>
        public const float MinimumContrast = 3f;

        /// <summary>
        /// The on-screen size of a state plate under a look with a fixed screen size (R1, T656, FR-029, brief 6.2): 24 pt at the fit view and at every zoom, whatever the
        /// machine art. <see cref="MachineIndicatorView"/> holds it; the pipeline manifest records the same number (<c>screenPoints</c>).
        /// </summary>
        public const float TargetPoints = 24f;

        /// <summary>The upgrade chevron plate is this fraction of a state plate on screen: as large, so it keeps the 24 pt floor (FR-029); its muted plate keeps it calmer than a problem glyph.</summary>
        public const float UpgradeSizeRatio = 1f;

        public const string WaitingKey = "F007-IND-WAITING";
        public const string MissingInputKey = "F007-IND-MISSING-INPUT";
        public const string StorageFullKey = "F007-IND-STORAGE-FULL";
        public const string PausedKey = "F007-IND-PAUSED";
        public const string InactiveKey = "F007-IND-INACTIVE";
        public const string UpgradeKey = "F007-IND-UPGRADE";

        /// <summary>The five state glyph keys (every non-running <see cref="MachineVisualState"/>) in state order, then the upgrade glyph.</summary>
        public static readonly string[] AllKeys = { WaitingKey, MissingInputKey, StorageFullKey, PausedKey, InactiveKey, UpgradeKey };

        /// <summary>The glyph key of a machine state, or null for <see cref="MachineVisualState.Running"/> (no indicator on a running machine).</summary>
        public static string KeyOf(MachineVisualState state)
        {
            switch (state)
            {
                case MachineVisualState.Waiting: return WaitingKey;
                case MachineVisualState.MissingInput: return MissingInputKey;
                case MachineVisualState.StorageFull: return StorageFullKey;
                case MachineVisualState.Paused: return PausedKey;
                case MachineVisualState.Inactive: return InactiveKey;
                default: return null;
            }
        }

        /// <summary>The fixed on-screen size in points of the plate of <paramref name="key"/> (<see cref="TargetPoints"/>, or the chevron's share of it).</summary>
        public static float ScreenPointsOf(string key) => key == UpgradeKey ? TargetPoints * UpgradeSizeRatio : TargetPoints;

        /// <summary>
        /// The factor on the authored sprite size (26 art px, 26 / 24 world units) that makes the plate <paramref name="targetPoints"/> tall on screen when one world unit
        /// spans <paramref name="pointsPerWorldUnit"/> points (<c>RunCameraFraming.PixelsPerCell</c>). It holds at any camera scale and any pixels-per-point, not only at the integer stops.
        /// </summary>
        public static float WorldScaleFor(float targetPoints, float pointsPerWorldUnit) =>
            pointsPerWorldUnit <= 0f ? 1f : targetPoints / (pointsPerWorldUnit * PlateSizePixels / (float)SlotGridLayout.Density);

        /// <summary>The on-screen size in points of a plate drawn at <paramref name="worldScale"/> times its authored size (the inverse of <see cref="WorldScaleFor"/>).</summary>
        public static float ScreenPointsAt(float worldScale, float pointsPerWorldUnit) =>
            worldScale * pointsPerWorldUnit * PlateSizePixels / (float)SlotGridLayout.Density;

        /// <summary>The on-screen size of the plated glyph in points at integer scale <paramref name="scale"/> (screen pixels per art pixel): <c>26 * n / pxPerPoint</c>.</summary>
        public static float PointsAt(int scale, float pixelsPerPoint) =>
            pixelsPerPoint <= 0f ? 0f : PlateSizePixels * scale / pixelsPerPoint;
    }

    /// <summary>
    /// Per-look instance data of the cue anchors and keep-outs (T611, architect finding F3 of T610, AD-7, AD-8): where the F006 badge and markers and the F007
    /// plated indicator and upgrade glyph sit, relative to the footprint pivot, for one <see cref="LayoutPitch"/>. The F006 constants of
    /// <see cref="StateCueGeometry"/> assume the 54 px F006 row pitch; at a denser pitch the 28 px marker row and the 16 px badge anchor leave the own cell
    /// (the marker boxes by 8 px, the badge with its tail by 13.5 px into the cell behind). A look therefore derives its anchors from its own pitch.
    /// <para>
    /// <see cref="F006"/> (and <c>default</c>, and every pitch with the F006 cell) returns exactly the <see cref="StateCueGeometry"/> values, bit for bit: the
    /// shifts are 0. For a denser cell each group is moved down by a whole number of art pixels (P3) until its box lies inside the own cell: the badge group,
    /// the marker group (M1, M2 and the F006 upgrade marker) and the F007 glyph group (indicator and upgrade glyph) each by the least shift that fits. Groups
    /// are separated by x, never by y, so the shifts cannot make two groups collide: the indicator box lies right of M2 (x &gt;= +7 px), the upgrade glyph box
    /// left of M2 (x &lt;= -5 px), and the upgrade glyph is drawn only while M1 is free (the F006 rule), so it never covers a marker. The upgrade glyph is placed
    /// at the side, not above the machine, in every look (AD-8): the body rises 39 px above the pivot, so a top placement leaves the cell of the machine behind
    /// at the F006 pitch as well.
    /// </para>
    /// </summary>
    public readonly struct CueAnchors : IEquatable<CueAnchors>
    {
        private const float Px = 1f / StateCueGeometry.ArtPixelsPerCell;

        /// <summary>The plate centre sits 2.5 art px above the footprint pivot (the pivot is 15 px above the plate bottom, the plate is 35 px high).</summary>
        public const float PlateCentreAbovePivotPixels = SlotGridLayout.PlateHeightPixels * 0.5f - SlotGridLayout.PivotAbovePlateBottomPixels;

        /// <summary>The F007 indicator: centre of its 26 px box, right of the Overdrive marker box M2 (x 6.5 px) and inside the 90 px hit diamond (20 / 45 + 9.5 / 22.5 = 0.87).</summary>
        public const int IndicatorCentreXPixels = 20;

        public const int IndicatorCentreYPixels = 12;

        /// <summary>The F007 upgrade glyph: left of M2 (x -4.5 px), mirrored below the Item marker M1, which it never accompanies.</summary>
        public const int UpgradeGlyphCentreXPixels = -18;

        public const int UpgradeGlyphCentreYPixels = 12;

        /// <summary>The body silhouette of a machine as a box: the 68 px footprint wide, from the pivot up to the 39 px content height (SlotGridLayout.ContentAbovePivotPixels). An anchor inside it is on the machine.</summary>
        public static Rect BodyBox() => new Rect(
            -BodyWidthPixels * 0.5f * Px, 0f, BodyWidthPixels * Px, SlotGridLayout.ContentAbovePivotPixels * Px);

        /// <summary>The width of the machine footprint in art pixels (Art Bible 3.2: 68 x 30).</summary>
        public const int BodyWidthPixels = 68;

        private readonly float pitchYWorld;
        private readonly float badgeShift;
        private readonly float markerShift;
        private readonly float glyphShift;
        private readonly bool hasUpgradeGlyphCentre;
        private readonly Vector2Int upgradeGlyphCentrePixels;

        private CueAnchors(float pitchYWorld, float badgeShift, float markerShift, float glyphShift, bool hasUpgradeGlyphCentre = false, Vector2Int upgradeGlyphCentrePixels = default)
        {
            this.pitchYWorld = pitchYWorld;
            this.badgeShift = badgeShift;
            this.markerShift = markerShift;
            this.glyphShift = glyphShift;
            this.hasUpgradeGlyphCentre = hasUpgradeGlyphCentre;
            this.upgradeGlyphCentrePixels = upgradeGlyphCentrePixels;
        }

        /// <summary>
        /// A copy whose upgrade glyph is centred at (<paramref name="x"/>, <paramref name="y"/>) F006 art pixels from the footprint pivot (y up) instead of the shared
        /// (<see cref="UpgradeGlyphCentreXPixels"/>, <see cref="UpgradeGlyphCentreYPixels"/>). A look uses it when its machines carry something at the shared spot (T618: the boom of look A).
        /// The indicator, the markers and the badge are unchanged. The per-look pitch shift still applies on top, so the glyph box stays inside the own cell when the pitch is dense.
        /// </summary>
        public CueAnchors WithUpgradeGlyphCentrePixels(int x, int y) => new CueAnchors(pitchYWorld, badgeShift, markerShift, glyphShift, true, new Vector2Int(x, y));

        /// <summary>The F006 anchors: the <see cref="StateCueGeometry"/> constants, no shift.</summary>
        public static CueAnchors F006 => default;

        /// <summary>The anchors of a look with lattice pitch <paramref name="pitch"/> (a pitch that was never set reads as F006).</summary>
        public static CueAnchors For(LayoutPitch pitch)
        {
            var cell = pitch.OrDefault;
            if (cell.HasF006Cell)
            {
                return F006;
            }

            var cellTopPixels = cell.PitchWorld.y * StateCueGeometry.ArtPixelsPerCell * 0.5f + PlateCentreAbovePivotPixels;
            var badgeTop = (StateCueGeometry.BadgeExtentBox().yMax) * StateCueGeometry.ArtPixelsPerCell;
            var markerTop = (StateCueGeometry.MarkerBox(0).yMax) * StateCueGeometry.ArtPixelsPerCell;
            var glyphTop = IndicatorCentreYPixels + IndicatorGlyphs.PlateSizePixels * 0.5f;
            return new CueAnchors(
                cell.PitchWorld.y,
                ShiftPixels(badgeTop, cellTopPixels) * Px,
                ShiftPixels(markerTop, cellTopPixels) * Px,
                ShiftPixels(glyphTop, cellTopPixels) * Px);
        }

        /// <summary>The whole art pixels a box with its top at <paramref name="topPixels"/> moves down to lie under <paramref name="cellTopPixels"/> (0 when it already does; 1e-3 px of float noise is ignored).</summary>
        private static float ShiftPixels(float topPixels, float cellTopPixels) =>
            Mathf.Max(0f, Mathf.Ceil(topPixels - cellTopPixels - 1e-3f));

        /// <summary>True when the anchors are the F006 constants unchanged.</summary>
        public bool IsF006 => badgeShift == 0f && markerShift == 0f && glyphShift == 0f && !hasUpgradeGlyphCentre;

        // ---- the own cell, relative to the footprint pivot ------------------------------------------------------------------

        private float PitchYWorld => pitchYWorld > 0f ? pitchYWorld : SlotGridLayout.PitchY;

        /// <summary>The top edge of the own lattice cell above the footprint pivot, in world units.</summary>
        public float CellTop => PitchYWorld * 0.5f + PlateCentreAbovePivotPixels * Px;

        /// <summary>The bottom edge of the own lattice cell relative to the footprint pivot, in world units (negative).</summary>
        public float CellBottom => -PitchYWorld * 0.5f + PlateCentreAbovePivotPixels * Px;

        // ---- F006 badge, markers and upgrade marker (a per-look vertical shift of the StateCueGeometry values) ----------------

        public Vector2 BadgeAnchorOffset => StateCueGeometry.BadgeAnchorOffset - new Vector2(0f, badgeShift);

        public Rect BadgeBox() => Lowered(StateCueGeometry.BadgeBox(), badgeShift);

        /// <summary>The badge box plus its pointer tail (the F006 keep-out 0), moved with the look's badge shift.</summary>
        public Rect BadgeExtentBox() => Lowered(StateCueGeometry.BadgeExtentBox(), badgeShift);

        public Vector2 Marker1Offset => StateCueGeometry.Marker1Offset - new Vector2(0f, markerShift);

        public Vector2 Marker2Offset => StateCueGeometry.Marker2Offset - new Vector2(0f, markerShift);

        public Rect MarkerBox(int marker) => Lowered(StateCueGeometry.MarkerBox(marker), markerShift);

        /// <summary>The F006 upgrade marker (FR-027, T563) of the F006 look.</summary>
        public Vector2 UpgradeMarkerOffset => StateCueGeometry.UpgradeMarkerOffset - new Vector2(0f, markerShift);

        public Rect UpgradeMarkerBox()
        {
            var size = new Vector2(StateCueGeometry.MarkerSizeWorld, StateCueGeometry.MarkerSizeWorld);
            return new Rect(UpgradeMarkerOffset - size * 0.5f, size);
        }

        // ---- the F007 plated indicator and upgrade glyph --------------------------------------------------------------------

        /// <summary>The centre of the state indicator (26 px plate) relative to the footprint pivot.</summary>
        public Vector2 IndicatorOffset => new Vector2(IndicatorCentreXPixels * Px, IndicatorCentreYPixels * Px - glyphShift);

        /// <summary>The centre of the upgrade glyph (same plate family) relative to the footprint pivot.</summary>
        public Vector2 UpgradeGlyphOffset => hasUpgradeGlyphCentre
            ? new Vector2(upgradeGlyphCentrePixels.x * Px, upgradeGlyphCentrePixels.y * Px - glyphShift)
            : new Vector2(UpgradeGlyphCentreXPixels * Px, UpgradeGlyphCentreYPixels * Px - glyphShift);

        public Rect IndicatorBox() => GlyphBox(IndicatorOffset);

        public Rect UpgradeGlyphBox() => GlyphBox(UpgradeGlyphOffset);

        private static Rect GlyphBox(Vector2 centre)
        {
            var size = new Vector2(IndicatorGlyphs.PlateSizePixels * Px, IndicatorGlyphs.PlateSizePixels * Px);
            return new Rect(centre - size * 0.5f, size);
        }

        // ---- keep-out ------------------------------------------------------------------------------------------------------

        /// <summary>
        /// The F006 keep-out boxes of a location (0 badge extent, 1 and 2 the marker boxes), derived for this look. These are the boxes
        /// <see cref="FactoryWorldLayout.KeepOutOf"/> places around a machine; the F007 indicator boxes are <see cref="IndicatorBox"/> and <see cref="UpgradeGlyphBox"/>.
        /// </summary>
        public Rect KeepOutBox(int index)
        {
            if (index < 0 || index >= FactoryWorldLayout.KeepOutCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return index == 0 ? BadgeExtentBox() : MarkerBox(index - 1);
        }

        /// <summary>True when <paramref name="box"/> (relative to the pivot) lies inside the own lattice cell in y (the cell is wider than every cue, 70 px against 68).</summary>
        public bool InsideOwnCell(Rect box) => box.yMax <= CellTop + 1e-4f && box.yMin >= CellBottom - 1e-4f;

        private static Rect Lowered(Rect box, float shift) => new Rect(box.x, box.y - shift, box.width, box.height);

        public bool Equals(CueAnchors other) =>
            badgeShift == other.badgeShift && markerShift == other.markerShift && glyphShift == other.glyphShift && PitchYWorld == other.PitchYWorld
            && hasUpgradeGlyphCentre == other.hasUpgradeGlyphCentre && upgradeGlyphCentrePixels == other.upgradeGlyphCentrePixels;

        public override bool Equals(object obj) => obj is CueAnchors other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(badgeShift, markerShift, glyphShift, PitchYWorld, hasUpgradeGlyphCentre, upgradeGlyphCentrePixels);
    }
}
