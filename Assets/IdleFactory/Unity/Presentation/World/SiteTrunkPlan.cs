using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>The overlay art of look C that is placed per location, not per site (T658): the trunk strip and the build-here mark. Both live in the marks family of the C pipeline manifests.</summary>
    public static class SiteOverlayArt
    {
        public const string TrunkKey = "F007-C-TRUNK";
        public const string BuildHereKey = "F007-C-BUILD-HERE";
        private const int Ppu = 96;

        /// <summary>One uniform strip, 32 x 8 px at 96 PPU (0.0625 world units of line). The view stretches it per segment and turns it for the vertical runs.</summary>
        public static readonly SiteArt Trunk = new SiteArt(SiteElementKind.Trunk, TrunkKey, 32, 8, 0.5f, 0.5f,
            "Carries a machine's output along one line to the depot (one line per machine, drawn under the machines)",
            "No: one line per machine that ends at the depot; no line meets another machine or another line before the depot", Ppu);

        /// <summary>The mark of an empty unlocked location on the 240 x 136 plate canvas: a dashed outline with a plus sign.</summary>
        public static readonly SiteArt BuildHere = new SiteArt(SiteElementKind.BuildHere, BuildHereKey, 240, 136, 0.5f, 0.5f, null, null, Ppu);
    }

    /// <summary>One trunk: the static polyline from the plate centre of a location to the inside of the depot. Axis aligned, three segments (stub, lane, port).</summary>
    public sealed class SiteTrunk
    {
        public SiteTrunk(int location, int channel, int lane, Vector2[] points)
        {
            Location = location;
            Channel = channel;
            Lane = lane;
            Points = points;
        }

        public int Location { get; }

        /// <summary>The row gap the horizontal run lies in (0 is the gap between the front row and the next).</summary>
        public int Channel { get; }

        /// <summary>The lane in the channel, counted from the bottom.</summary>
        public int Lane { get; }

        public IReadOnlyList<Vector2> Points { get; }

        public int SegmentCount => Points.Count - 1;

        public Vector2 Start => Points[0];

        public Vector2 End => Points[Points.Count - 1];

        public Vector2 SegmentStart(int index) => Points[index];

        public Vector2 SegmentEnd(int index) => Points[index + 1];

        public bool IsHorizontal(int index) => Mathf.Abs(Points[index].y - Points[index + 1].y) < 1e-4f;
    }

    /// <summary>
    /// The trunks of look C (T658, FR-023, FR-024, OD-2, W-01, direction decision condition 4): one static trunk for every location, from under its machine to the depot, as pure data derived from
    /// the layout. The view shows the trunk of an occupied location only; the plan itself never depends on occupancy, so nothing moves when a machine is built.
    /// <para>
    /// How a trunk is routed (all runs are axis aligned):
    /// <list type="number">
    /// <item><description><b>Stub.</b> From the plate centre straight out of the plate into the row gap (channel) its row uses. The plate hides the first part, so the line emerges from under the machine.</description></item>
    /// <item><description><b>Lane.</b> Along its own lane in that channel towards the depot. Every trunk has a lane of its own, spaced <see cref="LaneSpacing"/> at most, so no two trunks share a run. Row gaps are the only place a
    /// horizontal run lies: never beside the front kerb, the rail, the drain, the back wall, the conduit or the walkway (<see cref="MinParallelClearance"/>), so no trunk runs parallel to a cosmetic run.</description></item>
    /// <item><description><b>Port.</b> At its own x inside the depot margin column straight to a point inside the depot. Ports are spread over <c>2 * <see cref="PortHalfSpan"/></c> in the order of the lanes, which makes the
    /// whole set cross-free: a higher lane always gets a port further out, so a port run never meets the lane of another trunk.</description></item>
    /// </list>
    /// A row uses the channel above it or below it, whichever holds fewer lanes so far (the front row can only use the channel above, the back row only the one below). Inside a channel the trunks of the row below it take
    /// the lower lanes and the trunks of the row above it the upper lanes; the nearer a machine is to the depot, the nearer its lane is to its own plate, so a stub never crosses another lane.
    /// </para>
    /// <para>
    /// The trace test (FR-024, SC-007) is answered by <see cref="CanTrace"/> from the geometry: two locations connect only if their trunks touch outside the depot, or a trunk passes under the plate of another location. For the
    /// shipped layouts the answer is no for every pair.
    /// </para>
    /// </summary>
    public sealed class SiteTrunkPlan
    {
        /// <summary>The line thickness in world units (6 of the 8 strip rows at 96 PPU).</summary>
        public const float LineThickness = 6f / 96f;

        /// <summary>Half of the C slot plate canvas (240 x 136 at 96 PPU) in world units: the plate is what hides the stub.</summary>
        public const float PlateHalfWidth = 120f / 96f;

        public const float PlateHalfHeight = 68f / 96f;

        /// <summary>The free space kept between a lane band and the plate above or below it.</summary>
        public const float LaneMargin = 0.07f;

        public const float LaneSpacing = 0.12f;

        /// <summary>Half the width over which the ports spread in the depot column.</summary>
        public const float PortHalfSpan = 0.9f;

        /// <summary>How far above the depot anchor a trunk ends: inside the depot, under the depot mesh.</summary>
        public const float DockInside = 0.5f;

        /// <summary>The smallest gap between a trunk run and a parallel cosmetic run of the site (kerb, rail, drain, wall, conduit, walkway) in world units.</summary>
        public const float MinParallelClearance = 0.4f;

        private static readonly SiteElementKind[] RunKinds =
        {
            SiteElementKind.KerbFront, SiteElementKind.KerbSide, SiteElementKind.KerbBack, SiteElementKind.WallBack, SiteElementKind.WallSide,
            SiteElementKind.Conduit, SiteElementKind.Walkway, SiteElementKind.Rail, SiteElementKind.Drain,
        };

        private readonly FactoryWorldLayout layout;
        private SiteTrunk[] trunks = Array.Empty<SiteTrunk>();
        private int[] component = Array.Empty<int>();

        private SiteTrunkPlan(FactoryWorldLayout layout) => this.layout = layout;

        public FactoryWorldLayout Layout => layout;

        /// <summary>One trunk per location, in location order. Empty for a layout with a single row (it has no row gap to carry one).</summary>
        public IReadOnlyList<SiteTrunk> Trunks => trunks;

        /// <summary>The world rectangle the trunks end in (the depot).</summary>
        public Rect DepotRect => layout.DepotRect;

        /// <summary>The plate rectangle of a location (the C plate canvas around the plate centre).</summary>
        public Rect PlateRectOf(int location)
        {
            var centre = layout.PlateCentreOf(new BuildingLocationId(location));
            return new Rect(centre.x - PlateHalfWidth, centre.y - PlateHalfHeight, 2f * PlateHalfWidth, 2f * PlateHalfHeight);
        }

        public static SiteTrunkPlan Build(FactoryWorldLayout layout)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            var plan = new SiteTrunkPlan(layout);
            plan.Fill();
            return plan;
        }

        /// <summary>
        /// The trace test of FR-024: can a line be followed from machine <paramref name="from"/> to machine <paramref name="to"/>? True only when the two trunks touch outside the depot (through any chain of trunks), or a trunk of
        /// one passes under the plate of the other. The depot is the one place where trunks end, so ending there does not connect two machines.
        /// </summary>
        public bool CanTrace(int from, int to)
        {
            if (from < 0 || to < 0 || from >= component.Length || to >= component.Length)
            {
                return false;
            }

            return from != to && component[from] == component[to];
        }

        /// <summary>The smallest gap between the runs of a trunk and the parallel cosmetic runs of the site plan; <see cref="float.MaxValue"/> when none is parallel and overlapping.</summary>
        public static float ParallelClearance(SiteTrunk trunk, SiteEnvironmentPlan site)
        {
            var best = float.MaxValue;
            for (var s = 0; s < trunk.SegmentCount; s++)
            {
                var a = trunk.SegmentStart(s);
                var b = trunk.SegmentEnd(s);
                var horizontal = trunk.IsHorizontal(s);
                foreach (var element in site.Elements)
                {
                    if (Array.IndexOf(RunKinds, element.Kind) < 0)
                    {
                        continue;
                    }

                    var rect = element.Rect;
                    var runHorizontal = rect.width >= rect.height;
                    if (runHorizontal != horizontal)
                    {
                        continue;
                    }

                    float lo, hi, rLo, rHi, line, cLo, cHi;
                    if (horizontal)
                    {
                        lo = Mathf.Min(a.x, b.x);
                        hi = Mathf.Max(a.x, b.x);
                        rLo = rect.xMin;
                        rHi = rect.xMax;
                        line = a.y;
                        cLo = rect.yMin;
                        cHi = rect.yMax;
                    }
                    else
                    {
                        lo = Mathf.Min(a.y, b.y);
                        hi = Mathf.Max(a.y, b.y);
                        rLo = rect.yMin;
                        rHi = rect.yMax;
                        line = a.x;
                        cLo = rect.xMin;
                        cHi = rect.xMax;
                    }

                    if (hi <= rLo || rHi <= lo)
                    {
                        continue;
                    }

                    var gap = line < cLo ? cLo - line : line > cHi ? line - cHi : 0f;
                    best = Mathf.Min(best, gap - LineThickness * 0.5f);
                }
            }

            return best;
        }

        private void Fill()
        {
            var count = layout.LocationCount;
            var rows = layout.RowCount;
            if (rows < 2)
            {
                component = new int[count];
                for (var i = 0; i < count; i++)
                {
                    component[i] = i;
                }

                return;
            }

            var depotRight = layout.DepotOnRight;
            var side = depotRight ? 1f : -1f;
            var anchor = layout.DepotAnchor;
            var endY = anchor.y + DockInside;

            // The lane band of every row gap: between the top of the plates below it and the bottom of the plates above it.
            var channels = rows - 1;
            var bandLow = new float[channels];
            var bandHigh = new float[channels];
            for (var k = 0; k < channels; k++)
            {
                bandLow[k] = layout.PlateCentreAt(new Vector2Int(0, k)).y + PlateHalfHeight + LaneMargin;
                bandHigh[k] = layout.PlateCentreAt(new Vector2Int(0, k + 1)).y - PlateHalfHeight - LaneMargin;
            }

            // The channel of every row: the front row uses the gap above it, the back row the gap below it, a row between uses the one that holds fewer trunks so far (the gap above on a tie).
            var inRow = new int[rows];
            for (var i = 0; i < count; i++)
            {
                inRow[layout.CellOf(new BuildingLocationId(i)).y]++;
            }

            var load = new int[channels];
            var channelOfRow = new int[rows];
            for (var r = 0; r < rows; r++)
            {
                var above = Mathf.Min(r, channels - 1);
                var below = Mathf.Max(r - 1, 0);
                var pick = r == 0 ? above : r == rows - 1 ? below : load[above] <= load[below] ? above : below;
                channelOfRow[r] = pick;
                load[pick] += inRow[r];
            }

            // Lanes per channel, bottom to top: the trunks of the row below the gap (nearest to the depot first), then those of the row above it (farthest first).
            var laneY = new float[count];
            var channelOf = new int[count];
            var laneOf = new int[count];
            for (var k = 0; k < channels; k++)
            {
                var ordered = new List<int>();
                var fromBelow = new List<int>();
                var fromAbove = new List<int>();
                for (var i = 0; i < count; i++)
                {
                    var cell = layout.CellOf(new BuildingLocationId(i));
                    if (channelOfRow[cell.y] != k)
                    {
                        continue;
                    }

                    (cell.y <= k ? fromBelow : fromAbove).Add(i);
                }

                fromBelow.Sort((a, b) => DepotReach(b, side).CompareTo(DepotReach(a, side)));
                fromAbove.Sort((a, b) => DepotReach(a, side).CompareTo(DepotReach(b, side)));
                ordered.AddRange(fromBelow);
                ordered.AddRange(fromAbove);
                var n = ordered.Count;
                var spacing = n > 1 ? Mathf.Min(LaneSpacing, (bandHigh[k] - bandLow[k]) / (n - 1)) : 0f;
                var mid = 0.5f * (bandLow[k] + bandHigh[k]);
                for (var j = 0; j < n; j++)
                {
                    laneY[ordered[j]] = mid + (j - 0.5f * (n - 1)) * spacing;
                    channelOf[ordered[j]] = k;
                    laneOf[ordered[j]] = j;
                }
            }

            // Ports: lanes above the dock end are ordered by height (a higher lane gets the port further out), lanes below it mirrored, so no port run meets the lane of another trunk.
            var above2 = new List<int>();
            var below2 = new List<int>();
            for (var i = 0; i < count; i++)
            {
                (laneY[i] >= endY ? above2 : below2).Add(i);
            }

            above2.Sort((a, b) => laneY[a].CompareTo(laneY[b]));
            below2.Sort((a, b) => laneY[b].CompareTo(laneY[a]));
            above2.AddRange(below2);
            var portU = new float[count];
            for (var slot = 0; slot < above2.Count; slot++)
            {
                portU[above2[slot]] = count > 1 ? -PortHalfSpan + slot * (2f * PortHalfSpan) / (count - 1) : 0f;
            }

            trunks = new SiteTrunk[count];
            for (var i = 0; i < count; i++)
            {
                var plate = layout.PlateCentreOf(new BuildingLocationId(i));
                var portX = anchor.x + side * portU[i];
                trunks[i] = new SiteTrunk(i, channelOf[i], laneOf[i], new[]
                {
                    plate,
                    new Vector2(plate.x, laneY[i]),
                    new Vector2(portX, laneY[i]),
                    new Vector2(portX, endY),
                });
            }

            BuildComponents();
        }

        // How far a location is along the way to the depot: larger is nearer.
        private float DepotReach(int location, float side) => side * layout.PlateCentreOf(new BuildingLocationId(location)).x;

        private void BuildComponents()
        {
            var count = trunks.Length;
            var parent = new int[count];
            for (var i = 0; i < count; i++)
            {
                parent[i] = i;
            }

            int Find(int x)
            {
                while (parent[x] != x)
                {
                    parent[x] = parent[parent[x]];
                    x = parent[x];
                }

                return x;
            }

            void Union(int a, int b) => parent[Find(a)] = Find(b);

            var depot = DepotRect;
            var half = LineThickness * 0.5f;
            for (var a = 0; a < count; a++)
            {
                for (var b = a + 1; b < count; b++)
                {
                    if (TrunksTouch(trunks[a], trunks[b], half, depot))
                    {
                        Union(a, b);
                    }
                }

                // A trunk that passes under the plate of another machine reaches that machine.
                for (var other = 0; other < count; other++)
                {
                    if (other != a && TrunkCrosses(trunks[a], PlateRectOf(other), half))
                    {
                        Union(a, other);
                    }
                }
            }

            component = new int[count];
            for (var i = 0; i < count; i++)
            {
                component[i] = Find(i);
            }
        }

        private static Rect SegmentRect(SiteTrunk trunk, int index, float half)
        {
            var a = trunk.SegmentStart(index);
            var b = trunk.SegmentEnd(index);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x) - half, Mathf.Min(a.y, b.y) - half, Mathf.Max(a.x, b.x) + half, Mathf.Max(a.y, b.y) + half);
        }

        private static bool TrunksTouch(SiteTrunk first, SiteTrunk second, float half, Rect depot)
        {
            for (var i = 0; i < first.SegmentCount; i++)
            {
                var ra = SegmentRect(first, i, half);
                for (var j = 0; j < second.SegmentCount; j++)
                {
                    var rb = SegmentRect(second, j, half);
                    var minX = Mathf.Max(ra.xMin, rb.xMin);
                    var maxX = Mathf.Min(ra.xMax, rb.xMax);
                    var minY = Mathf.Max(ra.yMin, rb.yMin);
                    var maxY = Mathf.Min(ra.yMax, rb.yMax);
                    if (minX > maxX || minY > maxY)
                    {
                        continue;
                    }

                    // Meeting inside the depot is the end of both lines, not a link between them.
                    if (!depot.Contains(new Vector2(0.5f * (minX + maxX), 0.5f * (minY + maxY))))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool TrunkCrosses(SiteTrunk trunk, Rect plate, float half)
        {
            for (var i = 0; i < trunk.SegmentCount; i++)
            {
                if (SegmentRect(trunk, i, half).Overlaps(plate))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
