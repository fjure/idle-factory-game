using System;
using System.Collections.Generic;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace IdleFactory.DevTools.SpikeD2.Anim
{
    /// <summary>
    /// F007 D2 animation study (STUDY ONLY, DevTools scene <c>F007D2AnimStudy</c>). Plays the data-driven animation definition
    /// (<c>d2-animation-study.json</c>) on the D2 spike machines: machine-specific production cycles, state poses, progression events, environmental
    /// motion and the three motion modes. The presented state of each bay comes from a scripted scenario that stands in for the simulation; the driver
    /// never decides production, it only poses parts.
    /// Run options (persistentDataPath/d2anim-cmd.txt, key=value): <c>scenario=full|states|toggle|progress|closeup</c>, <c>target=press|miner|smelter|assembler|depot|env</c>,
    /// <c>motion=full|reduced|off</c>, <c>captions=1|0</c>, <c>warmup</c>, <c>sample</c> (seconds; the frame recorders log a D2ANIM result line).
    /// Steady state allocates nothing per frame (captions use OnGUI and are for clips only).
    /// </summary>
    public sealed class D2AnimStudyDriver : MonoBehaviour
    {
        [Serializable]
        public sealed class StudyBay
        {
            public string kind;
            public int slot;
            public Transform root;
            public GameObject[] variants = Array.Empty<GameObject>();
            public GameObject[] plinths = Array.Empty<GameObject>();
            public int active;
            public int activePlinth;
            public SpriteRenderer cue;
            public D2AnimPart ring;
            public GameObject overlayFree;
            public GameObject overlayLocked;
        }

        [Serializable]
        public sealed class EnvRoot
        {
            public string id;
            public Transform root;
        }

        public const string LogTag = "D2ANIM";
        private static readonly int EmissiveId = Shader.PropertyToID("_EmissiveIntensity");

        [SerializeField] private TextAsset definition;
        [SerializeField] private RenderPipelineAsset pipeline;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Vector2 cameraTarget = new Vector2(0.62f, 2.5f);
        [SerializeField] private float portraitWidth = 9f;
        [SerializeField] private StudyBay[] bays = Array.Empty<StudyBay>();
        [SerializeField] private EnvRoot[] envRoots = Array.Empty<EnvRoot>();
        [SerializeField] private Sprite[] cueSprites = Array.Empty<Sprite>();      // waiting, missing-input, storage-full, paused, inactive, upgrade
        [SerializeField] private string[] cueKeys = Array.Empty<string>();
        [SerializeField] private SpriteRenderer[] puffPool = Array.Empty<SpriteRenderer>();
        [SerializeField] private GameObject depotRoot;

        // ------------------------------------------------------------------ compiled definition

        private sealed class Ch
        {
            public int kind;
            public int ease;
            public float[] keys;
            public D2AnimPart part;
            public Renderer[] bodies;
            public Vector3 a, b;
            public bool environment;
            public float from;
            public float last = float.NaN;
        }

        private sealed class BayRt
        {
            public StudyBay bay;
            public AnimFamily family;
            public Ch[][] channels;            // per variant
            public float cycle;
            public float offset;
            public float u;
            public int state;                  // index into doc.states
            public float blend = 1f;
            public float lamp = 1f, lampFrom = 1f, lampTarget = 1f;
            public float lastBody = -1f;
            public int upAxis;
            public Vector3 rootPosition;
            public Vector3 rootScale;
            public int evKind = -1;
            public float evStart;
            public float evLastRequest = -10f;
            public int evPendingVariant = -1;
            public int evPendingPlinth = -1;
            public bool hidden;
        }

        private AnimDocument doc;
        private AnimMotionMode mode;
        private readonly List<BayRt> rts = new List<BayRt>();
        private readonly List<BayRt> envs = new List<BayRt>();
        private MaterialPropertyBlock block;
        private float time;
        private string scenario = "full";
        private string target = "press";
        private string modeId = "full";
        private bool captions = true;
        private string caption = "";
        private float warmup = 20f, sample = 30f;
        private bool sampling, done;
        private bool manualTime;
        private int running = -1, idle, blocked, missing, full, disabled;
        private float[] puffAge;
        private Vector3[] puffVelocity;
        private float[] puffLife;
        private GUIStyle captionStyle;

        private const int MaxSamples = 8192;
        private readonly float[] frameMs = new float[MaxSamples];
        private readonly long[] gcFrame = new long[MaxSamples];
        private readonly long[] setPass = new long[MaxSamples];
        private readonly double[] cpuMs = new double[MaxSamples];
        private readonly double[] gpuMs = new double[MaxSamples];
        private readonly FrameTiming[] timing = new FrameTiming[1];
        private readonly System.Diagnostics.Stopwatch evalWatch = new System.Diagnostics.Stopwatch();
        private readonly double[] evalUs = new double[MaxSamples];
        private int frames;
        private ProfilerRecorder gcRec, setPassRec;

        public string Caption => caption;

        public void Configure(TextAsset def, RenderPipelineAsset universal, Camera cam, Vector2 target, StudyBay[] bayList, EnvRoot[] env, Sprite[] cues, string[] keys,
            SpriteRenderer[] puffs, GameObject depot)
        {
            definition = def;
            pipeline = universal;
            worldCamera = cam;
            cameraTarget = target;
            bays = bayList;
            envRoots = env;
            cueSprites = cues;
            cueKeys = keys;
            puffPool = puffs;
            depotRoot = depot;
        }

        // ------------------------------------------------------------------ set-up

        private void Awake()
        {
            if (pipeline != null)
            {
                QualitySettings.renderPipeline = pipeline;
            }

            Application.targetFrameRate = 60;
            ReadCommand(Path.Combine(Application.persistentDataPath, "d2anim-cmd.txt"));
            Init();
            gcRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            setPassRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            Debug.Log(LogTag + " start scenario=" + scenario + " target=" + target + " motion=" + modeId + " screen=" + Screen.width + "x" + Screen.height + " api=" + SystemInfo.graphicsDeviceType);
        }

        private void Start()
        {
            // the dev speed overlay covers the top of the frame; the study has no game clock to speed up
            if (DevToolsRuntime.Host != null)
            {
                DevToolsRuntime.Host.SetActive(false);
            }

            FitCamera();
        }

        private void OnDestroy()
        {
            gcRec.Dispose();
            setPassRec.Dispose();
        }

        /// <summary>Editor captures: sets the run options without the command file and drives time by <see cref="Step"/>.</summary>
        public void InitForCapture(string scenarioId, string targetId, string motionId, bool showCaptions)
        {
            scenario = scenarioId;
            target = targetId;
            modeId = motionId;
            captions = showCaptions;
            manualTime = true;
            Init();
        }

        private void ReadCommand(string path)
        {
            if (!File.Exists(path))
            {
                return;
            }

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
                var ci = System.Globalization.CultureInfo.InvariantCulture;
                switch (key)
                {
                    case "scenario": scenario = value; break;
                    case "target": target = value; break;
                    case "motion": modeId = value == "1" ? "full" : value == "0" ? "off" : value; break;
                    case "captions": captions = value != "0"; break;
                    case "warmup": float.TryParse(value, System.Globalization.NumberStyles.Float, ci, out warmup); break;
                    case "sample": float.TryParse(value, System.Globalization.NumberStyles.Float, ci, out sample); break;
                }
            }
        }

        private void Init()
        {
            doc = JsonUtility.FromJson<AnimDocument>(definition.text);
            var problems = AnimValidator.Validate(doc, null);
            foreach (var p in problems)
            {
                Debug.LogWarning(LogTag + " definition " + p.Code + " " + p.Path + " " + p.Message);
            }

            mode = Array.Find(doc.motionModes, m => m.id == modeId) ?? doc.motionModes[0];
            running = Array.FindIndex(doc.states, s => s.id == "running");
            idle = Array.FindIndex(doc.states, s => s.id == "idle");
            blocked = Array.FindIndex(doc.states, s => s.id == "blocked");
            missing = Array.FindIndex(doc.states, s => s.id == "missingInput");
            full = Array.FindIndex(doc.states, s => s.id == "storageFull");
            disabled = Array.FindIndex(doc.states, s => s.id == "disabled");
            block = new MaterialPropertyBlock();
            rts.Clear();
            envs.Clear();
            time = 0f;
            foreach (var bay in bays)
            {
                var family = Array.Find(doc.families, f => f.id == bay.kind);
                var rt = new BayRt { bay = bay, family = family, cycle = family != null ? family.cycleSeconds : 1f, offset = AnimChannels.PhaseOffset(bay.slot) };
                rt.channels = new Ch[bay.variants.Length][];
                for (var v = 0; v < bay.variants.Length; v++)
                {
                    rt.channels[v] = Compile(family, bay.variants[v].transform, false);
                }

                rt.rootPosition = bay.root.localPosition;
                rt.rootScale = bay.root.localScale;
                rt.upAxis = UpAxis(bay.variants.Length > 0 ? bay.variants[0].transform : bay.root, bay.root);
                rt.state = running;
                if (bay.ring != null)
                {
                    bay.ring.transform.localScale = Vector3.zero;
                }

                rts.Add(rt);
            }

            foreach (var env in envRoots)
            {
                var family = Array.Find(doc.environment, f => f.id == env.id);
                var rt = new BayRt { family = family, cycle = family != null ? family.cycleSeconds : 1f, state = running, offset = 0f };
                rt.channels = new[] { Compile(family, env.root, true) };
                envs.Add(rt);
            }

            puffAge = new float[puffPool.Length];
            puffLife = new float[puffPool.Length];
            puffVelocity = new Vector3[puffPool.Length];
            for (var i = 0; i < puffPool.Length; i++)
            {
                puffPool[i].enabled = false;
            }

            ScenarioSetup();
        }

        private Ch[] Compile(AnimFamily family, Transform scope, bool environment)
        {
            if (family == null || family.tracks == null)
            {
                return Array.Empty<Ch>();
            }

            var parts = scope.GetComponentsInChildren<D2AnimPart>(true);
            var list = new List<Ch>();
            foreach (var t in family.tracks)
            {
                var ch = new Ch { kind = AnimChannels.Of(t.channel), ease = AnimChannels.EaseOf(t.ease), keys = t.keys, environment = environment };
                ch.a = t.a.Length == 3 ? new Vector3(t.a[0], t.a[1], t.a[2]) : new Vector3(t.a[0], 0f, 0f);
                ch.b = t.b.Length == 3 ? new Vector3(t.b[0], t.b[1], t.b[2]) : new Vector3(t.b[0], 0f, 0f);
                if (t.target == "body")
                {
                    var bodies = new List<Renderer>();
                    foreach (var r in scope.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (r.GetComponentInParent<D2AnimPart>(true) == null || IsMoverPart(r))
                        {
                            bodies.Add(r);
                        }
                    }

                    ch.bodies = bodies.ToArray();
                    list.Add(ch);
                    continue;
                }

                foreach (var p in parts)
                {
                    if (p.id == t.target)
                    {
                        ch.part = p;
                        break;
                    }
                }

                if (ch.part != null)
                {
                    list.Add(ch);
                }
            }

            return list.ToArray();
        }

        private static bool IsMoverPart(Renderer r)
        {
            var p = r.GetComponentInParent<D2AnimPart>(true);
            return p != null && AnimChannels.IsMover(p.id);
        }

        private static int UpAxis(Transform node, Transform root)
        {
            var up = node.InverseTransformDirection(root.up);
            var ax = Mathf.Abs(up.x) >= Mathf.Abs(up.y) && Mathf.Abs(up.x) >= Mathf.Abs(up.z) ? 0 : Mathf.Abs(up.y) >= Mathf.Abs(up.z) ? 1 : 2;
            return ax;
        }

        public void FitCamera()
        {
            if (worldCamera == null)
            {
                return;
            }

            var aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            worldCamera.orthographicSize = aspect < 1f ? portraitWidth / (2f * aspect) : 5.5f;
            worldCamera.transform.position = new Vector3(cameraTarget.x, cameraTarget.y, -60f);
        }

        // ------------------------------------------------------------------ frame

        private void Update()
        {
            if (manualTime)
            {
                return;
            }

            var dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            evalWatch.Restart();
            Step(dt);
            evalWatch.Stop();
            Sample();
        }

        /// <summary>Advances the study by dt seconds: scenario, cycles, state blends, events, puffs, then writes every pose. Allocation-free.</summary>
        public void Step(float dt)
        {
            time += dt;
            Scenario(time);
            var anyRunning = false;
            for (var i = 0; i < rts.Count; i++)
            {
                var rt = rts[i];
                if (rt.state == running && rt.bay.kind != "depot" && rt.bay.variants.Length > 0 && !rt.hidden)
                {
                    anyRunning = true;
                }
            }

            for (var i = 0; i < rts.Count; i++)
            {
                var rt = rts[i];
                if (rt.bay.kind == "depot")
                {
                    SetState(i, anyRunning ? running : idle);   // the store works while production delivers (presentation of the global inventory, no logistics)
                }

                if (rt.bay.variants.Length > 0)
                {
                    Advance(rt, dt);
                    Pose(rt, rt.channels[rt.bay.active], false);
                }

                Event(rt);
            }

            for (var i = 0; i < envs.Count; i++)
            {
                var rt = envs[i];
                rt.u = mode.environment ? Mathf.Repeat(time / rt.cycle, 1f) : 0f;
                Pose(rt, rt.channels[0], true);
            }

            Puffs(dt);
        }

        private void Advance(BayRt rt, float dt)
        {
            var s = doc.states[rt.state];
            if (s.cycle == "run" && mode.machineMotion)
            {
                rt.u = Mathf.Repeat(rt.u + dt * mode.cycleSpeed / rt.cycle, 1f);
            }

            if (rt.blend < 1f)
            {
                rt.blend = mode.stateBlend ? Mathf.Min(1f, rt.blend + dt / 0.45f) : 1f;
            }

            var f = rt.blend * rt.blend * (3f - 2f * rt.blend);
            rt.lamp = rt.lampFrom + (rt.lampTarget - rt.lampFrom) * f;
        }

        /// <summary>The cycle position whose pose a channel shows: the running cycle, or the state's held pose (also the static pose of a mode that does not move).</summary>
        private float PoseU(BayRt rt, Ch ch)
        {
            if (ch.environment)
            {
                return rt.u;
            }

            var s = doc.states[rt.state];
            var moves = AnimChannels.IsTransform(ch.kind) ? mode.machineMotion : mode.machineGlowPulse;
            if (s.cycle == "run")
            {
                return moves ? Mathf.Repeat(rt.u + rt.offset, 1f) : PoseAt(rt.family, "work");
            }

            return PoseAt(rt.family, s.pose);
        }

        private static float PoseAt(AnimFamily family, string id)
        {
            if (family?.poses == null)
            {
                return 0f;
            }

            for (var i = 0; i < family.poses.Length; i++)
            {
                if (family.poses[i].id == id)
                {
                    return family.poses[i].at;
                }
            }

            return 0f;
        }

        private void Pose(BayRt rt, Ch[] channels, bool environment)
        {
            for (var c = 0; c < channels.Length; c++)
            {
                var ch = channels[c];
                if (ch.part != null)
                {
                    ch.part.scaledThisFrame = false;
                }
            }

            var f = rt.blend * rt.blend * (3f - 2f * rt.blend);
            for (var c = 0; c < channels.Length; c++)
            {
                var ch = channels[c];
                var target = AnimChannels.Weight(ch.keys, PoseU(rt, ch), ch.ease);
                var w = environment || rt.blend >= 1f ? target : ch.from + (target - ch.from) * f;
                ch.last = w;
                Apply(rt, ch, w);
            }
        }

        private void Apply(BayRt rt, Ch ch, float w)
        {
            var p = ch.part;
            switch (ch.kind)
            {
                case AnimChannels.Position:
                    p.transform.localPosition = p.restPosition + p.BlenderDelta(Vector3.LerpUnclamped(ch.a, ch.b, w));
                    break;
                case AnimChannels.Scale:
                    p.scaleThisFrame = Vector3.Scale(p.restScale, D2AnimPart.BlenderScale(Vector3.LerpUnclamped(ch.a, ch.b, w)));
                    p.scaledThisFrame = true;
                    p.transform.localScale = p.scaleThisFrame;
                    break;
                case AnimChannels.Visible:
                    p.transform.localScale = w > 0.5f ? (p.scaledThisFrame ? p.scaleThisFrame : p.restScale) : Vector3.zero;
                    break;
                case AnimChannels.Travel:
                    p.transform.localPosition = p.restPosition + p.offset + p.vector * Mathf.LerpUnclamped(ch.a.x, ch.b.x, w);
                    break;
                case AnimChannels.Plunge:
                    p.transform.localPosition = p.restPosition + p.offset * Mathf.LerpUnclamped(ch.a.x, ch.b.x, w);
                    break;
                case AnimChannels.Spin:
                case AnimChannels.Swing:
                    p.transform.localRotation = Quaternion.AngleAxis(Mathf.LerpUnclamped(ch.a.x, ch.b.x, w), p.vector) * p.restRotation;
                    break;
                case AnimChannels.Emissive:
                    var level = Mathf.LerpUnclamped(ch.a.x, ch.b.x, w);
                    if (ch.bodies != null)
                    {
                        SetBody(rt, ch.bodies, level * rt.lamp);
                    }
                    else
                    {
                        SetEmissive(p, level);
                    }

                    break;
            }
        }

        private void SetBody(BayRt rt, Renderer[] bodies, float level)
        {
            if (Mathf.Abs(level - rt.lastBody) < 0.01f)
            {
                return;
            }

            rt.lastBody = level;
            block.Clear();
            block.SetFloat(EmissiveId, level);
            for (var i = 0; i < bodies.Length; i++)
            {
                bodies[i].SetPropertyBlock(block);
            }
        }

        private void SetEmissive(D2AnimPart p, float level)
        {
            if (Mathf.Abs(level - p.lastEmissive) < 0.01f)
            {
                return;
            }

            p.lastEmissive = level;
            if (p.isSprite)
            {
                for (var i = 0; i < p.renderers.Length; i++)
                {
                    var sr = (SpriteRenderer)p.renderers[i];
                    var col = sr.color;
                    col.a = Mathf.Clamp01(level);
                    sr.color = col;
                }

                return;
            }

            block.Clear();
            block.SetFloat(EmissiveId, level);
            for (var i = 0; i < p.renderers.Length; i++)
            {
                p.renderers[i].SetPropertyBlock(block);
            }
        }

        // ------------------------------------------------------------------ state (the presented simulation state; never decided here)

        /// <summary>Presents a machine state on a bay: the cycle runs only for running; every other state eases to its pose (Reduced/Off: switches).</summary>
        public void SetState(int bayIndex, int state)
        {
            var rt = rts[bayIndex];
            if (state < 0 || rt.state == state || rt.bay.variants.Length == 0)
            {
                return;
            }

            var channels = rt.channels[rt.bay.active];
            for (var c = 0; c < channels.Length; c++)
            {
                channels[c].from = float.IsNaN(channels[c].last) ? 0f : channels[c].last;
            }

            rt.lampFrom = rt.lamp;
            rt.state = state;
            rt.lampTarget = doc.states[state].lamp;
            rt.blend = 0f;

            if (rt.bay.cue != null)
            {
                var sprite = CueSprite(doc.states[state].cue);
                rt.bay.cue.sprite = sprite;
                rt.bay.cue.enabled = sprite != null && !rt.hidden;
            }
        }

        private Sprite CueSprite(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return null;
            }

            for (var i = 0; i < cueKeys.Length; i++)
            {
                if (cueKeys[i] == key)
                {
                    return cueSprites[i];
                }
            }

            return null;
        }

        private int BayIndex(int slot)
        {
            for (var i = 0; i < rts.Count; i++)
            {
                if (rts[i].bay.slot == slot)
                {
                    return i;
                }
            }

            return -1;
        }

        // ------------------------------------------------------------------ progression events (A04): never block, never delay the simulation

        public const int EvUpgrade = 0, EvStage = 1, EvPrestige = 2, EvConstruct = 3, EvUnlock = 4;

        private AnimEventDef EventDef(int kind) => doc.events[kind];

        /// <summary>Requests a progression event. A regular upgrade within the coalesce window of the last one is merged (bulk purchases); a stage or prestige change replaces a running pulse.</summary>
        public void Request(int bayIndex, int kind, int variant = -1, int plinth = -1, float delay = 0f)
        {
            var rt = rts[bayIndex];
            var def = EventDef(kind);
            if (kind == EvUpgrade && (time - rt.evLastRequest < def.coalesceSeconds || rt.evKind == EvStage || rt.evKind == EvPrestige))
            {
                rt.evLastRequest = time;
                return;
            }

            rt.evLastRequest = time;
            if (!mode.effects)
            {
                // Reduced and Off: the new look appears at once, nothing moves
                if (variant >= 0)
                {
                    Show(rt, variant);
                }

                if (plinth >= 0)
                {
                    ShowPlinth(rt.bay, plinth);
                }

                if (kind == EvConstruct)
                {
                    SetHidden(rt, false);
                }

                if (kind == EvUnlock)
                {
                    rt.bay.overlayLocked.SetActive(false);
                    rt.bay.overlayFree.SetActive(true);
                }

                return;
            }

            rt.evKind = kind;
            rt.evStart = time + delay;
            rt.evPendingVariant = variant;
            rt.evPendingPlinth = plinth;
            if (kind == EvConstruct)
            {
                SetHidden(rt, true);
            }
        }

        private void Event(BayRt rt)
        {
            if (rt.evKind < 0)
            {
                return;
            }

            var def = EventDef(rt.evKind);
            var t = time - rt.evStart;
            if (t < 0f)
            {
                return;
            }

            var p = Mathf.Clamp01(t / def.seconds);
            var root = rt.bay.root;
            switch (rt.evKind)
            {
                case EvUpgrade:
                    root.localScale = rt.rootScale * (1f + (def.scalePeak - 1f) * Mathf.Sin(Mathf.PI * p));
                    Ring(rt, Mathf.Clamp01(t / def.ringSeconds), false);
                    break;
                case EvStage:
                case EvPrestige:
                    if (p < 0.3f)
                    {
                        SquashVariant(rt, 1f - 0.85f * (p / 0.3f));
                    }
                    else
                    {
                        if (rt.evPendingVariant >= 0)
                        {
                            SquashVariant(rt, 1f);
                            Show(rt, rt.evPendingVariant);
                            rt.evPendingVariant = -1;
                            if (def.dust)
                            {
                                Dust(root.position, 4);
                            }
                        }

                        if (rt.evPendingPlinth >= 0)
                        {
                            ShowPlinth(rt.bay, rt.evPendingPlinth);
                            rt.evPendingPlinth = -1;
                        }

                        var q = (p - 0.3f) / 0.7f;
                        var back = 1f + 2.2f * Mathf.Pow(q - 1f, 3f) + 1.2f * Mathf.Pow(q - 1f, 2f);   // ease-out with a small overshoot
                        SquashVariant(rt, Mathf.Lerp(0.15f, 1f, back));
                    }

                    Ring(rt, Mathf.Clamp01(t / def.ringSeconds), rt.evKind == EvPrestige);
                    break;
                case EvConstruct:
                    // scaffold ring stands, the machine rises out of the pit, dust when it lands; the machine works from the first frame (simulation untouched)
                    if (rt.hidden && p > 0.05f)
                    {
                        SetHidden(rt, false);
                    }

                    var rise = Mathf.Clamp01((p - 0.1f) / 0.6f);
                    rise = 1f - (1f - rise) * (1f - rise);
                    root.localPosition = rt.rootPosition - root.parent.InverseTransformVector(root.up) * (1.1f * (1f - rise));
                    Ring(rt, p, false, true);
                    if (p >= 0.7f && rt.evPendingVariant != -2)
                    {
                        rt.evPendingVariant = -2;
                        Dust(rt.bay.root.position, 6);
                    }

                    break;
                case EvUnlock:
                    var roll = Mathf.Clamp01(p / 0.65f);
                    if (rt.bay.cue != null)
                    {
                        rt.bay.cue.enabled = false;   // the padlock goes with the tarp
                    }

                    var tarp = rt.bay.overlayLocked.transform;
                    tarp.localScale = new Vector3(1f - roll * roll, 1f, 1f);
                    if (p >= 0.65f && !rt.bay.overlayFree.activeSelf)
                    {
                        rt.bay.overlayLocked.SetActive(false);
                        rt.bay.overlayFree.SetActive(true);
                        Dust(rt.bay.overlayFree.transform.position, 3);
                    }

                    if (rt.bay.overlayFree.activeSelf)
                    {
                        var pop = Mathf.Clamp01((p - 0.65f) / 0.35f);
                        rt.bay.overlayFree.transform.localScale = Vector3.one * (0.8f + 0.2f * (1f - (1f - pop) * (1f - pop)));
                    }

                    break;
            }

            if (p >= 1f)
            {
                root.localScale = rt.rootScale;
                root.localPosition = rt.rootPosition;
                SquashVariant(rt, 1f);
                if (rt.evPendingVariant >= 0)
                {
                    Show(rt, rt.evPendingVariant);
                }

                if (rt.evPendingPlinth >= 0)
                {
                    ShowPlinth(rt.bay, rt.evPendingPlinth);
                }

                if (rt.bay.ring != null)
                {
                    rt.bay.ring.transform.localScale = Vector3.zero;
                }

                rt.evKind = -1;
                rt.evPendingVariant = -1;
                rt.evPendingPlinth = -1;
            }
        }

        private void SquashVariant(BayRt rt, float s)
        {
            if (rt.bay.variants.Length == 0)
            {
                return;
            }

            var v = rt.bay.variants[rt.bay.active].transform;
            var scale = Vector3.one;
            scale[rt.upAxis] = s;
            v.localScale = scale;
        }

        /// <summary>The light ring: rises from the plinth over the machine and fades (prestige: brass and slower; construction: the scaffold frame stands).</summary>
        private void Ring(BayRt rt, float p, bool prestige, bool scaffold = false)
        {
            var ring = rt.bay.ring;
            if (ring == null)
            {
                return;
            }

            if (p >= 1f)
            {
                ring.transform.localScale = Vector3.zero;
                return;
            }

            var rise = scaffold ? 0f : 1f - (1f - p) * (1f - p);
            ring.transform.localPosition = ring.restPosition + ring.BlenderDelta(new Vector3(0f, 0f, 1.6f * rise));
            var grow = prestige ? 1.15f + 0.25f * p : 1.05f;
            ring.transform.localScale = scaffold ? D2AnimPart.BlenderScale(new Vector3(1f, 1f, 14f * Mathf.Clamp01(p * 4f) * (1f - Mathf.Clamp01((p - 0.75f) * 4f)))) : Vector3.one * grow;
            SetEmissive(ring, scaffold ? 0f : (prestige ? 1f : 0.9f) * (1f - p));
        }

        private void SetHidden(BayRt rt, bool hidden)
        {
            rt.hidden = hidden;
            if (rt.bay.variants.Length == 0)
            {
                return;
            }

            rt.bay.variants[rt.bay.active].SetActive(!hidden);
            if (rt.bay.plinths.Length > 0)
            {
                rt.bay.plinths[rt.bay.activePlinth].SetActive(!hidden);
            }

            if (rt.bay.overlayFree != null)
            {
                rt.bay.overlayFree.SetActive(hidden);
            }

            if (rt.bay.cue != null)
            {
                rt.bay.cue.enabled = !hidden && rt.bay.cue.sprite != null;
            }
        }

        private void Show(BayRt rt, int variant)
        {
            if (variant < 0 || variant >= rt.bay.variants.Length || variant == rt.bay.active)
            {
                return;
            }

            var from = rt.channels[rt.bay.active];
            rt.bay.variants[rt.bay.active].SetActive(false);
            rt.bay.variants[variant].SetActive(!rt.hidden);
            rt.bay.active = variant;
            var to = rt.channels[variant];
            for (var c = 0; c < to.Length && c < from.Length; c++)
            {
                to[c].from = from[c].from;
                to[c].last = from[c].last;
            }

            rt.lastBody = -1f;
        }

        private static void ShowPlinth(StudyBay bay, int plinth)
        {
            if (plinth < 0 || plinth >= bay.plinths.Length || plinth == bay.activePlinth)
            {
                return;
            }

            bay.plinths[bay.activePlinth].SetActive(false);
            bay.plinths[plinth].SetActive(true);
            bay.activePlinth = plinth;
        }

        // ------------------------------------------------------------------ dust puffs (pooled sprites)

        private void Dust(Vector3 at, int count)
        {
            if (!mode.effects)
            {
                return;
            }

            for (var n = 0; n < count; n++)
            {
                for (var i = 0; i < puffPool.Length; i++)
                {
                    if (puffPool[i].enabled)
                    {
                        continue;
                    }

                    var a = (n + 0.5f) / count * Mathf.PI * 2f;
                    puffPool[i].enabled = true;
                    puffPool[i].transform.position = at + new Vector3(Mathf.Cos(a) * 0.55f, 0.15f + Mathf.Sin(a) * 0.25f, -3f);
                    puffVelocity[i] = new Vector3(Mathf.Cos(a) * 0.35f, 0.35f, 0f);
                    puffAge[i] = 0f;
                    puffLife[i] = 0.9f;
                    break;
                }
            }
        }

        private void Puffs(float dt)
        {
            for (var i = 0; i < puffPool.Length; i++)
            {
                var sr = puffPool[i];
                if (!sr.enabled)
                {
                    continue;
                }

                puffAge[i] += dt;
                var p = puffAge[i] / puffLife[i];
                if (p >= 1f)
                {
                    sr.enabled = false;
                    continue;
                }

                sr.transform.position += puffVelocity[i] * dt;
                sr.transform.localScale = Vector3.one * (0.35f + 0.5f * p);
                var col = sr.color;
                col.a = 0.75f * (1f - p);
                sr.color = col;
            }
        }

        // ------------------------------------------------------------------ scenarios (the stand-in for the simulation's presented state)

        private int phaseStep = -1;

        private void ScenarioSetup()
        {
            phaseStep = -1;
            for (var i = 0; i < rts.Count; i++)
            {
                SetState(i, running);
            }

            if (scenario == "closeup")
            {
                var k = BayIndexOfKind(target, 3);
                if (target == "env")
                {
                    Frame(new Vector2(cameraTarget.x, cameraTarget.y - 5.7f), 3.4f);
                }
                else if (k >= 0)
                {
                    var p = rts[k].bay.root.position;
                    Frame(new Vector2(p.x, p.y + (target == "depot" ? 0.9f : 0.75f)), target == "depot" ? 2.4f : 1.8f);
                }
            }
        }

        private int BayIndexOfKind(string kind, int stage)
        {
            for (var i = 0; i < rts.Count; i++)
            {
                if (rts[i].bay.kind == kind && (kind == "depot" || rts[i].bay.active == stage))
                {
                    return i;
                }
            }

            return -1;
        }

        private void Frame(Vector2 at, float halfHeight)
        {
            if (worldCamera == null)
            {
                return;
            }

            worldCamera.transform.position = new Vector3(at.x, at.y, -60f);
            worldCamera.orthographicSize = halfHeight;
        }

        private void Scenario(float t)
        {
            switch (scenario)
            {
                case "states": States(t); break;
                case "toggle": Toggle(t); break;
                case "progress": Progress(t); break;
                case "closeup": Closeup(t); break;
                default:
                    if (phaseStep < 0)
                    {
                        phaseStep = 0;
                        caption = "Alle Maschinen laufen (" + ModeLabel() + ")";
                    }

                    break;
            }
        }

        private string ModeLabel() => modeId == "full" ? "Bewegung: voll" : modeId == "reduced" ? "Bewegung: reduziert" : "Bewegung: aus";

        private void States(float t)
        {
            if (phaseStep < 0)
            {
                phaseStep = 0;
                // back row (stage 3): smelter running, press missing input, miner running, assembler storage full; middle row (stage 0): smelter disabled, press blocked, miner idle, assembler running
                SetState(BayIndex(1), missing);
                SetState(BayIndex(3), full);
                SetState(BayIndex(4), disabled);
                SetState(BayIndex(5), blocked);
                SetState(BayIndex(6), idle);
            }

            caption = "Zustände – hinten: Ofen läuft, Presse ohne Material, Bohrturm läuft, Montage Lager voll · Mitte: Ofen aus, Presse blockiert, Bohrturm ohne Arbeit, Montage läuft";
        }

        private void Toggle(float t)
        {
            var step = (int)(t / 3f) % 4;
            if (step == phaseStep)
            {
                return;
            }

            phaseStep = step;
            for (var i = 0; i < rts.Count; i++)
            {
                var slot = rts[i].bay.slot;
                var stop = step == 1 ? slot % 3 == 0 || slot % 4 == 1 : step == 2;
                SetState(i, stop ? disabled : running);
            }

            caption = step == 0 ? "Alle laufen" : step == 1 ? "Einige Maschinen gestoppt" : step == 2 ? "Alle gestoppt" : "Alle laufen wieder";
        }

        private void Closeup(float t)
        {
            var k = BayIndexOfKind(target, 3);
            if (k < 0 || target == "depot" || target == "env")
            {
                caption = target == "depot" ? "Lager: Einlagerung" : "Umgebung: Lüfter, Dampf, Signallichter, Kran";
                return;
            }

            // 6 s running, then 1.8 s per stopped state, then running again
            if (closeupSeq == null)
            {
                closeupSeq = new[] { running, blocked, missing, full, idle, disabled, running };
            }

            var at = t < 6f ? 0 : Mathf.Min(closeupSeq.Length - 1, 1 + (int)((t - 6f) / 1.8f));
            if (at != phaseStep)
            {
                phaseStep = at;
                SetState(k, closeupSeq[at]);
                caption = Label(target) + ": " + StateLabel(closeupSeq[at]);
            }
        }

        private int[] closeupSeq;

        private string Label(string kind) => kind == "press" ? "Presse" : kind == "miner" ? "Bohrturm" : kind == "smelter" ? "Hochofen" : kind == "assembler" ? "Montage" : kind;

        private string StateLabel(int s)
        {
            if (s == running) return "läuft";
            if (s == blocked) return "blockiert (fertig, kann nicht abgeben)";
            if (s == missing) return "Material fehlt";
            if (s == full) return "Lager voll";
            if (s == idle) return "ohne Arbeit";
            return "ausgeschaltet";
        }

        private void Progress(float t)
        {
            // the event script: regular upgrade, bulk x10 (one pulse), stage 2 -> 3, new machine, bay unlock, prestige wave
            var press0 = BayIndex(5);
            var miner0 = BayIndex(6);
            var asm0 = BayIndex(7);
            var step = t < 1f ? 0 : t < 3f ? 1 : t < 5.5f ? 2 : t < 8.5f ? 3 : t < 11.5f ? 4 : t < 14f ? 5 : 6;
            if (step != phaseStep)
            {
                phaseStep = step;
                switch (step)
                {
                    case 0:
                        Show(rts[press0], 1);   // the press in the middle row starts at stage 1 for the stage-change beat
                        SetHidden(rts[asm0], true);
                        break;
                    case 1:
                        Request(miner0, EvUpgrade);
                        break;
                    case 2:
                        for (var n = 0; n < 10; n++)
                        {
                            Request(miner0, EvUpgrade);   // a bulk purchase: one pulse
                        }

                        break;
                    case 3:
                        Request(press0, EvStage, 2);
                        break;
                    case 4:
                        Request(asm0, EvConstruct);
                        break;
                    case 5:
                        for (var slot = 9; slot <= 9; slot++)
                        {
                            UnlockSlot(slot);
                        }

                        break;
                    case 6:
                        for (var i = 0; i < rts.Count; i++)
                        {
                            var rt = rts[i];
                            var stage3 = rt.bay.active >= 3 && rt.bay.kind != "depot";
                            Request(i, EvPrestige, stage3 ? 5 : -1, rt.bay.plinths.Length > 0 ? 2 : -1, i * EventDef(EvPrestige).staggerSeconds);
                        }

                        break;
                }
            }

            caption = step <= 1 ? "Upgrade: kurzer Puls" : step == 2 ? "Sammelkauf x10: ein Puls" : step == 3 ? "Ausbaustufe 1 → 2: Umbau" : step == 4 ? "Neue Maschine wird gebaut"
                : step == 5 ? "Bauplatz freigeschaltet" : "Prestige: Aufwertung aller Anlagen";
        }

        private void UnlockSlot(int slot)
        {
            for (var i = 0; i < rts.Count; i++)
            {
                if (rts[i].bay.slot == slot && rts[i].bay.overlayLocked != null)
                {
                    Request(i, EvUnlock);
                }
            }
        }

        // ------------------------------------------------------------------ captions (clips only) and measurement

        private void OnGUI()
        {
            if (!captions || string.IsNullOrEmpty(caption))
            {
                return;
            }

            if (captionStyle == null)
            {
                captionStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * 0.018f), wordWrap = true, alignment = TextAnchor.MiddleCenter };
                captionStyle.normal.textColor = Color.white;
            }

            var h = Screen.height * 0.07f;
            var r = new Rect(0, Screen.height - h - Screen.height * 0.02f, Screen.width, h);
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x + 16, r.y, r.width - 32, r.height), caption, captionStyle);
        }

        private void Sample()
        {
            if (done)
            {
                return;
            }

            if (!sampling && time >= warmup)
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
                evalUs[frames] = evalWatch.Elapsed.TotalMilliseconds * 1000.0;
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
                {
                    cpuMs[frames] = timing[0].cpuFrameTime;
                    gpuMs[frames] = timing[0].gpuFrameTime;
                }

                frames++;
            }

            if (time >= warmup + sample || frames >= MaxSamples)
            {
                done = true;
                Report();
            }
        }

        private void Report()
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            Array.Sort(frameMs, 0, frames);
            Array.Sort(evalUs, 0, frames);
            double gc = 0, sp = 0, cpu = 0;
            long gcMax = 0;
            for (var i = 0; i < frames; i++)
            {
                gc += gcFrame[i];
                gcMax = Math.Max(gcMax, gcFrame[i]);
                sp += setPass[i];
                cpu += cpuMs[i];
            }

            var n = Math.Max(1, frames);
            Debug.Log(LogTag + " result scenario=" + scenario + " motion=" + modeId + " frames=" + frames
                + " frameMs p50=" + frameMs[n / 2].ToString("F2", ci) + " p95=" + frameMs[Math.Min(frames - 1, (int)(0.95 * frames))].ToString("F2", ci)
                + " p99=" + frameMs[Math.Min(frames - 1, (int)(0.99 * frames))].ToString("F2", ci) + " max=" + frameMs[Math.Max(0, frames - 1)].ToString("F2", ci)
                + " animEvalUs p50=" + evalUs[n / 2].ToString("F1", ci) + " p99=" + evalUs[Math.Min(frames - 1, (int)(0.99 * frames))].ToString("F1", ci)
                + " gcPerFrame mean=" + (gc / n).ToString("F1", ci) + " max=" + gcMax + " setPass mean=" + (sp / n).ToString("F2", ci) + " ftmCpu mean=" + (cpu / n).ToString("F3", ci));
        }
    }
}
