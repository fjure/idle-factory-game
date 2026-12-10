using System;
using System.Collections.Generic;
using System.IO;
using IdleFactory.Unity.Bootstrap;
using IdleFactory.Unity.Presentation;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;

namespace IdleFactory.DevTools
{
    /// <summary>
    /// The sort table of the C1 spike (T625, research R06 amendment ARCH-3, Direction C brief section 8): category-major, row-minor. Bottom to top:
    /// floor, contact-shadow blob, meshes by row, attention markers, effects, selection frame, state indicators. Every overlay sits on the existing
    /// <c>Overlay</c> sorting layer with a category base plus the layout sort key, so a front row draws over a back row inside one category and no category
    /// can be covered by a mesh. <c>C1SortingTests</c> (PlayMode assembly, which cannot reference this one) keeps its own copy of these numbers and
    /// <c>C1SpikeDevToolsTests.TheSortTableMatchesTheCopyInC1SortingTests</c> in the DevTools test assembly asserts that both agree. The row sort key is
    /// <c>0 .. RowCount - 1</c> (0 to 3 for the 4 x 3 portrait lattice); locations in the same row share an order. Every category advances by <see cref="RowStride"/> per row, which leaves
    /// <c>RowStride - 1</c> free orders between two rows: a 2D sprite that has to sit between a back mesh and a front mesh takes <see cref="InterleaveOrder"/>.
    /// </summary>
    public static class C1SortTable
    {
        // T628 (carry-over b): the spike's duplicate numbers are retired. Every value reads the F007-C profile's table (SortOrderTable.ForPrototypeC), so the spike rig and the real world cannot differ.
        private static readonly IdleFactory.Unity.Presentation.Look.SortOrderTable Table = IdleFactory.Unity.Presentation.Look.SortOrderTable.ForPrototypeC();

        public const string FloorBaseLayer = "WorldBase";
        public const string FloorDeckLayer = "WorldDeck";
        public const int FloorOrder = 0;

        public static string MeshLayer => Table.MeshLayer;

        public static string OverlayLayer => Table.OverlayLayer;

        public static int BlobOrder => Table.BlobOrder;

        public static int MeshOrderBase => Table.MeshOrder(0);

        public static int MarkerOrderBase => Table.MarkerOrder(0);

        public static int EffectOrderBase => Table.EffectOrder(0);

        public static int FrameOrderBase => Table.FrameOrder(0);

        public static int IndicatorOrderBase => Table.IndicatorOrder(0);

        public static int RowStride => Table.RowStride;

        public static int MeshOrder(int sortKey) => Table.MeshOrder(sortKey);

        /// <summary>The order of a 2D sprite that draws after the meshes of rows up to <paramref name="sortKey"/> and before the meshes of the row in front of it.</summary>
        public static int InterleaveOrder(int sortKey) => Table.InterleaveOrder(sortKey);

        public static int MarkerOrder(int sortKey) => Table.MarkerOrder(sortKey);

        public static int EffectOrder(int sortKey) => Table.EffectOrder(sortKey);

        public static int FrameOrder(int sortKey) => Table.FrameOrder(sortKey);

        public static int IndicatorOrder(int sortKey) => Table.IndicatorOrder(sortKey);
    }

    /// <summary>The run options of the spike player, read from the command line (<c>-f007c-floor lit</c>) or from <c>f007c.txt</c> under the persistent data path.</summary>
    public sealed class F007CSpikeOptions
    {
        public const string FileName = "f007c.txt";

        /// <summary>"unlit" (the default 2D floor, a sprite shader with no light) or "lit" (the floor sprites take the key light and the lamps).</summary>
        public string Floor = "unlit";

        /// <summary>"a" (depth-placed sprites, opaque meshes) or "b" (meshes in the transparent queue with sorting orders).</summary>
        public string Route = "b";

        /// <summary>"universal" (the dev URP asset, C1) or "2d" (the shipped 2D renderer: the same floor and overlays without the mesh, the A/B control).</summary>
        public string Pipeline = "universal";

