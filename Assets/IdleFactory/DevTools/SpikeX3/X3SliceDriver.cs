using System;
using System.Globalization;
using System.IO;
using IdleFactory.DevTools.SpikeD2.Anim;
using IdleFactory.Run.Application;
using IdleFactory.Unity.Presentation;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Debug = UnityEngine.Debug;

namespace IdleFactory.DevTools.SpikeX3
{
    /// <summary>
    /// F007-X3.1 Unity vertical slice (SPIKE ONLY, DevTools scene <c>F007X3Slice</c>, built by <c>D2SpikeBuilder.BuildX3Slice</c>). Ties the real Core run
    /// (<see cref="X3SliceGame"/>), the plate-registered portrait camera (<see cref="X3SliceCamera"/>), the D2 animation (<see cref="X3SliceAnimator"/>) and the
    /// UI Toolkit dock (<see cref="X3SliceUi"/>). Views delegate every gameplay decision to Core commands.
    /// Run options (<c>persistentDataPath/x3slice-cmd.txt</c>, key=value): <c>preset=small|dense</c>, <c>motion=full|reduced|off</c>, <c>text=1|2</c>,
    /// <c>prestige=n</c>, <c>select=slot</c>, <c>warmup</c>, <c>sample</c> (seconds; logs <c>X3SLICE warmup-done</c> and one <c>X3SLICE result</c> line).
    /// </summary>
    public sealed class X3SliceDriver : MonoBehaviour
    {
        public const string LogTag = "X3SLICE";
        public const float TargetMachineFraction = 220f / 1080f;   // brief: a machine about 200-240 px wide on a 1080 px wide screen

        [SerializeField] private TextAsset gameplayContent;
        [SerializeField] private TextAsset animDefinition;
        [SerializeField] private RenderPipelineAsset pipeline;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private SpriteRenderer plate;
        [SerializeField] private Sprite[] plates = Array.Empty<Sprite>();   // index (level - 1) * 4 + era, null where no plate was delivered
        [SerializeField] private GameObject fallbackFloor;
        [SerializeField] private Material[] materialBank = Array.Empty<Material>();
        [SerializeField] private int materialSets = 3;
        [SerializeField] private X3SlotRig[] slotRigs = Array.Empty<X3SlotRig>();
        [SerializeField] private X3EnvRig[] envRigs = Array.Empty<X3EnvRig>();
        [SerializeField] private Sprite[] cueSprites = Array.Empty<Sprite>();
        [SerializeField] private string[] cueKeys = Array.Empty<string>();
        [SerializeField] private SpriteRenderer[] puffs = Array.Empty<SpriteRenderer>();
        [SerializeField] private UIDocument document;
        [SerializeField] private string[] machineNames = Array.Empty<string>();   // display names per Core type index

        private X3SliceGame game;
        private X3SliceCamera rig;
        private X3SliceAnimator animator;
        private X3SliceUi ui;
        private readonly X3BuyHold hold = new X3BuyHold();
        private X3BuyStep step = X3BuyStep.One;
        private X3Motion motion = X3Motion.Full;
        private X3FactoryPreset preset = X3FactoryPreset.Dense;
        private long prestige = -1;   // -1 = the preset's own era (DefaultPrestige) unless the cmd file names one
        private float textScale = 1f;
        private int selected = -1;
        private X3DockSide dockSide = X3DockSide.Bottom;
        private bool detailsOpen;
        private bool manualTime;
        private float now;
        private float uiTimer;
        private string feedback = "";
        private readonly X3HitTarget[] hits = new X3HitTarget[16];
        private int hitCount;
        private int pendingSelect = -1;

        // pointer gestures on the world layer
        private int primaryPointer = -1, secondPointer = -1;
        private Vector2 primaryPos, secondPos, downPos;
        private bool dragged;

        // measurement
        private float warmup = -1f, sample = 30f;
        private bool sampling, done;
        private const int MaxSamples = 8192;
        private readonly float[] frameMs = new float[MaxSamples];
        private readonly long[] gcFrame = new long[MaxSamples];
        private readonly long[] setPass = new long[MaxSamples];
        private readonly long[] drawCalls = new long[MaxSamples];
        private readonly double[] cpuMs = new double[MaxSamples];
        private readonly double[] gpuMs = new double[MaxSamples];
        private readonly double[] evalUs = new double[MaxSamples];
        private readonly long[] evalBytes = new long[MaxSamples];
        private readonly FrameTiming[] timing = new FrameTiming[1];
        private readonly System.Diagnostics.Stopwatch evalWatch = new System.Diagnostics.Stopwatch();
        private int frames;
        private int probeLevel, probeControls, probeFixSmall = 4000, probeFixLarge = 80000;   // X5 animation CPU probe (cmd: probe, probectl, probefixsmall, probefixlarge)
        private AnimCpuProbe probe;
        private ProfilerRecorder gcRec, setPassRec, drawRec;
        private RenderPipelineAsset previousPipeline;
        private bool pipelineSwapped;

        public X3SliceGame Game => game;
        public X3SliceCamera CameraRig => rig;
        public X3SliceAnimator Animator => animator;
        public X3SliceUi Ui => ui;
        public int Selected => selected;
        public X3DockSide DockSide => dockSide;
        public X3BuyHold Hold => hold;
        public X3BuyStep Step => step;
        public X3SlotRig[] SlotRigs => slotRigs;
        public string Feedback => feedback;
        public float TextScale => textScale;

