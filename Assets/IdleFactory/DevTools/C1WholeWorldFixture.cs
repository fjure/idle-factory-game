using System;
using System.Collections.Generic;
using System.IO;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using Unity.Profiling;
using UnityEngine;

namespace IdleFactory.DevTools
{
    /// <summary>The floor variant of the synthetic whole-world fixture: A the shipped 2D renderer with an unlit floor and no mesh (the control), B key-only floor, C naive lit floor, D chunked lit floor.</summary>
    public enum FloorVariant
    {
        None = 0,
        A2DUnlit = 1,
        BKeyOnly = 2,
        CNaiveLit = 3,
        DChunkedLit = 4,
    }

    /// <summary>The fixture options of the showcase player (<c>-f007c-fixture A|B|C|D</c>, <c>-f007c-stats seconds</c>) from the command line or from <c>f007c.txt</c> under the persistent data path, as the spike runner pushes it.</summary>
    public static class C1FixtureOptions
    {
        public const string FileName = "f007c.txt";

        public static FloorVariant ParseVariant(string letter)
        {
            switch ((letter ?? string.Empty).Trim().ToUpperInvariant())
            {
                case "A": return FloorVariant.A2DUnlit;
                case "B": return FloorVariant.BKeyOnly;
                case "C": return FloorVariant.CNaiveLit;
                case "D": return FloorVariant.DChunkedLit;
                default: return FloorVariant.None;
            }
        }

        public static FloorVariant Parse(string[] arguments, string persistentDataPath, out float statsSeconds)
        {
            statsSeconds = 10f;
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
                // A dev showcase never fails on an options file it cannot read.
            }

            var variant = FloorVariant.None;
            for (var i = 0; i < tokens.Count - 1; i++)
            {
                if (tokens[i] == "-f007c-fixture")
                {
                    variant = ParseVariant(tokens[i + 1]);
                }
                else if (tokens[i] == "-f007c-stats")
                {
                    float.TryParse(tokens[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out statsSeconds);
                }
            }

            return variant;
        }
    }

    /// <summary>
    /// The dev-only synthetic whole-world fixture of the checkpoint-2 showcase (F007 T626 remediation, owner decision G2): twelve static C Miners on the shipped 4 x 3 lattice (the sort keys and plates of the real
    /// layout), a depot lamp plus the Q7 pool (all lamps on, every machine Running), a chunked floor that covers the fit-all view, and a floor-variant switch A (2D unlit control), B (key-only floor), C (naive lit floor),
    /// D (chunked lit floor). It is <b>synthetic, not the real world</b>: no simulation, no economy, no real world views (T622 and T623 wire the mesh view into the world); it exists so that the lit-floor whole-world cost can be
    /// measured on the phone at checkpoint 2. It logs <c>[F007C]</c> lines (the counts that explain the cost) on every variant switch and periodically.
    /// </summary>
    public sealed class C1WholeWorldFixture
    {
        public const string LogTag = "[F007C]";
        public const int DepotLampId = 100;

        private readonly List<MeshMachineView> machines = new List<MeshMachineView>();
        private readonly List<SpriteRenderer> chunks = new List<SpriteRenderer>();
        private readonly List<Rect> chunkRects = new List<Rect>();
        private readonly List<Texture2D> textures = new List<Texture2D>();
        private readonly List<Sprite> sprites = new List<Sprite>();
        private readonly List<LampCandidate> candidates = new List<LampCandidate>();
        private readonly List<Vector3> lampPositions = new List<Vector3>();
        private readonly List<Vector2> planePositions = new List<Vector2>();
        private readonly List<float> planeLevels = new List<float>();
        private ProfilerRecorder setPass;
        private ProfilerRecorder renderThread;
        private bool recorders;
        private Rect viewRect;
        private Vector2Int viewportPixels;
        private float nextLog;

        public FloorVariant Variant { get; private set; }

        public IReadOnlyList<MeshMachineView> Machines => machines;

        public IReadOnlyList<SpriteRenderer> Chunks => chunks;

        public IReadOnlyList<Rect> ChunkRects => chunkRects;

        /// <summary>The world rectangle of the twelve machines and the depot lamp (the content the camera fits).</summary>
        public Rect ContentRect { get; private set; }

        /// <summary>The number of floor chunks that use the lamp material now.</summary>
        public int LampChunkCount { get; private set; }

        /// <summary>The area share of the visible floor that the lamp-material chunks cover (0 to 1).</summary>
        public float ReachedShare { get; private set; }

        /// <summary>The number of lamp candidates that the allocator chose (the Q7 pool): the depot lamp and the machines nearest the camera centre.</summary>
        public int PoolSize { get; private set; }

