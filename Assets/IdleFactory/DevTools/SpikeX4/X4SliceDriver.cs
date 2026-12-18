using System;
using System.Globalization;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace IdleFactory.DevTools.SpikeX4
{
    /// <summary>
    /// F007-X4 art slice (SPIKE ONLY, DevTools): the X4 Miner and Smelter in the X4 hall section under one warm light rig, rendered in three switchable styles
    /// (refined toon, soft stylized, stylized PBR) with identical camera, light and geometry; the X3 machines can be shown next to them or in their place.
    /// Built by <c>D2SpikeBuilder.BuildX4Slice</c> (Editor/X4SliceBuilder.cs); no gameplay. Keys: 1/2/3 style, X compare mode, C camera.
    /// Device runs read <c>files/x4slice-cmd.txt</c> (style=, compare=, camera=, warmup=, sample=) and log one "X4SLICE result" line.
    /// </summary>
    public sealed class X4SliceDriver : MonoBehaviour
    {
        public const string LogTag = "X4SLICE";
        public static readonly string[] StyleNames = { "toon", "soft", "pbr" };

        public enum Compare
        {
            X4 = 0,          // X4 machines only
            SideBySide = 1,  // X3 machines on the free bays next to the X4 ones
            X3 = 2,          // X3 machines in the X4 machines' place (before/after)
        }

        public enum MoverKind
        {
            Spin = 0,
            Swing = 1,
            Pump = 2,
        }

        [Serializable]
        public struct Mover
        {
            public Transform part;
            public MoverKind kind;
            public Vector3 localAxis;     // in the part's parent space
            public float speed;           // degrees per second (spin) or cycles per second (swing, pump)
            public float amount;          // degrees (swing) or relative scale (pump)
            public float phase;
            public Quaternion restRotation;
            public Vector3 restScale;
        }

        [SerializeField] private RenderPipelineAsset pipeline;
        [SerializeField] private Camera phoneCamera;
        [SerializeField] private Camera closeCamera;
        [SerializeField] private Renderer[] styled;
        [SerializeField] private Material[] styleMaterials;   // styled.Length * 3, renderer-major
        [SerializeField] private GameObject[] x4Machines;
        [SerializeField] private GameObject[] x3InPlace;
        [SerializeField] private GameObject[] x3SideBySide;
        [SerializeField] private GameObject[] freeBays;
        [SerializeField] private Mover[] movers;
        [SerializeField] private int style = 1;
        [SerializeField] private Compare compare = Compare.X4;
        [SerializeField] private bool closeUp;

        private RenderPipelineAsset previousPipeline;
        private bool pipelineSwapped;
        private bool manualClock;
        private float clock;
        private float warmup = -1f, sample = 30f;
        private bool sampling, done;
        private int frames;
        private const int MaxSamples = 8000;
        private readonly float[] frameMs = new float[MaxSamples];
        private readonly float[] gpuMs = new float[MaxSamples];
        private readonly long[] gcFrame = new long[MaxSamples];
        private readonly long[] setPass = new long[MaxSamples];
        private readonly long[] drawCalls = new long[MaxSamples];
        private readonly long[] tris = new long[MaxSamples];
        private readonly FrameTiming[] timing = new FrameTiming[1];
        private ProfilerRecorder gcRec, setPassRec, drawRec, triRec;

        public int Style => style;
        public Compare CompareMode => compare;
        public bool CloseUp => closeUp;
        public Camera ActiveCamera => closeUp ? closeCamera : phoneCamera;
        public Camera PhoneCamera => phoneCamera;
        public Camera CloseCamera => closeCamera;
        public Renderer[] Styled => styled;
        public Mover[] Movers => movers;

        public void Configure(RenderPipelineAsset universal, Camera phone, Camera close, Renderer[] renderers, Material[] materials, GameObject[] x4, GameObject[] x3Place,
            GameObject[] x3Side, Mover[] parts, GameObject[] freePlinths)
        {
            pipeline = universal;
            phoneCamera = phone;
            closeCamera = close;
            styled = renderers;
            styleMaterials = materials;
            x4Machines = x4;
            x3InPlace = x3Place;
            x3SideBySide = x3Side;
            movers = parts;
            freeBays = freePlinths;
        }

        private void Awake()
        {
            if (pipeline != null && QualitySettings.renderPipeline != pipeline)
            {
                previousPipeline = QualitySettings.renderPipeline;
                pipelineSwapped = true;
                QualitySettings.renderPipeline = pipeline;   // runtime only: the project's pipeline and quality assets are never written
            }

            Screen.orientation = ScreenOrientation.Portrait;
            Application.targetFrameRate = 60;
            ReadCommand(Path.Combine(Application.persistentDataPath, "x4slice-cmd.txt"));
            gcRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            setPassRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            drawRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            triRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        }

        private void Start()
        {
            if (DevToolsRuntime.Host != null)
            {
                DevToolsRuntime.Host.SetActive(false);
            }

            SetStyle(style);
            SetCompare(compare);
            SetCloseUp(closeUp);
            Debug.Log(LogTag + " start style=" + StyleNames[style] + " compare=" + compare + " close=" + closeUp + " screen=" + Screen.width + "x" + Screen.height
                + " api=" + SystemInfo.graphicsDeviceType);
        }

        private void OnDestroy()
        {
            if (pipelineSwapped)
            {
                QualitySettings.renderPipeline = previousPipeline;
            }

            gcRec.Dispose();
            setPassRec.Dispose();
            drawRec.Dispose();
            triRec.Dispose();
        }

        // ------------------------------------------------------------------ switches

        public void SetStyle(int s)
        {
            style = Mathf.Clamp(s, 0, StyleNames.Length - 1);
            for (var i = 0; i < styled.Length; i++)
            {
                styled[i].sharedMaterial = styleMaterials[i * StyleNames.Length + style];
            }
        }

        public void SetCompare(Compare c)
        {
            compare = c;
            foreach (var g in x4Machines)
            {
                g.SetActive(c != Compare.X3);
            }

            foreach (var g in x3InPlace)
            {
                g.SetActive(c == Compare.X3);
            }

            foreach (var g in x3SideBySide)
            {
                g.SetActive(c == Compare.SideBySide);
            }

            foreach (var g in freeBays)
            {
                g.SetActive(c != Compare.SideBySide);
            }
        }

        public void SetCloseUp(bool on)
        {
            closeUp = on;
            phoneCamera.enabled = !on;
            closeCamera.enabled = on;
        }

        /// <summary>Tests and captures: drive the animation clock by hand instead of the frame clock.</summary>
        public void Advance(float seconds)
        {
            manualClock = true;
            clock += seconds;
            Animate(clock);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) SetStyle(0);
                if (kb.digit2Key.wasPressedThisFrame) SetStyle(1);
                if (kb.digit3Key.wasPressedThisFrame) SetStyle(2);
                if (kb.xKey.wasPressedThisFrame) SetCompare((Compare)(((int)compare + 1) % 3));
                if (kb.cKey.wasPressedThisFrame) SetCloseUp(!closeUp);
            }

            if (!manualClock)
            {
                clock += Time.deltaTime;
                Animate(clock);
            }

            Sample();
        }

        private void Animate(float t)
        {
            for (var i = 0; i < movers.Length; i++)
            {
                ref var m = ref movers[i];
                switch (m.kind)
                {
                    case MoverKind.Spin:
                        m.part.localRotation = Quaternion.AngleAxis(m.speed * t + m.phase, m.localAxis) * m.restRotation;
                        break;
                    case MoverKind.Swing:
                        var a = m.amount * (0.5f - 0.5f * Mathf.Cos((t * m.speed + m.phase) * 2f * Mathf.PI));
                        m.part.localRotation = Quaternion.AngleAxis(a, m.localAxis) * m.restRotation;
                        break;
                    case MoverKind.Pump:
                        var k = 1f - m.amount * (0.5f + 0.5f * Mathf.Sin((t * m.speed + m.phase) * 2f * Mathf.PI));
                        var s = m.restScale;
                        m.part.localScale = new Vector3(s.x * (m.localAxis.x != 0f ? k : 1f), s.y * (m.localAxis.y != 0f ? k : 1f), s.z * (m.localAxis.z != 0f ? k : 1f));
                        break;
                }
            }
        }

        // ------------------------------------------------------------------ device runs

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
                    case "style": style = Mathf.Max(0, Array.IndexOf(StyleNames, value)); break;
                    case "compare": compare = value == "x3" ? Compare.X3 : value == "side" ? Compare.SideBySide : Compare.X4; break;
                    case "camera": closeUp = value == "close"; break;
                    case "warmup": float.TryParse(value, NumberStyles.Float, ci, out warmup); break;
                    case "sample": float.TryParse(value, NumberStyles.Float, ci, out sample); break;
                }
            }
        }

        private void Sample()
        {
            if (warmup < 0f || done)
            {
                return;
            }

            var now = Time.realtimeSinceStartup;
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
                tris[frames] = triRec.LastValue;
                FrameTimingManager.CaptureFrameTimings();
                gpuMs[frames] = FrameTimingManager.GetLatestTimings(1, timing) > 0 ? (float)timing[0].gpuFrameTime : 0f;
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
            Array.Sort(gpuMs, 0, frames);
            double gc = 0, sp = 0, dc = 0, tr = 0;
            long gcMax = 0;
            for (var i = 0; i < frames; i++)
            {
                gc += gcFrame[i];
                gcMax = Math.Max(gcMax, gcFrame[i]);
                sp += setPass[i];
                dc += drawCalls[i];
                tr += tris[i];
            }

            var n = Math.Max(1, frames);
            string P(float[] a, double q) => a[Math.Min(frames - 1, Math.Max(0, (int)(q * frames)))].ToString("F2", ci);
            Debug.Log(LogTag + " result style=" + StyleNames[style] + " compare=" + compare + " close=" + closeUp + " frames=" + frames
                + " frameMs p50=" + P(frameMs, 0.5) + " p95=" + P(frameMs, 0.95) + " p99=" + P(frameMs, 0.99) + " max=" + P(frameMs, 1.0)
                + " ftmGpuMs p50=" + P(gpuMs, 0.5) + " p99=" + P(gpuMs, 0.99)
                + " gcPerFrame mean=" + (gc / n).ToString("F1", ci) + " max=" + gcMax
                + " setPass mean=" + (sp / n).ToString("F2", ci) + " drawCalls mean=" + (dc / n).ToString("F1", ci) + " tris mean=" + (tr / n).ToString("F0", ci));
        }
    }
}