        public void Configure(TextAsset content, TextAsset definition, RenderPipelineAsset universal, Camera cam, SpriteRenderer plateRenderer, Sprite[] plateSprites, GameObject floor,
            Material[] bank, int sets, X3SlotRig[] slots, X3EnvRig[] env, Sprite[] cues, string[] keys, SpriteRenderer[] puffPool, UIDocument uiDocument, string[] names)
        {
            gameplayContent = content;
            animDefinition = definition;
            pipeline = universal;
            worldCamera = cam;
            plate = plateRenderer;
            plates = plateSprites;
            fallbackFloor = floor;
            materialBank = bank;
            materialSets = sets;
            slotRigs = slots;
            envRigs = env;
            cueSprites = cues;
            cueKeys = keys;
            puffs = puffPool;
            document = uiDocument;
            machineNames = names;
        }

        // ------------------------------------------------------------------ set-up

        private void Awake()
        {
            if (pipeline != null && QualitySettings.renderPipeline != pipeline)
            {
                previousPipeline = QualitySettings.renderPipeline;
                pipelineSwapped = true;
                QualitySettings.renderPipeline = pipeline;
            }

            Screen.orientation = ScreenOrientation.Portrait;   // FR-011b: the slice runs portrait only (the project setting belongs to T700)
            Application.targetFrameRate = 60;
            ReadCommand(Path.Combine(Application.persistentDataPath, "x3slice-cmd.txt"));
            game = new X3SliceGame(gameplayContent.bytes);
            game.Upgraded += OnUpgraded;
            game.Built += OnBuilt;
            game.Expanded += OnExpanded;
            rig = new X3SliceCamera(worldCamera);
            var doc = JsonUtility.FromJson<AnimDocument>(animDefinition.text);
            animator = new X3SliceAnimator(doc, materialBank, materialSets, slotRigs, envRigs, cueSprites, cueKeys, puffs, worldCamera.transform.rotation);
            if (probeLevel > 0)
            {
                probe = new AnimCpuProbe(probeLevel, probeControls, probeFixSmall, probeFixLarge, "state+event+advance", "pose-eval", "transform-writes", "material-swaps(subset)");
                animator.Probe = probe;
            }

            gcRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            setPassRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            drawRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
        }

        private void Start()
        {
            if (DevToolsRuntime.Host != null)
            {
                DevToolsRuntime.Host.SetActive(false);
            }

            if (ui == null)
            {
                BuildUi();
            }

            LoadPreset(preset, prestige < 0 ? DefaultPrestige(preset) : prestige, true);
            animator.SetMotion(motion);
            SetTextScale(textScale);
            if (pendingSelect >= 0)
            {
                Select(pendingSelect);
            }

            Debug.Log(LogTag + " start preset=" + preset + " motion=" + motion + " prestige=" + prestige + " screen=" + Screen.width + "x" + Screen.height + " api=" + SystemInfo.graphicsDeviceType);
        }

        private void OnDestroy()
        {
            if (pipelineSwapped)
            {
                QualitySettings.renderPipeline = previousPipeline;   // editor play sessions must not leave the dev pipeline in the quality settings
            }

            gcRec.Dispose();
            setPassRec.Dispose();
            drawRec.Dispose();
        }

        private void ReadCommand(string path)
        {
            if (!File.Exists(path))
            {
                return;
            }

            var ci = CultureInfo.InvariantCulture;
            foreach (var raw in File.ReadAllLines(path))
            {
                var line = raw.Trim();
                var eq = line.IndexOf('=');
                if (eq <= 0)
                {
                    continue;
                }

                var key = line.Substring(0, eq).Trim();
                var value = line.Substring(eq + 1).Trim();
                switch (key)
                {
                    case "preset": preset = value == "small" ? X3FactoryPreset.Small : X3FactoryPreset.Dense; break;
                    case "motion": motion = value == "off" ? X3Motion.Off : value == "reduced" ? X3Motion.Reduced : X3Motion.Full; break;
                    case "text": textScale = value == "2" ? 2f : 1f; break;
                    case "prestige": long.TryParse(value, NumberStyles.Integer, ci, out prestige); break;
                    case "select": int.TryParse(value, NumberStyles.Integer, ci, out pendingSelect); break;
                    case "warmup": float.TryParse(value, NumberStyles.Float, ci, out warmup); break;
                    case "sample": float.TryParse(value, NumberStyles.Float, ci, out sample); break;
                    case "probe": int.TryParse(value, NumberStyles.Integer, ci, out probeLevel); break;
                    case "probectl": int.TryParse(value, NumberStyles.Integer, ci, out probeControls); break;
                    case "probefixsmall": int.TryParse(value, NumberStyles.Integer, ci, out probeFixSmall); break;
                    case "probefixlarge": int.TryParse(value, NumberStyles.Integer, ci, out probeFixLarge); break;
                }
            }
        }

        /// <summary>Tests and editor captures: drive time by <see cref="Advance"/> instead of the frame clock.</summary>
        public void UseManualTime(bool manual) => manualTime = manual;

        // ------------------------------------------------------------------ public intents (UI, tests, captures)

        /// <summary>
        /// The era each preset shows by default (coordinator, 2026-12-18): small stays in era 0 (Mechanisch, brick floor),
        /// dense shows era 2 (Automatisiert, tiled concrete floor), so the two states also show two looks of the era axis (brief §3).
        /// Prestige is the visual era axis only; the Core economy is the same in both.
        /// </summary>
        public static long DefaultPrestige(X3FactoryPreset p) => p == X3FactoryPreset.Dense ? 2 : 0;