        /// <summary>Real point lamps, 0 to 4 (the C brief caps them at 4).</summary>
        public int Lamps = 4;

        /// <summary>Screen pixels per world unit as a multiple of the 24 px art density (the integer camera model).</summary>
        public int Scale = 3;

        /// <summary>Seconds between stats log lines (0 disables).</summary>
        public float StatsSeconds = 10f;

        public bool TallMesh;

        public static F007CSpikeOptions Parse(string[] arguments, string persistentDataPath)
        {
            var options = new F007CSpikeOptions();
            var tokens = new List<string>();
            if (arguments != null)
            {
                tokens.AddRange(arguments);
            }

            try
            {
                var path = Path.Combine(persistentDataPath ?? string.Empty, FileName);
                if (!string.IsNullOrEmpty(persistentDataPath) && File.Exists(path))
                {
                    tokens.AddRange(File.ReadAllText(path).Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
                }
            }
            catch (Exception)
            {
                // A dev rig never fails on an options file it cannot read.
            }

            for (var i = 0; i < tokens.Count - 1; i++)
            {
                var value = tokens[i + 1];
                switch (tokens[i])
                {
                    case "-f007c-floor": options.Floor = value.ToLowerInvariant(); break;
                    case "-f007c-route": options.Route = value.ToLowerInvariant(); break;
                    case "-f007c-pipeline": options.Pipeline = value.ToLowerInvariant(); break;
                    case "-f007c-lamps": int.TryParse(value, out options.Lamps); break;
                    case "-f007c-scale": int.TryParse(value, out options.Scale); break;
                    case "-f007c-stats": float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out options.StatsSeconds); break;
                    case "-f007c-tall": options.TallMesh = value == "1" || value == "true"; break;
                }
            }

            options.Lamps = Mathf.Clamp(options.Lamps, 0, 4);
            options.Scale = Mathf.Clamp(options.Scale, 1, 8);
            return options;
        }

        public override string ToString() =>
            "floor=" + Floor + " route=" + Route + " pipeline=" + Pipeline + " lamps=" + Lamps + " scale=" + Scale + " tall=" + TallMesh;
    }

    /// <summary>
    /// The one-machine C1 spike scene (T625): the 2D floor (F006 deck and base tiles) plus one procedurally built machine mesh with the spike toon
    /// shader, its contact-shadow blob, a selection frame, an attention marker, a state indicator and an effect sprite, lit by the dusk key light and up to
    /// four warm point lamps. The scene is built in code from a few serialized references (the dev URP asset, three materials and the art sprites), so
    /// the one dev-only scene file holds nothing but this component. It exists only with <c>IDLEFACTORY_DEV</c>. See <c>reviews/directions/C-spike.md</c>.
    /// </summary>
    public sealed class F007CSpikeRig : MonoBehaviour
    {
        public const string SceneName = "F007CSpike";
        public const string LogTag = "[F007C]";

        /// <summary>The ground elevation of the dimetric view in degrees (a 2:1 plate diamond has sin(e) = 0.5).</summary>
        public const float ElevationDegrees = 30f;

        [SerializeField] private RenderPipelineAsset universalPipeline;
        [SerializeField] private Material toonMaterial;
        [SerializeField] private Material litSpriteMaterial;
        [SerializeField] private Material unlitSpriteMaterial;
        [SerializeField] private Sprite floorBaseSprite;
        [SerializeField] private Sprite floorDeckSprite;
        [SerializeField] private Sprite frameSprite;
        [SerializeField] private Sprite markerSprite;
        [SerializeField] private Sprite indicatorSprite;
        [SerializeField] private Sprite effectSprite;

        /// <summary>Test hook: when set, the next <c>Awake</c> uses these options instead of the command line and the options file.</summary>
        public static F007CSpikeOptions OptionsOverride;

        private F007CSpikeOptions options;
        private Camera worldCamera;

