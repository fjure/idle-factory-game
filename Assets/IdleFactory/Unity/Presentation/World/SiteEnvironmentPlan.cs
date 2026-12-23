using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>What a site element is (F007 T619, brief section 8 of direction A, World Bible sections 9 to 13).</summary>
    public enum SiteElementKind
    {
        SkyZenith = 0,
        SkyBand,
        Silhouette,
        Ground,
        Floor,
        SitePatch,
        KerbFront,
        KerbSide,
        KerbBack,
        WallBack,
        WallSide,
        Buttress,
        Conduit,
        Walkway,
        Tank,
        Rail,
        Drain,
        Containers,
        GantryUpright,
        GantryTruss,
        GantryLamp,
        /// <summary>T628 (look C): the corner pilaster where the back wall meets a side wall. Only a set that draws it (<see cref="SiteArtSet.HasWallCorner"/>) places it.</summary>
        WallCorner,
        /// <summary>T658 (look C): the build-here mark of an empty unlocked location. Placed per location by the view, never by <see cref="SiteEnvironmentPlan"/>.</summary>
        BuildHere,
    }

    /// <summary>
    /// The art of one site element: its catalog key, its canvas in art pixels at 48 per unit and its normalised pivot (the same values as the pipeline manifest, checked against the catalog by
    /// <c>SiteEnvironmentArtTests</c>), and, for a cosmetic infrastructure element, its purpose line (brief section 8, FR-023) and the answer to the trace test (SC-007).
    /// </summary>
    public readonly struct SiteArt
    {
        public SiteArt(SiteElementKind kind, string key, int widthPixels, int heightPixels, float pivotX, float pivotY, string purpose = null, string traceTest = null, int pixelsPerUnit = SiteEnvironmentPlan.PixelsPerUnit)
        {
            PixelsPerUnit = pixelsPerUnit;
            Kind = kind;
            Key = key;
            WidthPixels = widthPixels;
            HeightPixels = heightPixels;
            PivotX = pivotX;
            PivotY = pivotY;
            Purpose = purpose;
            TraceTest = traceTest;
        }

        public SiteElementKind Kind { get; }
        public string Key { get; }
        public int WidthPixels { get; }
        public int HeightPixels { get; }
        public float PivotX { get; }
        public float PivotY { get; }

        /// <summary>The art pixels per world unit of this art: 48 for the A set, 128 for the B set (T623).</summary>
        public int PixelsPerUnit { get; }

        /// <summary>The one purpose line of a cosmetic infrastructure element; null for floors, ground, sky and the finish tier patch.</summary>
        public string Purpose { get; }

        /// <summary>Why the element cannot be traced from machine X to machine Y (SC-007); null where there is no purpose line.</summary>
        public string TraceTest { get; }

        public bool IsInfrastructure => Purpose != null;

        public float Width => WidthPixels / (float)PixelsPerUnit;
        public float Height => HeightPixels / (float)PixelsPerUnit;
    }

    /// <summary>One drawn piece of the site: a sprite, or a tiled run of one sprite, with its world rectangle and sort order.</summary>
    public readonly struct SiteElement
    {
        public SiteElement(SiteArt art, Rect rect, bool tiled, bool flipX, string sortingLayer, int order)
        {
            Art = art;
            Rect = rect;
            Tiled = tiled;
            FlipX = flipX;
            SortingLayer = sortingLayer;
            Order = order;
        }

        public SiteArt Art { get; }

        /// <summary>The world rectangle the element covers (a tiled run covers a whole number of tiles).</summary>
        public Rect Rect { get; }

        public bool Tiled { get; }
        public bool FlipX { get; }
        public string SortingLayer { get; }
        public int Order { get; }

        public SiteElementKind Kind => Art.Kind;

        /// <summary>The world point where the pivot of the sprite sits: the pivot of the sprite inside <see cref="Rect"/>.</summary>
        public Vector2 Anchor => new Vector2(Rect.xMin + Art.PivotX * Rect.width, Rect.yMin + Art.PivotY * Rect.height);
    }

    /// <summary>
    /// The site environment of look F007-A at a dense pitch (T619): which floor, ground, boundary, infrastructure, background and finish tier pieces draw where, as pure data derived from the layout,
    /// the development stage and the finish tier. It owns no gameplay state and reads nothing but those three inputs; <see cref="SiteEnvironmentView"/> draws it.
    /// <para>
    /// Every piece lies on the <c>WorldBase</c> or <c>WorldDeck</c> sorting layer, below the links layer, the machines (<c>Default</c>), the cues and markers (<c>Overlay</c>) and the effects, so a
    /// machine, a cue, a marker, the selection frame or a hit area is never covered (FR-026). The infrastructure keeps to the boundary and the wall: nothing lies on a plate footprint or runs between
    /// two locations. A trunk or branch is not drawn at this pitch (there is no row gap to carry one), so nothing here runs parallel to one.
    /// </para>
    /// </summary>
    public sealed class SiteEnvironmentPlan
    {
        public const int PixelsPerUnit = 48;

        /// <summary>The sorting layers the site draws on (below the links layer).</summary>
        public const string BaseLayer = "WorldBase";

        public const string DeckLayer = "WorldDeck";

        /// <summary>Beyond the deck: how many cells of ground lie to the left and right, and in front.</summary>
        public const int GroundSideCells = 8;

        public const int GroundFrontCells = 6;

        /// <summary>The rows between the back of the deck and the horizon (the ground ends there, the silhouette stands on it).</summary>
        public const int HorizonRows = 1;

        /// <summary>The depth of one horizon row and of one side-wall segment: the art is drawn for the F006 row pitch, so a look with taller rows places more segments instead of leaving gaps.</summary>
        private const float ArtRowHeight = SlotGridLayout.PitchY;

        public const string FloorKey = "F007-A-ENV-FLOOR";

        public static readonly SiteArt Floor = new SiteArt(SiteElementKind.Floor, FloorKey, 140, 92, 0.5f, 0.5f);
        public static readonly SiteArt Ground = new SiteArt(SiteElementKind.Ground, "F007-A-ENV-GROUND", 140, 92, 0.5f, 0.5f);
        public static readonly SiteArt SitePatch = new SiteArt(SiteElementKind.SitePatch, "F007-A-ENV-SITE-PATCH-T1", 140, 92, 0.5f, 0.5f);
        public static readonly SiteArt SkyZenith = new SiteArt(SiteElementKind.SkyZenith, "F007-A-ENV-SKY-ZENITH", 128, 128, 0.5f, 0.5f);
        public static readonly SiteArt SkyBand = new SiteArt(SiteElementKind.SkyBand, "F007-A-ENV-SKY-BAND", 128, 288, 0.5f, 0f);
        public static readonly SiteArt Silhouette = new SiteArt(SiteElementKind.Silhouette, "F007-A-ENV-SILHOUETTE", 384, 96, 0.5f, 0f);

        public static readonly SiteArt KerbFront = new SiteArt(SiteElementKind.KerbFront, "F007-A-ENV-KERB-FRONT", 140, 16, 0.5f, 1f,
            "Marks the edge of the working deck and holds the plating; the guard rail posts stand on it", "No: runs along the boundary only");

        public static readonly SiteArt KerbSide = new SiteArt(SiteElementKind.KerbSide, "F007-A-ENV-KERB-SIDE", 8, 92, 0.5f, 0.5f,
            "Marks the side edge of the working deck", "No: runs along the boundary only");

        public static readonly SiteArt KerbBack = new SiteArt(SiteElementKind.KerbBack, "F007-A-ENV-KERB-BACK", 140, 8, 0.5f, 0f,
            "Marks the back edge of the deck while no wall stands", "No: runs along the boundary only");

        public static readonly SiteArt WallBack = new SiteArt(SiteElementKind.WallBack, "F007-A-ENV-WALL-BACK", 140, 72, 0.5f, 0f,
            "The yard wall that bounds the site", "No: boundary, ends at the corners");

        public static readonly SiteArt WallSide = new SiteArt(SiteElementKind.WallSide, "F007-A-ENV-WALL-SIDE", 20, 92, 0.5f, 0.5f,
            "The yard wall on a side of the site", "No: boundary, ends at the corners");

        public static readonly SiteArt Buttress = new SiteArt(SiteElementKind.Buttress, "F007-A-ENV-BUTTRESS", 24, 78, 0.5f, 0f,
            "Braces the yard wall (a pilaster that rises above the coping)", "No: part of the wall");

        public static readonly SiteArt Conduit = new SiteArt(SiteElementKind.Conduit, "F007-A-ENV-CONDUIT", 140, 40, 0.5f, 0.5f,
            "Carries site utilities along the yard wall", "No: wall-mounted, never meets two machines");

        public static readonly SiteArt Walkway = new SiteArt(SiteElementKind.Walkway, "F007-A-ENV-WALKWAY", 140, 40, 0.5f, 0.5f,
            "Gives the crew access along the yard wall", "No: mounted on the wall");

        public static readonly SiteArt Tank = new SiteArt(SiteElementKind.Tank, "F007-A-ENV-TANK", 80, 112, 0.5f, 0f,
            "Stores process water for the whole site", "No: stands on ground at the boundary, ends at ground");

        public static readonly SiteArt Rail = new SiteArt(SiteElementKind.Rail, "F007-A-ENV-RAIL", 140, 14, 0.5f, 0.5f,
            "Keeps the crew off the deck edge", "No: posts on the deck rim, boundary only");

        public static readonly SiteArt Drain = new SiteArt(SiteElementKind.Drain, "F007-A-ENV-DRAIN", 140, 14, 0.5f, 0.5f,
            "Takes rain and wash-down water off the deck", "No: in the ground along the boundary, ends at a grate");

        public static readonly SiteArt Containers = new SiteArt(SiteElementKind.Containers, "F007-A-ENV-CONTAINERS", 120, 92, 0.5f, 0f,
            "Stores site spares", "No: sits on the ground at the boundary");

        public static readonly SiteArt GantryUpright = new SiteArt(SiteElementKind.GantryUpright, "F007-A-ENV-GANTRY-UPRIGHT", 24, 200, 0.5f, 0f,
            "Carries the overhead frame above the yard", "No: frame structure on the boundary ground");

        public static readonly SiteArt GantryTruss = new SiteArt(SiteElementKind.GantryTruss, "F007-A-ENV-GANTRY-TRUSS", 140, 28, 0.5f, 0.5f,
            "Spans between the uprights", "No: frame structure, no run touches a machine");

        public static readonly SiteArt GantryLamp = new SiteArt(SiteElementKind.GantryLamp, "F007-A-ENV-GANTRY-LAMP", 24, 28, 0.5f, 1f,
            "Lights the back of the yard and the wall from above the wall (baked ramp, no light source)", "No: a lamp is not a run");

        /// <summary>Every art of the site, in a stable order (the catalog keys the A profile must carry).</summary>
        public static readonly IReadOnlyList<SiteArt> AllArt = new[]
        {
            SkyZenith, SkyBand, Silhouette, Ground, Floor, SitePatch, KerbFront, KerbSide, KerbBack, WallBack, WallSide, Buttress, Conduit, Walkway, Tank, Rail, Drain, Containers,
            GantryUpright, GantryTruss, GantryLamp,
        };

        /// <summary>The cosmetic infrastructure elements: each has a purpose line and answers "no" to the trace test.</summary>
        public static IEnumerable<SiteArt> Infrastructure
        {
            get
            {
                foreach (var art in AllArt)
                {
                    if (art.IsInfrastructure)
                    {
                        yield return art;
                    }
                }
            }
        }

        // Sort orders on the two layers (the deck Tilemap of the F006 look is not drawn under this look, so nothing else shares them).
        private const int OrderSkyZenith = -40;
        private const int OrderSkyBand = -30;
        private const int OrderSilhouette = -20;
        private const int OrderGround = -10;
        private const int OrderFloor = 0;
        private const int OrderPatch = 5;
        private const int OrderDrain = 8;
        private const int OrderWall = 10;
        private const int OrderConduit = 12;
        private const int OrderWalkway = 14;
        private const int OrderButtress = 16;
        private const int OrderCorner = 17;
        private const int OrderTank = 18;
        private const int OrderContainers = 18;
        private const int OrderKerb = 20;
        private const int OrderRail = 22;
        private const int OrderUpright = 30;
        private const int OrderTruss = 32;
        private const int OrderLamp = 34;

        private readonly List<SiteElement> elements = new List<SiteElement>();

        private SiteEnvironmentPlan(FactoryWorldLayout layout, int stage, int finishTier, SiteArtSet artSet)
        {
            ArtSet = artSet;
            Layout = layout;
            Stage = stage;
            FinishTier = finishTier;
        }

        public FactoryWorldLayout Layout { get; }

        /// <summary>The art set the plan was built with (T623: the A set or the B set; the same plan code places both).</summary>
        public SiteArtSet ArtSet { get; }

        private SiteArtSet S => ArtSet;

        /// <summary>The development stage drawn: 0 Open deck, 1 Walled yard, 2 Gantry line.</summary>
        public int Stage { get; }

        /// <summary>The facility finish tier drawn: 0 to 3; tier 1 and above add the site patch.</summary>
        public int FinishTier { get; }

        public IReadOnlyList<SiteElement> Elements => elements;

        /// <summary>The deck rectangle (every deck cell) the plan was built around.</summary>
        public Rect Deck { get; private set; }

        /// <summary>The world y of the horizon: the top of the ground and the base of the silhouette.</summary>
        public float HorizonY { get; private set; }

        /// <summary>The cell the finish tier 1 patch occupies, or (-1, -1) when it is not drawn.</summary>
        public Vector2Int PatchCell { get; private set; } = new Vector2Int(-1, -1);

        /// <summary>The elements of one kind.</summary>
        public IEnumerable<SiteElement> Of(SiteElementKind kind)
        {
            foreach (var element in elements)
            {
                if (element.Kind == kind)
                {
                    yield return element;
                }
            }
        }

        public int CountOf(SiteElementKind kind)
        {
            var count = 0;
            foreach (var element in elements)
            {
                if (element.Kind == kind)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>The art of a catalog key, or false when the key is not a site key.</summary>
        public static bool TryArtOf(string key, out SiteArt art)
        {
            foreach (var candidate in AllArt)
            {
                if (string.Equals(candidate.Key, key, StringComparison.Ordinal))
                {
                    art = candidate;
                    return true;
                }
            }

            art = default;
            return false;
        }

        /// <summary>Builds the plan of a layout with the A art set. The stage is clamped to 0 to 2 and the finish tier to 0 to 3.</summary>
        public static SiteEnvironmentPlan Build(FactoryWorldLayout layout, int stage, int finishTier) => Build(layout, stage, finishTier, SiteArtSet.A);

        /// <summary>Builds the plan of a layout with the art of <paramref name="artSet"/> (A or B). The stage is clamped to 0 to 2 and the finish tier to 0 to 3.</summary>
        public static SiteEnvironmentPlan Build(FactoryWorldLayout layout, int stage, int finishTier, SiteArtSet artSet)
        {
            artSet = artSet ?? SiteArtSet.A;
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            var plan = new SiteEnvironmentPlan(layout, Mathf.Clamp(stage, 0, WorldCompositionSettings.StageCount - 1), Mathf.Clamp(finishTier, 0, 3), artSet);
            plan.Fill();
            return plan;
        }

        /// <summary>The extra floor left and right of the outer columns in a look with 3D pads, in world units.</summary>
        public const float PadSideMargin = 0.2f;

        /// <summary>How many lattice rows of floor lie in front of the deck in a look with 3D pads: the yard with its drain and loading bay.</summary>
        public const float YardRows = 0.3f;

        private void Fill()
        {
            var deck = Layout.DeckBounds;
            Deck = deck;
            var cw = Layout.CellWidth;
            var ch = Layout.CellHeight;
            var cols = Mathf.Max(1, Mathf.RoundToInt(deck.width / cw));
            var rows = Mathf.Max(1, Mathf.RoundToInt(deck.height / ch));
            var deckWidth = cols * cw;
            var deckHeight = rows * ch;
            var centreX = deck.center.x;
            var u = 1f / PixelsPerUnit;

            // Ground: out to the sides and the front, and back to the horizon.
            var groundCols = cols + 2 * GroundSideCells;
            var horizonDepth = HorizonRows * Mathf.Min(ch, ArtRowHeight);
            var groundRect = new Rect(centreX - groundCols * cw * 0.5f, deck.yMin - GroundFrontCells * ch, groundCols * cw, (rows + GroundFrontCells) * ch + horizonDepth);
            HorizonY = groundRect.yMax;

            // Background: a zenith block over a six-tone band over the far silhouette, all behind the ground.
            var skyTilesWide = Mathf.CeilToInt(groundRect.width / S.SkyBand.Width);
            var skyWidth = skyTilesWide * S.SkyBand.Width;
            var skyX = centreX - skyWidth * 0.5f;
            const int ZenithTilesHigh = 9;
            Add(S.SkyZenith, new Rect(skyX, HorizonY + S.SkyBand.Height, skyWidth, ZenithTilesHigh * S.SkyZenith.Height), true, false, BaseLayer, OrderSkyZenith);
            Add(S.SkyBand, new Rect(skyX, HorizonY, skyWidth, S.SkyBand.Height), true, false, BaseLayer, OrderSkyBand);
            var silhouetteTiles = Mathf.CeilToInt(groundRect.width / S.Silhouette.Width);
            var silhouetteWidth = silhouetteTiles * S.Silhouette.Width;
            Add(S.Silhouette, new Rect(centreX - silhouetteWidth * 0.5f, HorizonY, silhouetteWidth, S.Silhouette.Height), true, false, BaseLayer, OrderSilhouette);
            Add(S.Ground, groundRect, true, false, BaseLayer, OrderGround);

            // The deck field: one tile per lattice cell (the tile period equals the pitch).
            // A look with 3D pads stands them three-quarter: the pad of the outer column needs a little more floor beside it. In front the floor runs on as the yard, down to where the phone's lower buttons begin.
            var side = S.DrawsProductionLines ? PadSideMargin : 0f;
            var front = S.DrawsProductionLines ? -ch * YardRows : 0f;
            deckHeight -= front;
            var deckRect = new Rect(centreX - deckWidth * 0.5f - side, deck.yMin + front, deckWidth + 2f * side, deckHeight);
            Add(S.Floor, deckRect, true, false, BaseLayer, OrderFloor);

            // Boundary: the deck kerb at every stage, the yard wall from stage 1, the gantry at stage 2.
            Add(S.KerbFront, new Rect(deckRect.xMin, deckRect.yMin - S.KerbFront.Height, deckRect.width, S.KerbFront.Height), true, false, DeckLayer, OrderKerb);
            Add(S.KerbSide, new Rect(deckRect.xMin, deckRect.yMin, S.KerbSide.Width, deckRect.height), true, false, DeckLayer, OrderKerb);
            Add(S.KerbSide, new Rect(deckRect.xMax - S.KerbSide.Width, deckRect.yMin, S.KerbSide.Width, deckRect.height), true, true, DeckLayer, OrderKerb);
            Add(S.Rail, new Rect(deckRect.xMin, deckRect.yMin + 3 * u, deckRect.width, S.Rail.Height), true, false, DeckLayer, OrderRail);
            Add(S.Drain, new Rect(deckRect.xMin, deckRect.yMin - S.KerbFront.Height - 4 * u - S.Drain.Height, deckRect.width, S.Drain.Height), true, false, DeckLayer, OrderDrain);

            if (Stage == 0)
            {
                Add(S.KerbBack, new Rect(deckRect.xMin, deckRect.yMax, deckRect.width, S.KerbBack.Height), true, false, DeckLayer, OrderKerb);
            }
            else
            {
                Add(S.WallBack, new Rect(deckRect.xMin, deckRect.yMax, deckRect.width, S.WallBack.Height), true, false, DeckLayer, OrderWall);
                // One wall piece per lattice row, flush on the kerb and running to the corners. The A segment is as tall as the row; the B segment rises above its row (T623), so it
                // is placed by its pivot (the middle of the row footprint) and the rows nearer the viewer draw later, so each covers the foot of the segment behind it.
                var wallRows = Mathf.Max(rows, Mathf.CeilToInt(deckHeight / ArtRowHeight - 0.01f));
                var wallRow = deckHeight / wallRows;
                for (var row = 0; row < wallRows; row++)
                {
                    var y = deckRect.yMin + row * wallRow;
                    var order = S.StackedSideWall ? OrderWall + (wallRows - 1 - row) : OrderWall;
                    var bottom = S.StackedSideWall ? y + wallRow * 0.5f - S.WallSide.PivotY * S.WallSide.Height : y;
                    var height = S.StackedSideWall ? S.WallSide.Height : wallRow;
                    Add(S.WallSide, new Rect(deckRect.xMin - S.WallSide.Width, bottom, S.WallSide.Width, height), false, false, DeckLayer, order);
                    Add(S.WallSide, new Rect(deckRect.xMax, bottom, S.WallSide.Width, height), false, true, DeckLayer, order);
                }

                Add(S.Conduit, new Rect(deckRect.xMin, deckRect.yMax + 28 * u, deckRect.width, S.Conduit.Height), true, false, DeckLayer, OrderConduit);
                Add(S.Walkway, new Rect(deckRect.xMin, deckRect.yMax + 4 * u, deckRect.width, S.Walkway.Height), true, false, DeckLayer, OrderWalkway);
                AddButtresses(deckRect, cw);
                AddCorners(deckRect);
            }

            AddTank(deckRect, cw);
            // The spares stand outside the left wall on the ground, away from the depot (right) and clear of the vein (a left margin cell on a back row).
            if (S.HasContainers)
            {
                Add(S.Containers, new Rect(deckRect.xMin - S.WallSide.Width - 0.4f - S.Containers.Width, deckRect.yMin + ch, S.Containers.Width, S.Containers.Height), false, false, DeckLayer, OrderContainers);
            }

            if (Stage >= 2)
            {
                AddGantry(deckRect);
            }

            if (FinishTier >= 1)
            {
                AddPatch();
            }
        }

        private void AddCorners(Rect deckRect)
        {
            // T628: a corner pilaster at both back corners, so the back wall and the side wall read as one enclosure (T623 lesson: legible side walls with a corner treatment).
            if (!S.HasWallCorner)
            {
                return;
            }

            var half = S.WallSide.Width * 0.5f;
            foreach (var x in new[] { deckRect.xMin - half, deckRect.xMax + half })
            {
                Add(S.WallCorner, new Rect(x - S.WallCorner.Width * 0.5f, deckRect.yMax, S.WallCorner.Width, S.WallCorner.Height), false, false, DeckLayer, OrderCorner);
            }
        }

        private void AddButtresses(Rect deckRect, float cw)
        {
            // One buttress every third cell along the wall, skipping a cell that the depot or the vein occupies.
            var depot = Layout.DepotRect;
            var deposit = Layout.DepositRect;
            for (var x = deckRect.xMin + 1.5f * cw; x < deckRect.xMax - cw; x += 3f * cw)
            {
                var rect = new Rect(x - S.Buttress.Width * 0.5f, deckRect.yMax, S.Buttress.Width, S.Buttress.Height);
                if (FactoryWorldLayout.Overlaps(rect, depot) || FactoryWorldLayout.Overlaps(rect, deposit))
                {
                    continue;
                }

                Add(S.Buttress, rect, false, false, DeckLayer, OrderButtress);
            }
        }

        private void AddTank(Rect deckRect, float cw)
        {
            // Stands on the ground at the back of the deck, left of the middle; moves one cell at a time when the depot or the vein is there.
            var depot = Layout.DepotRect;
            var deposit = Layout.DepositRect;
            for (var step = 0; step < 6; step++)
            {
                var x = deckRect.xMin + (2.5f + step * 3f) * cw;
                if (x > deckRect.xMax - cw)
                {
                    break;
                }

                var rect = new Rect(x - S.Tank.Width * 0.5f, deckRect.yMax, S.Tank.Width, S.Tank.Height);
                if (FactoryWorldLayout.Overlaps(rect, depot) || FactoryWorldLayout.Overlaps(rect, deposit))
                {
                    continue;
                }

                Add(S.Tank, rect, false, false, DeckLayer, OrderTank);
                return;
            }
        }

        private void AddGantry(Rect deckRect)
        {
            var baseY = deckRect.yMax;
            var uprightHeight = S.GantryUpright.Height;
            Add(S.GantryUpright, new Rect(deckRect.xMin - S.GantryUpright.Width * 0.5f, baseY, S.GantryUpright.Width, uprightHeight), false, false, DeckLayer, OrderUpright);
            Add(S.GantryUpright, new Rect(deckRect.xMax - S.GantryUpright.Width * 0.5f, baseY, S.GantryUpright.Width, uprightHeight), false, false, DeckLayer, OrderUpright);
            var cols = Mathf.Max(1, Mathf.RoundToInt(deckRect.width / S.GantryTruss.Width));
            var trussWidth = cols * S.GantryTruss.Width;
            var trussCentre = deckRect.center.x;
            var trussY = baseY + uprightHeight - 12f / PixelsPerUnit - S.GantryTruss.Height;
            Add(S.GantryTruss, new Rect(trussCentre - trussWidth * 0.5f, trussY, trussWidth, S.GantryTruss.Height), true, false, DeckLayer, OrderTruss);
            for (var i = 0; i < 2; i++)
            {
                var x = deckRect.xMin + deckRect.width * (i + 1) / 3f;
                Add(S.GantryLamp, new Rect(x - S.GantryLamp.Width * 0.5f, trussY - S.GantryLamp.Height, S.GantryLamp.Width, S.GantryLamp.Height), false, false, DeckLayer, OrderLamp);
            }
        }

        private void AddPatch()
        {
            // The new plating bay lies in the margin band next to the depot: the cell beside the depot along the band, never the depot or the vein itself.
            var depot = Layout.DepotCell;
            Vector2Int[] candidates = { new Vector2Int(depot.x, depot.y + 1), new Vector2Int(depot.x, depot.y - 1) };
            foreach (var cell in candidates)
            {
                if (cell == Layout.DepositCell || !IsDeckCell(cell))
                {
                    continue;
                }

                var centre = Layout.PlateCentreAt(cell);
                Add(S.SitePatch, new Rect(centre.x - S.SitePatch.Width * 0.5f, centre.y - S.SitePatch.Height * 0.5f, S.SitePatch.Width, S.SitePatch.Height), false, false, DeckLayer, OrderPatch);
                PatchCell = cell;
                return;
            }
        }

        private bool IsDeckCell(Vector2Int cell)
        {
            foreach (var deckCell in Layout.DeckCells)
            {
                if (deckCell == cell)
                {
                    return true;
                }
            }

            return false;
        }

        private void Add(SiteArt art, Rect rect, bool tiled, bool flipX, string layer, int order) => elements.Add(new SiteElement(art, rect, tiled, flipX, layer, order));
    }
}