        public void LoadPreset(X3FactoryPreset p, long prestigeCount, bool reframe)
        {
            var eraBefore = animator.Era;
            preset = p;
            prestige = Math.Max(0, prestigeCount);
            game.Start(p, prestige);
            CloseDock();
            animator.Instant = true;
            animator.SetEra(X3Era.Of(prestige));
            PresentAll(true);
            animator.Instant = false;
            ApplyPlate();
            if (reframe)
            {
                FrameDefault();
            }

            RefreshUi(true);
            if (eraBefore != animator.Era)
            {
                feedback = "";
            }
        }

        public void SetMotion(X3Motion m)
        {
            motion = m;
            animator.SetMotion(m);
            RefreshUi(true);
        }

        public void SetTextScale(float s)
        {
            textScale = s;
            ui?.ApplyTextScale(s);
            RefreshUi(true);
            if (selected >= 0)
            {
                PlaceDock();
            }
        }

        /// <summary>The dev sheet's prestige stepper: the run restarts from the preset with that prestige history; the era change plays the prestige wave (Full).</summary>
        public void SetPrestige(long count)
        {
            var eraBefore = animator.Era;
            LoadPreset(preset, count, false);
            var eraAfter = animator.Era;
            if (eraAfter != eraBefore)
            {
                animator.Instant = true;
                animator.SetEra(eraBefore);
                animator.Instant = false;
                animator.SetEra(eraAfter);
            }
        }

        public void SetStep(X3BuyStep s)
        {
            step = s;
            hold.Cancel();
            RefreshUi(true);
        }

        /// <summary>Buys one quantity step on the selected machine (tap, one hold repeat, or Enter/Space).</summary>
        public int BuyStep()
        {
            if (selected < 0 || game.Slots[selected].Status != SlotStatus.Occupied)
            {
                return 0;
            }

            var bought = game.BuyLevels(selected, X3BuyHold.Levels(step), out var paid, out var reason);
            feedback = bought > 0 ? "+" + bought + (bought == 1 ? " Stufe" : " Stufen") + " · −" + Money(paid) : ReasonText(reason);
            if (bought > 0 && reason != null && reason != RunReasons.LevelMax)
            {
                feedback += " (" + ReasonText(reason) + ")";
            }

            RefreshUi(true);
            return bought;
        }

        public bool BuildOn(int slot, int typeIndex)
        {
            var ok = game.Build(slot, typeIndex, out var reason);
            feedback = ok ? Name(typeIndex) + " gebaut" : ReasonText(reason);
            RefreshUi(true);
            return ok;
        }

        public bool ExpandHall()
        {
            var ok = game.Expand(out var reason);
            feedback = ok ? "Halle erweitert" : ReasonText(reason);
            RefreshUi(true);
            return ok;
        }

        public void Select(int slot)
        {
            if (slot < 0 || slot >= game.MaxSlots || X3SlotRule.LookOf(game.Slots[slot].Status, game.Slots[slot].UnlocksAtLevel, game.FactoryLevel) == X3SlotLook.Hidden)
            {
                CloseDock();
                return;
            }

            hold.Cancel();
            selected = slot;
            feedback = "";
            ui.Dock.style.display = DisplayStyle.Flex;
            RefreshUi(true);
            PlaceDock();
        }

        public void CloseDock()
        {
            selected = -1;
            hold.Cancel();
            if (ui != null)
            {
                ui.Dock.style.display = DisplayStyle.None;
                ui.Selection.style.visibility = Visibility.Hidden;
            }
        }

        /// <summary>A tap in panel points on the world layer: the nearest enlarged hit box (X3-03), or close the dock.</summary>
        public int TapWorld(Vector2 panelPoint)
        {
            BuildHitTargets();
            var slot = X3HitTargets.Pick(hits, hitCount, panelPoint);
            if (slot >= 0)
            {
                Select(slot);
            }
            else
            {
                CloseDock();
            }

            return slot;
        }

        /// <summary>Advances the run, the presentation and the UI by dt (manual time for tests and captures).</summary>
        public void Advance(float dt)
        {
            now += dt;
            game.Tick(dt);
            PresentAll(false);
            if (probe != null)
            {
                probe.PreControls();
                evalWatch.Restart();
                probe.BeginStep();
                animator.Step(dt);
                probe.EndStep(animator.LastPosedSlots, animator.LastEventSlots, animator.LastPoseWrites, animator.LastMaterialSwaps);
                evalWatch.Stop();
                probe.PostControls();
            }
            else
            {
                evalWatch.Restart();
                animator.Step(dt);
                evalWatch.Stop();
            }

            var steps = hold.Update(now);
            for (var i = 0; i < steps; i++)
            {
                if (BuyStep() == 0)
                {
                    hold.Cancel();
                    break;
                }
            }

            uiTimer -= dt;
            if (uiTimer <= 0f)
            {
                uiTimer = 0.25f;
                RefreshUi(false);
                if (selected >= 0)
                {
                    UpdateSelectionFrame();
                }
            }
        }

        // ------------------------------------------------------------------ frame

        private void Update()
        {
            if (manualTime)
            {
                return;
            }

            var dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            var before = ThreadBytes();
            Advance(dt);
            Sample(threadBytesOk ? ThreadBytes() - before : -1);
        }

        private bool threadBytesOk = true;

        private long ThreadBytes()
        {
            if (!threadBytesOk)
            {
                return 0;
            }

            try
            {
                return GC.GetAllocatedBytesForCurrentThread();
            }
            catch (Exception)
            {
                threadBytesOk = false;   // not every scripting backend implements it; the frame recorder still reports GC per frame
                return 0;
            }
        }

