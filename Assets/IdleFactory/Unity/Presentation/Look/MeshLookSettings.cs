using System;
using UnityEngine;

namespace IdleFactory.Unity.Presentation.Look
{
    /// <summary>
    /// The sort-order table of a look profile that draws meshes among sprites (F007 T626, C1 spike section 3 and finding F2, brief C section 8). The shipped sorting constants cannot give
    /// marker, effect, selection frame, state indicator in that order over every mesh (the shipped effects sit on the <c>Effects</c> layer, above <c>Overlay</c>), so the order is data of the
    /// profile: category-major, row-minor, every category advancing by <see cref="rowStride"/> per layout row. The bottom to top order is: floor (sprites at order 0 of their own layers),
    /// contact-shadow blob, mesh, attention marker, effect, selection frame, state indicator and upgrade marker. A 2D sprite that has to sit between two rows takes <see cref="InterleaveOrder"/>.
    /// A profile without a table (F006, A and B) keeps the shipped constants. The numbers are the C1 spike's (<c>C1SortTable</c>); a test keeps both copies equal.
    /// </summary>
    [Serializable]
    public sealed class SortOrderTable
    {
        public const string DefaultMeshLayer = "Default";
        public const string DefaultOverlayLayer = "Overlay";

        [SerializeField] private string meshLayer = DefaultMeshLayer;
        [SerializeField] private string overlayLayer = DefaultOverlayLayer;
        [SerializeField] private int blobOrder = -100;
        [SerializeField] private int meshOrderBase;
        [SerializeField] private int markerOrderBase = 1000;
        [SerializeField] private int effectOrderBase = 2000;
        [SerializeField] private int frameOrderBase = 3000;
        [SerializeField] private int indicatorOrderBase = 4000;
        [Min(2)] [SerializeField] private int rowStride = 8;

        /// <summary>The sorting layer of the blob and the meshes.</summary>
        public string MeshLayer => meshLayer;

        /// <summary>The one sorting layer of marker, effect, frame and indicator: the effect no longer sits on the <c>Effects</c> layer above the frame (F2).</summary>
        public string OverlayLayer => overlayLayer;

        public int RowStride => rowStride;

        public int BlobOrder => blobOrder;

        public int MeshOrder(int sortKey) => meshOrderBase + sortKey * rowStride;

        /// <summary>The order of a 2D sprite that draws after the meshes of rows up to <paramref name="sortKey"/> and before the meshes of the row in front of it.</summary>
        public int InterleaveOrder(int sortKey) => MeshOrder(sortKey) + rowStride / 2;

        public int MarkerOrder(int sortKey) => markerOrderBase + sortKey * rowStride;

        public int EffectOrder(int sortKey) => effectOrderBase + sortKey * rowStride;

        public int FrameOrder(int sortKey) => frameOrderBase + sortKey * rowStride;

        public int IndicatorOrder(int sortKey) => indicatorOrderBase + sortKey * rowStride;

        /// <summary>The proposal of the C1 spike, which is the table of profile <c>F007-C</c>.</summary>
        public static SortOrderTable ForPrototypeC() => new SortOrderTable();

        /// <summary>The largest layout sort key a table with this stride keeps inside its category (the spacing of the category bases is 1000).</summary>
        public int MaxSortKey => (1000 - rowStride) / rowStride;

