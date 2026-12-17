using System;
using System.Diagnostics;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace IdleFactory.DevTools.SpikeD2
{
    /// <summary>
    /// F007 D2 Unity feasibility spike (SPIKE ONLY, DevTools scene <c>F007D2Spike</c>): drives the D2 machines on the real F007C Universal renderer.
    /// Every stage, finish tier, plinth and depot fill is a pre-built child that is switched with <see cref="GameObject.SetActive"/> (the D-concept §4 hitch
    /// rule: no Configure rebuild, no Instantiate, no new Material). Moving parts follow the C Carriage/Spinner pattern. The run is set once at start from
    /// <c>persistentDataPath/d2spike-cmd.txt</c> (lines <c>key=value</c>): <c>mode=static|cycle|switchtest|rebuildtest|plate</c> (rebuildtest: every 30th frame the Configure pattern, destroy + Instantiate of the depot model, for comparison; plate: machines hidden), <c>motion=1|0</c> (0 = reduced motion: every
    /// moving part holds its rest pose), <c>warmup</c> and <c>sample</c> in seconds.
    /// Results go to the log with the tag <c>D2SPIKE</c>; sampling allocates nothing per frame.
    /// </summary>
    public sealed class D2SpikeDriver : MonoBehaviour
    {
        [Serializable]
        public sealed class Bay
        {
            public string kind;
            public Transform root;
            public GameObject[] variants = Array.Empty<GameObject>();
            public GameObject[] plinths = Array.Empty<GameObject>();
            public int active;
            public int activePlinth;
        }

        [Serializable]
        public sealed class Mover
        {
            public Transform part;
            public bool spinner;
            public Vector3 rest;
            public Quaternion restRotation;
            public Vector3 vector;
            public float period = 1f;

            /// <summary>Carriage: the start of the rail relative to the rest pose (Press: down onto the blank). Spinner: the plunge travel (Miner head and kelly).</summary>
            public Vector3 offset;

            /// <summary>Spinner: the plunge cycle in seconds (0 = no plunge).</summary>
            public float cycle;

            /// <summary>Swing (Assembler robot): the amplitude in degrees about <see cref="vector"/>; 0 = not a swing.</summary>
            public float swingDegrees;

            /// <summary>Cycle phase offset, 0..1 (the second robot runs half a cycle behind the first).</summary>
            public float phase;
        }

        /// <summary>Gate A lighting study: the plate, key light and toon materials (one per ramp set: base, smelter, assembler) of one variant.</summary>
        [Serializable]
        public sealed class LightVariant
        {
            public string name;
            public Sprite plate;
            public Color keyColour = Color.white;
            public float keyIntensity = 1f;
            public Material[] setMaterials = Array.Empty<Material>();
        }

        public const string LogTag = "D2SPIKE";

        [SerializeField] private RenderPipelineAsset pipeline;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private float portraitWidth = 9f;
        [SerializeField] private float contentHeight = 10f;
        [SerializeField] private Bay[] bays = Array.Empty<Bay>();
        [SerializeField] private Mover[] movers = Array.Empty<Mover>();
        [SerializeField] private GameObject[] machineRoots = Array.Empty<GameObject>();
        [SerializeField] private GameObject rebuildPrefab;
        [SerializeField] private Transform rebuildParent;

        [Header("Gate A (lighting studies, local light)")]
        [SerializeField] private LightVariant[] lightVariants = Array.Empty<LightVariant>();
        [SerializeField] private MeshRenderer[] toonRenderers = Array.Empty<MeshRenderer>();
        [SerializeField] private int[] toonSets = Array.Empty<int>();
        [SerializeField] private SpriteRenderer plateRenderer;
        [SerializeField] private Light keyLight;
        [SerializeField] private GameObject[] localLamps = Array.Empty<GameObject>();
        [SerializeField] private GameObject[] localPools = Array.Empty<GameObject>();
        [SerializeField] private string lightName = "";
        [SerializeField] private string localMode = "none";

        private RenderPipelineAsset previous;
        private string mode = "static";
        private bool motion = true;
        private float warmup = 20f;
        private float sample = 30f;
        private float startTime;
        private float nextCycle;
        private int cycleStep;
        private int frames;
        private bool sampling;
        private bool done;

        private const int MaxSamples = 8192;
        private readonly float[] frameMs = new float[MaxSamples];
        private readonly long[] setPass = new long[MaxSamples];
        private readonly long[] drawCalls = new long[MaxSamples];
        private readonly long[] batches = new long[MaxSamples];
        private readonly long[] triangles = new long[MaxSamples];
        private readonly long[] gcFrame = new long[MaxSamples];
        private readonly double[] cpuMs = new double[MaxSamples];
        private readonly double[] gpuMs = new double[MaxSamples];
        private readonly double[] switchUs = new double[MaxSamples];
        private readonly long[] switchBytes = new long[MaxSamples];
        private readonly FrameTiming[] timing = new FrameTiming[1];
        private int switches;
        private GameObject rebuilt;
        private readonly System.Collections.Generic.List<MeshRenderer> rendererScratch = new System.Collections.Generic.List<MeshRenderer>();
        private ProfilerRecorder setPassRec, drawRec, batchRec, triRec, gcRec;
        private readonly Stopwatch watch = new Stopwatch();

        public Bay[] Bays => bays;

        public Mover[] Movers => movers;

        public void Configure(RenderPipelineAsset universal, Camera cameraRef, Bay[] bayList, Mover[] moverList, GameObject[] machineRootList, float width, float height,
            GameObject rebuildModel, Transform rebuildHost)
        {
            rebuildPrefab = rebuildModel;
            rebuildParent = rebuildHost;
            pipeline = universal;
            worldCamera = cameraRef;
            bays = bayList;
            movers = moverList;
            machineRoots = machineRootList;
            portraitWidth = width;
            contentHeight = height;
        }

        public void ConfigureGateA(LightVariant[] variants, MeshRenderer[] renderers, int[] sets, SpriteRenderer plate, Light key, GameObject[] lamps, GameObject[] pools, string initialLight)
        {
            lightVariants = variants;
            toonRenderers = renderers;
            toonSets = sets;
            plateRenderer = plate;
            keyLight = key;
            localLamps = lamps;
            localPools = pools;
            lightName = initialLight;
            localMode = "none";
        }

        public string LightName => lightName;

        /// <summary>Gate A: switch the plate, the key light and the toon materials to a lighting variant (A, B, C, D). Allocates nothing.</summary>
        public bool ApplyLight(string variantName)
        {
            foreach (var v in lightVariants)
            {
                if (v.name != variantName)
                {
                    continue;
                }

                if (plateRenderer != null && v.plate != null)
                {
                    plateRenderer.sprite = v.plate;
                }

                if (keyLight != null)
                {
                    keyLight.color = v.keyColour;
                    keyLight.intensity = v.keyIntensity;
                }

                for (var i = 0; i < toonRenderers.Length; i++)
                {
                    if (toonRenderers[i] != null && toonSets[i] < v.setMaterials.Length)
                    {
                        toonRenderers[i].sharedMaterial = v.setMaterials[toonSets[i]];
                    }
                }

                lightName = variantName;
                return true;
            }

            return false;
        }

        /// <summary>Gate A V05: warm local light at the running hot machines. none | lights (up to 4 real point lights) | pools (decal sprites) | both.</summary>
        public void ApplyLocal(string modeName)
        {
            var lamps = modeName == "lights" || modeName == "both";
            var pools = modeName == "pools" || modeName == "both";
            foreach (var l in localLamps)
            {
                if (l != null)
                {
                    l.SetActive(lamps);
                }
            }

            foreach (var p in localPools)
            {
                if (p != null)
                {
                    p.SetActive(pools);
                }
            }

            localMode = modeName;
        }

        private void Awake()
        {
            if (pipeline != null)
            {
                previous = QualitySettings.renderPipeline;
                QualitySettings.renderPipeline = pipeline;
            }

            Application.targetFrameRate = 60;
            ReadCommand();
            if (lightVariants.Length > 0)
            {
                ApplyLight(lightName);
                ApplyLocal(localMode);
            }

            if (!motion)
            {
                Debug.Log(LogTag + " reduced motion: every moving part holds its rest pose");
            }

            foreach (var root in machineRoots)
            {
                if (root != null && mode == "plate")
                {
                    root.SetActive(false);
                }
            }

            setPassRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            drawRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            batchRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            triRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            gcRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            startTime = Time.realtimeSinceStartup;
            FitCamera();
            Debug.Log(LogTag + " start mode=" + mode + " motion=" + (motion ? 1 : 0) + " light=" + lightName + " local=" + localMode + " warmup=" + warmup + " sample=" + sample + " screen=" + Screen.width + "x" + Screen.height
                + " api=" + SystemInfo.graphicsDeviceType + " pipeline=" + (QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline.name : "none"));
        }

        private void OnDestroy()
        {
            if (pipeline != null)
            {
                QualitySettings.renderPipeline = previous;
            }

            setPassRec.Dispose();
            drawRec.Dispose();
            batchRec.Dispose();
            triRec.Dispose();
            gcRec.Dispose();
        }

        private void ReadCommand()
        {
            var path = Path.Combine(Application.persistentDataPath, "d2spike-cmd.txt");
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
                switch (key)
                {
                    case "mode": mode = value; break;
                    case "motion": motion = value != "0"; break;
                    case "light": lightName = value; break;
                    case "local": localMode = value; break;
                    case "warmup": float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out warmup); break;
                    case "sample": float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out sample); break;
                }
            }
        }

        /// <summary>Portrait: the 9 m plate width fills the screen width. Landscape: the content height fills the screen height.</summary>
        public void FitCamera()
        {
            if (worldCamera == null)
            {
                return;
            }

            var aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            worldCamera.orthographicSize = aspect < 1f ? portraitWidth / (2f * aspect) : contentHeight / 2f;
        }

        /// <summary>Activates exactly one variant of the bay; returns false for an index out of range. Allocates nothing.</summary>
        public static bool Show(Bay bay, int variant)
        {
            if (variant < 0 || variant >= bay.variants.Length || variant == bay.active)
            {
                return false;
            }

            bay.variants[bay.active].SetActive(false);
            bay.variants[variant].SetActive(true);
            bay.active = variant;
            return true;
        }

        public static bool ShowPlinth(Bay bay, int plinth)
        {
            if (plinth < 0 || plinth >= bay.plinths.Length || plinth == bay.activePlinth)
            {
                return false;
            }

            bay.plinths[bay.activePlinth].SetActive(false);
            bay.plinths[plinth].SetActive(true);
            bay.activePlinth = plinth;
            return true;
        }

        private void Update()
        {
            var now = Time.realtimeSinceStartup - startTime;
            Animate(now);
            if (mode == "cycle" && now >= nextCycle)
            {
                nextCycle = now + 2f;
                cycleStep++;
                foreach (var bay in bays)
                {
                    if (bay.variants.Length > 0)
                    {
                        Show(bay, cycleStep % bay.variants.Length);
                    }

                    if (bay.plinths.Length > 0)
                    {
                        ShowPlinth(bay, (cycleStep / 2) % bay.plinths.Length);
                    }
                }
            }

            if (done)
            {
                return;
            }

            if (!sampling && now >= warmup)
            {
                sampling = true;
                frames = 0;
                Debug.Log(LogTag + " warmup-done t=" + now.ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
            }

            if (!sampling)
            {
                return;
            }

            if (mode == "switchtest" && switches < MaxSamples)
            {
                // one switch per frame, round robin over the bays: the next variant, or the next plinth (prestige) on every third frame
                var bay = bays[frames % bays.Length];
                var before = GC.GetAllocatedBytesForCurrentThread();
                watch.Restart();
                if (frames % 3 == 2 && bay.plinths.Length > 1)
                {
                    ShowPlinth(bay, (bay.activePlinth + 1) % bay.plinths.Length);
                }
                else if (bay.variants.Length > 1)
                {
                    Show(bay, (bay.active + 1) % bay.variants.Length);
                }

                watch.Stop();
                switchBytes[switches] = GC.GetAllocatedBytesForCurrentThread() - before;
                switchUs[switches] = watch.Elapsed.TotalMilliseconds * 1000.0;
                switches++;
            }

            if (mode == "rebuildtest" && switches < MaxSamples && rebuildPrefab != null && frames % 30 == 0)
            {
                // the MeshMachineView.Configure pattern of a depot fill change: destroy the shown instance, instantiate the prefab, collect its renderers
                var before = GC.GetAllocatedBytesForCurrentThread();
                watch.Restart();
                if (rebuilt != null)
                {
                    Destroy(rebuilt);
                }

                rebuilt = Instantiate(rebuildPrefab, rebuildParent);
                var renderersFound = rebuilt.GetComponentsInChildren<MeshRenderer>(true);
                watch.Stop();
                switchBytes[switches] = GC.GetAllocatedBytesForCurrentThread() - before;
                switchUs[switches] = watch.Elapsed.TotalMilliseconds * 1000.0;
                switches++;
                if (renderersFound.Length == 0)
                {
                    Debug.Log(LogTag + " rebuild found no renderer");
                }
            }

            if (frames < MaxSamples)
            {
                frameMs[frames] = Time.unscaledDeltaTime * 1000f;
                setPass[frames] = setPassRec.LastValue;
                drawCalls[frames] = drawRec.LastValue;
                batches[frames] = batchRec.LastValue;
                triangles[frames] = triRec.LastValue;
                gcFrame[frames] = gcRec.LastValue;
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

        private void Animate(float t)
        {
            if (!motion)
            {
                return;
            }

            foreach (var m in movers)
            {
                if (m.part == null || !m.part.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Pose(m, t);
            }
        }

        private static void Pose(Mover m, float t)
        {
            if (m.swingDegrees > 0f)
            {
                var a = m.swingDegrees * Mathf.Sin(2f * Mathf.PI * (t / m.period + m.phase));
                m.part.localRotation = Quaternion.AngleAxis(a, m.vector) * m.restRotation;
            }
            else if (m.spinner)
            {
                m.part.localRotation = Quaternion.AngleAxis(360f * t / m.period, m.vector) * m.restRotation;
                if (m.cycle > 0f)
                {
                    m.part.localPosition = m.rest + m.offset * (0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * (t / m.cycle + m.phase)));
                }
            }
            else
            {
                var s = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * (t / m.period + m.phase));
                m.part.localPosition = m.rest + m.offset + m.vector * s;
            }
        }

        /// <summary>Editor captures: every mover at the same fraction of its own cycle (0 = rest or the bottom of the stroke, 0.5 = the far end).</summary>
        public void PoseAtFraction(float fraction)
        {
            foreach (var m in movers)
            {
                if (m.part == null)
                {
                    continue;
                }

                var cycleOf = m.spinner && m.cycle > 0f ? m.cycle : m.period;
                Pose(m, (fraction - m.phase) * cycleOf);
            }
        }

        /// <summary>Editor captures: every mover back to its rest pose.</summary>
        public void ResetPose()
        {
            foreach (var m in movers)
            {
                if (m.part == null)
                {
                    continue;
                }

                m.part.localPosition = m.rest;
                m.part.localRotation = m.restRotation;
            }
        }

        private void Report()
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            Array.Sort(frameMs, 0, frames);
            var sb = new System.Text.StringBuilder();
            sb.Append(LogTag).Append(" result mode=").Append(mode).Append(" motion=").Append(motion ? 1 : 0).Append(" light=").Append(lightName).Append(" local=").Append(localMode).Append(" frames=").Append(frames);
            sb.Append(" frameMs p50=").Append(Pct(frameMs, frames, 0.50).ToString("F2", ci)).Append(" p95=").Append(Pct(frameMs, frames, 0.95).ToString("F2", ci))
              .Append(" p99=").Append(Pct(frameMs, frames, 0.99).ToString("F2", ci)).Append(" max=").Append((frames > 0 ? frameMs[frames - 1] : 0f).ToString("F2", ci));
            var over33 = 0;
            for (var i = 0; i < frames; i++)
            {
                if (frameMs[i] >= 33f)
                {
                    over33++;
                }
            }

            sb.Append(" ge33=").Append(over33);
            sb.Append(" setPass mean=").Append(Mean(setPass, frames).ToString("F2", ci)).Append(" max=").Append(Max(setPass, frames));
            sb.Append(" drawCalls mean=").Append(Mean(drawCalls, frames).ToString("F2", ci)).Append(" max=").Append(Max(drawCalls, frames));
            sb.Append(" batches mean=").Append(Mean(batches, frames).ToString("F2", ci));
            sb.Append(" triangles mean=").Append(Mean(triangles, frames).ToString("F0", ci));
            sb.Append(" gcPerFrame mean=").Append(Mean(gcFrame, frames).ToString("F1", ci)).Append(" max=").Append(Max(gcFrame, frames));
            sb.Append(" ftmCpu mean=").Append(MeanD(cpuMs, frames).ToString("F3", ci)).Append(" ftmGpu mean=").Append(MeanD(gpuMs, frames).ToString("F3", ci));
            if (switches > 0)
            {
                var bytes = 0L;
                var maxUs = 0.0;
                var sumUs = 0.0;
                for (var i = 0; i < switches; i++)
                {
                    bytes += switchBytes[i];
                    sumUs += switchUs[i];
                    maxUs = Math.Max(maxUs, switchUs[i]);
                }

                Array.Sort(switchUs, 0, switches);
                sb.Append(" switches=").Append(switches).Append(" switchUs mean=").Append((sumUs / switches).ToString("F1", ci)).Append(" p99=")
                  .Append(Pct(switchUs, switches, 0.99).ToString("F1", ci)).Append(" max=").Append(maxUs.ToString("F1", ci)).Append(" switchBytes total=").Append(bytes);
            }

            Debug.Log(sb.ToString());
        }

        private static float Pct(float[] a, int n, double p) => n == 0 ? 0f : a[Math.Min(n - 1, (int)Math.Ceiling(p * n) - 1)];

        private static double Pct(double[] a, int n, double p) => n == 0 ? 0 : a[Math.Min(n - 1, (int)Math.Ceiling(p * n) - 1)];

        private static double Mean(long[] a, int n)
        {
            if (n == 0)
            {
                return 0;
            }

            double s = 0;
            for (var i = 0; i < n; i++)
            {
                s += a[i];
            }

            return s / n;
        }

        private static double MeanD(double[] a, int n)
        {
            if (n == 0)
            {
                return 0;
            }

            double s = 0;
            for (var i = 0; i < n; i++)
            {
                s += a[i];
            }

            return s / n;
        }

        private static long Max(long[] a, int n)
        {
            long m = 0;
            for (var i = 0; i < n; i++)
            {
                m = Math.Max(m, a[i]);
            }

            return m;
        }
    }
}