        public IReadOnlyList<int> ChosenLampIds { get; private set; } = Array.Empty<int>();

        /// <summary>The lattice and the machine and lamp candidates of the fixture; the meshes are created for every variant but A.</summary>
        public void BuildMachines(Transform parent, LookProfile profile, GameObject prefab, Material clay, LampPool pool)
        {
            Clear();
            var layout = LatticeLayoutBuilder.Shipped(WorldOrientation.Portrait);
            var yFront = float.MaxValue;
            for (var i = 0; i < layout.LocationCount; i++)
            {
                yFront = Mathf.Min(yFront, layout.PlateCentreOf(new BuildingLocationId(i)).y);
            }

            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            var centre = layout.Bounds.center;
            candidates.Clear();
            lampPositions.Clear();
            for (var i = 0; i < layout.LocationCount; i++)
            {
                var id = new BuildingLocationId(i);
                var plate = layout.PlateCentreOf(id);
                var host = new GameObject("Fixture machine " + i);
                host.transform.SetParent(parent, false);
                var view = host.AddComponent<MeshMachineView>();
                if (!view.Configure(prefab, profile.SortOrders, profile.MeshDepth, clay))
                {
                    throw new InvalidOperationException("The fixture machine failed: " + view.Problem);
                }

                view.Place(plate, yFront, layout.SortKeyOf(id));
                view.Advance(0, true);
                view.SetLampLevel(MachineLampLevel.Full);
                machines.Add(view);
                var rect = view.WorldRect;
                min = Vector2.Min(min, new Vector2(rect.xMin, rect.yMin));
                max = Vector2.Max(max, new Vector2(rect.xMax, rect.yMax));
                candidates.Add(new LampCandidate(i, false, false, MachineLampLevel.Full, Vector2.Distance(plate, centre), layout.SortKeyOf(id)));
                lampPositions.Add(view.LampLightPosition);
            }

            var depot = new Vector3(layout.Bounds.xMin - 0.5f, centre.y, -MeshMachineView.LampHover);
            candidates.Add(new LampCandidate(DepotLampId, true, false, MachineLampLevel.Full, Vector2.Distance(depot, centre), 0));
            lampPositions.Add(depot);
            min = Vector2.Min(min, new Vector2(depot.x, depot.y));
            max = Vector2.Max(max, new Vector2(depot.x, depot.y));
            ContentRect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            pool.Apply(candidates, lampPositions, 1f, true);
            var chosen = new List<int>();
            LampAllocator.Allocate(candidates, chosen);
            ChosenLampIds = chosen;
            PoolSize = chosen.Count;
        }