        /// <summary>The camera of the spike scene (tests).</summary>
        public Camera WorldCamera => worldCamera;
        private readonly List<KeyValuePair<string, ProfilerRecorder>> recorders = new List<KeyValuePair<string, ProfilerRecorder>>();
        private readonly List<float> frameTimes = new List<float>(4096);
        private float nextStats;
        private float statsStart;

        /// <summary>Gives the rig its references (scene builder and tests).</summary>
        public void Wire(RenderPipelineAsset pipeline, Material toon, Material litSprite, Material unlitSprite, Sprite floorBase, Sprite floorDeck, Sprite frame, Sprite marker, Sprite indicator, Sprite effect)
        {
            universalPipeline = pipeline;
            toonMaterial = toon;
            litSpriteMaterial = litSprite;
            unlitSpriteMaterial = unlitSprite;
            floorBaseSprite = floorBase;
            floorDeckSprite = floorDeck;
            frameSprite = frame;
            markerSprite = marker;
            indicatorSprite = indicator;
            effectSprite = effect;
        }

        private void Awake()
        {
            CoreGameFoundationBootstrap.ApplyFrameRateTarget();
            options = OptionsOverride ?? F007CSpikeOptions.Parse(Environment.GetCommandLineArgs(), Application.persistentDataPath);
            var universal = options.Pipeline != "2d";
            if (universal)
            {
                // Before the first frame: this Awake runs before any camera of this scene renders.
                DevRenderPipelineSwitch.Apply(universalPipeline);
            }

            Debug.Log(LogTag + " options " + options + " pipeline=" + (QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline.name : "none"));
            BuildScene(universal);
            StartStats();
        }

        private void OnDestroy()
        {
            foreach (var recorder in recorders)
            {
                recorder.Value.Dispose();
            }

            DevRenderPipelineSwitch.Restore();
        }

        private void BuildScene(bool universal)
        {
            var routeA = options.Route == "a";
            var lit = options.Floor == "lit" && universal;
            var layout = LatticeLayoutBuilder.Shipped(WorldOrientation.Portrait);
            var machine = new BuildingLocationId(layout.LocationCount / 2);
            var plate = layout.PlateCentreOf(machine);
            var sortKey = layout.SortKeyOf(machine);

            var farZ = routeA ? 20f : 0f;
            var nearZ = routeA ? -20f : 0f;
            var floorMaterial = lit ? litSpriteMaterial : unlitSpriteMaterial;

            // Camera: the integer camera model of F004 (one world unit is 24 art px; the screen shows it at Scale x).
            var cameraObject = new GameObject("C1 Camera");
            cameraObject.transform.SetParent(transform, false);
            worldCamera = cameraObject.AddComponent<Camera>();
            worldCamera.orthographic = true;
            worldCamera.orthographicSize = Screen.height / (2f * SlotGridLayout.Density * options.Scale);
            worldCamera.clearFlags = CameraClearFlags.SolidColor;
            worldCamera.backgroundColor = new Color(0.04f, 0.05f, 0.07f, 1f);
            worldCamera.allowMSAA = false;
            worldCamera.allowHDR = false;
            worldCamera.nearClipPlane = 0.3f;
            worldCamera.farClipPlane = routeA ? 80f : 60f;
            cameraObject.transform.position = new Vector3(plate.x, plate.y + 0.8f, routeA ? -30f : -10f);

            BuildFloor(plate, floorMaterial, farZ);
            BuildBlob(plate, sortKey, farZ - (routeA ? 0.5f : 0f));

            if (universal)
            {
                BuildLights(plate);
                BuildMachine(plate, sortKey, routeA);
            }

            // Overlays: unlit 2D sprites above every mesh, one per category of the sort table.
            var rect = layout.MachineRectOf(machine);
            AddSprite("Marker", markerSprite, unlitSpriteMaterial, new Vector3(plate.x + 1.3f, rect.yMax - 0.3f, nearZ), C1SortTable.OverlayLayer, C1SortTable.MarkerOrder(sortKey));
            AddSprite("Effect", effectSprite, unlitSpriteMaterial, new Vector3(plate.x - 0.2f, plate.y + 1.1f, nearZ), C1SortTable.OverlayLayer, C1SortTable.EffectOrder(sortKey));
            AddSprite("Selection frame", frameSprite, unlitSpriteMaterial, new Vector3(plate.x, plate.y, nearZ), C1SortTable.OverlayLayer, C1SortTable.FrameOrder(sortKey));
            AddSprite("Indicator", indicatorSprite, unlitSpriteMaterial, new Vector3(plate.x, rect.yMax - 0.5f, nearZ), C1SortTable.OverlayLayer, C1SortTable.IndicatorOrder(sortKey));
        }

