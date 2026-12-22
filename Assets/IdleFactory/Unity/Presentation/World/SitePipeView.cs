using System.Collections.Generic;
using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// Draws the main lines of a <see cref="SitePipePlan"/> as one low mesh on the floor: bundled copper pipes in a shallow channel, with clamps, and one branch per occupied location. The mesh is rebuilt only when the
    /// occupancy or the layout changes; it has no collider and never animates.
    /// </summary>
    public sealed class SitePipeView : MonoBehaviour
    {
        /// <summary>The pipes of one bundle.</summary>
        public const int PipesPerMain = 3;

        private const float PipeRadius = 0.085f;
        private const float PipeSpacing = 0.21f;
        private const float BranchRadius = 0.075f;
        private const float ChannelMargin = 0.16f;
        private const float CornerRadius = 0.7f;
        private const int CornerSteps = 6;
        private const int Sides = 5;
        private const float FloorDepth = -0.02f;
        private const float PipeDepth = -0.06f;
        private const float ClampSpacing = 1.4583334f;

        // The colours are the texels of the pipe palette (F007R3BlobPrefabBuilder.PipePalette): its first four in the lower half, the next four (1 and up) in the upper half.
        private const float Copper = 0.125f, Bronze = 0.375f, Steel = 0.625f, Channel = 0.875f, Paint = 1.125f;

        // The painted lane of the yard in front of the machines: two worn lines, dashes between them and a hatched bay in front of the depot.
        private const float LaneFromFront = 2.5f;
        private const float LaneWidth = 1.7f;
        private const float LaneLine = 0.1f;
        private const float PaintDepth = -0.01f;

        private readonly List<Vector3> vertices = new List<Vector3>(2048);
        private readonly List<Vector3> normals = new List<Vector3>(2048);
        private readonly List<Vector2> uvs = new List<Vector2>(2048);
        private readonly List<int> triangles = new List<int>(8192);
        private readonly List<Vector2> path = new List<Vector2>(16);
        private readonly List<Vector2> sides = new List<Vector2>(16);
        private MeshRenderer meshRenderer;
        private Mesh mesh;
        private SitePipePlan plan;
        private Vector3 floorUp = Vector3.back;
        private Vector3 floorDepth = Vector3.up;

        public SitePipePlan Plan => plan;
        public int ShownBranches { get; private set; }
        public int ShownMains { get; private set; }
        public Renderer Renderer => meshRenderer;

        /// <param name="elevationDegrees">The view elevation of the machines, so the light falls on the pipes as on the machines.</param>
        public void Configure(Material material, float elevationDegrees)
        {
            if (mesh == null)
            {
                mesh = new Mesh { name = "Production lines" };
                mesh.MarkDynamic();
                gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                meshRenderer = gameObject.AddComponent<MeshRenderer>();
                meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                meshRenderer.receiveShadows = false;
            }

            meshRenderer.sharedMaterial = material;
            var e = elevationDegrees * Mathf.Deg2Rad;
            floorUp = new Vector3(0f, Mathf.Cos(e), -Mathf.Sin(e));
            floorDepth = new Vector3(0f, Mathf.Sin(e), Mathf.Cos(e));
        }

        /// <summary>Shows the lines of the occupied locations; no occupied location shows no line at all. The painted lane of the yard lies on <paramref name="floor"/> in every state.</summary>
        public void Show(SitePipePlan newPlan, System.Func<int, bool> occupied, Rect floor = default)
        {
            plan = newPlan;
            vertices.Clear();
            normals.Clear();
            uvs.Clear();
            triangles.Clear();
            ShownBranches = 0;
            ShownMains = 0;
            if (floor.width > 0f)
            {
                AddLane(floor);
            }

            for (var m = 0; m < plan.Mains.Count; m++)
            {
                AddMain(m, occupied);
            }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            meshRenderer.enabled = triangles.Count > 0;
        }

        public void Hide()
        {
            plan = null;
            ShownBranches = 0;
            ShownMains = 0;
            if (meshRenderer != null)
            {
                meshRenderer.enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (mesh != null)
            {
                Destroy(mesh);
            }
        }

        private void AddLane(Rect floor)
        {
            const float Inset = 0.5f;
            var low = floor.yMin + LaneFromFront;
            var high = low + LaneWidth;
            var bay = plan.Depot.x;
            const float BayHalf = 1.15f;
            foreach (var y in new[] { low, high })
            {
                AddPaint(new Vector2(floor.xMin + Inset, y), new Vector2(bay - BayHalf, y));
                AddPaint(new Vector2(bay + BayHalf, y), new Vector2(floor.xMax - Inset, y));
            }

            for (var x = floor.xMin + Inset + 0.5f; x + 0.9f < bay - BayHalf; x += 1.8f)
            {
                AddPaint(new Vector2(x, (low + high) * 0.5f), new Vector2(x + 0.9f, (low + high) * 0.5f));
            }

            // The bay: a frame with slanted strokes.
            AddPaint(new Vector2(bay - BayHalf, low), new Vector2(bay - BayHalf, high));
            AddPaint(new Vector2(bay + BayHalf, low), new Vector2(bay + BayHalf, high));
            AddPaint(new Vector2(bay - BayHalf, low), new Vector2(bay + BayHalf, low));
            AddPaint(new Vector2(bay - BayHalf, high), new Vector2(bay + BayHalf, high));
            for (var i = 0; i < 3; i++)
            {
                var x = bay - BayHalf + 0.3f + i * 0.55f;
                AddPaint(new Vector2(x, low + 0.35f), new Vector2(x + 0.75f, high - 0.35f));
            }
        }

        private void AddPaint(Vector2 from, Vector2 to)
        {
            if ((to - from).sqrMagnitude < 1e-4f || (Mathf.Abs(to.y - from.y) < 1e-4f && to.x < from.x))
            {
                return;
            }

            var along = (to - from).normalized * LaneLine * 0.5f;
            var across = Across(along);
            var first = vertices.Count;
            AddVertex(from - along - across, PaintDepth, floorUp, Paint);
            AddVertex(to + along - across, PaintDepth, floorUp, Paint);
            AddVertex(to + along + across, PaintDepth, floorUp, Paint);
            AddVertex(from - along + across, PaintDepth, floorUp, Paint);
            AddQuad(first, first + 1, first + 2, first + 3);
        }

        private void AddMain(int m, System.Func<int, bool> occupied)
        {
            var main = plan.Mains[m];
            var far = main.TurnX;
            var count = 0;
            for (var i = 0; i < plan.LocationCount; i++)
            {
                if (plan.MainOf(i) == m && occupied(i))
                {
                    var x = plan.BranchStart(i).x;
                    far = count == 0 || Mathf.Abs(x - main.TurnX) > Mathf.Abs(far - main.TurnX) ? x : far;
                    count++;
                }
            }

            if (count == 0)
            {
                return;
            }

            ShownMains++;
            ShownBranches += count;
            var toDepot = Mathf.Sign(main.TurnX - far);
            var start = new Vector2(far - toDepot * 0.3f, main.Y);
            var corner = new Vector2(main.TurnX, main.Y);
            var end = new Vector2(main.TurnX, plan.Depot.y);
            BuildPath(start, corner, end);
            var half = PipeSpacing * (PipesPerMain - 1) * 0.5f;
            AddStrip(half + ChannelMargin);
            for (var pipe = 0; pipe < PipesPerMain; pipe++)
            {
                AddTube((pipe - (PipesPerMain - 1) * 0.5f) * PipeSpacing, PipeRadius, pipe == 1 ? Bronze : Copper);
            }

            for (var x = ClampSpacing * 0.5f; x < Mathf.Abs(corner.x - start.x) - CornerRadius; x += ClampSpacing)
            {
                AddClamp(start + new Vector2(toDepot * x, 0f), Vector2.up, half + 0.13f);
            }

            var down = Mathf.Sign(end.y - corner.y);
            for (var y = CornerRadius + 0.5f; y < Mathf.Abs(end.y - corner.y) - 1.2f; y += ClampSpacing)
            {
                AddClamp(corner + new Vector2(0f, down * y), Vector2.right, half + 0.13f);
            }

            for (var i = 0; i < plan.LocationCount; i++)
            {
                if (plan.MainOf(i) != m || !occupied(i))
                {
                    continue;
                }

                var from = plan.BranchStart(i);
                var side = Mathf.Sign(from.y - main.Y);
                path.Clear();
                sides.Clear();
                path.Add(from);
                path.Add(new Vector2(from.x, main.Y + side * half));
                sides.Add(Vector2.right);
                sides.Add(Vector2.right);
                AddStrip(BranchRadius + 0.09f);
                AddTube(0f, BranchRadius, Copper);
                AddClamp(new Vector2(from.x, main.Y + side * half), Vector2.right, 0.15f);
            }
        }

        // The centre line with a rounded corner; sides holds the direction across the line at each point.
        private void BuildPath(Vector2 start, Vector2 corner, Vector2 end)
        {
            path.Clear();
            sides.Clear();
            var a = (corner - start).normalized;
            var b = (end - corner).normalized;
            path.Add(start);
            sides.Add(Across(a));
            var centre = corner - a * CornerRadius + b * CornerRadius;
            for (var i = 0; i <= CornerSteps; i++)
            {
                var t = i / (float)CornerSteps * Mathf.PI * 0.5f;
                path.Add(centre - b * (Mathf.Cos(t) * CornerRadius) + a * (Mathf.Sin(t) * CornerRadius));
                sides.Add(Across(a * Mathf.Cos(t) + b * Mathf.Sin(t)));
            }

            path.Add(end);
            sides.Add(Across(b));
        }

        private static Vector2 Across(Vector2 along) => new Vector2(-along.y, along.x);

        // A direction on the floor in the space the machines are lit in: right stays right, "up the screen" is away from the viewer along the floor.
        private Vector3 OnFloor(Vector2 direction) => Vector3.right * direction.x + floorDepth * direction.y;

        private void AddStrip(float halfWidth)
        {
            var first = vertices.Count;
            for (var i = 0; i < path.Count; i++)
            {
                AddVertex(path[i] - sides[i] * halfWidth, FloorDepth, floorUp, Channel);
                AddVertex(path[i] + sides[i] * halfWidth, FloorDepth, floorUp, Channel);
                if (i > 0)
                {
                    AddQuad(first + i * 2 - 2, first + i * 2 - 1, first + i * 2 + 1, first + i * 2);
                }
            }
        }

        private void AddTube(float offset, float radius, float colour)
        {
            var first = vertices.Count;
            for (var i = 0; i < path.Count; i++)
            {
                for (var s = 0; s < Sides; s++)
                {
                    var angle = (s / (float)(Sides - 1) - 0.5f) * Mathf.PI;
                    var across = Mathf.Sin(angle);
                    var up = Mathf.Cos(angle);
                    AddVertex(path[i] + sides[i] * (offset + across * radius), PipeDepth - up * radius, OnFloor(sides[i]) * across + floorUp * up, colour);
                    if (i > 0 && s > 0)
                    {
                        var v = first + i * Sides + s;
                        AddQuad(v - Sides - 1, v - Sides, v, v - 1);
                    }
                }
            }
        }

        private void AddClamp(Vector2 centre, Vector2 across, float halfLength)
        {
            const float HalfWidth = 0.05f;
            var along = new Vector2(across.y, across.x) * HalfWidth;
            var first = vertices.Count;
            const float Depth = PipeDepth - PipeRadius - 0.02f;
            AddVertex(centre - across * halfLength - along, Depth, floorUp, Steel);
            AddVertex(centre + across * halfLength - along, Depth, floorUp, Steel);
            AddVertex(centre + across * halfLength + along, Depth, floorUp, Steel);
            AddVertex(centre - across * halfLength + along, Depth, floorUp, Steel);
            AddQuad(first, first + 1, first + 2, first + 3);
        }

        private void AddVertex(Vector2 position, float z, Vector3 normal, float colour)
        {
            vertices.Add(new Vector3(position.x, position.y, z));
            normals.Add(normal.normalized);
            uvs.Add(colour < 1f ? new Vector2(colour, 0.25f) : new Vector2(colour - 1f, 0.75f));
        }

        // Every face of the lines looks at the camera (which looks along +z), whichever way round its corners were given.
        private void AddQuad(int a, int b, int c, int d)
        {
            var ab = vertices[b] - vertices[a];
            var ac = vertices[c] - vertices[a];
            if (ab.x * ac.y - ab.y * ac.x > 0f)
            {
                (b, d) = (d, b);
            }

            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
            triangles.Add(a);
            triangles.Add(c);
            triangles.Add(d);
        }
    }
}