        /// <summary>
        /// The first problem of the table, or null: the categories must rise strictly (blob, mesh, marker, effect, frame, indicator), the overlay categories must share the overlay layer
        /// (the effect is on it), and the largest sort key of a 4 x 3 lattice (and of <see cref="MaxSortKey"/> rows) must stay inside its category band.
        /// </summary>
        public string FirstProblem()
        {
            if (string.IsNullOrEmpty(meshLayer) || string.IsNullOrEmpty(overlayLayer))
            {
                return "sortOrders: a layer name is empty";
            }

            if (string.Equals(overlayLayer, "Effects", StringComparison.Ordinal))
            {
                return "sortOrders: the overlay layer must not be the Effects layer, which sorts above the selection frame (F2)";
            }

            if (rowStride < 4)
            {
                // The overlay offsets of the real views (a marker draws at MarkerOrder + 1 to + 3, a pop effect at EffectOrder + 1, the world markers above the indicator band) stay inside their row band only with a stride of 4 or more.
                return "sortOrders: rowStride must be at least 4";
            }

            var bases = new[] { blobOrder, meshOrderBase, markerOrderBase, effectOrderBase, frameOrderBase, indicatorOrderBase };
            for (var i = 1; i < bases.Length; i++)
            {
                if (bases[i] <= bases[i - 1])
                {
                    return "sortOrders: the categories must rise blob, mesh, marker, effect, frame, indicator";
                }
            }

            // The blob sits below every mesh; the mesh band, the marker band, the effect band and the frame band must not reach the next base.
            var top = MaxSortKey * rowStride + rowStride / 2;
            if (blobOrder >= meshOrderBase
                || meshOrderBase + top >= markerOrderBase
                || markerOrderBase + top >= effectOrderBase
                || effectOrderBase + top >= frameOrderBase
                || frameOrderBase + top >= indicatorOrderBase)
            {
                return "sortOrders: a category band reaches the next category";
            }

            return null;
        }
    }

    /// <summary>
    /// The mesh depth data of a look profile that draws meshes in the transparent queue among sprites (F007 T626, C1 spike S3 and route (b)). Sprites keep z = 0; the mesh must lie behind the sprite
    /// plane (a mesh nearer than z = 0 writes depth in front of the overlay sprites, which then fail their own depth test) and mesh against mesh is decided by the depth buffer, so the root depth
    /// of a mesh follows its plate position:
    /// <c>z = zBase + (plateY - yFrontRow) x cot(e)</c> with <c>zBase &gt;= maxMeshHeight x sin(e) + margin</c>, where <c>e</c> is the ground elevation of the view (30 degrees for a 2:1 plate). The values are profile
    /// data, never a hand-set constant at the call site.
    /// </summary>
    [Serializable]
    public sealed class MeshDepthSettings
    {
        [Tooltip("The root depth of a mesh in the front row (positive: behind the sprite plane at z = 0).")]
        [SerializeField] private float zBase = 4f;

        [Tooltip("The ground elevation of the view in degrees; a 2:1 plate diamond has sin(e) = 0.5, so 30.")]
        [Range(5f, 60f)] [SerializeField] private float elevationDegrees = 30f;

        [Tooltip("The height of the tallest mesh of the profile in world units (the fully built Smelter, FR-027a, included).")]
        [Min(0.01f)] [SerializeField] private float maxMeshHeight = 4.3f;

        [Tooltip("The clearance behind the sprite plane that the top of the tallest mesh keeps.")]
        [Min(0f)] [SerializeField] private float margin = 0.5f;

        [Tooltip("The yaw of the model about its up axis in degrees: 45 for the 2:1 dimetric view plus 180 because the FBX axis conversion of the Blender export (-Z forward, Y up) puts the drill direction of Direction B's Miner at the rear; with 225 the drill points forward-left on screen and the tall engine stands rear-right, as in B.")]
        [SerializeField] private float yawDegrees = 225f;

        public float ZBase => zBase;

        public float ElevationDegrees => elevationDegrees;

        public float MaxMeshHeight => maxMeshHeight;

        public float Margin => margin;

        public float YawDegrees => yawDegrees;

        public static MeshDepthSettings ForPrototypeC() => new MeshDepthSettings();

        /// <summary>The least <see cref="ZBase"/> that keeps the top of the tallest mesh behind the sprite plane: <c>maxMeshHeight x sin(e) + margin</c>.</summary>
        public float MinimumZBase => maxMeshHeight * Mathf.Sin(elevationDegrees * Mathf.Deg2Rad) + margin;

        /// <summary>The root depth of a mesh whose plate centre is at <paramref name="plateY"/> when the front row's plate is at <paramref name="yFrontRow"/> (a plate further back has a larger y and lies deeper).</summary>
        public float DepthFor(float plateY, float yFrontRow) =>
            zBase + (plateY - yFrontRow) / Mathf.Tan(elevationDegrees * Mathf.Deg2Rad);

