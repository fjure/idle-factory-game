using UnityEngine;
using UnityEngine.Rendering;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// Draws all steam, glow and dust of the 3D machines as one mesh of soft round quads: one renderer, one material, one draw. The adapter writes the quads of a frame between <see cref="Begin"/> and <see cref="End"/>. The
    /// arrays have a fixed size, so a frame allocates nothing; what does not fit is left out.
    /// </summary>
    public sealed class F007VapourView : MonoBehaviour
    {
        /// <summary>Enough for twelve Smelters at full steam and four machines that reach their next stage in the same moment.</summary>
        public const int MaxQuads = 128;

        // Above the floor and the pads, below every sign, frame and marker of the overlay layer.
        private const int OrderBelowSigns = -100;

        private readonly Vector3[] positions = new Vector3[MaxQuads * 4];
        private readonly Color[] colours = new Color[MaxQuads * 4];
        private Mesh mesh;
        private MeshRenderer meshRenderer;
        private int count;

        /// <summary>The quads drawn now.</summary>
        public int Shown { get; private set; }

        public Renderer Renderer => meshRenderer;

        /// <summary>The centre of a drawn quad and its colour, for the tests.</summary>
        public Vector3 CentreOf(int quad) => (positions[quad * 4] + positions[quad * 4 + 2]) * 0.5f;

        public Color ColourOf(int quad) => colours[quad * 4];

        public void Configure(Material material)
        {
            if (mesh == null)
            {
                mesh = new Mesh { name = "Steam and glow" };
                mesh.MarkDynamic();
                var corners = new Vector2[MaxQuads * 4];
                var triangles = new ushort[MaxQuads * 6];
                for (var i = 0; i < MaxQuads; i++)
                {
                    var v = i * 4;
                    corners[v] = new Vector2(-1f, -1f);
                    corners[v + 1] = new Vector2(-1f, 1f);
                    corners[v + 2] = new Vector2(1f, 1f);
                    corners[v + 3] = new Vector2(1f, -1f);
                    var t = i * 6;
                    triangles[t] = (ushort)v;
                    triangles[t + 1] = (ushort)(v + 1);
                    triangles[t + 2] = (ushort)(v + 2);
                    triangles[t + 3] = (ushort)v;
                    triangles[t + 4] = (ushort)(v + 2);
                    triangles[t + 5] = (ushort)(v + 3);
                }

                mesh.SetVertices(positions);
                mesh.SetUVs(0, corners);
                mesh.SetIndices(triangles, MeshTopology.Triangles, 0, false);
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200f); // the quads move every frame; the site is always in view
                gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                meshRenderer = gameObject.AddComponent<MeshRenderer>();
                meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
                meshRenderer.receiveShadows = false;
                meshRenderer.sortingLayerName = SlotGridView.OverlaySortingLayer;
                meshRenderer.sortingOrder = OrderBelowSigns;
                meshRenderer.enabled = false;
            }

            meshRenderer.sharedMaterial = material;
        }

        public void Begin() => count = 0;

        /// <summary>Adds one round quad. <paramref name="premultiplied"/> with alpha covers what is behind it; with alpha 0 it only adds light.</summary>
        public void Add(Vector3 centre, float radius, Color premultiplied)
        {
            if (count >= MaxQuads)
            {
                return;
            }

            var v = count++ * 4;
            positions[v] = new Vector3(centre.x - radius, centre.y - radius, centre.z);
            positions[v + 1] = new Vector3(centre.x - radius, centre.y + radius, centre.z);
            positions[v + 2] = new Vector3(centre.x + radius, centre.y + radius, centre.z);
            positions[v + 3] = new Vector3(centre.x + radius, centre.y - radius, centre.z);
            colours[v] = colours[v + 1] = colours[v + 2] = colours[v + 3] = premultiplied;
        }

        public void End()
        {
            if (count == 0 && Shown == 0)
            {
                return;
            }

            Shown = count;
            meshRenderer.enabled = count > 0;
            if (count > 0)
            {
                const MeshUpdateFlags Unchecked = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
                mesh.SetVertices(positions, 0, positions.Length, Unchecked);
                mesh.SetColors(colours, 0, colours.Length, Unchecked);
                mesh.SetSubMesh(0, new SubMeshDescriptor(0, count * 6) { vertexCount = count * 4 }, Unchecked);
            }
        }

        private void OnDestroy()
        {
            if (mesh != null)
            {
                Destroy(mesh);
            }
        }
    }
}