        private void BuildFloor(Vector2 centre, Material material, float z)
        {
            // About the coverage of the F006 world on the phone (45 % of the screen, base ground plus deck): two full tile layers on a 5 x 9 lattice.
            const int columns = 5;
            const int rows = 9;
            var pitchX = SlotGridLayout.PitchX;
            var pitchY = SlotGridLayout.PitchY;
            for (var row = 0; row < rows; row++)
            {
                for (var column = 0; column < columns; column++)
                {
                    var offset = (row & 1) == 0 ? 0f : pitchX * 0.5f;
                    var position = new Vector3(
                        centre.x + (column - (columns - 1) * 0.5f) * pitchX + offset - pitchX * 0.25f,
                        centre.y + (row - (rows - 1) * 0.5f) * pitchY * 0.5f,
                        z);
                    AddSprite("Floor base", floorBaseSprite, material, position, C1SortTable.FloorBaseLayer, C1SortTable.FloorOrder);
                    AddSprite("Floor deck", floorDeckSprite, material, position, C1SortTable.FloorDeckLayer, C1SortTable.FloorOrder);
                }
            }
        }

        private void BuildBlob(Vector2 plate, int sortKey, float z)
        {
            var texture = new Texture2D(64, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "C1 blob" };
            var pixels = new Color32[64 * 32];
            for (var y = 0; y < 32; y++)
            {
                for (var x = 0; x < 64; x++)
                {
                    var dx = (x + 0.5f - 32f) / 32f;
                    var dy = (y + 0.5f - 16f) / 16f;
                    var falloff = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    pixels[y * 64 + x] = new Color32(26, 31, 46, (byte)Mathf.RoundToInt(255f * Mathf.SmoothStep(0f, 1f, falloff) * 0.7f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 64, 32), new Vector2(0.5f, 0.5f), 22f);
            AddSprite("Contact shadow blob", sprite, unlitSpriteMaterial, new Vector3(plate.x + 0.35f, plate.y - 0.15f, z), C1SortTable.MeshLayer, C1SortTable.BlobOrder);
        }

        private void BuildLights(Vector2 plate)
        {
            // Dusk key (brief section 5): cool, 40 degrees above the ground plane, from -100 degrees azimuth (screen left, slightly behind).
        // T650: the shipped look path (MeshLookLighting) owns the key light and ambient in the real scene; running this rig next to an applied C world doubles the key light.
            var keyObject = new GameObject("C1 Key light");
            keyObject.transform.SetParent(transform, false);
            var key = keyObject.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = Color.HSVToRGB(218f / 360f, 0.18f, 1f);
            key.intensity = 1f;
            key.shadows = LightShadows.None;
            keyObject.transform.rotation = Quaternion.LookRotation(-KeyDirectionToLight());

            // Lamps (brief section 5): at most 4 warm point lights, hue 42, about a cell in radius.
            var offsets = new[] { new Vector2(-1.2f, 0.6f), new Vector2(1.3f, 0.9f), new Vector2(-0.9f, -0.9f), new Vector2(1.2f, -0.6f) };
            for (var i = 0; i < options.Lamps; i++)
            {
                var lampObject = new GameObject("C1 Lamp " + i);
                lampObject.transform.SetParent(transform, false);
                lampObject.transform.position = new Vector3(plate.x + offsets[i].x, plate.y + offsets[i].y, -1.2f);
                var lamp = lampObject.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.color = Color.HSVToRGB(42f / 360f, 0.55f, 1f);
                lamp.intensity = 1.2f;
                lamp.range = 3.2f;
                lamp.shadows = LightShadows.None;
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.20f, 0.23f, 0.30f);
        }

        /// <summary>The direction towards the key light in world space, for the ground-plane azimuth and elevation of the C brief (screen-down on the ground is 0 degrees, screen-right +90).</summary>
        public static Vector3 KeyDirectionToLight(float azimuthDegrees = -100f, float elevationDegrees = 40f)
        {
            var e = ElevationDegrees * Mathf.Deg2Rad;
            var up = new Vector3(0f, Mathf.Cos(e), -Mathf.Sin(e));
            var towardCamera = new Vector3(0f, -Mathf.Sin(e), -Mathf.Cos(e));
            var right = Vector3.right;
            var az = azimuthDegrees * Mathf.Deg2Rad;
            var el = elevationDegrees * Mathf.Deg2Rad;
            var horizontal = Mathf.Cos(az) * towardCamera + Mathf.Sin(az) * right;
            return (Mathf.Cos(el) * horizontal + Mathf.Sin(el) * up).normalized;
        }

        /// <summary>The rotation that lays a y-up model on the dimetric ground: a 45 degree yaw, then a tilt of the up axis towards the camera.</summary>
        public static Quaternion GroundRotation() =>
            Quaternion.AngleAxis(-ElevationDegrees, Vector3.right) * Quaternion.AngleAxis(45f, Vector3.up);

        private void BuildMachine(Vector2 plate, int sortKey, bool routeA)
        {
            var mesh = F007CSpikeMachineMesh.Build(options.TallMesh ? 3.4f : 1.6f);
            var machine = new GameObject("C1 Machine");
            machine.transform.SetParent(transform, false);
            // Depth behind the sprite plane (route b) or inside the depth band between the far floor and the near overlays (route a).
            machine.transform.position = new Vector3(plate.x, plate.y, 4f);
            machine.transform.rotation = GroundRotation();
            machine.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = machine.AddComponent<MeshRenderer>();
            var material = new Material(toonMaterial) { name = "C1 Toon (route " + (routeA ? "a" : "b") + ")" };
            // Route b: the mesh joins the transparent queue (still opaque, no blending, ZWrite on) so that its sorting layer and order place it among the sprites.
            material.renderQueue = routeA ? (int)RenderQueue.Geometry : (int)RenderQueue.Transparent;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingLayerName = C1SortTable.MeshLayer;
            renderer.sortingOrder = C1SortTable.MeshOrder(sortKey);
            Debug.Log(LogTag + " mesh triangles=" + (mesh.triangles.Length / 3) + " vertices=" + mesh.vertexCount + " queue=" + material.renderQueue);
        }

        private void AddSprite(string label, Sprite sprite, Material material, Vector3 position, string layer, int order)
        {
            if (sprite == null)
            {
                return;
            }

            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            child.transform.position = position;
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingLayerName = layer;
            renderer.sortingOrder = order;
        }

        // ----------------------------------------------------------------------------------------------------------------------------------
        // Stats. In-app counters are a complement to the SurfaceFlinger TimeStats and Perfetto GPU method of baseline-device.md, not a replacement: the
        // present-to-present histogram and the GPU busy time are the gate numbers. SetPass and batch counts come from the player's profiler recorders.
        // ----------------------------------------------------------------------------------------------------------------------------------
        private void StartStats()
        {
            if (options.StatsSeconds <= 0f)
            {
                return;
            }

            foreach (var name in new[] { "SetPass Calls Count", "Draw Calls Count", "Batches Count", "Triangles Count", "Vertices Count" })
            {
                recorders.Add(new KeyValuePair<string, ProfilerRecorder>(name, ProfilerRecorder.StartNew(ProfilerCategory.Render, name)));
            }

            statsStart = Time.realtimeSinceStartup;
            nextStats = statsStart + options.StatsSeconds;
        }

        private void Update()
        {
            if (options == null || options.StatsSeconds <= 0f)
            {
                return;
            }

            frameTimes.Add(Time.unscaledDeltaTime * 1000f);
            if (Time.realtimeSinceStartup < nextStats)
            {
                return;
            }

            nextStats += options.StatsSeconds;
            frameTimes.Sort();
            float Percentile(float p) => frameTimes.Count == 0 ? 0f : frameTimes[Mathf.Min(frameTimes.Count - 1, Mathf.CeilToInt(frameTimes.Count * p) - 1)];
            var line = LogTag + " t=" + Mathf.RoundToInt(Time.realtimeSinceStartup - statsStart) + "s frames=" + frameTimes.Count
                + " cpu_frame_ms p50=" + Percentile(0.5f).ToString("F2") + " p95=" + Percentile(0.95f).ToString("F2") + " p99=" + Percentile(0.99f).ToString("F2");
            foreach (var recorder in recorders)
            {
                line += " " + recorder.Key.Replace(" Count", string.Empty).Replace(" ", "_").ToLowerInvariant() + "=" + (recorder.Value.Valid ? recorder.Value.LastValue : -1);
            }

            Debug.Log(line);
            frameTimes.Clear();
        }
    }

    /// <summary>The procedural machine of the spike: a plinth, a body, a hopper, a chimney and a side pipe, flat-shaded with vertex colours (one material, one draw).</summary>
    public static class F007CSpikeMachineMesh
    {
        public static Mesh Build(float bodyHeight)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var colours = new List<Color32>();
            var indices = new List<int>();

            AddBox(vertices, normals, colours, indices, new Vector3(0f, 0.125f, 0f), new Vector3(2.06f, 0.25f, 2.06f), new Color32(120, 120, 124, 255));
            AddBox(vertices, normals, colours, indices, new Vector3(0f, 0.25f + bodyHeight * 0.5f, 0f), new Vector3(1.7f, bodyHeight, 1.7f), new Color32(140, 150, 168, 255));
            AddBox(vertices, normals, colours, indices, new Vector3(0f, 0.25f + bodyHeight + 0.2f, 0f), new Vector3(1.1f, 0.4f, 1.1f), new Color32(96, 104, 120, 255));
            AddBox(vertices, normals, colours, indices, new Vector3(0.45f, 0.25f + bodyHeight + 0.55f, -0.45f), new Vector3(0.35f, 0.9f, 0.35f), new Color32(184, 112, 72, 255));
            AddBox(vertices, normals, colours, indices, new Vector3(0f, 0.25f + bodyHeight * 0.4f, 0.95f), new Vector3(0.2f, 0.2f, 0.9f), new Color32(184, 112, 72, 255));

            var mesh = new Mesh { name = "C1 spike machine" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colours);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddBox(List<Vector3> vertices, List<Vector3> normals, List<Color32> colours, List<int> indices, Vector3 centre, Vector3 size, Color32 colour)
        {
            var half = size * 0.5f;
            var faces = new[]
            {
                (Vector3.up, Vector3.right, Vector3.forward),
                (Vector3.down, Vector3.right, Vector3.back),
                (Vector3.right, Vector3.forward, Vector3.up),
                (Vector3.left, Vector3.back, Vector3.up),
                (Vector3.forward, Vector3.left, Vector3.up),
                (Vector3.back, Vector3.right, Vector3.up),
            };
            foreach (var (normal, u, v) in faces)
            {
                var origin = centre + Vector3.Scale(normal, half);
                var du = Vector3.Scale(u, half);
                var dv = Vector3.Scale(v, half);
                var start = vertices.Count;
                vertices.Add(origin - du - dv);
                vertices.Add(origin + du - dv);
                vertices.Add(origin + du + dv);
                vertices.Add(origin - du + dv);
                for (var i = 0; i < 4; i++)
                {
                    normals.Add(normal);
                    colours.Add(colour);
                }

                // Wind so the face points along its normal.
                var winding = Vector3.Dot(Vector3.Cross(u, v), normal) > 0f;
                if (winding)
                {
                    indices.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
                }
                else
                {
                    indices.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
                }
            }
        }
    }
}