        private void PresentAll(bool instant)
        {
            var slots = game.Slots;
            for (var s = 0; s < slotRigs.Length && s < game.MaxSlots; s++)
            {
                var st = slots[s];
                var look = X3SlotRule.LookOf(st.Status, st.UnlocksAtLevel, game.FactoryLevel);
                var occupied = look == X3SlotLook.Machine;
                var visual = occupied ? (int)X3StateMap.Of(st.View) : 0;
                animator.Present(s, occupied ? st.TypeIndex : -1, occupied ? X3Stage.OfLevel(st.Level) : 0, visual, look == X3SlotLook.Free, look == X3SlotLook.Locked);
            }
        }

        private void OnUpgraded(int slot, int from, int to)
        {
            if (X3Stage.OfLevel(from) == X3Stage.OfLevel(to))
            {
                animator.Upgrade(slot);
            }
        }

        private void OnBuilt(int slot, int type)
        {
            PresentAll(false);
            animator.Construct(slot);
        }

        private void OnExpanded(int level)
        {
            PresentAll(false);
            for (var s = 0; s < game.MaxSlots; s++)
            {
                if (game.Slots[s].Status == SlotStatus.Empty && s >= game.Catalog.FactoryLevels[level - 2].SlotCount)
                {
                    animator.Unlock(s);
                }
            }

            ApplyPlate();
        }

        // ------------------------------------------------------------------ plate and camera

        /// <summary>The factory-level axis: the plate of the hall level and era. Levels without a delivered plate use the next delivered larger hall (L5), then L1.</summary>
        public Sprite PlateFor(int level, int era)
        {
            Sprite Of(int l) => (l - 1) * 4 + era < plates.Length ? plates[(l - 1) * 4 + era] : null;
            return Of(level) ?? Of(5) ?? Of(1);
        }

        private void ApplyPlate()
        {
            var sprite = PlateFor(game.FactoryLevel, animator.Era);
            if (plate != null)
            {
                plate.sprite = sprite;
                plate.enabled = sprite != null;
                if (sprite != null)
                {
                    // camera-locked at a fixed distance; its width fills the base frame exactly (focal and lens shift then move plate and world together)
                    var d = plate.transform.localPosition.z;
                    var width = d * X3Layout.SensorWidth / rig.BaseFocal;
                    var s = width / sprite.bounds.size.x;
                    plate.transform.localScale = new Vector3(s, s, 1f);
                }
            }

            if (fallbackFloor != null)
            {
                fallbackFloor.SetActive(sprite == null);
            }
        }

        /// <summary>Adaptive default framing: zoom so the median built machine is about 220 px of 1080 (scaled to the screen), centred on the built machines.</summary>
        public void FrameDefault()
        {
            rig.Set(1f, Vector2.zero);
            var count = 0;
            var centre = Vector3.zero;
            var widths = new float[16];
            for (var s = 0; s < game.MaxSlots; s++)
            {
                if (game.Slots[s].Status != SlotStatus.Occupied)
                {
                    continue;
                }

                var b = SlotBounds(s);
                widths[count++] = rig.ScreenRect(b).width;
                centre += b.center;
            }

            if (count == 0)
            {
                return;
            }

            Array.Sort(widths, 0, count);
            var median = widths[count / 2];
            var want = TargetMachineFraction * worldCamera.pixelWidth;
            rig.Set(want / Mathf.Max(1f, median), Vector2.zero);
            rig.Place(centre / count, new Vector2(0.5f, 0.55f));
        }

        public Bounds SlotBounds(int slot)
        {
            var r = slotRigs[slot];
            var type = animator.ShownType(slot);
            if (type >= 0)
            {
                var m = r.machines[type];
                var v = animator.ShownVariant(slot);
                if (v >= 0)
                {
                    // localBounds are in the slot anchor's frame (world-aligned, unrotated): the box's screen width is the machine's silhouette width
                    var lb = m.variants[v].localBounds;
                    return new Bounds(r.anchor.TransformPoint(lb.center), Vector3.Scale(lb.size, r.anchor.lossyScale));
                }
            }

            return new Bounds(r.anchor.position + Vector3.up * 0.4f, new Vector3(2.8f, 0.8f, 2.8f));
        }

        private float PanelScale => ui != null && ui.Root.layout.width > 0f ? ui.Root.layout.width / Mathf.Max(1, worldCamera.pixelWidth) : 1f;

        /// <summary>The projected rectangle of a slot in panel points (y down).</summary>
        public Rect SlotPanelRect(int slot)
        {
            var r = rig.ScreenRect(SlotBounds(slot));
            var k = PanelScale;
            var h = worldCamera.pixelHeight;
            return Rect.MinMaxRect(r.xMin * k, (h - r.yMax) * k, r.xMax * k, (h - r.yMin) * k);
        }

        public int BuildHitTargets()
        {
            hitCount = 0;
            for (var s = 0; s < game.MaxSlots && s < slotRigs.Length; s++)
            {
                var st = game.Slots[s];
                if (X3SlotRule.LookOf(st.Status, st.UnlocksAtLevel, game.FactoryLevel) == X3SlotLook.Hidden)
                {
                    continue;
                }

                hits[hitCount++] = new X3HitTarget { Slot = s, Visual = SlotPanelRect(s) };
            }

            X3HitTargets.Resolve(hits, hitCount);
            return hitCount;
        }

        public X3HitTarget[] HitTargets => hits;

        public int HitCount => hitCount;

