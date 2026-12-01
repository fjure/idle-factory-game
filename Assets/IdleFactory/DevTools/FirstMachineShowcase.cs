using System;
using System.Collections.Generic;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using UnityEngine;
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

        private const int PlateOrder = 0;
        private const int MachineOrder = 10;

        [SerializeField] private Direction[] directions = Array.Empty<Direction>();
        [SerializeField] private Material additiveMaterial;
        [SerializeField] private Material multiplyMaterial;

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

            directionIndex = index;
            viewProblem = string.Empty;
            infoFrameKey = -1;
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
            machineView.Advance(lastMilliseconds, reducedMotion);
            FitToScreen();
        }

        /// <summary>The next of the six machine states (Running, Waiting, Missing input, Storage full, Paused, Inactive); the indicator follows.</summary>
        public void CycleState()
        {
            machineState = FirstMachineShowcaseModel.NextState(machineState);
            infoFrameKey = -1;
            RenderIndicator();
        }

        public void SetState(MachineVisualState state)
        {
            machineState = state;
            infoFrameKey = -1;
            RenderIndicator();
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
            machineView.Advance(lastMilliseconds, reducedMotion);
        }

        public void SetReducedMotion(bool value)
        {
            reducedMotion = value;
            infoFrameKey = -1;
            machineView.Advance(lastMilliseconds, reducedMotion);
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
                machineView.Advance(presentationMilliseconds, reducedMotion);
            }
        }

        private void Update() => Tick((long)((Time.unscaledTimeAsDouble - startTime) * 1000.0));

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
            indicatorView.Configure(entry.Catalog, entry.Profile.CueAnchors);
            indicatorView.Bind(slotGrid);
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
        }

        private static float MarginInsetX(ShowcaseControlRects rects) => rects.Info.x;

        private void RefreshInfo(float ppp)
        {
            var entry = SelectedEntry;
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

        private void OnDestroy() => DestroyPlate();
    }
}
