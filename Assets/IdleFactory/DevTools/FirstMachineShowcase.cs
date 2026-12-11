using System;
using System.Collections.Generic;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace IdleFactory.DevTools
{
    /// <summary>
    /// The dev-only first-machine showcase (F007 T647, owner checkpoint 2). It lives in the dev-only scene <c>F007FirstMachines</c>, which <c>PlatformBuildCommands.Run</c> adds only to an
    /// <c>IDLEFACTORY_DEV</c> build, like <c>F007LookProfiles</c>; this type is in the DevTools assembly, so no release build compiles it, and the prototype profiles it names are referenced
    /// from nothing else (ARCH-1). Contracts/look-profile.md rule 3 (fail closed, no fallback between profiles) and the start-up content-key check keep a one-machine prototype profile out of
    /// the real game, so the showcase is the one place that shows each direction's first machine in the engine: the machine on its own floor plate at the profile's integer camera scale (rule 8),
    /// its run loop, the six machine states through the existing <c>MachineIndicatorView</c> and the profile's <c>CueAnchors</c> (as wired in T617), the reduced-motion pose (frame 0) and a
    /// direction switch. A direction without a first machine (C before T626) or with a profile that fails validation shows its message, never another direction's art.
    /// <para>
    /// It decides nothing about the game: the pure choices (validation, state cycle, scale, control layout) are in <see cref="FirstMachineShowcaseModel"/>; this component applies them to
    /// Unity objects. The controls are IMGUI scaled by the screen density, 48 pt high, the bottom of the screen up, inside the safe area (a phone, one thumb). It does not run the game and
    /// changes no save.
    /// </para>
    /// </summary>
    public sealed class FirstMachineShowcase : MonoBehaviour
    {
        public const string SceneName = "F007FirstMachines";

        [Serializable]
        public sealed class Direction
        {
            [SerializeField] private string id;
            [SerializeField] private LookProfile profile;
            [SerializeField] private LayeredMachineLayout layout;

            public Direction()
            {
            }

            public Direction(string id, LookProfile profile, LayeredMachineLayout layout)
            {
                this.id = id;
                this.profile = profile;
                this.layout = layout;
            }

            public string Id => id;

            public LookProfile Profile => profile;

            public LayeredMachineLayout Layout => layout;
        }

        /// <summary>
        /// Where the showcase reports an error that must be visible (N1: a profile whose dev pipeline asset is missing). It is <c>Debug.LogError</c>; a test replaces it to capture the message,
        /// because the batch runner treats every logged error as fatal, and restores it afterwards.
        /// </summary>
        public static Action<string> ErrorSink = message => Debug.LogError(message);

        private const int PlateOrder = 0;
        private const int MachineOrder = 10;

        [SerializeField] private Direction[] directions = Array.Empty<Direction>();
        [SerializeField] private Material additiveMaterial;
        [SerializeField] private Material multiplyMaterial;

        // Direction C (T626): the clay-frame material and the two lit-floor materials (lamp loop off and on). The toon material, the blob and the sprite material are on the mesh prefab.
        [SerializeField] private Material clayMaterial;
        [SerializeField] private Material floorKeyMaterial;
        [SerializeField] private Material floorLampMaterial;

        private FirstMachineEntry[] entries = Array.Empty<FirstMachineEntry>();
        private int directionIndex;
        private MachineVisualState machineState = MachineVisualState.Running;
        private bool upgradeGlyph;
        private bool reducedMotion;
        private int scale = 1;
        private int fitScale = 1;
        private string viewProblem = string.Empty;
        private double startTime;
        private long lastMilliseconds;

        private Camera worldCamera;
        private Transform worldRoot;
        private LayeredMachineView machineView;
        private SlotGridView slotGrid;
        private MachineIndicatorView indicatorView;
        private FactoryWorldLayout oneCellLayout;
        private SpriteRenderer plateRenderer;
        private Material defaultPlateMaterial;

        // Direction C: the mesh look. All of it exists only while C is selected; entering builds it, leaving restores the pipeline, the ambient light, the sprite materials and the sorting.
        private MeshMachineView meshView;
        private LampPool lampPool;
        private GameObject meshRig;
        private Light keyLight;
        private bool meshLookActive;
        private string meshKey = MeshMachineCatalog.MinerKey;
        private bool clayOn;
        private float emissiveLevel = 1f;
        private C1WholeWorldFixture fixture;
        private FloorVariant fixtureVariant;
        private float fixtureStatsSeconds = 10f;
        private bool fixtureActive;
        private bool ambientSaved;
        private AmbientMode savedAmbientMode;
        private Color savedAmbientLight;
        private readonly List<SpriteRenderer> floorChunks = new List<SpriteRenderer>();
        private readonly List<Rect> floorChunkRects = new List<Rect>();
        private readonly List<Texture2D> floorTextures = new List<Texture2D>();
        private readonly List<Sprite> floorSprites = new List<Sprite>();
        private readonly List<LampCandidate> lampCandidates = new List<LampCandidate>(1);
        private readonly List<Vector3> lampPositions = new List<Vector3>(1);
        private readonly List<Vector2> lampPlanePositions = new List<Vector2>(LampAllocator.Capacity);
        private readonly List<float> lampPlaneLevels = new List<float>(LampAllocator.Capacity);
        private Texture2D plateTexture;
        private Sprite plateSprite;
        private Rect contentBounds;
        private readonly SlotVisual[] visuals = new SlotVisual[1];

        // The screen the showcase frames for: the real one, or a declared one (tests drive the screen classes of a phone without resizing the Game view).
        private bool viewportOverridden;
        private Vector2Int viewportPixels;
        private float viewportPixelsPerPoint = 1f;
        private Rect viewportSafeAreaPixels;

        private GUIStyle buttonStyle;
        private GUIStyle selectedStyle;
        private GUIStyle infoStyle;
        private GUIStyle messageStyle;
        private string infoText = string.Empty;
        private int infoFrameKey = -1;

        // ------------------------------------------------------------------------------------------------ read-outs (tests and diagnostics)

        public IReadOnlyList<FirstMachineEntry> Entries => entries;

        public FirstMachineEntry SelectedEntry => directionIndex >= 0 && directionIndex < entries.Length ? entries[directionIndex] : null;

        public int DirectionIndex => directionIndex;

        public MachineVisualState MachineState => machineState;

        public bool UpgradeGlyphShown => upgradeGlyph;

        public bool ReducedMotion => reducedMotion;

        public int Scale => scale;

        public int FitScaleValue => fitScale;

        public LayeredMachineView MachineView => machineView;

        public MachineIndicatorView IndicatorView => indicatorView;

        public Camera WorldCamera => worldCamera;

        /// <summary>The mesh view of direction C (null before C is first selected).</summary>
        public MeshMachineView MeshView => meshView;

        /// <summary>The lamp pool of direction C (null before C is first selected).</summary>
        public LampPool Lamps => lampPool;

        /// <summary>True while direction C is shown: the Universal renderer is applied, the key light, the lamp pool and the lit floor exist.</summary>
        public bool MeshLookActive => meshLookActive;

        public bool ClayOn => clayOn;

        /// <summary>The synthetic whole-world fixture of direction C (null before it was shown); see <see cref="C1WholeWorldFixture"/>.</summary>
        public C1WholeWorldFixture Fixture => fixture;

        public bool FixtureActive => fixtureActive;

        public FloorVariant FixtureVariant => fixtureVariant;

        /// <summary>
        /// Chooses the floor variant of the synthetic whole-world fixture (A 2D unlit control, B key-only, C naive lit, D chunked lit; <see cref="FloorVariant.None"/> shows the one-machine showcase). It comes from
        /// <c>-f007c-fixture</c> or <c>f007c.txt</c> at start-up; the next <see cref="SelectDirection"/> of C builds it.
        /// </summary>
        public void SetFixtureVariant(FloorVariant variant) => fixtureVariant = variant;

        /// <summary>The lit-floor chunk renderers (the plate first) and their world rectangles; each reads the lamp loop only when a lamp reaches it.</summary>
        public IReadOnlyList<SpriteRenderer> FloorChunks => floorChunks;

        public IReadOnlyList<Rect> FloorChunkRects => floorChunkRects;

        /// <summary>The world rectangle of the machine layers and the plate of the selected direction (empty when nothing is drawn).</summary>
        public Rect ContentBounds => contentBounds;

        /// <summary>The part of the camera's view above the control panel, in world units: where the content must lie at fit-all.</summary>
        public Rect VisibleAreaAboveControls
        {
            get
            {
                var size = ViewportPixels;
                var entry = SelectedEntry;
                var ppu = entry != null && entry.IsReady ? entry.Profile.PixelsPerUnit : FirstMachineShowcaseModel.ReferencePixelsPerUnit;
                var worldPerPixel = 1f / (scale * ppu);
                var centre = (Vector2)worldCamera.transform.position;
                var panel = PanelHeightPixels() * worldPerPixel;
                var width = size.x * worldPerPixel;
                var height = size.y * worldPerPixel;
                return Rect.MinMaxRect(centre.x - width * 0.5f, centre.y - height * 0.5f + panel, centre.x + width * 0.5f, centre.y + height * 0.5f);
            }
        }

        /// <summary>Frames for a declared screen (pixels, pixels per point, safe area in pixels with a bottom-left origin) instead of the real one, and fits again. For tests and screen-class checks.</summary>
        public void SetViewport(int widthPixels, int heightPixels, float pixelsPerPoint, Rect safeAreaPixels)
        {
            viewportOverridden = true;
            viewportPixels = new Vector2Int(widthPixels, heightPixels);
            viewportPixelsPerPoint = pixelsPerPoint;
            viewportSafeAreaPixels = safeAreaPixels;
            FitToScreen();
        }

        private Vector2Int ViewportPixels => viewportOverridden ? viewportPixels : new Vector2Int(Screen.width, Screen.height);

        private float ViewportPixelsPerPoint => viewportOverridden ? viewportPixelsPerPoint : FirstMachineShowcaseModel.PixelsPerPoint(Screen.dpi);

        private Rect ViewportSafeArea => viewportOverridden ? viewportSafeAreaPixels : Screen.safeArea;

        /// <summary>The empty or error line shown for the selected direction, or empty when its machine is drawn.</summary>
        public string StatusMessage
        {
            get
            {
                var entry = SelectedEntry;
                if (entry == null)
                {
                    return "No direction.";
                }

                return !entry.IsReady ? entry.Message : viewProblem;
            }
        }

        public bool MachineShown => SelectedEntry != null && SelectedEntry.IsReady && string.IsNullOrEmpty(viewProblem);

        /// <summary>The glyph key the indicator shows now (null for a running machine or when nothing is drawn).</summary>
        public string IndicatorKeyShown => indicatorView == null || !MachineShown ? null : indicatorView.IndicatorKeyOf(0);

        public bool UpgradeGlyphVisible => indicatorView != null && MachineShown && indicatorView.UpgradeRendererOf(0) != null && indicatorView.UpgradeRendererOf(0).enabled;

        // ------------------------------------------------------------------------------------------------ build

        private void Awake()
        {
            fixtureVariant = C1FixtureOptions.Parse(Environment.GetCommandLineArgs(), Application.persistentDataPath, out fixtureStatsSeconds);
            var list = new FirstMachineEntry[FirstMachineShowcaseModel.DirectionIds.Length];
            for (var i = 0; i < list.Length; i++)
            {
                var id = FirstMachineShowcaseModel.DirectionIds[i];
                Direction match = null;
                foreach (var direction in directions)
                {
                    if (direction != null && string.Equals(direction.Id, id, StringComparison.Ordinal))
                    {
                        match = direction;
                        break;
                    }
                }

                list[i] = FirstMachineShowcaseModel.Describe(id, match?.Profile, match?.Layout);
            }

            entries = list;
            BuildWorld();
            var first = 0;
            for (var i = 0; i < entries.Length; i++)
            {
                if (entries[i].IsReady)
                {
                    first = i;
                    break;
                }
            }

            startTime = Time.unscaledTimeAsDouble;
            SelectDirection(first);
        }

        private void BuildWorld()
        {
            var cameraObject = new GameObject("Showcase Camera") { tag = "MainCamera" };
            cameraObject.transform.SetParent(transform, false);
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            worldCamera = cameraObject.AddComponent<Camera>();
            worldCamera.orthographic = true;
            worldCamera.clearFlags = CameraClearFlags.SolidColor;
            worldCamera.backgroundColor = new Color(0.09f, 0.11f, 0.14f, 1f);
            worldCamera.nearClipPlane = 0.1f;
            worldCamera.farClipPlane = 30f;

            worldRoot = new GameObject("Showcase World").transform;
            worldRoot.SetParent(transform, false);

            oneCellLayout = new FactoryWorldLayout("showcase-one-cell", new[] { Vector2Int.zero }, WorldOrientation.Portrait);

            var plateObject = new GameObject("Floor Plate");
            plateObject.transform.SetParent(worldRoot, false);
            plateRenderer = plateObject.AddComponent<SpriteRenderer>();
            plateRenderer.sortingOrder = PlateOrder;
            defaultPlateMaterial = plateRenderer.sharedMaterial;

            var machineObject = new GameObject("Layered Machine");
            machineObject.transform.SetParent(worldRoot, false);
            machineView = machineObject.AddComponent<LayeredMachineView>();
            machineView.SetSorting(SortingLayer.NameToID("Default"), MachineOrder);

            // The indicator path of T617: a one-slot grid that holds the visual of the machine's state, and the indicator view that reads it with the profile's cue anchors. The grid's own
            // catalog is empty, so it draws no machine art: the layered view draws the machine.
            var gridObject = new GameObject("Slot Grid (state only)");
            gridObject.transform.SetParent(worldRoot, false);
            slotGrid = gridObject.AddComponent<SlotGridView>();
            slotGrid.SetLayout(oneCellLayout);
            var emptyCatalog = new PresentationSpriteCatalog();
            emptyCatalog.Configure(Array.Empty<PresentationSpriteEntry>());
            slotGrid.Configure(emptyCatalog);

            var indicatorObject = new GameObject("Machine Indicator View");
            indicatorObject.transform.SetParent(worldRoot, false);
            indicatorView = indicatorObject.AddComponent<MachineIndicatorView>();
        }

        // ------------------------------------------------------------------------------------------------ actions

        /// <summary>Shows the first machine of direction <paramref name="index"/> (A, B, C), or its empty or error line.</summary>
        public void SelectDirection(int index)
        {
            if (index < 0 || index >= entries.Length)
            {
                return;
            }

            ClearPpu192SideBySide();
            directionIndex = index;
            viewProblem = string.Empty;
            infoFrameKey = -1;
            LeaveMeshLook();
            DestroyPlate();
            var entry = entries[index];
            if (!entry.IsReady)
            {
                machineView.Configure(null, null, null, null);
                plateRenderer.enabled = false;
                SetIndicator(null);
                ApplyCamera();
                return;
            }

            if (entry.IsMesh)
            {
                SelectMesh(entry);
                return;
            }

            var origin = oneCellLayout.AnchorOf(new BuildingLocationId(0));
            machineView.transform.position = new Vector3(origin.x, origin.y, 0f);
            if (!machineView.Configure(entry.Catalog, entry.Layout, additiveMaterial, multiplyMaterial))
            {
                viewProblem = "Direction " + entry.DirectionId + ": layered view failed: " + machineView.Problem;
                plateRenderer.enabled = false;
                SetIndicator(null);
                ApplyCamera();
                return;
            }

            BuildPlate(entry.Profile, origin);
            SetIndicator(entry);
            var machine = machineView.WorldBounds;
            var plate = plateRenderer.bounds;
            var min = new Vector2(Mathf.Min(machine.min.x, plate.min.x), Mathf.Min(machine.min.y, plate.min.y));
            var max = new Vector2(Mathf.Max(machine.max.x, plate.max.x), Mathf.Max(machine.max.y, plate.max.y));
            // The state indicator and its plate sit at the profile's cue anchor, partly above the hull: they are part of what must fit above the panel.
            var glyph = entry.Profile.CueAnchors.IndicatorBox();
            min = new Vector2(Mathf.Min(min.x, origin.x + glyph.xMin), Mathf.Min(min.y, origin.y + glyph.yMin));
            max = new Vector2(Mathf.Max(max.x, origin.x + glyph.xMax), Mathf.Max(max.y, origin.y + glyph.yMax));
            contentBounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            machineView.Advance(lastMilliseconds, reducedMotion, MachineRunning);
            FitToScreen();
        }

        /// <summary>
        /// Draws another machine of the selected sprite direction in place of its first machine (T618: the Smelter, Press, Assembler, the Miner stage and tier, the Depot of look A), from the
        /// direction's own validated catalog. The plate, the indicator and the camera stay as they are. Returns false (with <see cref="StatusMessage"/> unchanged) for a mesh direction, a
        /// direction that is not ready or a layout whose key the catalog lacks; the first machine stays drawn then.
        /// </summary>
        public bool ShowMachine(LayeredMachineLayout layout)
        {
            var entry = SelectedEntry;
            if (entry == null || !entry.IsReady || entry.IsMesh || layout == null)
            {
                return false;
            }

            ClearPpu192SideBySide();
            if (!machineView.Configure(entry.Catalog, layout, additiveMaterial, multiplyMaterial))
            {
                machineView.Configure(entry.Catalog, entry.Layout, additiveMaterial, multiplyMaterial);
                return false;
            }

            infoFrameKey = -1;
            machineView.Advance(lastMilliseconds, reducedMotion, MachineRunning);
            return true;
        }

        /// <summary>The import PPU of the B rules and the PPU of the one-machine test (brief B section 14); the 192 px sprite is drawn at <see cref="Ppu192DrawScale"/>.</summary>
        public const float ImportPpu = 128f;

        public const float TestPpu = 192f;
        public const float Ppu192DrawScale = ImportPpu / TestPpu;

        /// <summary>Half the distance between the two machines of the side-by-side, in world units: a little over the width of the Miner base (3.5 units).</summary>
        public const float SideBySideHalfGap = 1.9f;

        private GameObject ppu192Object;
        private Vector3 ppu192RestoreOrigin;
        private Rect ppu192RestoreBounds;

        /// <summary>True while the one-machine 192 px test is on screen (see <see cref="ToggleMinerPpu192SideBySide"/>).</summary>
        public bool Ppu192SideBySideShown => ppu192Object != null;

        /// <summary>The key of the 192 px Miner base of direction B (dev only).</summary>
        public const string Ppu192Key = "F007-B-MACHINE-MINER-PPU192";

        /// <summary>Removes the 192 px side-by-side if it is shown and puts the machine view and the framing back as they were; a no-op otherwise.</summary>
        private void ClearPpu192SideBySide()
        {
            if (ppu192Object == null)
            {
                return;
            }

            Destroy(ppu192Object);
            ppu192Object = null;
            machineView.transform.position = ppu192RestoreOrigin;
            contentBounds = ppu192RestoreBounds;
        }

        /// <summary>
        /// T622 (brief B section 14, dev only): shows the B Miner base at 128 px per unit (left) and at 192 px per unit (right, drawn at 2/3 scale of its 128 PPU import, which is 192 PPU) side by side at
        /// the same world size, for the owner-run Pixel session. Returns the new state (true = shown). It needs the B direction and the 192 px sprite in its catalog (the prototype profile only, never
        /// a release build) and does nothing else: a second call restores the single machine.
        /// </summary>
        public bool ToggleMinerPpu192SideBySide()
        {
            if (ppu192Object != null)
            {
                var restored = SelectedEntry;
                ClearPpu192SideBySide();
                if (restored != null && restored.IsReady && !restored.IsMesh)
                {
                    machineView.Configure(restored.Catalog, restored.Layout, additiveMaterial, multiplyMaterial);
                    infoFrameKey = -1;
                    machineView.Advance(lastMilliseconds, reducedMotion, MachineRunning);
                    FitToScreen();
                }

                return false;
            }

            var entry = SelectedEntry;
            if (entry == null || !entry.IsReady || entry.IsMesh || entry.DirectionId != "B" || !entry.Catalog.TryGetEntry(Ppu192Key, out _) || !entry.Catalog.TryGetEntry("F003-MACHINE-MINER", out _))
            {
                return false;
            }

            ppu192RestoreOrigin = machineView.transform.position;
            ppu192RestoreBounds = contentBounds;
            machineView.transform.position = ppu192RestoreOrigin + new Vector3(-SideBySideHalfGap, 0f, 0f);
            if (!machineView.Configure(entry.Catalog, LayeredMachineLayout.SingleKey("miner-128", "F003-MACHINE-MINER"), additiveMaterial, multiplyMaterial))
            {
                machineView.Configure(entry.Catalog, entry.Layout, additiveMaterial, multiplyMaterial);
                machineView.transform.position = ppu192RestoreOrigin;
                return false;
            }

            ppu192Object = new GameObject("ppu192-miner");
            ppu192Object.transform.SetParent(machineView.transform.parent, false);
            ppu192Object.transform.position = ppu192RestoreOrigin + new Vector3(SideBySideHalfGap, 0f, 0f);
            ppu192Object.transform.localScale = new Vector3(Ppu192DrawScale, Ppu192DrawScale, 1f);
            var second = ppu192Object.AddComponent<LayeredMachineView>();
            second.SetSorting(SortingLayer.NameToID("Default"), MachineOrder);
            if (!second.Configure(entry.Catalog, LayeredMachineLayout.SingleKey("miner-192", Ppu192Key), additiveMaterial, multiplyMaterial))
            {
                Destroy(ppu192Object);
                ppu192Object = null;
                machineView.transform.position = ppu192RestoreOrigin;
                machineView.Configure(entry.Catalog, entry.Layout, additiveMaterial, multiplyMaterial);
                return false;
            }

            var left = machineView.WorldBounds;
            var right = second.WorldBounds;
            var min = Vector2.Min(Vector2.Min(left.min, right.min), contentBounds.min);
            var max = Vector2.Max(Vector2.Max(left.max, right.max), contentBounds.max);
            contentBounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            infoFrameKey = -1;
            FitToScreen();
            return true;
        }

        /// <summary>The next of the six machine states (Running, Waiting, Missing input, Storage full, Paused, Inactive); the indicator follows.</summary>
        public void CycleState()
        {
            machineState = FirstMachineShowcaseModel.NextState(machineState);
            infoFrameKey = -1;
            RenderIndicator();
            StepLamps(0f);
            RefreshMachineMotion();
        }

        public void SetState(MachineVisualState state)
        {
            machineState = state;
            infoFrameKey = -1;
            RenderIndicator();
            StepLamps(0f);
            RefreshMachineMotion();
        }

        /// <summary>Only a Running machine animates (T618): every other state holds the still frame 0 of the layered machine (A and B). The motion of direction C mesh is T627.</summary>
        public bool MachineRunning => machineState == MachineVisualState.Running;

        private void RefreshMachineMotion()
        {
            if (machineView != null && machineView.IsConfigured)
            {
                machineView.Advance(lastMilliseconds, reducedMotion, MachineRunning);
            }

            AdvanceMesh();
        }

        public void ToggleUpgradeGlyph()
        {
            upgradeGlyph = !upgradeGlyph;
            infoFrameKey = -1;
            RenderIndicator();
        }

        public void ToggleReducedMotion()
        {
            reducedMotion = !reducedMotion;
            infoFrameKey = -1;
            machineView.Advance(lastMilliseconds, reducedMotion, MachineRunning);
            AdvanceMesh();
        }

        public void SetReducedMotion(bool value)
        {
            reducedMotion = value;
            infoFrameKey = -1;
            machineView.Advance(lastMilliseconds, reducedMotion, MachineRunning);
            AdvanceMesh();
        }

        public void SetScale(int value)
        {
            scale = Mathf.Clamp(value, 1, FirstMachineShowcaseModel.MaximumScale);
            infoFrameKey = -1;
            ApplyCamera();
        }

        public void FitToScreen()
        {
            var entry = SelectedEntry;
            if (entry == null || !entry.IsReady)
            {
                scale = fitScale = 1;
                ApplyCamera();
                return;
            }

            var panelPx = PanelHeightPixels();
            var size = ViewportPixels;
            fitScale = FirstMachineShowcaseModel.FitScale(size.x, size.y - panelPx, entry.Profile.PixelsPerUnit, contentBounds.width, contentBounds.height);
            scale = fitScale;
            infoFrameKey = -1;
            ApplyCamera();
        }

        /// <summary>Advances the presentation clock to <paramref name="presentationMilliseconds"/> (unscaled time since the scene started) and shows the frames of that time.</summary>
        public void Tick(long presentationMilliseconds)
        {
            lastMilliseconds = presentationMilliseconds;
            if (machineView != null && machineView.IsConfigured)
            {
                machineView.Advance(presentationMilliseconds, reducedMotion, MachineRunning);
            }

            AdvanceMesh();
        }

        private void AdvanceMesh()
        {
            if (meshLookActive && meshView != null && meshView.IsConfigured)
            {
                // T627 (checkpoint-2 finding 2): the mesh holds its rest pose, as the layered view does, when reduced motion is on or the machine is not running.
                meshView.Advance(lastMilliseconds, reducedMotion, MachineRunning);
            }
        }

        /// <summary>The content key of the C machine drawn now (the Miner until another is shown).</summary>
        public string MeshMachineKey => meshKey;

        /// <summary>
        /// Draws another mesh machine of direction C (T627: Smelter, Press, Assembler, Miner stage 1 and tier 1, the Depot in one fill state) in place of the Miner, from the profile's own binding of the key.
        /// The state, the upgrade glyph, reduced motion and the clay frame stay. Returns false (nothing changes) outside the one-machine look of C or for a key that the profile does not bind.
        /// </summary>
        public bool ShowMeshMachine(string key)
        {
            var entry = SelectedEntry;
            if (entry == null || !entry.IsReady || !entry.IsMesh || fixtureActive || MeshMachineCatalog.For(key) == null || entry.Profile.MeshPrefabFor(key) == null)
            {
                return false;
            }

            var previous = meshKey;
            meshKey = key;
            SelectDirection(directionIndex);
            if (meshKey == key && meshView != null && meshView.IsConfigured)
            {
                return true;
            }

            // the configure failed: the key goes back to the one that was drawn, and that machine is drawn again
            meshKey = previous;
            SelectDirection(directionIndex);
            return false;
        }

        /// <summary>Shows the next mesh machine of the cycle (the Miner, its stage and tier, Smelter, Press, Assembler, the four Depot states); the info block of direction C is the button for it on the device.</summary>
        public bool CycleMeshMachine() => ShowMeshMachine(MeshMachineCatalog.Next(meshKey).Key);

        private void Update()
        {
            Tick((long)((Time.unscaledTimeAsDouble - startTime) * 1000.0));
            StepLamps(Time.unscaledDeltaTime);
            if (fixtureActive)
            {
                fixture.Tick(Time.unscaledTime, fixtureStatsSeconds);
            }
        }

        // ------------------------------------------------------------------------------------------------ direction C: the mesh look

        /// <summary>
        /// Shows the first machine of direction C (T626): applies the profile's dev render pipeline (N1: a missing asset logs the coded error, keeps the 2D renderer and draws nothing), builds the dusk key light, the lamp pool
        /// and the lit floor, puts the Miner mesh on its plate and the indicator above it. Everything built here is undone by <see cref="LeaveMeshLook"/>.
        /// </summary>
        private void SelectMesh(FirstMachineEntry entry)
        {
            var profile = entry.Profile;
            SaveAmbient();
            if (fixtureVariant != FloorVariant.None)
            {
                SelectWorldFixture(entry);
                return;
            }

            var applied = DevRenderPipelineSwitch.ApplyFor(profile, message => ErrorSink(message));
            if (applied == ProfileRenderer.Missing)
            {
                viewProblem = "Direction " + entry.DirectionId + ": " + profile.RendererProblem();
                machineView.Configure(null, null, null, null);
                plateRenderer.enabled = false;
                SetIndicator(null);
                ApplyCamera();
                return;
            }

            meshLookActive = true;
            EnsureMeshRig();
            machineView.Configure(null, null, null, null);
            var meshPrefab = meshKey == MeshMachineCatalog.MinerKey ? entry.MeshPrefab : profile.MeshPrefabFor(meshKey);
            if (meshPrefab == null || !meshView.Configure(meshPrefab, profile.SortOrders, profile.MeshDepth, clayMaterial, MeshMachineCatalog.For(meshKey)))
            {
                viewProblem = "Direction " + entry.DirectionId + ": mesh view failed: " + (meshPrefab == null ? "no mesh prefab for " + meshKey : meshView.Problem);
                LeaveMeshLook();
                plateRenderer.enabled = false;
                SetIndicator(null);
                ApplyCamera();
                return;
            }

            meshRig.SetActive(true);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.20f, 0.23f, 0.30f);
            worldCamera.allowMSAA = false;
            worldCamera.allowHDR = false;
            worldCamera.farClipPlane = 60f;

            var origin = oneCellLayout.AnchorOf(new BuildingLocationId(0));
            var plateCentre = new Vector2(origin.x, origin.y + CueAnchors.PlateCentreAbovePivotPixels / StateCueGeometry.ArtPixelsPerCell);
            meshView.Place(plateCentre, plateCentre.y, 0);
            meshView.SetVisible(true);
            meshView.SetClay(clayOn);
            BuildPlate(profile, origin);
            plateRenderer.sortingLayerName = "WorldDeck";
            plateRenderer.sortingOrder = 0;
            BuildLitFloor(profile, plateCentre);
            SetIndicator(entry);

            var mesh = meshView.WorldRect;
            var plate = plateRenderer.bounds;
            var min = new Vector2(Mathf.Min(mesh.xMin, plate.min.x), Mathf.Min(mesh.yMin, plate.min.y));
            var max = new Vector2(Mathf.Max(mesh.xMax, plate.max.x), Mathf.Max(mesh.yMax, plate.max.y));
            var glyph = profile.CueAnchors.IndicatorBox();
            min = new Vector2(Mathf.Min(min.x, origin.x + glyph.xMin), Mathf.Min(min.y, origin.y + glyph.yMin));
            max = new Vector2(Mathf.Max(max.x, origin.x + glyph.xMax), Mathf.Max(max.y, origin.y + glyph.yMax));
            contentBounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            emissiveLevel = MachineLampLevel.For(machineState);
            meshView.SetLampLevel(emissiveLevel);
            AdvanceMesh();
            StepLamps(1f);
            FitToScreen();
        }

        /// <summary>
        /// The synthetic whole-world fixture (variant A: the shipped 2D renderer, no mesh; B to D: the Universal dev pipeline): twelve static Miners on the shipped 4 x 3 lattice, the depot lamp and the Q7 pool, a floor that
        /// covers the fit-all view, the floor variant applied. Undone by <see cref="LeaveMeshLook"/> like the one-machine look.
        /// </summary>
        private void SelectWorldFixture(FirstMachineEntry entry)
        {
            var profile = entry.Profile;
            var variant = fixtureVariant;
            machineView.Configure(null, null, null, null);
            plateRenderer.enabled = false;
            SetIndicator(null);
            EnsureMeshRig();
            lampPool.Clear();
            if (variant != FloorVariant.A2DUnlit)
            {
                var applied = DevRenderPipelineSwitch.ApplyFor(profile, message => ErrorSink(message));
                if (applied == ProfileRenderer.Missing)
                {
                    viewProblem = "Direction " + entry.DirectionId + ": " + profile.RendererProblem();
                    ApplyCamera();
                    return;
                }

                meshLookActive = true;
                EnsureMeshRig();
                meshRig.SetActive(true);
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.20f, 0.23f, 0.30f);
                worldCamera.allowMSAA = false;
                worldCamera.allowHDR = false;
                worldCamera.farClipPlane = 60f;
            }

            fixtureActive = true;
            fixture = fixture ?? new C1WholeWorldFixture();
            if (variant != FloorVariant.A2DUnlit)
            {
                fixture.BuildMachines(worldRoot, profile, entry.MeshPrefab, clayMaterial, lampPool);
                contentBounds = fixture.ContentRect;
            }
            else
            {
                fixture.Clear();
                contentBounds = LatticeLayoutBuilder.Shipped(WorldOrientation.Portrait).Bounds;
            }

            FitToScreen();
            var size = ViewportPixels;
            var halfHeight = worldCamera.orthographicSize;
            var halfWidth = halfHeight * size.x / Mathf.Max(1, size.y);
            var centre = (Vector2)worldCamera.transform.position;
            var view = Rect.MinMaxRect(centre.x - halfWidth, centre.y - halfHeight, centre.x + halfWidth, centre.y + halfHeight);
            fixture.BuildFloor(worldRoot, profile, view, size, variant, floorKeyMaterial, floorLampMaterial, defaultPlateMaterial, lampPool);
            infoFrameKey = -1;
        }

        // The ambient light of the scene is saved before any path of C can fail and restored only when it was saved: a failed mesh view writes nothing over the scene's skybox ambient.
        private void SaveAmbient()
        {
            if (ambientSaved)
            {
                return;
            }

            savedAmbientMode = RenderSettings.ambientMode;
            savedAmbientLight = RenderSettings.ambientLight;
            ambientSaved = true;
        }

        private void RestoreAmbient()
        {
            if (!ambientSaved)
            {
                return;
            }

            RenderSettings.ambientMode = savedAmbientMode;
            RenderSettings.ambientLight = savedAmbientLight;
            ambientSaved = false;
        }

        private void EnsureMeshRig()
        {
            if (meshView != null)
            {
                return;
            }

            var viewObject = new GameObject("Mesh Machine");
            viewObject.transform.SetParent(worldRoot, false);
            meshView = viewObject.AddComponent<MeshMachineView>();

            meshRig = new GameObject("Direction C Lights");
            meshRig.transform.SetParent(transform, false);
        // T650: the shipped look path (MeshLookLighting) owns the key light and ambient in the real scene; running this rig next to an applied C world doubles the key light.
            var keyObject = new GameObject("Key light");
            keyObject.transform.SetParent(meshRig.transform, false);
            keyLight = keyObject.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = DuskKeyLight.Colour;
            keyLight.intensity = 1f;
            keyLight.shadows = LightShadows.None;
            keyObject.transform.rotation = DuskKeyLight.LightRotation();
            var poolObject = new GameObject("Lamp pool");
            poolObject.transform.SetParent(meshRig.transform, false);
            lampPool = poolObject.AddComponent<LampPool>();
            lampPool.Build();
            meshRig.SetActive(false);
        }

        /// <summary>
        /// Leaves the mesh look (any other direction, an invalid C, Back or a destroyed showcase): hides the mesh, turns the lamps and the floor off, gives the sprite renderers their original
        /// material and sorting, restores the ambient light and puts the shipped 2D renderer back. A and B never see any of C.
        /// </summary>
        private void LeaveMeshLook()
        {
            if (!meshLookActive && !fixtureActive && !DevRenderPipelineSwitch.IsApplied)
            {
                return;
            }

            meshLookActive = false;
            if (fixtureActive && fixture != null)
            {
                fixture.Clear();
            }

            fixtureActive = false;
            if (meshView != null)
            {
                meshView.SetVisible(false);
            }

            if (lampPool != null)
            {
                lampPool.Clear();
            }

            if (meshRig != null)
            {
                meshRig.SetActive(false);
            }

            RestoreAmbient();

            DestroyLitFloor();
            if (plateRenderer != null)
            {
                plateRenderer.sharedMaterial = defaultPlateMaterial;
                plateRenderer.sortingLayerName = "Default";
                plateRenderer.sortingOrder = PlateOrder;
            }

            if (indicatorView != null)
            {
                indicatorView.SetSpriteMaterial(null);
                indicatorView.SetSortOrders(null);
            }

            if (worldCamera != null)
            {
                worldCamera.farClipPlane = 30f;
            }

            DevRenderPipelineSwitch.Restore();
        }

        public void ToggleClay() => SetClay(!clayOn);

        /// <summary>The clay frame (brief C section 7): the exact mesh in the same pose, camera and scale with the neutral clay material. A no-op outside direction C.</summary>
        public void SetClay(bool value)
        {
            clayOn = value;
            infoFrameKey = -1;
            if (meshLookActive && meshView != null)
            {
                meshView.SetClay(clayOn);
            }
        }

        /// <summary>
        /// Advances the lamp pool, the emissive level and the floor chunks by <paramref name="deltaSeconds"/> (0 applies the current state at once). The one machine of the showcase is the selected
        /// machine: its lamp is a candidate while its state has lights on (Running full, Paused dimmed, stopped states off).
        /// </summary>
        public void StepLamps(float deltaSeconds)
        {
            if (!meshLookActive || meshView == null || !meshView.IsConfigured)
            {
                return;
            }

            var target = MachineLampLevel.For(machineState);
            emissiveLevel = LampFade.Step(emissiveLevel, target, deltaSeconds, reducedMotion || deltaSeconds <= 0f);
            meshView.SetLampLevel(emissiveLevel);
            lampCandidates.Clear();
            lampPositions.Clear();
            lampCandidates.Add(new LampCandidate(0, false, true, target, 0f, 0));
            lampPositions.Add(meshView.LampLightPosition);
            lampPool.Apply(lampCandidates, lampPositions, deltaSeconds <= 0f ? 1f : deltaSeconds, reducedMotion || deltaSeconds <= 0f);
            UpdateFloorChunks();
        }

        // The lit floor (G2): a grid of chunk sprites around the plate, each a renderer of its own; a chunk that a real lamp reaches reads the lamp loop, every other chunk the key and ambient only.
        private void BuildLitFloor(LookProfile profile, Vector2 plateCentre)
        {
            DestroyLitFloor();
            var pitch = profile.LayoutPitch.OrDefault.PitchWorld;
            var chunkWidth = pitch.x * 2f;
            var chunkHeight = pitch.y * 2f;
            const int columns = 5;
            const int rows = 5;
            var ppu = profile.PixelsPerUnit;
            var width = Mathf.Max(8, Mathf.RoundToInt(chunkWidth * ppu));
            var height = Mathf.Max(8, Mathf.RoundToInt(chunkHeight * ppu));
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, false) { name = "showcase-floor-chunk", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var fill = new Color32(54, 62, 80, 255);
            var pixels = new Color32[width * height];
            for (var i = 0; i < pixels.Length; i++)
            {
                pixels[i] = fill;
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            floorTextures.Add(texture);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
            sprite.name = "showcase-floor-chunk";
            floorSprites.Add(sprite);

            floorChunks.Add(plateRenderer);
            floorChunkRects.Add(RectOf(plateRenderer.bounds));
            for (var row = 0; row < rows; row++)
            {
                for (var column = 0; column < columns; column++)
                {
                    var centre = new Vector2(plateCentre.x + (column - (columns - 1) * 0.5f) * chunkWidth, plateCentre.y + (row - (rows - 1) * 0.5f) * chunkHeight);
                    var chunkObject = new GameObject("Floor chunk " + column + "," + row);
                    chunkObject.transform.SetParent(worldRoot, false);
                    chunkObject.transform.position = new Vector3(centre.x, centre.y, 0f);
                    var renderer = chunkObject.AddComponent<SpriteRenderer>();
                    renderer.sprite = sprite;
                    renderer.sharedMaterial = floorKeyMaterial;
                    renderer.sortingLayerName = "WorldBase";
                    renderer.sortingOrder = 0;
                    floorChunks.Add(renderer);
                    floorChunkRects.Add(RectOf(renderer.bounds));
                }
            }

            plateRenderer.sharedMaterial = floorKeyMaterial;
        }

        private static Rect RectOf(Bounds bounds) => Rect.MinMaxRect(bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y);

        private void UpdateFloorChunks()
        {
            if (floorChunks.Count == 0 || lampPool == null)
            {
                return;
            }

            lampPlanePositions.Clear();
            lampPlaneLevels.Clear();
            for (var i = 0; i < lampPool.Capacity; i++)
            {
                var light = lampPool.LightAt(i);
                lampPlanePositions.Add(light != null ? (Vector2)light.transform.position : Vector2.zero);
                lampPlaneLevels.Add(light != null && light.enabled ? 1f : 0f);
            }

            for (var i = 0; i < floorChunks.Count; i++)
            {
                var mask = LitFloorChunkPlan.LampMask(floorChunkRects[i], lampPlanePositions, lampPlaneLevels, MeshMachineView.LampHover, lampPool.Range);
                var wanted = mask != 0 ? floorLampMaterial : floorKeyMaterial;
                if (!ReferenceEquals(floorChunks[i].sharedMaterial, wanted))
                {
                    floorChunks[i].sharedMaterial = wanted;
                }
            }
        }

        private void DestroyLitFloor()
        {
            for (var i = floorChunks.Count - 1; i >= 0; i--)
            {
                if (floorChunks[i] != null && floorChunks[i] != plateRenderer)
                {
                    Destroy(floorChunks[i].gameObject);
                }
            }

            floorChunks.Clear();
            floorChunkRects.Clear();
            foreach (var sprite in floorSprites)
            {
                Destroy(sprite);
            }

            foreach (var texture in floorTextures)
            {
                Destroy(texture);
            }

            floorSprites.Clear();
            floorTextures.Clear();
        }

        // ------------------------------------------------------------------------------------------------ indicator, plate, camera

        private void SetIndicator(FirstMachineEntry entry)
        {
            if (entry == null || !entry.IsReady)
            {
                visuals[0] = FirstMachineShowcaseModel.VisualFor(MachineVisualState.Running, false);
                indicatorView.gameObject.SetActive(false);
                return;
            }

            indicatorView.gameObject.SetActive(true);
            slotGrid.LegacyUpgradeMarker = !entry.Profile.UsesPlatedIndicators; // T656: one upgrade cue per slot
            indicatorView.Configure(entry.Catalog, entry.Profile.CueAnchors);
            indicatorView.Bind(slotGrid);
            // Direction C (F1, F2): an explicit sprite material under the Universal renderer, and the indicator order of the profile's sort table above every mesh. Null for A and B.
            indicatorView.SetSpriteMaterial(entry.IsMesh && meshView != null ? meshView.SpriteMaterial : null);
            indicatorView.SetSortOrders(entry.IsMesh ? entry.Profile.SortOrders : null);
            // T656 (R1): a look with a fixed indicator size holds the plate at that many points on the showcase camera, at the showcase's panel scale.
            indicatorView.UseFixedScreenSize(entry.Profile.IndicatorScreenPoints > 0f ? worldCamera : null, () => ViewportPixelsPerPoint, entry.Profile.IndicatorScreenPoints);
            RenderIndicator();
        }

        private void RenderIndicator()
        {
            if (indicatorView == null || !MachineShown)
            {
                return;
            }

            visuals[0] = FirstMachineShowcaseModel.VisualFor(machineState, upgradeGlyph);
            slotGrid.Render(visuals);
        }

        private void BuildPlate(LookProfile profile, Vector2 origin)
        {
            // A neutral 2:1 floor plate of the profile's own lattice cell (no F007 floor art exists yet; T618 and T631 own it). Its width is the pitch, so the plate shows the footprint a
            // machine of this look owns; it sits where the F006 plate sits under the footprint pivot.
            var ppu = profile.PixelsPerUnit;
            var pitch = profile.LayoutPitch.OrDefault.PitchWorld;
            var width = Mathf.Max(8, Mathf.RoundToInt(pitch.x * ppu));
            var height = Mathf.Max(4, Mathf.RoundToInt(pitch.x * ppu * 0.5f));
            plateTexture = new Texture2D(width, height, TextureFormat.RGBA32, false, false) { name = "showcase-plate", filterMode = FilterMode.Point };
            var pixels = new Color32[width * height];
            var fill = new Color32(58, 66, 80, 255);
            var rim = new Color32(30, 36, 46, 255);
            var halfW = width * 0.5f;
            var halfH = height * 0.5f;
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var d = Mathf.Abs((x + 0.5f - halfW) / halfW) + Mathf.Abs((y + 0.5f - halfH) / halfH);
                    var edge = 1f - 1.6f / halfH;
                    pixels[y * width + x] = d > 1f ? new Color32(0, 0, 0, 0) : d > edge ? rim : fill;
                }
            }

            plateTexture.SetPixels32(pixels);
            plateTexture.Apply(false, false);
            plateSprite = Sprite.Create(plateTexture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
            plateSprite.name = "showcase-plate";
            plateRenderer.sprite = plateSprite;
            plateRenderer.enabled = true;
            plateRenderer.transform.position = new Vector3(origin.x, origin.y + CueAnchors.PlateCentreAbovePivotPixels / StateCueGeometry.ArtPixelsPerCell, 0f);
        }

        private void DestroyPlate()
        {
            if (plateRenderer != null)
            {
                plateRenderer.sprite = null;
            }

            if (plateSprite != null)
            {
                Destroy(plateSprite);
                plateSprite = null;
            }

            if (plateTexture != null)
            {
                Destroy(plateTexture);
                plateTexture = null;
            }
        }

        private float PanelHeightPixels()
        {
            var ppp = ViewportPixelsPerPoint;
            var safe = ViewportSafeArea;
            var size = ViewportPixels;
            var rects = FirstMachineShowcaseModel.Layout(size.x / ppp, size.y / ppp, safe.xMin / ppp, (size.x - safe.xMax) / ppp, safe.yMin / ppp);
            return rects.PanelHeight * ppp;
        }

        private void ApplyCamera()
        {
            if (worldCamera == null)
            {
                return;
            }

            var entry = SelectedEntry;
            var ppu = entry != null && entry.IsReady ? entry.Profile.PixelsPerUnit : FirstMachineShowcaseModel.ReferencePixelsPerUnit;
            worldCamera.orthographicSize = FirstMachineShowcaseModel.OrthographicSize(ViewportPixels.y, scale, ppu);
            var centre = entry != null && entry.IsReady ? contentBounds.center : Vector2.zero;
            // The content sits in the area above the control panel: lower the camera by half the panel, then snap to whole screen pixels so art pixels stay on the pixel grid.
            var pixelWorld = 1f / (scale * ppu);
            var x = Mathf.Round(centre.x / pixelWorld) * pixelWorld;
            var y = Mathf.Round((centre.y - PanelHeightPixels() * 0.5f * pixelWorld) / pixelWorld) * pixelWorld;
            worldCamera.transform.position = new Vector3(x, y, -10f);
        }

        // ------------------------------------------------------------------------------------------------ controls (IMGUI, dev tooling)

        private void OnGUI()
        {
            if (entries.Length == 0)
            {
                return;
            }

            var ppp = FirstMachineShowcaseModel.PixelsPerPoint(Screen.dpi);
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(ppp, ppp, 1f));
            try
            {
                DrawControls(ppp);
            }
            finally
            {
                GUI.matrix = previous;
            }
        }

        private void EnsureStyles()
        {
            if (buttonStyle != null)
            {
                return;
            }

            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = (int)FirstMachineShowcaseModel.ButtonFontPoints, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            selectedStyle = new GUIStyle(buttonStyle) { fontStyle = FontStyle.Bold };
            infoStyle = new GUIStyle(GUI.skin.box) { fontSize = (int)FirstMachineShowcaseModel.InfoFontPoints, alignment = TextAnchor.UpperLeft, wordWrap = true, normal = { textColor = Color.white } };
            messageStyle = new GUIStyle(GUI.skin.box) { fontSize = 18, alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = Color.white } };
        }

        private void DrawControls(float ppp)
        {
            EnsureStyles();
            var safe = Screen.safeArea;
            var widthPoints = Screen.width / ppp;
            var heightPoints = Screen.height / ppp;
            var rects = FirstMachineShowcaseModel.Layout(widthPoints, heightPoints, safe.xMin / ppp, (Screen.width - safe.xMax) / ppp, safe.yMin / ppp);

            var message = StatusMessage;
            if (!string.IsNullOrEmpty(message))
            {
                var box = new Rect(MarginInsetX(rects), heightPoints * 0.22f, rects.Info.width, 96f);
                GUI.Box(box, message, messageStyle);
            }

            RefreshInfo(ppp);
            GUI.Box(rects.Info, infoText, infoStyle);
            if (meshLookActive && !fixtureActive && GUI.Button(rects.Info, GUIContent.none, GUIStyle.none))
            {
                CycleMeshMachine();
            }

            var previousBackground = GUI.backgroundColor;
            for (var i = 0; i < rects.Directions.Length; i++)
            {
                var id = FirstMachineShowcaseModel.DirectionIds[i];
                var available = entries[i].IsReady;
                var selected = i == directionIndex;
                GUI.backgroundColor = selected ? new Color(0.25f, 0.55f, 0.95f, 1f) : previousBackground;
                var label = FirstMachineShowcaseModel.DirectionLabel(id, selected, available);
                if (GUI.Button(rects.Directions[i], label, selected ? selectedStyle : buttonStyle))
                {
                    meshKey = MeshMachineCatalog.MinerKey;
                    SelectDirection(i);
                }
            }

            GUI.backgroundColor = previousBackground;
            var canGoBack = SceneManager.sceneCountInBuildSettings > 0;
            var enabled = GUI.enabled;
            GUI.enabled = canGoBack;
            if (GUI.Button(rects.Back, FirstMachineShowcaseModel.BackLabel, buttonStyle))
            {
                SceneManager.LoadScene(0);
            }

            GUI.enabled = enabled;

            if (GUI.Button(rects.State, FirstMachineShowcaseModel.StateButtonLabel(machineState), buttonStyle))
            {
                CycleState();
            }

            if (GUI.Button(rects.Upgrade, FirstMachineShowcaseModel.UpgradeLabel(upgradeGlyph), buttonStyle))
            {
                ToggleUpgradeGlyph();
            }

            if (GUI.Button(rects.ReducedMotion, FirstMachineShowcaseModel.ReducedMotionLabel(reducedMotion), buttonStyle))
            {
                ToggleReducedMotion();
            }

            if (GUI.Button(rects.ScaleDown, FirstMachineShowcaseModel.ScaleDownLabel, buttonStyle))
            {
                SetScale(scale - 1);
            }

            if (GUI.Button(rects.ScaleUp, FirstMachineShowcaseModel.ScaleUpLabel, buttonStyle))
            {
                SetScale(scale + 1);
            }

            if (GUI.Button(rects.Fit, FirstMachineShowcaseModel.FitLabel, buttonStyle))
            {
                FitToScreen();
            }

            var clayEnabled = GUI.enabled;
            GUI.enabled = meshLookActive;
            if (GUI.Button(rects.Clay, FirstMachineShowcaseModel.ClayLabel(clayOn), buttonStyle))
            {
                ToggleClay();
            }

            GUI.enabled = clayEnabled;
        }

        private static float MarginInsetX(ShowcaseControlRects rects) => rects.Info.x;

        private void RefreshInfo(float ppp)
        {
            var entry = SelectedEntry;
            if (fixtureActive && fixture != null && entry != null)
            {
                if (infoFrameKey == 7)
                {
                    return;
                }

                infoFrameKey = 7;
                infoText = "C whole-world fixture (synthetic), floor " + fixture.Variant + "\nMachines " + fixture.Machines.Count + ", floor renderers " + fixture.Chunks.Count + ", lamp chunks " + fixture.LampChunkCount
                    + "\nReached share " + fixture.ReachedShare.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ", pool lamps " + fixture.PoolSize + ", scale " + scale + "x";
                return;
            }

            if (entry != null && entry.IsReady && entry.IsMesh && meshLookActive && meshView.IsConfigured)
            {
                var poseKey = Mathf.RoundToInt(meshView.CarriageS * 100f) * 100000 + Mathf.RoundToInt(meshView.SpinDegrees) * 100 + Mathf.RoundToInt(emissiveLevel * 10f) * 2 + (clayOn ? 1 : 0)
                    + lampPool.ActiveCount * 1000000000;
                if (poseKey == infoFrameKey)
                {
                    return;
                }

                infoFrameKey = poseKey;
                infoText = FirstMachineShowcaseModel.MeshInfoText(entry.DirectionId, entry.Profile.Id, entry.Profile.PixelsPerUnit, scale, fitScale, machineState, reducedMotion,
                    meshView.CarriageS, meshView.SpinDegrees, emissiveLevel, lampPool.ActiveCount, clayOn, meshView.Spec.Label);
                return;
            }

            var key = entry == null ? 0 : (machineView.BaseFrame + 1) * 1000 + (machineView.OverlayFrame + 1);
            if (key == infoFrameKey)
            {
                return;
            }

            infoFrameKey = key;
            if (entry == null || !entry.IsReady)
            {
                infoText = "First-machine showcase (dev only)" + (entry == null ? string.Empty : "\nDirection " + entry.DirectionId + ": no machine to draw.");
                return;
            }

            infoText = FirstMachineShowcaseModel.InfoText(entry.DirectionId, entry.Profile.Id, entry.Profile.PixelsPerUnit, entry.Profile.Filtering, scale, fitScale, machineState,
                reducedMotion, machineView.BaseFrame, machineView.BaseFrameCount, machineView.OverlayFrame, machineView.OverlayFrameCount);
        }

        private void OnDestroy()
        {
            LeaveMeshLook();
            DestroyPlate();
        }
    }
}