        private void PlaceDock()
        {
            if (selected < 0 || ui == null)
            {
                return;
            }

            var root = ui.Root.layout;
            var sel = SlotPanelRect(selected);
            var safe = Screen.safeArea;
            var k = PanelScale;
            var safeTop = (Screen.height - safe.yMax) * k;
            var safeBottom = safe.yMin * k;
            dockSide = X3DockPlacement.SideFor(sel, root.height, safeTop + TopBarHeight, safeBottom);
            var dockH = Mathf.Min(DockHeight(), root.height * DockMaxShare);
            ApplyDockSide(dockH, safeTop, safeBottom);
            var dy = X3DockPlacement.ScrollToClear(sel, dockSide, root.height, dockH, safeTop, safeBottom, TopBarHeight);
            if (Mathf.Abs(dy) > 0.5f)
            {
                // auto-scroll: move the world on screen by dy points (positive = down)
                rig.PanPixels(new Vector2(0f, -dy / k));
            }

            // where the camera has no pan room left (the whole hall already fits, or the plate edge is reached), the dock gives way:
            // it shrinks to the space beside the selection and its content scrolls (X3-04 before X3-06; never below MinDockHeight)
            sel = SlotPanelRect(selected);
            var room = dockSide == X3DockSide.Bottom
                ? root.height - safeBottom - sel.yMax - X3DockPlacement.Margin
                : sel.yMin - X3DockPlacement.Margin - safeTop - TopBarHeight;
            if (room < dockH && room >= MinDockHeight)
            {
                dockH = Mathf.Floor(room);
                ApplyDockSide(dockH, safeTop, safeBottom);
            }

            UpdateSelectionFrame();
        }

        private float TopBarHeight => ui != null ? ui.TopBar.layout.height + (ui.DevSheet.style.visibility == Visibility.Visible ? ui.DevSheet.layout.height : 0f) : 0f;

        /// <summary>The dock may take at most this share of the panel height; beyond it the dock content scrolls (X3-06 at 200 % text).</summary>
        public const float DockMaxShare = 0.5f;

        /// <summary>The dock never shrinks below this (points): the header plus one row of 44 pt controls.</summary>
        public const float MinDockHeight = 140f;

        private float DockHeight()
        {
            // the content's own height, never the dock's laid-out height: that one is already clamped by the previous maxHeight,
            // so reading it back would freeze the first guess and cut the last control off (coordinator early-look note 1)
            var content = ui.DockContent.layout.height;
            if (float.IsNaN(content) || content <= 1f)
            {
                return 260f * Mathf.Max(1f, textScale * 0.8f);
            }

            var box = ui.Dock.resolvedStyle;
            return Mathf.Ceil(content + box.paddingTop + box.paddingBottom + box.borderTopWidth + box.borderBottomWidth);
        }

        /// <summary>True when the whole dock content fits without scrolling.</summary>
        public bool DockFitsWithoutScroll => ui != null && ui.DockContent.layout.height <= ui.DockScroll.contentViewport.layout.height + 0.5f;

        private void ApplyDockSide(float maxHeight, float safeTop, float safeBottom)
        {
            var d = ui.Dock.style;
            if (d.maxHeight.keyword != StyleKeyword.Undefined || Mathf.Abs(d.maxHeight.value.value - maxHeight) > 0.5f)
            {
                d.maxHeight = maxHeight;   // written only on a real change, so the GeometryChanged re-placement settles in one pass
            }
            if (dockSide == X3DockSide.Bottom)
            {
                d.top = StyleKeyword.Auto;
                d.bottom = safeBottom;
            }
            else
            {
                d.bottom = StyleKeyword.Auto;
                d.top = safeTop + TopBarHeight;
            }
        }

        private void UpdateSelectionFrame()
        {
            if (selected < 0)
            {
                return;
            }

            var hit = X3HitTargets.Enlarge(SlotPanelRect(selected));
            var s = ui.Selection.style;
            s.left = hit.x;
            s.top = hit.y;
            s.width = hit.width;
            s.height = hit.height;
            s.visibility = Visibility.Visible;
        }

        /// <summary>The dock and the selection in panel points, after layout (tests).</summary>
        public Rect DockPanelRect => ui.Dock.worldBound;

        // ------------------------------------------------------------------ UI

        private void BuildUi()
        {
            if (document == null)
            {
                return;
            }

            ui = new X3SliceUi(document.rootVisualElement);
            ui.SetBuildOptions(BuildLabels());
            ui.SellButton.clicked += () =>
            {
                var cash = game.SellAll();
                feedback = cash > 0 ? "Verkauft: +" + Money(cash) : "Nichts zu verkaufen";
                RefreshUi(true);
            };
            ui.ExpandButton.clicked += () => ExpandHall();
            ui.DockExpand.clicked += () => ExpandHall();
            ui.MenuButton.clicked += () =>
            {
                var show = ui.DevSheet.style.visibility != Visibility.Visible;
                ui.DevSheet.style.visibility = show ? Visibility.Visible : Visibility.Hidden;
                ui.DevSheet.pickingMode = show ? PickingMode.Position : PickingMode.Ignore;
            };
            ui.DevSheet.pickingMode = PickingMode.Ignore;
            ui.PresetButtons[0].clicked += () => LoadPreset(X3FactoryPreset.Small, DefaultPrestige(X3FactoryPreset.Small), true);
            ui.PresetButtons[1].clicked += () => LoadPreset(X3FactoryPreset.Dense, DefaultPrestige(X3FactoryPreset.Dense), true);
            ui.MotionButtons[0].clicked += () => SetMotion(X3Motion.Full);
            ui.MotionButtons[1].clicked += () => SetMotion(X3Motion.Reduced);
            ui.MotionButtons[2].clicked += () => SetMotion(X3Motion.Off);
            ui.TextButtons[0].clicked += () => SetTextScale(1f);
            ui.TextButtons[1].clicked += () => SetTextScale(2f);
            ui.PrestigeDown.clicked += () => SetPrestige(prestige - 1);
            ui.PrestigeUp.clicked += () => SetPrestige(prestige + 1);
            ui.AutoSell.clicked += () =>
            {
                game.AutoSellAll(!game.AutoSellOn);
                RefreshUi(true);
            };
            ui.DockClose.clicked += CloseDock;
            for (var i = 0; i < 4; i++)
            {
                var s = (X3BuyStep)i;
                ui.Qty[i].clicked += () => SetStep(s);
            }

            for (var i = 0; i < ui.BuildButtons.Length; i++)
            {
                var type = i;
                ui.BuildButtons[i].clicked += () =>
                {
                    if (selected >= 0)
                    {
                        BuildOn(selected, type);
                    }
                };
            }

            ui.Dock.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                if (selected >= 0)
                {
                    PlaceDock();   // the dock's real height is known after its first layout (and after a text-scale reflow)
                }
            });
            ui.DetailsToggle.clicked += () =>
            {
                detailsOpen = !detailsOpen;
                ui.SetDetailsOpen(detailsOpen);
            };
            ui.SetDetailsOpen(false);

