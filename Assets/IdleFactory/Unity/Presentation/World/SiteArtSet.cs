using System;
using System.Collections.Generic;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// The art of one look's site environment (T623): the catalog key, canvas and pivot of every <see cref="SiteElementKind"/> that look draws, and the pixel density of that art.
    /// <see cref="SiteEnvironmentPlan"/> places the pieces of whichever set it is given, so look A (48 PPU, pixel art) and look B (128 PPU, Blender renders) share one planner
    /// and one view; nothing in the planner knows which look it draws. The values are the pipeline manifest rows (checked against the catalogs by <c>F007AEnvironmentTests</c> and
    /// <c>F007BEnvironmentTests</c>); a set holds data only.
    /// </summary>
    public sealed class SiteArtSet
    {
        private readonly SiteArt[] byKind;
        private readonly bool[] present;

        public SiteArtSet(string environmentFamily, int pixelsPerUnit, bool stackedSideWall, IReadOnlyList<SiteArt> arts)
        {
            EnvironmentFamily = environmentFamily;
            PixelsPerUnit = pixelsPerUnit;
            StackedSideWall = stackedSideWall;
            var kinds = Enum.GetValues(typeof(SiteElementKind)).Length;
            byKind = new SiteArt[kinds];
            present = new bool[kinds];
            var all = new List<SiteArt>(arts.Count);
            foreach (var art in arts)
            {
                byKind[(int)art.Kind] = art;
                present[(int)art.Kind] = true;
                all.Add(art);
            }

            AllArt = all;
        }

        /// <summary>The <see cref="Look.LookProfile.EnvironmentFamily"/> value of the look that owns this set.</summary>
        public string EnvironmentFamily { get; }

        public int PixelsPerUnit { get; }

        /// <summary>True when a side wall segment rises above its lattice row (B): the plan places it by its pivot and draws the rows front to back. False for the A segment, which is as tall as its row.</summary>
        public bool StackedSideWall { get; }

        /// <summary>Every art of the set, in a stable order (the catalog keys the profile of the look must carry).</summary>
        public IReadOnlyList<SiteArt> AllArt { get; }

        /// <summary>
        /// True when the sky pieces (zenith block, sky band) are horizontally uniform art that the view draws as ONE stretched sprite instead of a tiled run (C). A tiled run samples the edge texel of every tile with the
        /// neighbouring atlas texel at each join, which draws a thin dark line along every tile join (T628 R1); one quad has no inner join.
        /// </summary>
        public bool StretchesSky { get; private set; }

        /// <summary>
        /// T658: true when the look draws one static trunk per occupied location and the build-here mark of empty unlocked locations (look C, <see cref="SiteOverlayArt"/>). The overlay art is
        /// not part of <see cref="AllArt"/>: it is placed per location by <see cref="SitePipePlan"/>, not by the site plan, and lives in the marks family of the pipeline manifests.
        /// </summary>
        public bool DrawsProductionLines { get; private set; }

        public bool HasContainers => present[(int)SiteElementKind.Containers];

        /// <summary>True when the set draws a corner pilaster (look C, T628).</summary>
        public bool HasWallCorner => present[(int)SiteElementKind.WallCorner];

        public SiteArt SkyZenith => byKind[(int)SiteElementKind.SkyZenith];
        public SiteArt SkyBand => byKind[(int)SiteElementKind.SkyBand];
        public SiteArt Silhouette => byKind[(int)SiteElementKind.Silhouette];
        public SiteArt Ground => byKind[(int)SiteElementKind.Ground];
        public SiteArt Floor => byKind[(int)SiteElementKind.Floor];
        public SiteArt SitePatch => byKind[(int)SiteElementKind.SitePatch];
        public SiteArt KerbFront => byKind[(int)SiteElementKind.KerbFront];
        public SiteArt KerbSide => byKind[(int)SiteElementKind.KerbSide];
        public SiteArt KerbBack => byKind[(int)SiteElementKind.KerbBack];
        public SiteArt WallBack => byKind[(int)SiteElementKind.WallBack];
        public SiteArt WallSide => byKind[(int)SiteElementKind.WallSide];
        public SiteArt Buttress => byKind[(int)SiteElementKind.Buttress];
        public SiteArt Conduit => byKind[(int)SiteElementKind.Conduit];
        public SiteArt Walkway => byKind[(int)SiteElementKind.Walkway];
        public SiteArt Tank => byKind[(int)SiteElementKind.Tank];
        public SiteArt Rail => byKind[(int)SiteElementKind.Rail];
        public SiteArt Drain => byKind[(int)SiteElementKind.Drain];
        public SiteArt Containers => byKind[(int)SiteElementKind.Containers];
        public SiteArt GantryUpright => byKind[(int)SiteElementKind.GantryUpright];
        public SiteArt GantryTruss => byKind[(int)SiteElementKind.GantryTruss];
        public SiteArt GantryLamp => byKind[(int)SiteElementKind.GantryLamp];
        public SiteArt WallCorner => byKind[(int)SiteElementKind.WallCorner];

        /// <summary>The cosmetic infrastructure elements of the set: each has a purpose line and answers "no" to the trace test.</summary>
        public IEnumerable<SiteArt> Infrastructure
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

        /// <summary>The art of a catalog key, or false when the key is not a key of this set.</summary>
        public bool TryArtOf(string key, out SiteArt art)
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

        /// <summary>The A set: the T619 pixel art at 48 per unit (the statics of <see cref="SiteEnvironmentPlan"/>, kept for the existing tests).</summary>
        public static readonly SiteArtSet A = new SiteArtSet(Look.LookProfile.SiteEnvironmentFamily, SiteEnvironmentPlan.PixelsPerUnit, false, SiteEnvironmentPlan.AllArt);

        /// <summary>The B set (T623): the Blender renders at 128 per unit, canvases and pivots of <c>art-source/f007/prototype/B/environment/&lt;family&gt;/manifest.json</c>.</summary>
        public static readonly SiteArtSet B = BuildB();

        /// <summary>The C set (T628): the Blender renders at 96 per unit, canvases and pivots of <c>art-source/f007/prototype/C/environment/&lt;family&gt;/manifest.json</c>.</summary>
        public static readonly SiteArtSet C = BuildC();

        /// <summary>The set of a site environment family, or null when the family draws no site (the F006 deck).</summary>
        public static SiteArtSet ForFamily(string environmentFamily)
        {
            if (string.Equals(environmentFamily, A.EnvironmentFamily, StringComparison.Ordinal))
            {
                return A;
            }

            if (string.Equals(environmentFamily, B.EnvironmentFamily, StringComparison.Ordinal))
            {
                return B;
            }

            return string.Equals(environmentFamily, C.EnvironmentFamily, StringComparison.Ordinal) ? C : null;
        }

        private const int BPpu = 128;

        private static SiteArt Art(SiteElementKind kind, string key, int w, int h, float px, float py, string purpose = null, string trace = null) =>
            new SiteArt(kind, key, w, h, px, py, purpose, trace, BPpu);

        private const int CPpu = 96;

        private static SiteArt ArtC(SiteElementKind kind, string key, int w, int h, float px, float py, string purpose = null, string trace = null) =>
            new SiteArt(kind, key, w, h, px, py, purpose, trace, CPpu);

        private static SiteArtSet BuildB()
        {
            var arts = new[]
            {
                Art(SiteElementKind.SkyZenith, "F007-B-ENV-SKY-ZENITH", 128, 128, 0.5f, 0.5f),
                Art(SiteElementKind.SkyBand, "F007-B-ENV-SKY-BAND", 128, 504, 0.5f, 0f),
                Art(SiteElementKind.Silhouette, "F007-B-ENV-SILHOUETTE", 496, 128, 0.5f, 0f),
                Art(SiteElementKind.Ground, "F007-B-ENV-GROUND", 384, 256, 0.5f, 0.5f),
                Art(SiteElementKind.Floor, "F007-B-ENV-FLOOR", 384, 256, 0.5f, 0.5f),
                Art(SiteElementKind.SitePatch, "F007-B-ENV-SITE-PATCH-T1", 384, 256, 0.5f, 0.5f),
                Art(SiteElementKind.KerbFront, "F007-B-ENV-KERB-FRONT", 384, 40, 0.5f, 1f,
                    "Marks the edge of the working deck and holds the plating; the guard rail posts stand on it", "No: runs along the boundary only"),
                Art(SiteElementKind.KerbSide, "F007-B-ENV-KERB-SIDE", 16, 256, 0.5f, 0.5f, "Marks the side edge of the working deck", "No: runs along the boundary only"),
                Art(SiteElementKind.KerbBack, "F007-B-ENV-KERB-BACK", 384, 16, 0.5f, 0f, "Marks the back edge of the deck while no wall stands", "No: runs along the boundary only"),
                Art(SiteElementKind.WallBack, "F007-B-ENV-WALL-BACK", 384, 176, 0.5f, 0f, "The yard wall that bounds the site", "No: boundary, ends at the corners"),
                Art(SiteElementKind.WallSide, "F007-B-ENV-WALL-SIDE", 64, 368, 0.5f, 0.345109f, "The yard wall on a side of the site", "No: boundary, ends at the corners"),
                Art(SiteElementKind.Buttress, "F007-B-ENV-BUTTRESS", 64, 200, 0.5f, 0f, "Braces the yard wall (a pilaster that rises above the coping)", "No: part of the wall"),
                Art(SiteElementKind.Conduit, "F007-B-ENV-CONDUIT", 384, 56, 0.5f, 0.5f, "Carries site utilities along the yard wall", "No: wall-mounted, never meets two machines"),
                Art(SiteElementKind.Walkway, "F007-B-ENV-WALKWAY", 384, 56, 0.5f, 0.5f, "Gives the crew access along the yard wall", "No: mounted on the wall"),
                Art(SiteElementKind.Tank, "F007-B-ENV-TANK", 224, 299, 0.5f, 0f, "Stores process water for the whole site", "No: stands on ground at the boundary, ends at ground"),
                Art(SiteElementKind.Rail, "F007-B-ENV-RAIL", 384, 36, 0.5f, 0.5f, "Keeps the crew off the deck edge", "No: posts on the deck rim, boundary only"),
                Art(SiteElementKind.Drain, "F007-B-ENV-DRAIN", 384, 36, 0.5f, 0.5f, "Takes rain and wash-down water off the deck", "No: in the ground along the boundary, ends at a grate"),
                Art(SiteElementKind.GantryUpright, "F007-B-ENV-GANTRY-UPRIGHT", 80, 488, 0.5f, 0f, "Carries the overhead frame above the yard", "No: frame structure on the boundary ground"),
                Art(SiteElementKind.GantryTruss, "F007-B-ENV-GANTRY-TRUSS", 384, 80, 0.5f, 0.5f, "Spans between the uprights", "No: frame structure, no run touches a machine"),
                Art(SiteElementKind.GantryLamp, "F007-B-ENV-GANTRY-LAMP", 48, 54, 0.5f, 1f,
                    "Lights the back of the yard and the wall from above the wall (a dark lens, no light source)", "No: a lamp is not a run"),
            };
            return new SiteArtSet(Look.LookProfile.SiteEnvironmentFamilyB, BPpu, true, arts);
        }
        private static SiteArtSet BuildC()
        {
            var arts = new[]
            {
                ArtC(SiteElementKind.SkyZenith, "F007-C-ENV-SKY-ZENITH", 128, 128, 0.5f, 0.5f),
                ArtC(SiteElementKind.SkyBand, "F007-C-ENV-SKY-BAND", 128, 378, 0.5f, 0f),
                ArtC(SiteElementKind.Silhouette, "F007-C-ENV-SILHOUETTE", 372, 96, 0.5f, 0f),
                ArtC(SiteElementKind.Ground, "F007-C-ENV-GROUND", 280, 216, 0.5f, 0.5f),
                ArtC(SiteElementKind.Floor, "F007-C-ENV-FLOOR", 280, 346, 0.5f, 0.5f),
                ArtC(SiteElementKind.SitePatch, "F007-C-ENV-SITE-PATCH-T1", 280, 216, 0.5f, 0.5f),
                ArtC(SiteElementKind.KerbFront, "F007-C-ENV-KERB-FRONT", 280, 30, 0.5f, 1f,
                    "Marks the edge of the working deck and holds the plating; the guard rail posts stand on it", "No: runs along the boundary only"),
                ArtC(SiteElementKind.KerbSide, "F007-C-ENV-KERB-SIDE", 12, 216, 0.5f, 0.5f, "Marks the side edge of the working deck", "No: runs along the boundary only"),
                ArtC(SiteElementKind.KerbBack, "F007-C-ENV-KERB-BACK", 280, 12, 0.5f, 0f, "Marks the back edge of the deck while no wall stands", "No: runs along the boundary only"),
                ArtC(SiteElementKind.WallBack, "F007-C-ENV-WALL-BACK", 280, 132, 0.5f, 0f, "The yard wall that bounds the site", "No: boundary, ends at the corners"),
                ArtC(SiteElementKind.WallSide, "F007-C-ENV-WALL-SIDE", 48, 276, 0.5f, 0.344203f, "The yard wall on a side of the site", "No: boundary, ends at the corners"),
                ArtC(SiteElementKind.Buttress, "F007-C-ENV-BUTTRESS", 48, 150, 0.5f, 0f, "Braces the yard wall (a pilaster that rises above the coping)", "No: part of the wall"),
                ArtC(SiteElementKind.WallCorner, "F007-C-ENV-WALL-CORNER", 60, 170, 0.5f, 0f, "Closes the yard enclosure at the corner where the back wall meets a side wall (a corner pilaster)", "No: part of the wall"),
                ArtC(SiteElementKind.Conduit, "F007-C-ENV-CONDUIT", 280, 42, 0.5f, 0.5f, "Carries site utilities along the yard wall", "No: wall-mounted, never meets two machines"),
                ArtC(SiteElementKind.Walkway, "F007-C-ENV-WALKWAY", 280, 42, 0.5f, 0.5f, "Gives the crew access along the yard wall", "No: mounted on the wall"),
                ArtC(SiteElementKind.Tank, "F007-C-ENV-TANK", 168, 224, 0.5f, 0f, "Stores process water for the whole site", "No: stands on ground at the boundary, ends at ground"),
                ArtC(SiteElementKind.Rail, "F007-C-ENV-RAIL", 280, 27, 0.5f, 0.5f, "Keeps the crew off the deck edge", "No: posts on the deck rim, boundary only"),
                ArtC(SiteElementKind.Drain, "F007-C-ENV-DRAIN", 280, 28, 0.5f, 0.5f, "Takes rain and wash-down water off the deck", "No: in the ground along the boundary, ends at a grate"),
                ArtC(SiteElementKind.GantryUpright, "F007-C-ENV-GANTRY-UPRIGHT", 60, 366, 0.5f, 0f, "Carries the overhead frame above the yard", "No: frame structure on the boundary ground"),
                ArtC(SiteElementKind.GantryTruss, "F007-C-ENV-GANTRY-TRUSS", 280, 60, 0.5f, 0.5f, "Spans between the uprights", "No: frame structure, no run touches a machine"),
                ArtC(SiteElementKind.GantryLamp, "F007-C-ENV-GANTRY-LAMP", 36, 41, 0.5f, 1f,
                    "Lights the back of the yard and the wall from above the wall (a dark lens, no light source)", "No: a lamp is not a run"),
            };
            return new SiteArtSet(Look.LookProfile.SiteEnvironmentFamilyC, CPpu, true, arts) { StretchesSky = true, DrawsProductionLines = true };
        }
    }
}
