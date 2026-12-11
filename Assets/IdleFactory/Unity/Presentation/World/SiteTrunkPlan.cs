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
    /// How a trunk is routed (all runs are axis aligned; R1 review remediation: no bus, no run under another machine's plate):
    /// <list type="number">
    /// <item><description><b>Stub.</b> From the plate centre straight out of the plate into a row gap (channel). The plate hides the first part, so the line emerges from under its own machine.</description></item>
    /// <item><description><b>Lane.</b> Along its own lane in that gap towards the depot. The lanes of a gap are spread over the whole gap (up to <see cref="MaxLaneSpacing"/> apart), and every location chooses the gap above or below its
    /// row so that the fullest gap holds as few lanes as possible (4, 4 and 4 for the shipped 12). Horizontal runs lie in row gaps only: never beside the kerb, rail, drain, back wall, conduit or walkway (<see cref="MinParallelClearance"/>),
    /// and never over the plate of another location.</description></item>
    /// <item><description><b>Entry.</b> A lane at the height of the depot housing runs straight in from the side and ends under the mesh at its own height. Every other lane comes down at a port of its own on the top of the housing; the
    /// ports spread over <see cref="PortMinU"/> to <see cref="PortMaxU"/> in the order of the lane heights, which keeps the whole set cross-free.</description></item>
    /// </list>
    /// Inside a gap the trunks of the row below take the lower lanes and those of the row above the upper lanes; the nearer a machine is to the depot, the nearer its lane is to its own plate, so a stub never crosses another lane.
    /// </para>
    /// <para>
    /// The trace test (FR-024, SC-007) is answered by <see cref="CanTrace"/> from the geometry: two locations connect only if their trunks touch outside the depot, or a trunk passes under the plate of another location. For the
    /// shipped layouts the answer is no for every pair.
    /// </para>
    /// </summary>
    public sealed class SiteTrunkPlan
    {
        /// <summary>The strip is drawn this much thicker than its 6 line rows (R1 review: the line was too thin to read at the phone fit scale); the view scales the strip's height by it.</summary>
        public const float LineScale = 1.5f;

        /// <summary>The line thickness in world units: 6 of the 8 strip rows at 96 PPU times <see cref="LineScale"/>.</summary>
        public const float LineThickness = 6f / 96f * LineScale;

        /// <summary>Half of the C slot plate canvas (240 x 136 at 96 PPU) in world units: the plate is what hides the stub.</summary>
        public const float PlateHalfWidth = 120f / 96f;

        public const float PlateHalfHeight = 68f / 96f;

        /// <summary>The free space kept between a lane band and the plate above or below it.</summary>
        public const float LaneMargin = 0.08f;

        /// <summary>The widest gap between two lanes. A channel with few trunks spreads them over its whole band up to this gap; a full channel (4 trunks of the shipped 12) keeps about 0.22.</summary>
        public const float MaxLaneSpacing = 0.3f;

        /// <summary>Lanes whose height above the depot anchor lies in 0 to this value enter the depot housing from the side (the housing is about 1.5 tall); higher lanes come down onto its top.</summary>
        public const float SideEntryMaxHeight = 1.35f;

        /// <summary>Where a side entry ends, measured from the depot anchor towards the lattice (negative): inside the housing, under the depot mesh.</summary>
        public const float SideEndU = -0.9f;

        /// <summary>The range over which the top (and bottom) entries spread, measured from the depot anchor away from the lattice. It starts right of <see cref="SideEndU"/> so no port run meets a side lane, and ends clear of the side kerb.</summary>
        public const float PortMinU = -0.7f;

        public const float PortMaxU = 0.85f;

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

        /// <summary>
        /// The smallest gap between two parallel runs of different trunks that lie side by side (their ranges overlap), measured between line centres in world units. At the phone fit scale (about 72 pixels per unit) 0.2 is
        /// 14 px; at 640 x 360 (about 28 pixels per unit) 5.6 px. <see cref="float.MaxValue"/> when no two runs are parallel and overlapping.
        /// </summary>
        public float MinParallelSpacing()
        {
            var best = float.MaxValue;
            for (var a = 0; a < trunks.Length; a++)
            {
                for (var b = a + 1; b < trunks.Length; b++)
                {
                    for (var i = 0; i < trunks[a].SegmentCount; i++)
                    {
                        for (var j = 0; j < trunks[b].SegmentCount; j++)
                        {
                            if (trunks[a].IsHorizontal(i) != trunks[b].IsHorizontal(j))
                            {
                                continue;
                            }

                            var h = trunks[a].IsHorizontal(i);
                            var p0 = trunks[a].SegmentStart(i);
                            var p1 = trunks[a].SegmentEnd(i);
                            var q0 = trunks[b].SegmentStart(j);
                            var q1 = trunks[b].SegmentEnd(j);
                            var aLo = h ? Mathf.Min(p0.x, p1.x) : Mathf.Min(p0.y, p1.y);
                            var aHi = h ? Mathf.Max(p0.x, p1.x) : Mathf.Max(p0.y, p1.y);
                            var bLo = h ? Mathf.Min(q0.x, q1.x) : Mathf.Min(q0.y, q1.y);
                            var bHi = h ? Mathf.Max(q0.x, q1.x) : Mathf.Max(q0.y, q1.y);
                            if (aHi - aLo < 1e-4f || bHi - bLo < 1e-4f || aHi <= bLo || bHi <= aLo)
                            {
                                continue;
                            }

                            best = Mathf.Min(best, Mathf.Abs(h ? p0.y - q0.y : p0.x - q0.x));
                        }
                    }
                }
            }

            return best;
        }

        /// <summary>True when no run of the trunk of <paramref name="location"/> crosses the plate of another location (a run under another machine would read as a line to it).</summary>
        public bool AvoidsOtherPlates(int location)
        {
            for (var other = 0; other < trunks.Length; other++)
            {
                if (other != location && TrunkCrosses(trunks[location], PlateRectOf(other), LineThickness * 0.5f))
                {
                    return false;
                }
            }

            return true;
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

            // The channel of every location: the front row uses the gap above it, the back row the gap below it, the rows between choose, location by location, so that the fullest gap holds as few lanes as possible
            // (fewer lanes per gap means a wider gap between them; the shipped 12 locations give 4, 4 and 4).
            var rowOf = new int[count];
            for (var i = 0; i < count; i++)
            {
                rowOf[i] = layout.CellOf(new BuildingLocationId(i)).y;
            }

            var channelOf = ChooseChannels(rowOf, rows);
            var laneY = new float[count];
            var laneOf = new int[count];

            // Lanes per channel, bottom to top: the trunks of the row below the gap (nearest to the depot first), then those of the row above it (farthest first).
            for (var k = 0; k < channels; k++)
            {
                var ordered = new List<int>();
                var fromBelow = new List<int>();
                var fromAbove = new List<int>();
                for (var i = 0; i < count; i++)
                {
                    if (channelOf[i] != k)
                    {
                        continue;
                    }

                    (rowOf[i] <= k ? fromBelow : fromAbove).Add(i);
                }

                fromBelow.Sort((a, b) => DepotReach(b, side).CompareTo(DepotReach(a, side)));
                fromAbove.Sort((a, b) => DepotReach(a, side).CompareTo(DepotReach(b, side)));
                ordered.AddRange(fromBelow);
                ordered.AddRange(fromAbove);
                var n = ordered.Count;
                var spacing = n > 1 ? Mathf.Min(MaxLaneSpacing, (bandHigh[k] - bandLow[k]) / (n - 1)) : 0f;
                var mid = 0.5f * (bandLow[k] + bandHigh[k]);
                for (var j = 0; j < n; j++)
                {
                    laneY[ordered[j]] = mid + (j - 0.5f * (n - 1)) * spacing;
                    laneOf[ordered[j]] = j;
                }
            }

            // Entries into the depot housing. A lane at the height of the housing runs straight in from the side and ends under the mesh at its own height, so it needs no port run at all. Every other lane
            // comes down (or up) at a port of its own on the top (bottom) of the housing: the ports spread over PortMinU..PortMaxU in the order of the lane heights (a higher lane gets the port further out),
            // so no port run meets the lane of another trunk and no two trunks share a run.
            var isSide = new bool[count];
            var above2 = new List<int>();
            var below2 = new List<int>();
            for (var i = 0; i < count; i++)
            {
                var height = laneY[i] - anchor.y;
                if (height >= 0.1f && height <= SideEntryMaxHeight)
                {
                    isSide[i] = true;
                }
                else
                {
                    (height > SideEntryMaxHeight ? above2 : below2).Add(i);
                }
            }

            above2.Sort((a, b) => laneY[a].CompareTo(laneY[b]));
            below2.Sort((a, b) => laneY[b].CompareTo(laneY[a]));
            above2.AddRange(below2);
            var portU = new float[count];
            for (var slot = 0; slot < above2.Count; slot++)
            {
                portU[above2[slot]] = above2.Count > 1 ? PortMinU + slot * (PortMaxU - PortMinU) / (above2.Count - 1) : 0.5f * (PortMinU + PortMaxU);
            }

            trunks = new SiteTrunk[count];
            for (var i = 0; i < count; i++)
            {
                var plate = layout.PlateCentreOf(new BuildingLocationId(i));
                var points = new List<Vector2> { plate, new Vector2(plate.x, laneY[i]) };
                if (isSide[i])
                {
                    points.Add(new Vector2(anchor.x + side * SideEndU, laneY[i]));
                }
                else
                {
                    var portX = anchor.x + side * portU[i];
                    points.Add(new Vector2(portX, laneY[i]));
                    points.Add(new Vector2(portX, endY));
                }

                trunks[i] = new SiteTrunk(i, channelOf[i], laneOf[i], points.ToArray());
            }

            BuildComponents();
        }

        // The channel of every location. Row 0 can only use the gap above it, the top row only the gap below it; a location of a row in between uses either. The assignment minimises the fullest gap, then the
        // spread of the loads, then prefers the gap above (so the same layout always gives the same trunks). The flexible locations of the shipped layouts number 6 or 4, so all combinations are tried.
        private static int[] ChooseChannels(int[] rowOf, int rows)
        {
            var count = rowOf.Length;
            var channels = rows - 1;
            var result = new int[count];
            var flexible = new List<int>();
            for (var i = 0; i < count; i++)
            {
                var row = rowOf[i];
                if (row == 0)
                {
                    result[i] = 0;
                }
                else if (row == rows - 1)
                {
                    result[i] = channels - 1;
                }
                else
                {
                    flexible.Add(i);
                    result[i] = row;
                }
            }

            if (flexible.Count > 16)
            {
                return result;
            }

            var best = (int[])result.Clone();
            var bestMax = int.MaxValue;
            var bestSpread = int.MaxValue;
            var bestBelow = int.MaxValue;
            var load = new int[channels];
            for (var mask = 0; mask < 1 << flexible.Count; mask++)
            {
                Array.Clear(load, 0, channels);
                var below = 0;
                for (var i = 0; i < count; i++)
                {
                    load[result[i]] += rowOf[i] == 0 || rowOf[i] == rows - 1 ? 1 : 0;
                }

                for (var f = 0; f < flexible.Count; f++)
                {
                    var i = flexible[f];
                    var useBelow = (mask >> f & 1) == 1;
                    load[useBelow ? rowOf[i] - 1 : rowOf[i]]++;
                    below += useBelow ? 1 : 0;
                }

                var max = 0;
                var spread = 0;
                foreach (var l in load)
                {
                    max = Mathf.Max(max, l);
                    spread += l * l;
                }

                if (max < bestMax || (max == bestMax && (spread < bestSpread || (spread == bestSpread && below < bestBelow))))
                {
                    bestMax = max;
                    bestSpread = spread;
                    bestBelow = below;
                    for (var f = 0; f < flexible.Count; f++)
                    {
                        best[flexible[f]] = (mask >> f & 1) == 1 ? rowOf[flexible[f]] - 1 : rowOf[flexible[f]];
                    }
                }
            }

            return best;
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
