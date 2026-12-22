using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// The screen orientation a layout is built for. The game is portrait only (F007 FR-011b, T700): the F004 lattice has 3 columns, and
    /// there is no landscape layout. The single-member enum stays as the seam that names the one orientation.
    /// </summary>
    public enum WorldOrientation
    {
        Portrait = 0,
    }

    /// <summary>
    /// The tap shape of one location: a diamond (<c>nx + ny &lt;= 1</c>) around the plate centre, clipped to the location's lattice
    /// <see cref="Cell"/>, so the shapes of two locations never overlap.
    /// </summary>
    public readonly struct HitShape
    {
        public HitShape(Vector2 centre, float halfWidth, float halfHeight, Rect cell)
        {
            Centre = centre;
            HalfWidth = halfWidth;
            HalfHeight = halfHeight;
            Cell = cell;
        }

        public Vector2 Centre { get; }
        public float HalfWidth { get; }
        public float HalfHeight { get; }

        /// <summary>The lattice cell (70 x 54 art px) the diamond is clipped to.</summary>
        public Rect Cell { get; }

        public bool Contains(Vector2 world)
        {
            if (world.x < Cell.xMin || world.x >= Cell.xMax || world.y < Cell.yMin || world.y >= Cell.yMax)
            {
                return false;
            }

            return Mathf.Abs(world.x - Centre.x) / HalfWidth + Mathf.Abs(world.y - Centre.y) / HalfHeight <= 1f;
        }
    }

    /// <summary>
    /// A static lane as an axis-aligned polyline in world units: a branch (plate rear edge to its row trunk) or a row trunk (the far end of the
    /// row to the depot). Immutable.
    /// </summary>
    public sealed class LanePath
    {
        public static readonly LanePath Empty = new LanePath(Array.Empty<Vector2>());

        private readonly Vector2[] points;

        public LanePath(Vector2[] points)
        {
            this.points = points ?? throw new ArgumentNullException(nameof(points));
        }

        public IReadOnlyList<Vector2> Points => points;

        public bool IsEmpty => points.Length < 2;

        public int SegmentCount => Math.Max(0, points.Length - 1);

        public Vector2 Start => points[0];

        public Vector2 End => points[points.Length - 1];

        /// <summary>The bounding rectangle of one segment (zero thickness on its constant axis).</summary>
        public Rect SegmentRect(int index)
        {
            var a = points[index];
            var b = points[index + 1];
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        /// <summary>True when the point lies on one of the segments (within a small tolerance).</summary>
        public bool Touches(Vector2 point)
        {
            const float tolerance = 1e-4f;
            for (var i = 0; i < SegmentCount; i++)
            {
                var rect = SegmentRect(i);
                if (point.x >= rect.xMin - tolerance && point.x <= rect.xMax + tolerance && point.y >= rect.yMin - tolerance && point.y <= rect.yMax + tolerance)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>True when a segment passes through the open interior of the rectangle (touching an edge is allowed).</summary>
        public bool CrossesInterior(Rect rect)
        {
            const float epsilon = 1e-4f;
            for (var i = 0; i < SegmentCount; i++)
            {
                var segment = SegmentRect(i);
                if (segment.xMax > rect.xMin + epsilon && segment.xMin < rect.xMax - epsilon &&
                    segment.yMax > rect.yMin + epsilon && segment.yMin < rect.yMax - epsilon)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// The immutable world layout of the building locations (Feature 006, R04, data-model.md, contracts/world-presentation.md section 4).
    /// Everything that positions or measures the world reads it: the camera model and framing (<see cref="Bounds"/>, <see cref="LayoutId"/>),
    /// the slot view and its hit test (<see cref="TryHit"/>, <see cref="AnchorOf"/>, <see cref="FootprintOf"/>, <see cref="SortKeyOf"/>), the
    /// deck (<see cref="DeckCells"/>), and the depot, trunks, branches and deposit. No code outside this class assumes 12 locations or a fixed
    /// column count (FR-037).
    /// <para>
    /// <see cref="Bounds"/> is exactly the F004 <see cref="SlotGridLayout.Extent"/> (plates plus the badge band, margin not included);
    /// <see cref="Margin"/> is kept separate and the camera model adds it. Locations sit on the F004 lattice (pitch 70 x 54 art px, plates 70
    /// x 35, tap shape 90 x 45 clipped to the lattice cell). A location is placed by a lattice cell (column from the left, row from the
    /// bottom); the builder or a test supplies the cells and the geometry follows from them. Positions are whole art pixels (rule P3).
    /// World origin: the lower-left corner of <see cref="Bounds"/>.
    /// </para>
    /// <para>
    /// Links (R07): one static trunk per occupied row runs in the 19 art px row gap behind the row to the depot side and ends at the depot;
    /// each location has one branch from the plate's rear edge to its row trunk. There is no lane between machines (a trunk touches no
    /// footprint, a branch touches only its own).
    /// </para>
    /// </summary>
    public sealed class FactoryWorldLayout
    {
        /// <summary>The lane centreline of a row trunk, art pixels above the pivot of the row behind which it runs (the middle of the 19 px gap, whole pixels).</summary>
        public const int LaneAbovePivotPixels = 29;

        /// <summary>The plate rear (back) edge, art pixels above the pivot: the plate centre plus half the plate height.</summary>
        public const int RearEdgeAbovePivotPixels = 20;

        /// <summary>Badge box and two marker boxes: the per-location areas that nothing else may cover.</summary>
        public const int KeepOutCount = 3;

        private const float Density = SlotGridLayout.Density;

        private readonly Vector2Int[] cells;
        private readonly int[] gridToLocation;
        private readonly int columnCount;
        private readonly int rowCount;
        private readonly Vector2Int[] deckCells;
        private readonly LanePath[] branches;
        private readonly LanePath[] trunks;
        private readonly LayoutPitch pitch;
        private readonly float cellWidth;
        private readonly float cellHeight;
        private readonly float pitchXPixels;
        private readonly float pitchYPixels;

        /// <summary>
        /// Builds a layout from explicit lattice cells, one per location in id order: <c>cells[i]</c> is (column from the left, row from the
        /// bottom) of location <c>i</c>. The cells are shifted so that the smallest column and row are 0. Without settings the
        /// <see cref="WorldCompositionSettings.DefaultComposition"/> values apply.
        /// </summary>
        public FactoryWorldLayout(string layoutId, IReadOnlyList<Vector2Int> cells, WorldOrientation orientation, WorldCompositionSettings settings = null)
            : this(layoutId, cells, orientation, settings != null ? settings.ComposeFor(orientation) : WorldCompositionSettings.DefaultComposition(orientation))
        {
        }

        public FactoryWorldLayout(string layoutId, IReadOnlyList<Vector2Int> cells, WorldOrientation orientation, LayoutComposition composition)
        {
            if (string.IsNullOrEmpty(layoutId))
            {
                throw new ArgumentException("A layout needs an id.", nameof(layoutId));
            }

            if (cells == null || cells.Count == 0)
            {
                throw new ArgumentException("A layout needs at least one location.", nameof(cells));
            }

            // P1-F1: a composition that differs from the F004 defaults carries its own identity, so the camera model refits on a settings change.
            LayoutId = layoutId + composition.IdentitySuffix;
            Orientation = orientation;
            Margin = composition.MarginWorldUnits;
            DeckBandCells = Math.Max(1, composition.DeckBandCells);

            // F007 T610 (ARCH-4): the pitch is instance data in world units. The art-pixel values are floats: at the F006 cell they are exactly 70 and 54, so every
            // position below reproduces the former integer arithmetic bit for bit; any other pitch goes through the world-unit values.
            pitch = composition.Pitch.OrDefault;
            cellWidth = pitch.PitchWorld.x;
            cellHeight = pitch.PitchWorld.y;
            // Per axis: a pitch that changes only the rows leaves every column position exactly where F006 puts it.
            pitchXPixels = cellWidth == SlotGridLayout.PitchX ? SlotGridLayout.PitchXPixels : cellWidth * Density;
            pitchYPixels = cellHeight == SlotGridLayout.PitchY ? SlotGridLayout.PitchYPixels : cellHeight * Density;

            var minColumn = int.MaxValue;
            var minRow = int.MaxValue;
            var maxColumn = int.MinValue;
            var maxRow = int.MinValue;
            for (var i = 0; i < cells.Count; i++)
            {
                minColumn = Math.Min(minColumn, cells[i].x);
                minRow = Math.Min(minRow, cells[i].y);
                maxColumn = Math.Max(maxColumn, cells[i].x);
                maxRow = Math.Max(maxRow, cells[i].y);
            }

            columnCount = maxColumn - minColumn + 1;
            rowCount = maxRow - minRow + 1;
            this.cells = new Vector2Int[cells.Count];
            gridToLocation = new int[columnCount * rowCount];
            for (var i = 0; i < gridToLocation.Length; i++)
            {
                gridToLocation[i] = -1;
            }

            for (var i = 0; i < cells.Count; i++)
            {
                var cell = new Vector2Int(cells[i].x - minColumn, cells[i].y - minRow);
                var slot = cell.y * columnCount + cell.x;
                if (gridToLocation[slot] >= 0)
                {
                    throw new ArgumentException("Two locations share the lattice cell (" + cell.x + ", " + cell.y + ").", nameof(cells));
                }

                gridToLocation[slot] = i;
                this.cells[i] = cell;
            }

            // The F004 extent: every plate plus the badge band above the back row (SlotGridLayout.Extent).
            var widthPixels = (columnCount - 1) * pitchXPixels + SlotGridLayout.PlateWidthPixels;
            var heightPixels = (rowCount - 1) * pitchYPixels + SlotGridLayout.PivotAbovePlateBottomPixels + SlotGridLayout.ContentAbovePivotPixels;
            Bounds = new Rect(0f, 0f, widthPixels / Density, heightPixels / Density);

            deckCells = BuildDeckCells();
            DepotCell = ResolveRule(composition.DepotRule);
            DepositCell = ResolveRule(composition.DepositRule);
            DepotAnchor = PivotOfCell(DepotCell);
            DepositAnchor = PivotOfCell(DepositCell);
            DepotOnRight = DepotCell.x >= columnCount;

            branches = new LanePath[this.cells.Length];
            trunks = new LanePath[rowCount];
            BuildLanes();
        }

        /// <summary>The identity the camera model keys on (log, cache and layout change detection).</summary>
        public string LayoutId { get; }

        /// <summary>The lattice pitch of this layout (world units, arrangement key, hit floor).</summary>
        public LayoutPitch Pitch => pitch;

        /// <summary>The cue anchors and keep-outs derived for this layout's pitch (T611): the F006 values at the F006 pitch.</summary>
        public global::IdleFactory.Unity.Presentation.Look.CueAnchors CueAnchors => global::IdleFactory.Unity.Presentation.Look.CueAnchors.For(pitch);

        /// <summary>
        /// The code that the F006-lattice world views log, once, when they are given a layout of another pitch (T610 review F2). The deck, the depot links and their planners
        /// are built on the F006 whole-pixel lattice; until a profile ships its own art and plan for a denser pitch (T619) they refuse such a layout instead of
        /// drawing it misaligned.
        /// </summary>
        public const string F006LatticeOnlyCode = "world.layout.pitch.f006only";

        /// <summary>True when the cell is the F006 one (70 x 54 art px): the layouts that the F006-lattice deck and link views can draw.</summary>
        public bool IsF006Lattice => pitch.HasF006Cell;

        /// <summary>The lattice cell width in world units (the horizontal pitch).</summary>
        public float CellWidth => cellWidth;

        /// <summary>The lattice cell height in world units (the vertical pitch).</summary>
        public float CellHeight => cellHeight;

        /// <summary>
        /// The height of a tap shape in world units: the 45 art px hit diamond clipped to the lattice cell. The camera's hit-size check reads it
        /// (<see cref="CameraScaleModel.FootprintPoints(FactoryWorldLayout, int, int, float)"/>), so a denser pitch is measured, not assumed (ARCH-10).
        /// </summary>
        public float HitHeightWorld => pitch.HitHeightWorld;

        public int LocationCount => cells.Length;

        public WorldOrientation Orientation { get; }

        /// <summary>The lattice columns and rows that hold at least the cells of the locations (the bounding grid).</summary>
        public int ColumnCount => columnCount;

        /// <summary>The number of rows from the back (row 0) to the front. Also the number of trunks, some of which may be empty.</summary>
        public int RowCount => rowCount;

        /// <summary>The content extent: equals <see cref="SlotGridLayout.Extent"/> for the F004 lattice. The margin is not included.</summary>
        public Rect Bounds { get; }

        /// <summary>The fit margin in world units that the camera model adds around <see cref="Bounds"/> (F004: half a cell).</summary>
        public float Margin { get; }

        /// <summary>The width of the deck margin band in lattice cells.</summary>
        public int DeckBandCells { get; }

        /// <summary>Every lattice cell the deck covers: all locations plus the margin band, row by row from the front-left (rectangle grid of 70 x 54 art px).</summary>
        public IReadOnlyList<Vector2Int> DeckCells => deckCells;

        /// <summary>The union of the deck tiles: <see cref="Bounds"/> grown by the margin band, at least.</summary>
        public Rect DeckBounds
        {
            get
            {
                var first = DeckTileRect(deckCells[0]);
                var last = DeckTileRect(deckCells[deckCells.Length - 1]);
                return Rect.MinMaxRect(first.xMin, first.yMin, last.xMax, last.yMax);
            }
        }

        /// <summary>The margin-band cell of the depot (at the end of the row trunks).</summary>
        public Vector2Int DepotCell { get; }

        /// <summary>The world point where every trunk ends: the depot's anchor (the pivot of its cell).</summary>
        public Vector2 DepotAnchor { get; }

        /// <summary>The margin-band cell of the ore-vein deposit (scenery; never a hit target).</summary>
        public Vector2Int DepositCell { get; }

        public Vector2 DepositAnchor { get; }

        /// <summary>True when the depot lies right of the lattice, false when it lies left of it.</summary>
        public bool DepotOnRight { get; }

        /// <summary>The depot canvas in art pixels (80 x 76, pivot (40, 20), Art Bible 21.4): what the view extent keeps in view.</summary>
        public static readonly Vector2Int DepotCanvasPixels = new Vector2Int(80, 76);

        /// <summary>The depot pivot inside its canvas in art pixels, from the lower-left corner.</summary>
        public static readonly Vector2Int DepotPivotPixels = new Vector2Int(40, 20);

        /// <summary>The world rectangle the depot sprite covers around <see cref="DepotAnchor"/>.</summary>
        public Rect DepotRect => new Rect(
            DepotAnchor.x - DepotPivotPixels.x / Density,
            DepotAnchor.y - DepotPivotPixels.y / Density,
            DepotCanvasPixels.x / Density,
            DepotCanvasPixels.y / Density);

        /// <summary>The world rectangle of the ore-vein deposit: its margin cell (the 48 x 34 sprite sits inside it).</summary>
        public Rect DepositRect => DeckTileRect(DepositCell);

        /// <summary>
        /// The view extent (T534, P1-F2, OD-9b UI/UX C1): <see cref="Bounds"/> plus the depot and the deposit, which sit one lattice cell outside
        /// the bounds. The camera always pans over it, and it fits over it, stepping down to the next integer scale when the depot column would clip (T558, U-C1) as long as the readable floor n_min holds;
        /// only then fit-all frames <see cref="Bounds"/> and the depot or the vein may be out of view until the player pans (recorded per screen
        /// class, never hidden by art).
        /// </summary>
        public Rect ViewBounds
        {
            get
            {
                // C-64 (T560): the layout is immutable, so the extent is computed once; the framing reads it every frame.
                if (!hasViewBounds)
                {
                    viewBounds = Union(FitBounds, DepositRect);
                    if (DepthSelectsOverlap)
                    {
                        // The 3D pads reach to the edge of the deck: the whole deck width and the inner half of both side walls stay in view, so the site sits in the middle of the screen.
                        var deck = DeckBounds;
                        viewBounds.xMin = Mathf.Min(viewBounds.xMin, deck.xMin - SideWallView);
                        viewBounds.xMax = Mathf.Max(viewBounds.xMax, deck.xMax + SideWallView);
                        // Room above the tall back row: the group moves down towards the middle of a tall phone, away from the empty yard.
                        viewBounds.yMax += BackRowView;
                    }

                    hasViewBounds = true;
                }

                return viewBounds;
            }
        }

        private const float SideWallView = 0.45f;
        private const float BackRowView = 1.8f;
        private Rect viewBounds;
        private bool hasViewBounds;
        private Rect fitBounds;
        private bool hasFitBounds;

        /// <summary>
        /// The fit extent (T558, U-C1): <see cref="Bounds"/> plus the depot column, framed as a whole: the depot sprite, the collector spine along <see cref="DepotAnchor"/>'s column, the
        /// store-full marker box at the anchor and the shortage marker boxes at the row junctions (the rank-0 shortage marker). It does not include the deposit (the vein is scenery,
        /// recorded per screen class). Fit-all frames it, stepping down an integer scale when the depot column would clip, while the readable floor holds.
        /// </summary>
        public Rect FitBounds
        {
            get
            {
                if (!hasFitBounds)
                {
                    fitBounds = ComputeFitBounds();
                    hasFitBounds = true;
                }

                return fitBounds;
            }
        }

        private Rect ComputeFitBounds()
        {
            {
                var depot = DepotRect;
                var fit = Union(Bounds, depot);
                fit = Union(fit, AttentionModel.MarkerBoxAt(DepotAnchor));
                for (var row = 0; row < rowCount; row++)
                {
                    var trunk = TrunkOf(row);
                    if (trunk.IsEmpty)
                    {
                        continue;
                    }

                    if (trunk.Points.Count < 2)
                    {
                        continue;
                    }

                    var junction = trunk.Points[1];
                    fit = Union(fit, AttentionModel.MarkerBoxAt(junction));
                    fit = Union(fit, new Rect(junction.x, Mathf.Min(junction.y, DepotAnchor.y), 0f, Mathf.Abs(junction.y - DepotAnchor.y)));
                }

                return fit;
            }
        }

        private static Rect Union(Rect a, Rect b) =>
            Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

        /// <summary>
        /// The whole visual extent of a location in world units: the plate width, from the plate bottom up to the top of the badge band
        /// (<see cref="SlotGridLayout.ContentAbovePivotPixels"/>). A card that must not hide the machine keeps this rectangle in view,
        /// not only the plate footprint (SC-002).
        /// </summary>
        public Rect MachineRectOf(BuildingLocationId id)
        {
            var pivot = AnchorOf(id);
            var width = SlotGridLayout.PlateWidthPixels / Density;
            var bottom = pivot.y - SlotGridLayout.PivotAbovePlateBottomPixels / Density;
            var top = pivot.y + SlotGridLayout.ContentAbovePivotPixels / Density;
            return new Rect(pivot.x - width * 0.5f, bottom, width, top - bottom);
        }

        public bool IsValidId(BuildingLocationId id) => id.Value >= 0 && id.Value < cells.Length;

        /// <summary>The lattice cell (column from the left, row from the bottom) of a location.</summary>
        public Vector2Int CellOf(BuildingLocationId id) => cells[Checked(id)];

        /// <summary>The footprint pivot of a location in world units: the origin of its canvas layers and of every overlay anchor.</summary>
        public Vector2 AnchorOf(BuildingLocationId id) => PivotOfCell(cells[Checked(id)]);

        /// <summary>The plate centre of a location (and the centre of its lattice cell).</summary>
        public Vector2 PlateCentreOf(BuildingLocationId id) => PlateCentreAt(cells[Checked(id)]);

        /// <summary>The bounding box of the plate diamond (70 x 35 art px): the footprint a sheet has to keep in view.</summary>
        public Rect FootprintOf(BuildingLocationId id)
        {
            var size = new Vector2(SlotGridLayout.PlateWidthPixels, SlotGridLayout.PlateHeightPixels) / SlotGridLayout.Density;
            return new Rect(PlateCentreOf(id) - size * 0.5f, size);
        }

        /// <summary>The lattice cell of a location around its plate centre (70 x 54 art px): the clip of its tap shape.</summary>
        public Rect LocationCellRectOf(BuildingLocationId id) =>
            new Rect(PlateCentreOf(id) - new Vector2(cellWidth, cellHeight) * 0.5f, new Vector2(cellWidth, cellHeight));

        /// <summary>The tap shape: the plate diamond grown to 90 x 45 art px, clipped to the lattice cell.</summary>
        public HitShape HitShapeOf(BuildingLocationId id) => new HitShape(
            PlateCentreOf(id),
            SlotGridLayout.HitWidthPixels * 0.5f / SlotGridLayout.Density,
            SlotGridLayout.HitHeightPixels * 0.5f / SlotGridLayout.Density,
            LocationCellRectOf(id));

        /// <summary>The sorting depth of a location: its row counted from the back (top) row; a front row draws later.</summary>
        public int SortKeyOf(BuildingLocationId id) => rowCount - 1 - cells[Checked(id)].y;

        /// <summary>The sorting row of a lattice cell (T628: the depot cell is not a location but sorts like one).</summary>
        public int SortKeyOfCell(Vector2Int cell) => Mathf.Max(0, rowCount - 1 - cell.y);

        /// <summary>The world y of the plate centre of the front row: the reference of the mesh depth (S3, <c>MeshDepthSettings.DepthFor</c>).</summary>
        public float FrontRowPlateY
        {
            get
            {
                if (float.IsNaN(frontRowPlateY))
                {
                    var y = float.MaxValue;
                    for (var i = 0; i < LocationCount; i++)
                    {
                        y = Mathf.Min(y, PlateCentreOf(new BuildingLocationId(i)).y);
                    }

                    frontRowPlateY = y;
                }

                return frontRowPlateY;
            }
        }

        private float frontRowPlateY = float.NaN;

        /// <summary>The row of a location counted from the back (0); the index <see cref="TrunkOf"/> takes.</summary>
        public int RowOf(BuildingLocationId id) => SortKeyOf(id);

        /// <summary>
        /// The badge extent (0) and the two marker boxes (1, 2) of a location in world units: no deposit, depot, prop or wall tile may cover them.
        /// Box 0 is <see cref="StateCueGeometry.BadgeExtentBox"/>, the 23 x 27 art px badge plus its K4 pointer tail (T526: the production tail
        /// sprites are imported, and the tail is opaque art, so a decoration must stay off it). Lanes are not checked against these boxes, by
        /// geometry: a location's badge and marker boxes lie over its own trunk and branch, and lanes draw below the overlay layer, so the cue
        /// reads over the lane by its fill (cue fill against the lane is at least 3.5:1, the 1 px ink outline only 1.2 to 1.5:1; the
        /// contrast gate is palette membership, not luminance; Art Direction F-2, P1-F3). The lane-versus-keep-out question is therefore
        /// answered here in the doc and not by a check (T526 decision).
        /// </summary>
        public Rect KeepOutOf(BuildingLocationId id, int index)
        {
            if (index < 0 || index >= KeepOutCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            // T611 (AD-7, F3): derived per look. The F006 pitch returns the StateCueGeometry boxes bit for bit; a denser pitch moves them inside the own cell.
            var box = CueAnchors.KeepOutBox(index);
            return new Rect(AnchorOf(id) + box.position, box.size);
        }

        /// <summary>The location under a world point, or false. A closed-form lattice lookup: no loop over locations, no allocation.</summary>
        public bool TryHit(Vector2 world, out BuildingLocationId id)
        {
            id = default;
            if (!TryCellOwner(world, out var owner))
            {
                return false;
            }

            var location = owner.Value;
            var centre = PlateCentreAt(cells[location]);
            var nx = Mathf.Abs(world.x - centre.x) / (SlotGridLayout.HitWidthPixels * 0.5f / SlotGridLayout.Density);
            var ny = Mathf.Abs(world.y - centre.y) / (SlotGridLayout.HitHeightPixels * 0.5f / SlotGridLayout.Density);
            if (nx + ny > 1f)
            {
                return false;
            }

            id = owner;
            return true;
        }

        /// <summary>True when this layout resolves a tap on overlapping body envelopes by depth (<see cref="LayoutPitch.DepthSelectsOverlap"/>, T645).</summary>
        public bool DepthSelectsOverlap => pitch.DepthSelectsOverlap;

        /// <summary>The most lattice rows a body envelope may reach over: the row of the point and the two in front of it (T645).</summary>
        private const int DepthRows = 3;

        /// <summary>
        /// The tap of a layout whose profile sets <see cref="LayoutPitch.DepthSelectsOverlap"/> (T645, contracts/look-profile.md rule 7, owner decision 2026-11-27 "depth decides").
        /// A point that lies in the body envelope (<see cref="MachineRectOf"/>, layout-owned and independent of the art) of one or more locations selects the one in the front-most
        /// row (the highest <see cref="SortKeyOf"/>), so a front machine's body wins over the neighbour behind it where the two overlap, and the neighbour keeps the rest of its
        /// envelope: at least one pitch of height. A point in no envelope falls back to <see cref="TryHit"/>. The registered hit shapes are unchanged and disjoint.
        /// Closed form over at most <see cref="DepthRows"/> rows of one column, no loop over locations, no allocation. Layouts without the flag never call it.
        /// Preconditions, enforced fail-closed by <see cref="LayoutPitch.Problems(float)"/> for a flagged pitch only: the pitch width is at least the plate width (70 art px), so the
        /// envelopes of neighbouring columns never overlap and one column is enough; and the pitch height is at least <see cref="LayoutPitch.DepthMinPitchHeightPixels"/> (35 art px),
        /// so an envelope never reaches beyond the row of the point and the two rows in front of it.
        /// </summary>
        public bool TryHitByDepth(Vector2 world, out BuildingLocationId id)
        {
            var first = PlateCentreAt(Vector2Int.zero);
            var column = Mathf.FloorToInt((world.x - first.x) / cellWidth + 0.5f);
            if (column >= 0 && column < columnCount)
            {
                // The row whose cell holds the point; an envelope reaches up into the cells behind its own, so the candidates are this row and the rows in front of it (below).
                var row = Mathf.FloorToInt((world.y - first.y) / cellHeight + 0.5f);
                for (var step = DepthRows - 1; step >= 0; step--)
                {
                    var candidate = row - step;
                    if (candidate < 0 || candidate >= rowCount)
                    {
                        continue;
                    }

                    var location = gridToLocation[candidate * columnCount + column];
                    if (location >= 0 && MachineRectOf(new BuildingLocationId(location)).Contains(world))
                    {
                        id = new BuildingLocationId(location);
                        return true;
                    }
                }
            }

            return TryHit(world, out id);
        }

        /// <summary>
        /// The location whose lattice cell holds a world point, or false (outside the lattice or on an empty cell). Unlike <see cref="TryHit"/> the cell
        /// corners count too: this is the ownership of a point, such as a cue anchor, not a tap. Closed form, no allocation.
        /// </summary>
        public bool TryCellOwner(Vector2 world, out BuildingLocationId id)
        {
            var first = PlateCentreAt(Vector2Int.zero); // bottom-left cell centre
            var column = Mathf.FloorToInt((world.x - first.x) / cellWidth + 0.5f);
            var rowFromBottom = Mathf.FloorToInt((world.y - first.y) / cellHeight + 0.5f);
            id = default;
            if (column < 0 || column >= columnCount || rowFromBottom < 0 || rowFromBottom >= rowCount)
            {
                return false;
            }

            var location = gridToLocation[rowFromBottom * columnCount + column];
            if (location < 0)
            {
                return false;
            }

            id = new BuildingLocationId(location);
            return true;
        }

        /// <summary>
        /// The arrangement group of a location (a shared slab, <see cref="LayoutPitch.BaysRule"/>). Without a group rule every location is its own group (its id).
        /// With <c>bays</c>, the two locations that sit side by side in a row share a group. The group depends only on the lattice cell, never on the
        /// location id order or on the machine type, and so never follows the production chain (WD-4). The values are only comparable within one layout: they are not
        /// stable across layouts of another shape or pitch.
        /// </summary>
        public int GroupOf(BuildingLocationId id)
        {
            var cell = cells[Checked(id)];
            if (pitch.GroupRule != LayoutPitch.BaysRule)
            {
                return id.Value;
            }

            return cell.y * ((columnCount + 1) / 2) + cell.x / 2;
        }

        /// <summary>True when the location is one of the first <paramref name="unlockedCount"/> locations (the unlock order is the id order).</summary>
        public bool IsUnlocked(BuildingLocationId id, int unlockedCount) => IsValidId(id) && id.Value < unlockedCount;

        /// <summary>The footprint pivot of a deck cell (the same lattice phase as every location): the pivot of a floor tile.</summary>
        public Vector2 PivotOfCell(Vector2Int cell) => new Vector2(
            (SlotGridLayout.PlateWidthPixels / 2 + cell.x * pitchXPixels) / Density,
            (SlotGridLayout.PivotAbovePlateBottomPixels + cell.y * pitchYPixels) / Density);

        /// <summary>The plate centre of a lattice cell of this layout (its own pitch).</summary>
        public Vector2 PlateCentreAt(Vector2Int cell) => PivotOfCell(cell) + new Vector2(0f, SlotGridLayout.PlateCentreAbovePivot);

        /// <summary>
        /// <b>F006 lattice only.</b> The plate centre of a lattice cell on the F006 lattice (the default pitch), kept static because the F006 layout-independence tests
        /// call it that way and T610 does not change them. It is wrong for a layout of another pitch: code that has a layout asks <see cref="PlateCentreAt"/>, which
        /// follows the layout's pitch.
        /// </summary>
        [Obsolete("F006 lattice only: use layout.PlateCentreAt(cell), which follows the layout's pitch.")]
        public static Vector2 PlateCentreOfCell(Vector2Int cell) => new Vector2(
            (SlotGridLayout.PlateWidthPixels / 2 + cell.x * SlotGridLayout.PitchXPixels) / Density,
            (SlotGridLayout.PivotAbovePlateBottomPixels + cell.y * SlotGridLayout.PitchYPixels) / Density + SlotGridLayout.PlateCentreAbovePivot);

        /// <summary>The deck tile of a cell: one lattice cell (70 x 54 art px at the F006 pitch) around the cell's pivot, half a cell above and below it.</summary>
        public Rect DeckTileRect(Vector2Int cell)
        {
            var pivot = PivotOfCell(cell);

            // The explicit float casts round each term to a float, as the former constant expressions did: the editor's runtime may keep a wider intermediate, and
            // 35 / 24 in that precision is not the float 35f / 24f (a difference of 4e-8 shows as a seam between deck tiles).
            var halfWidth = (float)(pitchXPixels * 0.5f / Density);
            var halfHeight = (float)(pitchYPixels * 0.5f / Density);
            return new Rect(
                pivot.x - halfWidth,
                pivot.y - halfHeight,
                (float)(pitchXPixels / Density),
                (float)(pitchYPixels / Density));
        }

        /// <summary>The trunk of a row, counted from the back (0): from the far end of the row to the depot. Empty when the row holds no location.</summary>
        public LanePath TrunkOf(int row)
        {
            if (row < 0 || row >= rowCount)
            {
                throw new ArgumentOutOfRangeException(nameof(row));
            }

            return trunks[row];
        }

        /// <summary>The branch of a location: from the middle of the plate's rear edge to the trunk of its row.</summary>
        public LanePath BranchOf(BuildingLocationId id) => branches[Checked(id)];

        /// <summary>True when two rectangles share an area (touching edges and float rounding of 1e-3 world units do not count).</summary>
        public static bool Overlaps(Rect a, Rect b)
        {
            const float tolerance = 1e-3f;
            return a.xMax > b.xMin + tolerance && b.xMax > a.xMin + tolerance && a.yMax > b.yMin + tolerance && b.yMax > a.yMin + tolerance;
        }

        /// <summary>The problems of the layout against the contract rules; empty when the layout is valid (data-model.md FactoryWorldLayout validation).</summary>
        public IReadOnlyList<string> Validate(float readableCellPoints = LayoutPitch.DefaultReadableCellPoints)
        {
            var problems = new List<string>();
            foreach (var pitchProblem in pitch.Problems(readableCellPoints))
            {
                problems.Add("pitch: " + pitchProblem);
            }

            var count = LocationCount;
            for (var i = 0; i < count; i++)
            {
                var a = new BuildingLocationId(i);
                var footprint = FootprintOf(a);
                var shape = HitShapeOf(a);
                if (footprint.xMin < Bounds.xMin - 1e-4f || footprint.yMin < Bounds.yMin - 1e-4f || footprint.xMax > Bounds.xMax + 1e-4f || footprint.yMax > Bounds.yMax + 1e-4f)
                {
                    problems.Add(a + ": the footprint lies outside the bounds.");
                }

                if (!shape.Cell.Contains(shape.Centre))
                {
                    problems.Add(a + ": the hit shape centre lies outside its cell.");
                }

                for (var j = i + 1; j < count; j++)
                {
                    var b = new BuildingLocationId(j);
                    if (Overlaps(footprint, FootprintOf(b)))
                    {
                        problems.Add(a + " and " + b + ": the footprints overlap.");
                    }

                    if (Overlaps(shape.Cell, LocationCellRectOf(b)))
                    {
                        problems.Add(a + " and " + b + ": the hit shapes are not disjoint.");
                    }
                }
            }

            for (var row = 0; row < rowCount; row++)
            {
                var trunk = trunks[row];
                if (trunk.IsEmpty)
                {
                    continue;
                }

                if (Vector2.Distance(trunk.End, DepotAnchor) > 1e-4f)
                {
                    problems.Add("trunk " + row + " does not end at the depot.");
                }

                for (var i = 0; i < count; i++)
                {
                    if (trunk.CrossesInterior(FootprintOf(new BuildingLocationId(i))))
                    {
                        problems.Add("trunk " + row + " crosses the footprint of " + new BuildingLocationId(i) + ".");
                    }

                }
            }

            for (var i = 0; i < count; i++)
            {
                var id = new BuildingLocationId(i);
                var branch = branches[i];
                var footprint = FootprintOf(id);
                var trunk = trunks[RowOf(id)];
                if (branch.IsEmpty)
                {
                    problems.Add(id + ": the branch is missing.");
                    continue;
                }

                if (Mathf.Abs(branch.Start.y - footprint.yMax) > 1e-4f || branch.Start.x < footprint.xMin || branch.Start.x > footprint.xMax)
                {
                    problems.Add(id + ": the branch does not start on the plate's rear edge.");
                }

                if (trunk.IsEmpty || !trunk.Touches(branch.End))
                {
                    problems.Add(id + ": the branch does not reach its trunk.");
                }

                for (var j = 0; j < count; j++)
                {
                    if (branch.CrossesInterior(FootprintOf(new BuildingLocationId(j))))
                    {
                        problems.Add(id + ": the branch crosses the footprint of " + new BuildingLocationId(j) + ".");
                    }
                }
            }

            CheckMarginCell(DepotCell, "DepotCell", problems);
            CheckMarginCell(DepositCell, "DepositCell", problems);
            if (DepotCell == DepositCell)
            {
                problems.Add("The depot and the deposit share a cell.");
            }

            // P1-F4: every trunk runs along its row to the depot's anchor and then along the collector column to it, so the deposit must not
            // sit in the depot's collector column (for example deposit Right while the depot is Right).
            if (DepositCell.x == DepotCell.x)
            {
                problems.Add("The deposit shares the depot's collector column (x = " + DepotCell.x + "): move it to the other side or to the bottom.");
            }

            return problems;
        }

        private void CheckMarginCell(Vector2Int cell, string name, List<string> problems)
        {
            if (cell.x >= 0 && cell.x < columnCount && cell.y >= 0 && cell.y < rowCount)
            {
                problems.Add(name + " lies inside the lattice, not in the margin band.");
            }

            if (Array.IndexOf(deckCells, cell) < 0)
            {
                problems.Add(name + " lies outside the deck cells.");
            }

            var tile = DeckTileRect(cell);
            for (var i = 0; i < LocationCount; i++)
            {
                var id = new BuildingLocationId(i);
                if (Overlaps(tile, LocationCellRectOf(id)))
                {
                    problems.Add(name + " overlaps the hit shape of " + id + ".");
                }

                for (var k = 0; k < KeepOutCount; k++)
                {
                    if (Overlaps(tile, KeepOutOf(id, k)))
                    {
                        problems.Add(name + " overlaps keep-out " + k + " of " + id + ".");
                    }
                }
            }
        }

        private int Checked(BuildingLocationId id)
        {
            if (id.Value < 0 || id.Value >= cells.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(id), id.Value, "Unknown building location.");
            }

            return id.Value;
        }

        private Vector2Int[] BuildDeckCells()
        {
            var band = DeckBandCells;
            var columns = columnCount + 2 * band;
            var rows = rowCount + 2 * band;
            var result = new Vector2Int[columns * rows];
            var index = 0;
            for (var row = -band; row < rowCount + band; row++)
            {
                for (var column = -band; column < columnCount + band; column++)
                {
                    result[index++] = new Vector2Int(column, row);
                }
            }

            return result;
        }

        private Vector2Int ResolveRule(MarginCellRule rule)
        {
            var horizontal = rule.side == MarginSide.Bottom || rule.side == MarginSide.Top;
            var length = horizontal ? columnCount : rowCount;
            var along = rule.along < 0 ? length + rule.along : rule.along;
            along = Mathf.Clamp(along, 0, length - 1);
            switch (rule.side)
            {
                case MarginSide.Left:
                    return new Vector2Int(-1, along);
                case MarginSide.Bottom:
                    return new Vector2Int(along, -1);
                case MarginSide.Top:
                    return new Vector2Int(along, rowCount);
                default:
                    return new Vector2Int(columnCount, along);
            }
        }

        private void BuildLanes()
        {
            var minX = new float[rowCount];
            var maxX = new float[rowCount];
            var any = new bool[rowCount];
            for (var i = 0; i < cells.Length; i++)
            {
                var row = rowCount - 1 - cells[i].y;
                var x = PivotOfCell(cells[i]).x;
                minX[row] = any[row] ? Mathf.Min(minX[row], x) : x;
                maxX[row] = any[row] ? Mathf.Max(maxX[row], x) : x;
                any[row] = true;
            }

            var collectorX = DepotAnchor.x;
            for (var row = 0; row < rowCount; row++)
            {
                if (!any[row])
                {
                    trunks[row] = LanePath.Empty;
                    continue;
                }

                var rowFromBottom = rowCount - 1 - row;
                var laneY = (SlotGridLayout.PivotAbovePlateBottomPixels + rowFromBottom * pitchYPixels + LaneAbovePivotPixels) / Density;
                var startX = DepotOnRight ? minX[row] : maxX[row];
                var points = new List<Vector2> { new Vector2(startX, laneY), new Vector2(collectorX, laneY) };
                if (Mathf.Abs(laneY - DepotAnchor.y) > 1e-4f)
                {
                    points.Add(DepotAnchor);
                }

                trunks[row] = new LanePath(points.ToArray());
            }

            for (var i = 0; i < cells.Length; i++)
            {
                var pivot = PivotOfCell(cells[i]);
                var row = rowCount - 1 - cells[i].y;
                var rearY = (SlotGridLayout.PivotAbovePlateBottomPixels + cells[i].y * pitchYPixels + RearEdgeAbovePivotPixels) / Density;
                var laneY = trunks[row].Start.y;
                branches[i] = new LanePath(new[] { new Vector2(pivot.x, rearY), new Vector2(pivot.x, laneY) });
            }
        }
    }
}
