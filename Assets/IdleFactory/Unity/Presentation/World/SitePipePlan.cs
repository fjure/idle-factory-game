using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>The per-location overlay art of look C: the build-here mark of an empty unlocked location (T658, FR-025).</summary>
    public static class SiteOverlayArt
    {
        public const string BuildHereKey = "F007-C-BUILD-HERE";

        /// <summary>The plate under the icon of a world warning (a shortage, a full store).</summary>
        public const string MarkerPlateKey = "F007-C-MARKER-PLATE";
        private const int Ppu = 96;

        /// <summary>A square mark that lies on the building pad (the view turns it into the plane of the pad).</summary>
        public static readonly SiteArt BuildHere = new SiteArt(SiteElementKind.BuildHere, BuildHereKey, 190, 190, 0.5f, 0.5f, null, null, Ppu);
    }

    /// <summary>One main line: a bundle of pipes that runs behind a pair of rows to its own side of the depot column and down into the depot.</summary>
    public readonly struct SitePipeMain
    {
        public SitePipeMain(float y, float turnX)
        {
            Y = y;
            TurnX = turnX;
        }

        /// <summary>The world y of the horizontal part.</summary>
        public float Y { get; }

        /// <summary>The world x where the line turns towards the depot.</summary>
        public float TurnX { get; }
    }

    /// <summary>
    /// The production lines of look C (owner decision, spec clarification "2-3 visible main runs, muted matte copper"): two rows share one main line, and every main line ends in the depot. Four rows give two lines.
    /// A machine joins its main line with one short branch. The lines are nested around the depot, so no line crosses another. Pure data of the layout; <see cref="SitePipeView"/> draws it.
    /// <para>Trace test (FR-024): a branch only reaches the shared main line, and a main line only ends at the depot. No line leads from one machine to another, whatever the layout or the occupancy.</para>
    /// </summary>
    public sealed class SitePipePlan
    {
        public const int RowsPerMain = 2;

        /// <summary>How far below the plate centre of its upper row a main line runs: just clear of the pad's front corner.</summary>
        public const float MainBelowRow = 1.42f;

        /// <summary>Half the distance between the vertical parts of neighbouring main lines at the depot.</summary>
        public const float TurnSpacing = 0.55f;

        /// <summary>The branches of the two rows of a line sit left and right of the machine axis, so two machines of one column never look like one connected line.</summary>
        public const float BranchOffset = 0.42f;

        private readonly int[] mainOf;
        private readonly Vector2[] branchStart;

        private SitePipePlan(FactoryWorldLayout layout, SitePipeMain[] mains, int[] mainOf, Vector2[] branchStart)
        {
            Layout = layout;
            Mains = mains;
            this.mainOf = mainOf;
            this.branchStart = branchStart;
            Depot = layout.PlateCentreAt(layout.DepotCell);
        }

        public FactoryWorldLayout Layout { get; }
        public IReadOnlyList<SitePipeMain> Mains { get; }

        /// <summary>The plate centre of the depot, where every main line ends (under the depot model).</summary>
        public Vector2 Depot { get; }

        public int LocationCount => mainOf.Length;

        /// <summary>The main line a location feeds.</summary>
        public int MainOf(int location) => mainOf[location];

        /// <summary>Where the branch of a location starts (under its machine). It runs straight to the main line.</summary>
        public Vector2 BranchStart(int location) => branchStart[location];

        public static SitePipePlan Build(FactoryWorldLayout layout)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            var rows = new List<float>();
            for (var i = 0; i < layout.LocationCount; i++)
            {
                var y = layout.PlateCentreOf(new BuildingLocationId(i)).y;
                if (!rows.Exists(row => Mathf.Abs(row - y) < 1e-3f))
                {
                    rows.Add(y);
                }
            }

            rows.Sort((a, b) => b.CompareTo(a)); // the back row first
            var depot = layout.PlateCentreAt(layout.DepotCell);
            var centreX = 0f;
            for (var i = 0; i < layout.LocationCount; i++)
            {
                centreX += layout.PlateCentreOf(new BuildingLocationId(i)).x / layout.LocationCount;
            }

            var outward = depot.x >= centreX ? 1f : -1f;
            var mains = new SitePipeMain[(rows.Count + RowsPerMain - 1) / RowsPerMain];
            for (var m = 0; m < mains.Length; m++)
            {
                // The line from the back turns down farthest from the machines, so the lines in front of it stay inside its corner.
                var turn = depot.x + outward * TurnSpacing * (mains.Length - 1 - 2 * m);
                mains[m] = new SitePipeMain(rows[m * RowsPerMain] - MainBelowRow, turn);
            }

            var mainOf = new int[layout.LocationCount];
            var starts = new Vector2[layout.LocationCount];
            for (var i = 0; i < mainOf.Length; i++)
            {
                var centre = layout.PlateCentreOf(new BuildingLocationId(i));
                var row = rows.FindIndex(y => Mathf.Abs(y - centre.y) < 1e-3f);
                mainOf[i] = row / RowsPerMain;
                starts[i] = new Vector2(centre.x + (row % RowsPerMain == 0 ? -BranchOffset : BranchOffset), centre.y);
            }

            return new SitePipePlan(layout, mains, mainOf, starts);
        }
    }
}