        /// <summary>
        /// Builds the chunked floor that covers <paramref name="view"/> (the fit-all view of the camera, in world units) and applies the floor variant: A leaves every chunk on <paramref name="defaultSprite"/> (the control
        /// under the 2D renderer), B uses the key material everywhere, C the lamp material everywhere, D the lamp material only on the chunks that a pool lamp reaches.
        /// </summary>
        public void BuildFloor(Transform parent, LookProfile profile, Rect view, Vector2Int viewport, FloorVariant variant, Material key, Material lamps, Material defaultSprite, LampPool pool)
        {
            DestroyFloor();
            Variant = variant;
            viewRect = view;
            viewportPixels = viewport;
            var pitch = profile.LayoutPitch.OrDefault.PitchWorld;
            var width = pitch.x * 2f;
            var height = pitch.y * 2f;
            var ppu = profile.PixelsPerUnit;
            var w = Mathf.Max(8, Mathf.RoundToInt(width * ppu));
            var h = Mathf.Max(8, Mathf.RoundToInt(height * ppu));
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false, false) { name = "fixture-floor-chunk", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[w * h];
            for (var i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(54, 62, 80, 255);
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            textures.Add(texture);
            var sprite = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
            sprites.Add(sprite);
            var columns = Mathf.CeilToInt(view.width / width) + 2;
            var rows = Mathf.CeilToInt(view.height / height) + 2;
            for (var row = 0; row < rows; row++)
            {
                for (var column = 0; column < columns; column++)
                {
                    var centre = new Vector2(view.center.x + (column - (columns - 1) * 0.5f) * width, view.center.y + (row - (rows - 1) * 0.5f) * height);
                    var go = new GameObject("Fixture floor " + column + "," + row);
                    go.transform.SetParent(parent, false);
                    go.transform.position = new Vector3(centre.x, centre.y, 0f);
                    var renderer = go.AddComponent<SpriteRenderer>();
                    renderer.sprite = sprite;
                    renderer.sortingLayerName = "WorldBase";
                    renderer.sortingOrder = 0;
                    chunks.Add(renderer);
                    chunkRects.Add(Rect.MinMaxRect(centre.x - width / 2f, centre.y - height / 2f, centre.x + width / 2f, centre.y + height / 2f));
                }
            }

            ApplyVariant(key, lamps, defaultSprite, pool);
            if (!recorders)
            {
                setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
                renderThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Render Thread");
                recorders = true;
            }

            Log("variant switch");
        }

        public void ApplyVariant(Material key, Material lamps, Material defaultSprite, LampPool pool)
        {
            planePositions.Clear();
            planeLevels.Clear();
            for (var i = 0; i < pool.Capacity; i++)
            {
                var light = pool.LightAt(i);
                planePositions.Add(light != null ? (Vector2)light.transform.position : Vector2.zero);
                planeLevels.Add(light != null && light.enabled ? 1f : 0f);
            }

            LampChunkCount = 0;
            var reachedArea = 0f;
            for (var i = 0; i < chunks.Count; i++)
            {
                var reached = LitFloorChunkPlan.LampMask(chunkRects[i], planePositions, planeLevels, MeshMachineView.LampHover, pool.Range) != 0;
                Material material;
                switch (Variant)
                {
                    case FloorVariant.A2DUnlit: material = defaultSprite; break;
                    case FloorVariant.BKeyOnly: material = key; break;
                    case FloorVariant.CNaiveLit: material = lamps; break;
                    default: material = reached ? lamps : key; break;
                }

                if (!ReferenceEquals(chunks[i].sharedMaterial, material))
                {
                    chunks[i].sharedMaterial = material;
                }

                if (Variant == FloorVariant.CNaiveLit || (Variant == FloorVariant.DChunkedLit && reached))
                {
                    LampChunkCount++;
                    reachedArea += OverlapArea(chunkRects[i], viewRect);
                }
            }

            ReachedShare = viewRect.width * viewRect.height > 0f ? Mathf.Clamp01(reachedArea / (viewRect.width * viewRect.height)) : 0f;
        }

        private static float OverlapArea(Rect a, Rect b)
        {
            var w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            var h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w > 0f && h > 0f ? w * h : 0f;
        }

        /// <summary>The <c>[F007C]</c> line: the variant, the machine and lamp counts, the lamp-material chunk count and the reached share of the visible floor (chunks and approximate pixels), the floor renderer count, SetPass calls and render thread time.</summary>
        public string StatusLine(string reason)
        {
            var pixels = Mathf.RoundToInt(ReachedShare * viewportPixels.x * viewportPixels.y);
            return LogTag + " fixture " + reason + " variant=" + Variant + " machines=" + machines.Count + " poolLamps=" + PoolSize + " allLampsOn=true"
                + " floorRenderers=" + chunks.Count + " lampChunks=" + LampChunkCount + " reachedShare=" + ReachedShare.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)
                + " reachedPixelsApprox=" + pixels + " viewport=" + viewportPixels.x + "x" + viewportPixels.y
                + " setpass=" + (recorders && setPass.Valid ? setPass.LastValue : -1)
                + " renderThreadMs=" + (recorders && renderThread.Valid ? (renderThread.LastValue / 1e6).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) : "-1");
        }

        public void Log(string reason) => Debug.Log(StatusLine(reason));

        /// <summary>The periodic line (every <paramref name="seconds"/> of unscaled time).</summary>
        public void Tick(float unscaledTime, float seconds)
        {
            if (seconds <= 0f || chunks.Count == 0 || unscaledTime < nextLog)
            {
                return;
            }

            nextLog = unscaledTime + seconds;
            Log("periodic");
        }

        public void SetVisible(bool visible)
        {
            foreach (var machine in machines)
            {
                machine.SetVisible(visible);
            }
        }

        private void DestroyFloor()
        {
            foreach (var chunk in chunks)
            {
                if (chunk != null)
                {
                    UnityEngine.Object.Destroy(chunk.gameObject);
                }
            }

            chunks.Clear();
            chunkRects.Clear();
            foreach (var sprite in sprites)
            {
                UnityEngine.Object.Destroy(sprite);
            }

            foreach (var texture in textures)
            {
                UnityEngine.Object.Destroy(texture);
            }

            sprites.Clear();
            textures.Clear();
        }

        /// <summary>Destroys the machines and the floor and disposes the recorders.</summary>
        public void Clear()
        {
            foreach (var machine in machines)
            {
                if (machine != null)
                {
                    UnityEngine.Object.Destroy(machine.gameObject);
                }
            }

            machines.Clear();
            DestroyFloor();
            if (recorders)
            {
                setPass.Dispose();
                renderThread.Dispose();
                recorders = false;
            }

            LampChunkCount = 0;
            ReachedShare = 0f;
            PoolSize = 0;
            Variant = FloorVariant.None;
        }
    }
}