        /// <summary>The depth step between two rows whose plates are <paramref name="rowPitchY"/> apart on screen.</summary>
        public float DepthPerRow(float rowPitchY) => rowPitchY / Mathf.Tan(elevationDegrees * Mathf.Deg2Rad);

        /// <summary>The rotation that lays a y-up model on the dimetric ground: the yaw about the up axis, then a tilt of the up axis towards the camera.</summary>
        public Quaternion GroundRotation() =>
            Quaternion.AngleAxis(-elevationDegrees, Vector3.right) * Quaternion.AngleAxis(yawDegrees, Vector3.up);

        /// <summary>The first problem, or null: <c>zBase &gt;= maxMeshHeight x sin(e) + margin</c>.</summary>
        public string FirstProblem()
        {
            if (elevationDegrees <= 0f || elevationDegrees >= 90f)
            {
                return "meshDepth: elevationDegrees must lie between 0 and 90";
            }

            if (maxMeshHeight <= 0f || margin < 0f)
            {
                return "meshDepth: maxMeshHeight must be positive and margin must not be negative";
            }

            if (zBase < MinimumZBase)
            {
                return "meshDepth: zBase " + zBase + " is below maxMeshHeight x sin(e) + margin = " + MinimumZBase;
            }

            return null;
        }
    }

    /// <summary>
    /// The dusk key light of look C (brief C section 5, amended by R1 T655): one directional light, constant, no shadows. Since R1 the colour is warm (hue 40, low saturation: the A dusk, owner pick "V2 colours, V1 light"); the fill,
    /// the ambient and the rim stay cool (hue 218, <see cref="HueDegrees"/>). Azimuth is measured from the direction toward
    /// the camera (screen-down on the ground) as 0, screen-right +90 and screen-left -90; the key comes from -100 degrees at 40 degrees elevation. With the 2:1 ground the visible faces get N dot L
    /// 0.64 (top), 0.44 (screen-left side) and 0 (screen-right side): light, mid and shade, none at a band edge (C-spike section 4).
    /// </summary>
    public static class DuskKeyLight
    {
        public const float AzimuthDegrees = -100f;
        public const float ElevationDegrees = 40f;
        public const float HueDegrees = 218f;

        /// <summary>R1 (T655): the warm hue of the key (inside the WB amber window 30 to 54) and its saturation. The lit deck is scaled back into the cool ground band by the floor material's <c>_DeckGain</c>.</summary>
        public const float KeyHueDegrees = 40f;

        public const float KeySaturation = 0.16f;

        public static Color Colour => Color.HSVToRGB(KeyHueDegrees / 360f, KeySaturation, 1f);

        /// <summary>The key intensity of look C.</summary>
        public const float Intensity = 1f;

        /// <summary>The flat ambient of look C (brief C section 5): the colour the shade faces get. Owned here with the key so a look that draws lit meshes sets both from one definition (T650, <see cref="MeshLookLighting"/>).</summary>
        public static readonly Color AmbientColour = new Color(0.20f, 0.23f, 0.30f);

        /// <summary>The direction towards the key light in world space for a view whose ground has <paramref name="groundElevationDegrees"/> (30 for a 2:1 plate).</summary>
        public static Vector3 DirectionToLight(float groundElevationDegrees = 30f, float azimuthDegrees = AzimuthDegrees, float elevationDegrees = ElevationDegrees)
        {
            var e = groundElevationDegrees * Mathf.Deg2Rad;
            var up = new Vector3(0f, Mathf.Cos(e), -Mathf.Sin(e));
            var towardCamera = new Vector3(0f, -Mathf.Sin(e), -Mathf.Cos(e));
            var az = azimuthDegrees * Mathf.Deg2Rad;
            var el = elevationDegrees * Mathf.Deg2Rad;
            var horizontal = Mathf.Cos(az) * towardCamera + Mathf.Sin(az) * Vector3.right;
            return (Mathf.Cos(el) * horizontal + Mathf.Sin(el) * up).normalized;
        }

        /// <summary>The rotation of a directional light that shines from <see cref="DirectionToLight"/>.</summary>
        public static Quaternion LightRotation(float groundElevationDegrees = 30f) => Quaternion.LookRotation(-DirectionToLight(groundElevationDegrees));
    }
}