            // hold-to-buy (X3-05)
            var buy = ui.BuyButton;
            buy.RegisterCallback<PointerDownEvent>(e =>
            {
                buy.CapturePointer(e.pointerId);
                hold.Press(now);
                e.StopPropagation();
            });
            buy.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (hold.IsPressed && !buy.worldBound.Contains(e.position))
                {
                    hold.Cancel();
                    feedback = "Abgebrochen";
                }
            });
            buy.RegisterCallback<PointerUpEvent>(e =>
            {
                if (buy.HasPointerCapture(e.pointerId))
                {
                    buy.ReleasePointer(e.pointerId);
                }

                if (!hold.IsPressed)
                {
                    return;
                }

                if (!buy.worldBound.Contains(e.position))
                {
                    hold.Cancel();
                    return;
                }

                var n = hold.Release(now);
                for (var i = 0; i < n; i++)
                {
                    BuyStep();
                }
            });
            buy.RegisterCallback<PointerCaptureOutEvent>(_ => hold.Cancel());
            buy.RegisterCallback<FocusOutEvent>(_ => hold.Cancel());
            buy.RegisterCallback<KeyDownEvent>(e => OnBuyKey(e.keyCode), TrickleDown.TrickleDown);

            // world gestures: tap selects, one-finger drag scrolls (lens shift), two-finger pinch or the wheel zooms (focal length)
            var w = ui.World;
            w.RegisterCallback<PointerDownEvent>(e =>
            {
                if (primaryPointer < 0)
                {
                    primaryPointer = e.pointerId;
                    primaryPos = downPos = e.position;
                    dragged = false;
                    w.CapturePointer(e.pointerId);
                }
                else if (secondPointer < 0)
                {
                    secondPointer = e.pointerId;
                    secondPos = e.position;
                    dragged = true;
                }
            });
            w.RegisterCallback<PointerMoveEvent>(e =>
            {
                var k = PanelScale;
                if (e.pointerId == primaryPointer)
                {
                    var delta = (Vector2)e.position - primaryPos;
                    if (secondPointer >= 0)
                    {
                        PinchBy(primaryPos, e.position, secondPos, secondPos);
                    }
                    else if (dragged || (delta + primaryPos - downPos).magnitude > 8f)
                    {
                        dragged = true;
                        rig.PanPixels(new Vector2(delta.x / k, -delta.y / k));
                        UpdateSelectionFrame();
                    }

                    primaryPos = e.position;
                }
                else if (e.pointerId == secondPointer)
                {
                    PinchBy(primaryPos, primaryPos, secondPos, e.position);
                    secondPos = e.position;
                }
            });
            w.RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.pointerId == primaryPointer)
                {
                    if (w.HasPointerCapture(e.pointerId))
                    {
                        w.ReleasePointer(e.pointerId);
                    }

                    if (!dragged)
                    {
                        TapWorld(e.position);
                    }

                    primaryPointer = -1;
                    secondPointer = -1;
                }
                else if (e.pointerId == secondPointer)
                {
                    secondPointer = -1;
                }
            });
            w.RegisterCallback<WheelEvent>(e =>
            {
                var k = PanelScale;
                var px = new Vector2(e.mousePosition.x / k, worldCamera.pixelHeight - e.mousePosition.y / k);
                rig.ZoomAbout(e.delta.y < 0 ? 1.1f : 1f / 1.1f, px);
                UpdateSelectionFrame();
            });
            w.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode == KeyCode.Escape)
                {
                    CloseDock();
                }
            });
        }

        public void OnBuyKey(KeyCode key)
        {
            if (key == KeyCode.Return || key == KeyCode.KeypadEnter || key == KeyCode.Space)
            {
                for (var i = 0; i < X3BuyHold.Key(); i++)
                {
                    BuyStep();
                }
            }
            else if (key == KeyCode.Escape)
            {
                hold.Cancel();
                feedback = "Abgebrochen";
            }
        }

        private void PinchBy(Vector2 a0, Vector2 a1, Vector2 b0, Vector2 b1)
        {
            var d0 = (b0 - a0).magnitude;
            var d1 = (b1 - a1).magnitude;
            if (d0 < 4f || d1 < 4f)
            {
                return;
            }

            var k = PanelScale;
            var mid = (a1 + b1) * 0.5f;
            rig.ZoomAbout(d1 / d0, new Vector2(mid.x / k, worldCamera.pixelHeight - mid.y / k));
            UpdateSelectionFrame();
        }

        private string[] BuildLabels()
        {
            var labels = new string[game == null ? 4 : Math.Max(1, machineNames.Length)];
            for (var i = 0; i < labels.Length; i++)
            {
                labels[i] = i < machineNames.Length ? machineNames[i] : "?";
            }

            return labels;
        }

        public string Name(int typeIndex) => typeIndex >= 0 && typeIndex < machineNames.Length ? machineNames[typeIndex] : "?";

        private static string Money(long v) => v.ToString("#,0", CultureInfo.GetCultureInfo("de-DE"));

        public static string ReasonText(string reason)
        {
            switch (reason)
            {
                case null: return "";
                case RunReasons.CashInsufficient: return "Zu wenig Geld";
                case RunReasons.LevelMax: return "Höchststufe erreicht";
                case RunReasons.MachineLocked: return "Noch gesperrt";
                case RunReasons.SlotOccupied: return "Platz belegt";
                case RunReasons.SlotUnavailable: return "Platz nicht verfügbar";
                default: return reason;
            }
        }

        private long lastRevision = -1;
        private string lastCash, lastStock;

        /// <summary>Writes the UI from Core. Values that did not change are not re-formatted (keeps the per-frame allocation low).</summary>
        public void RefreshUi(bool force)
        {
            if (ui == null || game.Session == null)
            {
                return;
            }

            var cash = Money(game.Cash) + " €";
            if (force || cash != lastCash)
            {
                ui.Cash.text = cash;
                lastCash = cash;
            }

            var stock = "Lager " + Money(game.StockTotal) + "/" + Money(game.StockCapacity);
            if (force || stock != lastStock)
            {
                ui.Stock.text = stock;
                lastStock = stock;
            }

            var structural = force || game.StructureRevision != lastRevision;
            lastRevision = game.StructureRevision;
            if (structural)
            {
                ui.Hall.text = "Halle Stufe " + game.FactoryLevel + "/" + game.FactoryLevelCount;
                var f = game.FactorySnapshot();
                ui.ExpandButton.text = f.Factory.HasNext ? "Halle + (" + Money(f.Factory.NextCost) + ")" : "Halle max.";
                ui.ExpandButton.SetEnabled(f.Factory.HasNext);
                X3SliceUi.Mark(ui.PresetButtons[0], preset == X3FactoryPreset.Small);
                X3SliceUi.Mark(ui.PresetButtons[1], preset == X3FactoryPreset.Dense);
                for (var i = 0; i < 3; i++)
                {
                    X3SliceUi.Mark(ui.MotionButtons[i], (int)motion == i);
                }

                X3SliceUi.Mark(ui.TextButtons[0], textScale < 1.5f);
                X3SliceUi.Mark(ui.TextButtons[1], textScale >= 1.5f);
                X3SliceUi.Mark(ui.AutoSell, game.AutoSellOn);
                var era = X3Era.Of(prestige);
                ui.PrestigeLabel.text = "Prestige " + prestige + " · Ära " + X3Era.Names[era] + (X3Era.IsLastLook(prestige) ? " (letzte Optik)" : "");
                for (var i = 0; i < 4; i++)
                {
                    X3SliceUi.Mark(ui.Qty[i], (int)step == i);
                }
            }

            if (selected >= 0)
            {
                RefreshDock();
            }
        }

        private void RefreshDock()
        {
            var st = game.Slots[selected];
            var look = X3SlotRule.LookOf(st.Status, st.UnlocksAtLevel, game.FactoryLevel);
            var machine = look == X3SlotLook.Machine;
            var free = look == X3SlotLook.Free;
            ui.QtyRow.style.display = machine ? DisplayStyle.Flex : DisplayStyle.None;
            ui.BuyButton.style.display = machine ? DisplayStyle.Flex : DisplayStyle.None;
            ui.DetailsToggle.style.display = machine ? DisplayStyle.Flex : DisplayStyle.None;
            ui.Details.style.display = machine ? DisplayStyle.Flex : DisplayStyle.None;
            ui.BuildRow.style.display = free ? DisplayStyle.Flex : DisplayStyle.None;
            ui.DockExpand.style.display = look == X3SlotLook.Locked ? DisplayStyle.Flex : DisplayStyle.None;
            ui.DockFeedback.text = feedback;
            if (machine)
            {
                var snap = game.MachineSnapshotAt(selected);
                var visual = X3StateMap.Of(st.View);
                var stage = X3Stage.OfLevel(st.Level);
                ui.DockTitle.text = Name(st.TypeIndex) + " · Platz " + (selected + 1);
                ui.DockState.text = X3StateMap.Label[(int)visual];
                ui.DockState.style.backgroundColor = visual == MachineVisualState.Running ? new Color(0.20f, 0.42f, 0.24f) : new Color(0.55f, 0.22f, 0.16f);
                var next = X3Stage.NextStageLevel(st.Level);
                ui.DockLine1.text = "Stufe " + st.Level + "/" + snap.MaxLevel + " · Ausbau " + (stage + 1) + "/" + X3Stage.Count + (next > 0 ? " (nächster Umbau bei Stufe " + next + ")" : " (Endausbau)");
                ui.DockLine2.text = RatesText(snap.Rates);
                var cost = game.PreviewCost(selected, X3BuyHold.Levels(step), out var count);
                var qty = step == X3BuyStep.Max ? "Max (" + count + ")" : "×" + X3BuyHold.Levels(step);
                ui.BuyLabel.text = count == 0 ? (snap.Level >= snap.MaxLevel ? "Höchststufe erreicht" : "Ausbauen " + qty + " — zu wenig Geld")
                    : "Ausbauen " + qty + " — " + Money(cost) + " €" + (count < X3BuyHold.Levels(step) && step != X3BuyStep.Max ? " (nur " + count + " möglich)" : "");
                ui.BuyButton.SetEnabled(true);
                ui.DetailsText.text = "Zyklus " + (snap.Rates.CycleTicks / (double)(RunSession.TicksPerMs * 1000)).ToString("0.0#", CultureInfo.GetCultureInfo("de-DE")) + " s · Charge ×" + snap.Rates.BatchFactor
                    + " · Investiert " + Money(snap.InvestedCash) + " € · Fortschritt " + (snap.ProgressPpm / 10000) + " % · Prestige-Ära " + X3Era.Names[X3Era.Of(prestige)]
                    + " · Hold: halten wiederholt den Schritt, Loslassen beendet, Wegziehen oder Esc bricht ab; Enter/Leertaste kauft einen Schritt.";
            }
            else if (free)
            {
                ui.DockTitle.text = "Freier Bauplatz " + (selected + 1);
                ui.DockState.text = "frei";
                ui.DockState.style.backgroundColor = new Color(0.25f, 0.25f, 0.30f);
                ui.DockLine1.text = "Maschine wählen:";
                var f = game.FactorySnapshot();
                ui.DockLine2.text = "";
                for (var i = 0; i < ui.BuildButtons.Length && i < f.MachineTypes.Count; i++)
                {
                    var t = f.MachineTypes[i];
                    ui.BuildButtons[i].text = Name(i) + (t.Unlocked ? " · " + Money(t.BuildCost) + " €" : " · ab Halle " + t.UnlockLevel);
                    ui.BuildButtons[i].SetEnabled(t.Unlocked && t.Affordable);
                }
            }
            else
            {
                ui.DockTitle.text = "Gesperrter Platz " + (selected + 1);
                ui.DockState.text = "gesperrt";
                ui.DockState.style.backgroundColor = new Color(0.25f, 0.25f, 0.30f);
                ui.DockLine1.text = "Wird mit Halle Stufe " + st.UnlocksAtLevel + " frei.";
                ui.DockLine2.text = "";
            }
        }

        private string RatesText(MachineRates rates)
        {
            var s = "";
            foreach (var o in rates.Outputs)
            {
                s += "+" + o.PerMinuteText + "/min " + ResourceName(o.ResourceId) + "  ";
            }

            foreach (var i in rates.Inputs)
            {
                s += "−" + i.PerMinuteText + "/min " + ResourceName(i.ResourceId) + "  ";
            }

            return s.TrimEnd();
        }

        private static string ResourceName(string id) => id == "iron.ore" ? "Erz" : id == "iron.bar" ? "Barren" : id == "iron.plate" ? "Platten" : id == "iron.gear" ? "Zahnräder" : id;

        // ------------------------------------------------------------------ measurement

        private void Sample(long evalAlloc)
        {
            if (warmup < 0f || done)
            {
                return;
            }

            if (!sampling && now >= warmup)
            {
                sampling = true;
                frames = 0;
                Debug.Log(LogTag + " warmup-done");
            }

            if (!sampling)
            {
                return;
            }

            if (frames < MaxSamples)
            {
                frameMs[frames] = Time.unscaledDeltaTime * 1000f;
                gcFrame[frames] = gcRec.LastValue;
                setPass[frames] = setPassRec.LastValue;
                drawCalls[frames] = drawRec.LastValue;
                evalUs[frames] = evalWatch.Elapsed.TotalMilliseconds * 1000.0;
                evalBytes[frames] = evalAlloc;
                probe?.Commit(Time.realtimeSinceStartup, Time.frameCount, frameMs[frames]);
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
                {
                    cpuMs[frames] = timing[0].cpuFrameTime;
                    gpuMs[frames] = timing[0].gpuFrameTime;
                }

                frames++;
            }

            if (now >= warmup + sample || frames >= MaxSamples)
            {
                done = true;
                Report();
            }
        }

        private void Report()
        {
            var ci = CultureInfo.InvariantCulture;
            Array.Sort(frameMs, 0, frames);
            Array.Sort(evalUs, 0, frames);
            double gc = 0, sp = 0, dc = 0, cpu = 0, eb = 0;
            long gcMax = 0, ebMax = 0;
            for (var i = 0; i < frames; i++)
            {
                gc += gcFrame[i];
                gcMax = Math.Max(gcMax, gcFrame[i]);
                sp += setPass[i];
                dc += drawCalls[i];
                cpu += cpuMs[i];
                eb += evalBytes[i];
                ebMax = Math.Max(ebMax, evalBytes[i]);
            }

            var n = Math.Max(1, frames);
            Debug.Log(LogTag + " result preset=" + preset + " motion=" + motion + " prestige=" + prestige + " frames=" + frames
                + " frameMs p50=" + frameMs[n / 2].ToString("F2", ci) + " p95=" + frameMs[Math.Min(frames - 1, (int)(0.95 * frames))].ToString("F2", ci)
                + " p99=" + frameMs[Math.Min(frames - 1, (int)(0.99 * frames))].ToString("F2", ci) + " max=" + frameMs[Math.Max(0, frames - 1)].ToString("F2", ci)
                + " animEvalUs p50=" + evalUs[n / 2].ToString("F1", ci) + " p99=" + evalUs[Math.Min(frames - 1, (int)(0.99 * frames))].ToString("F1", ci)
                + " gcPerFrame mean=" + (gc / n).ToString("F1", ci) + " max=" + gcMax + " sliceUpdateBytes mean=" + (eb / n).ToString("F1", ci) + " max=" + ebMax
                + " setPass mean=" + (sp / n).ToString("F2", ci) + " drawCalls mean=" + (dc / n).ToString("F1", ci) + " ftmCpu mean=" + (cpu / n).ToString("F3", ci));
            probe?.Report(LogTag);
        }
    }
}
