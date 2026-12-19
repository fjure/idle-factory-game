using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using IdleFactory.DevTools.SpikeX3;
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
    /// Device runs read <c>files/x4slice-cmd.txt</c> and log one "X4SLICE result" line. The F007-X5 rendering-cost isolation knobs (shadows, lights, material
    /// variants, LOD, machine count, animation, MSAA/HDR/render scale) are listed in <see cref="X4IsoConfig"/>; every run echoes its full configuration.
    /// </summary>
    public sealed class X4SliceDriver : MonoBehaviour
    {
        public const string LogTag = "X4SLICE";
        public const int MaxMachines = 12;
        public const int VariantsPerRenderer = 16;   // style * 4 + (no normal ? 1 : 0) + (no ORM ? 2 : 0), then simple, unlit, baked, baked toon
        private const int LegacyVariantsPerRenderer = 14;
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
            public int machine;           // index into the machine roots; movers of machines beyond the active count are skipped
            public bool primary;          // the one mover per machine that still runs in reduced motion
        }

        public struct IsoStats
        {
            public int activeMachines, activeRenderers, enabledRenderers, additionalLights, totalLights, materials, shadowCasters;
            public int activePoolDecals, activeBlobs;
            public long trisLod0, trisLod1, trisRendered, shadowCasterTris;
            public float casterDistMin, casterDistMax;
        }

        [SerializeField] private RenderPipelineAsset pipeline;
        [SerializeField] private Camera phoneCamera;
        [SerializeField] private Camera closeCamera;
        [SerializeField] private Renderer[] styled;
        [SerializeField] private Material[] styleMaterials;   // styled.Length * VariantsPerRenderer, renderer-major
        [SerializeField] private GameObject[] x4Machines;     // MaxMachines roots: 0 Miner, 1 Smelter (the original pair), then the isolation copies
        [SerializeField] private GameObject[] x3InPlace;
        [SerializeField] private GameObject[] x3SideBySide;
        [SerializeField] private GameObject[] freeBays;
        [SerializeField] private Mover[] movers;
        [SerializeField] private int style = 1;
        [SerializeField] private Compare compare = Compare.X4;
        [SerializeField] private bool closeUp;
        [SerializeField] private Light sun;
        [SerializeField] private Light[] addLights;
        [SerializeField] private int[] rendererGroup;         // parallel to styled: 0 architecture, 1 machine
        [SerializeField] private int[] rendererTris;          // parallel to styled: triangles of the mesh (all sub-meshes)
        [SerializeField] private GameObject extraFloor;
        [SerializeField] private Vector3[] layoutPositions;   // 3 layouts (2, 6, 12 machines) x MaxMachines root positions
        [SerializeField] private Vector3[] cameraTargets;     // per layout
        [SerializeField] private float[] cameraWidths;        // per layout: horizontal view width in metres at the target (phone camera)
        [SerializeField] private float cameraDistance = 40f;
        [SerializeField] private GameObject[] poolDecals;
        [SerializeField] private int[] poolDecalLight;
        [SerializeField] private Material[] decalMaterials;
        [SerializeField] private GameObject[] blobs;
        [SerializeField] private Material[] topMaterials;

        private X4IsoConfig cfg = new X4IsoConfig();
        private RenderPipelineAsset previousPipeline;
        private RenderPipelineAsset runtimePipeline;
        private bool pipelineSwapped;
        private string reflectionErrors = "";
        private bool manualClock;
        private float clock;
        private bool sampling, done;
        private int frames;
        private int activeMachines = 2;
        private Vector3 phoneForward;
        private bool[] inLodGroup;
        private bool[] isLod1;
        private LODGroup[] lodGroups;
        private readonly Dictionary<Material, Material> runtimeMaterials = new Dictionary<Material, Material>();
        private int materialStride;
        private int stillFrame;
        private string stillHoldPath;
        private string stillPrefix;
        private const int LastStillFrame = 45;
        private static readonly int GainId = Shader.PropertyToID("_Gain");
        private static readonly int TopLightId = Shader.PropertyToID("_TopLight");

        // sampling buffers, preallocated: nothing in the per-frame path allocates
        public const int MaxSamples = 40000;       // 600 s at 60 Hz plus headroom
        private const int MaxSlow = 2048;
        private const int MaxWindows = 64;
        private const float WindowSeconds = 30f;
        private readonly float[] frameMs = new float[MaxSamples];
        private readonly float[] gpuMs = new float[MaxSamples];
        private readonly long[] gcFrame = new long[MaxSamples];
        private readonly long[] setPass = new long[MaxSamples];
        private readonly long[] drawCalls = new long[MaxSamples];
        private readonly long[] batches = new long[MaxSamples];
        private readonly long[] tris = new long[MaxSamples];
        private readonly long[] casterCount = new long[MaxSamples];
        private readonly float[] slowAt = new float[MaxSlow];
        private readonly float[] slowMs = new float[MaxSlow];
        private int slow33Count, slowStored, over25, over33, over50;
        private readonly double[] winSum = new double[MaxWindows];
        private readonly int[] winN = new int[MaxWindows];
        private readonly float[] winMax = new float[MaxWindows];
        private float sampleStart;
        private readonly FrameTiming[] timing = new FrameTiming[1];
        private ProfilerRecorder gcRec, setPassRec, drawRec, triRec, batchRec, casterRec;
        private AnimCpuProbe probe;      // X5 animation CPU probe (cmd: probe, probectl); null in normal runs
        private int lastMoved;

        public int Style => style;
        public Compare CompareMode => compare;
        public bool CloseUp => closeUp;
        public Camera ActiveCamera => closeUp ? closeCamera : phoneCamera;
        public Camera PhoneCamera => phoneCamera;
        public Camera CloseCamera => closeCamera;
        public Renderer[] Styled => styled;
        public Mover[] Movers => movers;
        public GameObject[] MachineRoots => x4Machines;
        public Light Sun => sun;
        public Light[] AdditionalLights => addLights;
        public X4IsoConfig Config => cfg;
        public RenderPipelineAsset RuntimePipeline => runtimePipeline;
        public bool SamplingDone => done;
        public int SampledFrames => frames;
        public string ReflectionErrors => reflectionErrors;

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

        /// <summary>F007-X5 isolation rig: lights, renderer groups and mesh triangle counts, extra floor, machine layouts and camera framings per machine count.</summary>
        public void ConfigureIso(Light sunLight, Light[] additional, int[] groups, int[] triangles, GameObject floorExtra, Vector3[] layouts, Vector3[] camTargets, float[] camWidths,
            float camDistance, GameObject[] poolDecals = null, int[] poolDecalLight = null, Material[] decalMaterials = null, GameObject[] blobs = null,
            Material[] topMaterials = null)
        {
            sun = sunLight;
            addLights = additional;
            rendererGroup = groups;
            rendererTris = triangles;
            extraFloor = floorExtra;
            layoutPositions = layouts;
            cameraTargets = camTargets;
            cameraWidths = camWidths;
            cameraDistance = camDistance;
            this.poolDecals = poolDecals;
            this.poolDecalLight = poolDecalLight;
            this.decalMaterials = decalMaterials;
            this.blobs = blobs;
            this.topMaterials = topMaterials;
        }

        private void Awake()
        {
            ReadCommand(Path.Combine(Application.persistentDataPath, "x4slice-cmd.txt"));
            stillHoldPath = Path.Combine(Application.persistentDataPath, "x4still.hold");
            materialStride = styleMaterials.Length == styled.Length * LegacyVariantsPerRenderer
                ? LegacyVariantsPerRenderer : VariantsPerRenderer;
            if (pipeline != null)
            {
                previousPipeline = QualitySettings.renderPipeline;
                pipelineSwapped = true;
                runtimePipeline = Instantiate(pipeline);   // a runtime clone: the knobs below change the clone, never the project's pipeline or quality assets
                runtimePipeline.name = pipeline.name + " (runtime clone)";
                QualitySettings.renderPipeline = runtimePipeline;
            }

            Screen.orientation = ScreenOrientation.Portrait;
            Application.targetFrameRate = 60;
            if (cfg.probe > 0)
            {
                probe = new AnimCpuProbe(cfg.probe, cfg.probectl, cfg.probefixsmall, cfg.probefixlarge, "spin", "swing", "pump", "-");
            }

            gcRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1);
            setPassRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count", 1);
            drawRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", 1);
            triRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count", 1);
            batchRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count", 1);
            casterRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count", 1);

            inLodGroup = new bool[styled.Length];
            isLod1 = new bool[styled.Length];
            for (var i = 0; i < styled.Length; i++)
            {
                inLodGroup[i] = styled[i].GetComponentInParent<LODGroup>(true) != null;
                isLod1[i] = styled[i].name.EndsWith("_LOD1", StringComparison.Ordinal);
            }

            lodGroups = FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            phoneForward = phoneCamera.transform.forward;
            PrepareLightingMaterials();
        }

        private void Start()
        {
            if (DevToolsRuntime.Host != null)
            {
                DevToolsRuntime.Host.SetActive(false);
            }

            ApplyConfig(cfg);
            Debug.Log(LogTag + " start style=" + StyleNames[style] + " compare=" + compare + " close=" + closeUp + " screen=" + Screen.width + "x" + Screen.height
                + " api=" + SystemInfo.graphicsDeviceType);
            Debug.Log(LogTag + " config " + Describe());
        }

        private void OnDestroy()
        {
            if (pipelineSwapped)
            {
                QualitySettings.renderPipeline = previousPipeline;
                if (runtimePipeline != null)
                {
                    Destroy(runtimePipeline);
                }
            }

            gcRec.Dispose();
            setPassRec.Dispose();
            drawRec.Dispose();
            triRec.Dispose();
            batchRec.Dispose();
            casterRec.Dispose();
            foreach (var material in runtimeMaterials.Values)
            {
                Destroy(material);
            }
        }

        // ------------------------------------------------------------------ switches

        /// <summary>Applies every knob of <paramref name="c"/> (used at start and by tests); the sampling window settings stay with the command file.</summary>
        public void ApplyConfig(X4IsoConfig c)
        {
            cfg = c;
            style = Mathf.Clamp(c.style, 0, StyleNames.Length - 1);
            compare = c.compare;
            closeUp = c.closeUp;
            ApplyPipelineKnobs();
            ApplyMachines();
            ApplyMaterials();
            ApplyShadowsAndLights();
            ApplyLod();
            ApplyShadowFit();
            SetCloseUp(closeUp);
            if (c.anim == X4IsoConfig.AnimMode.Off)
            {
                manualClock = false;
                Animate(0f);
            }
        }

        public void SetStyle(int s)
        {
            style = Mathf.Clamp(s, 0, StyleNames.Length - 1);
            cfg.style = style;
            ApplyMaterials();
        }

        public void SetCompare(Compare c)
        {
            compare = c;
            cfg.compare = c;
            ApplyMachines();
            ApplyShadowsAndLights();
            ApplyShadowFit();
        }

        public void SetCloseUp(bool on)
        {
            closeUp = on;
            cfg.closeUp = on;
            phoneCamera.enabled = !on;
            closeCamera.enabled = on;
        }

        private int LayoutIndex() => cfg.machines <= 2 ? 0 : cfg.machines <= 6 ? 1 : 2;

        private void ApplyMachines()
        {
            var count = compare == Compare.X4 ? cfg.machines : Mathf.Min(2, cfg.machines);
            activeMachines = count;
            var li = LayoutIndex();
            for (var i = 0; i < x4Machines.Length; i++)
            {
                var on = compare != Compare.X3 && i < count;
                if (on && layoutPositions != null && layoutPositions.Length >= (li + 1) * MaxMachines)
                {
                    x4Machines[i].transform.position = layoutPositions[li * MaxMachines + i];
                }

                x4Machines[i].SetActive(on);
            }

            foreach (var g in x3InPlace)
            {
                g.SetActive(compare == Compare.X3);
            }

            foreach (var g in x3SideBySide)
            {
                g.SetActive(compare == Compare.SideBySide);
            }

            foreach (var g in freeBays)
            {
                g.SetActive(compare != Compare.SideBySide && count <= 2);
            }

            if (extraFloor != null)
            {
                extraFloor.SetActive(count > 2);
            }

            if (cameraTargets != null && cameraTargets.Length > li && cameraWidths != null && phoneCamera != null)
            {
                var t = phoneCamera.transform;
                t.position = cameraTargets[li] - phoneForward * cameraDistance;
                phoneCamera.focalLength = 36f * cameraDistance / cameraWidths[li];
            }
        }

        private void ApplyMaterials()
        {
            var full = style * 4 + (cfg.normal ? 0 : 1) + (cfg.orm ? 0 : 2);
            var variant = cfg.mat switch
            {
                X4IsoConfig.MaterialSet.Simple => 12,
                X4IsoConfig.MaterialSet.Unlit => 13,
                X4IsoConfig.MaterialSet.Baked when materialStride == VariantsPerRenderer => 14,
                X4IsoConfig.MaterialSet.BakedToon when materialStride == VariantsPerRenderer => 15,
                _ => full,
            };
            for (var i = 0; i < styled.Length; i++)
            {
                var material = styleMaterials[i * materialStride + variant];
                styled[i].sharedMaterial = material != null && runtimeMaterials.TryGetValue(material, out var clone) ? clone : material;
            }
        }

        private void PrepareLightingMaterials()
        {
            // Share one runtime copy per source material so lighting knobs do not mutate authored assets or break batching.
            RegisterRuntimeMaterials(decalMaterials);
            RegisterRuntimeMaterials(topMaterials);
            if (poolDecals == null)
            {
                return;
            }

            foreach (var decal in poolDecals)
            {
                var renderer = decal.GetComponent<Renderer>();
                if (renderer.sharedMaterial != null && runtimeMaterials.TryGetValue(renderer.sharedMaterial, out var clone))
                {
                    renderer.sharedMaterial = clone;
                }
            }
        }

        private void RegisterRuntimeMaterials(Material[] materials)
        {
            if (materials == null)
            {
                return;
            }

            foreach (var material in materials)
            {
                if (material != null && !runtimeMaterials.ContainsKey(material))
                {
                    runtimeMaterials.Add(material, new Material(material));
                }
            }
        }

        private void ApplyShadowsAndLights()
        {
            if (sun != null)
            {
                sun.shadows = cfg.shadows == X4IsoConfig.ShadowMode.Off ? LightShadows.None : cfg.shadows == X4IsoConfig.ShadowMode.Hard ? LightShadows.Hard : LightShadows.Soft;
            }

            for (var i = 0; i < styled.Length; i++)
            {
                var machine = rendererGroup != null && rendererGroup[i] == 1;
                var on = cfg.casters == X4IsoConfig.CasterSet.All || (cfg.casters == X4IsoConfig.CasterSet.Machines && machine);
                styled[i].shadowCastingMode = on ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }

            var baked = cfg.lights == X4IsoConfig.LightSource.Baked;
            if (addLights != null)
            {
                for (var i = 0; i < addLights.Length; i++)
                {
                    addLights[i].enabled = !baked && i < cfg.addLights;
                }
            }

            if (poolDecals != null)
            {
                for (var i = 0; i < poolDecals.Length; i++)
                {
                    // Extension quads are clipped to the larger floor, which only exists beyond two machines.
                    poolDecals[i].SetActive(baked && poolDecalLight[i] < cfg.pools && (poolDecalLight[i] < 3 || activeMachines > 2));
                }
            }

            if (decalMaterials != null)
            {
                foreach (var material in decalMaterials)
                {
                    if (material != null)
                    {
                        runtimeMaterials[material].SetFloat(GainId, cfg.poolGain);
                    }
                }
            }

            if (topMaterials != null)
            {
                var topLight = baked ? cfg.topLight * new Vector4(1f, 0.74f, 0.48f, 0f) : Vector4.zero;
                foreach (var material in topMaterials)
                {
                    if (material != null)
                    {
                        runtimeMaterials[material].SetVector(TopLightId, topLight);
                    }
                }
            }

            if (blobs != null)
            {
                foreach (var blob in blobs)
                {
                    blob.SetActive(cfg.contact == X4IsoConfig.ContactMode.Blob);
                }
            }
        }

        private void ApplyLod()
        {
            var auto = cfg.lod < 0;
            for (var i = 0; i < lodGroups.Length; i++)
            {
                lodGroups[i].enabled = auto;   // a disabled LODGroup leaves every renderer to its own enabled flag
            }

            for (var i = 0; i < styled.Length; i++)
            {
                if (inLodGroup[i])
                {
                    styled[i].enabled = auto || (isLod1[i] ? cfg.lod == 1 : cfg.lod == 0);
                }
            }
        }

        private void ApplyPipelineKnobs()
        {
            if (runtimePipeline == null)
            {
                return;
            }

            SetAsset("m_MainLightShadowmapResolution", cfg.shadowRes);
            SetAsset("m_ShadowDistance", cfg.shadowDist);
            SetAsset("m_SoftShadowsSupported", true);   // hard or soft is the main light's own shadow mode
            SetAsset("m_MSAA", cfg.msaa);
            SetAsset("m_SupportsHDR", cfg.hdr);
            SetAsset("m_RenderScale", cfg.renderScale);
            var additionalMode = cfg.lights == X4IsoConfig.LightSource.Baked ? X4IsoConfig.LightMode.Off : cfg.addLightMode;
            SetAsset("m_AdditionalLightsRenderingMode", additionalMode == X4IsoConfig.LightMode.Off ? 0 : additionalMode == X4IsoConfig.LightMode.PerVertex ? 2 : 1);
            phoneCamera.allowHDR = cfg.hdr;
            closeCamera.allowHDR = cfg.hdr;
            phoneCamera.allowMSAA = cfg.msaa > 1;
            closeCamera.allowMSAA = cfg.msaa > 1;
        }

        private void ApplyShadowFit()
        {
            if (runtimePipeline != null && cfg.shadowFit)
            {
                SetAsset("m_ShadowDistance", Mathf.Ceil(Stats().casterDistMax + 2f));
            }
        }

        /// <summary>Sets a serialized field of the runtime URP clone (the public setters of some are internal); a missing field is recorded, not thrown.</summary>
        private void SetAsset(string field, object value)
        {
            var f = runtimePipeline.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (f == null)
            {
                reflectionErrors += field + "; ";
                return;
            }

            f.SetValue(runtimePipeline, f.FieldType.IsEnum ? Enum.ToObject(f.FieldType, value) : Convert.ChangeType(value, f.FieldType, CultureInfo.InvariantCulture));
        }

        /// <summary>Reads a serialized field of the runtime URP clone (tests and the config echo); null when it does not exist.</summary>
        public object AssetValue(string field) => runtimePipeline == null
            ? null
            : runtimePipeline.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(runtimePipeline);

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

            if (!manualClock && probe != null)
            {
                // probe run: the same region is timed in every mode; in Off nothing runs inside it, so it is the empty-region control of the real frame position
                var animating = cfg.anim != X4IsoConfig.AnimMode.Off;
                if (animating)
                {
                    clock += Time.deltaTime;
                }

                lastMoved = 0;
                probe.PreControls();
                probe.BeginStep();
                if (animating)
                {
                    Animate(clock);
                }

                probe.EndStep(lastMoved, 0, lastMoved, 0);
                probe.PostControls();
            }
            else if (!manualClock && cfg.anim != X4IsoConfig.AnimMode.Off)
            {
                clock += Time.deltaTime;
                Animate(clock);
            }

            Sample(Time.realtimeSinceStartup, Time.unscaledDeltaTime);
            if (done && cfg.stills && stillFrame < LastStillFrame)
            {
                // The host starts Perfetto after receiving warmup-done, so its trace can outlast our sample.
                if (stillFrame == 0 && File.Exists(stillHoldPath)) return;
                CaptureStills();
            }
        }

        private void CaptureStills()
        {
            switch (++stillFrame)
            {
                case 1:
                    SetCloseUp(false);
                    var name = new StringBuilder(cfg.name.Length);
                    foreach (var character in cfg.name)
                    {
                        name.Append(char.IsLetterOrDigit(character) || character == '-' || character == '_' || character == '.' || character == '+' ? character : '_');
                    }
                    stillPrefix = "x4still-" + (name.Length == 0 ? "-" : name.ToString());
                    break;
                case 31:
                    SaveStill("phone");
                    break;
                case 32:
                    SetCloseUp(true);
                    break;
                case 44:
                    SaveStill("close");
                    break;
                case LastStillFrame:
                    SetCloseUp(false);
                    break;
            }
        }

        private void SaveStill(string cameraName)
        {
            var file = stillPrefix + "-" + cameraName + ".png";
            ScreenCapture.CaptureScreenshot(Application.isMobilePlatform ? file : Path.Combine(Application.persistentDataPath, file));
            Debug.Log(LogTag + " still " + file);
        }

        private void Animate(float t)
        {
            if (cfg.anim == X4IsoConfig.AnimMode.Off)
            {
                t = 0f;
            }

            var reduced = cfg.anim == X4IsoConfig.AnimMode.Reduced;
            if (reduced)
            {
                t *= 0.5f;
            }

            var fine = probe != null && probe.Level >= 2;
            for (var i = 0; i < movers.Length; i++)
            {
                ref var m = ref movers[i];
                if (m.machine >= activeMachines || (reduced && !m.primary))
                {
                    continue;
                }

                lastMoved++;
                var m0 = fine ? System.Diagnostics.Stopwatch.GetTimestamp() : 0L;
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

                if (fine)
                {
                    var d = System.Diagnostics.Stopwatch.GetTimestamp() - m0;
                    if (m.kind == MoverKind.Spin)
                    {
                        probe.Acc1 += d;
                    }
                    else if (m.kind == MoverKind.Swing)
                    {
                        probe.Acc2 += d;
                    }
                    else
                    {
                        probe.Acc3 += d;
                    }
                }
            }
        }

        // ------------------------------------------------------------------ statistics and echo

        public IsoStats Stats()
        {
            var st = new IsoStats { casterDistMin = float.MaxValue, casterDistMax = 0f, activeMachines = activeMachines };
            var materials = new HashSet<Material>();
            var camPos = phoneCamera.transform.position;
            for (var i = 0; i < styled.Length; i++)
            {
                var r = styled[i];
                if (!r.gameObject.activeInHierarchy)
                {
                    continue;
                }

                var t = rendererTris != null ? rendererTris[i] : 0;
                st.activeRenderers++;
                var level1 = isLod1 != null && isLod1[i];
                if (!level1)
                {
                    st.trisLod0 += t;
                }

                if (level1 || inLodGroup == null || !inLodGroup[i])
                {
                    st.trisLod1 += t;
                }

                if (!r.enabled)
                {
                    continue;
                }

                st.enabledRenderers++;
                st.trisRendered += t;
                materials.Add(r.sharedMaterial);
                if (r.shadowCastingMode != ShadowCastingMode.Off && sun != null && sun.shadows != LightShadows.None)
                {
                    st.shadowCasters++;
                    st.shadowCasterTris += t;
                    var d = Vector3.Distance(camPos, r.bounds.center);
                    st.casterDistMin = Mathf.Min(st.casterDistMin, d);
                    st.casterDistMax = Mathf.Max(st.casterDistMax, d);
                }
            }

            if (st.shadowCasters == 0)
            {
                st.casterDistMin = 0f;
            }

            st.materials = materials.Count;
            if (addLights != null)
            {
                st.totalLights = addLights.Length;
                foreach (var l in addLights)
                {
                    if (l.enabled && l.gameObject.activeInHierarchy)
                    {
                        st.additionalLights++;
                    }
                }
            }

            st.activePoolDecals = CountActive(poolDecals);
            st.activeBlobs = CountActive(blobs);
            return st;
        }

        private static int CountActive(GameObject[] objects)
        {
            var count = 0;
            if (objects != null)
            {
                foreach (var item in objects)
                {
                    if (item.activeInHierarchy)
                    {
                        count++;
                    }
                }
            }
            return count;
        }

        /// <summary>One self-describing line: every knob, the counts of what is active and the state of the pipeline clone and the profiler counters.</summary>
        public string Describe()
        {
            var ci = CultureInfo.InvariantCulture;
            var st = Stats();
            var sb = new StringBuilder(768);
            sb.Append(cfg).Append(" | renderersActive=").Append(st.activeRenderers).Append(" renderersEnabled=").Append(st.enabledRenderers)
                .Append(" machinesActive=").Append(st.activeMachines)
                .Append(" lightsActive=").Append(st.additionalLights + (sun != null && sun.enabled ? 1 : 0)).Append(" (additional=").Append(st.additionalLights).Append(")")
                .Append(" poolDecalsActive=").Append(st.activePoolDecals).Append(" blobsActive=").Append(st.activeBlobs)
                .Append(" materials=").Append(st.materials)
                .Append(" shadowCasters=").Append(st.shadowCasters).Append(" shadowCasterTris=").Append(st.shadowCasterTris)
                .Append(" trisLOD0=").Append(st.trisLod0).Append(" trisLOD1=").Append(st.trisLod1).Append(" trisRendered=").Append(st.trisRendered)
                .Append(" casterDist=").Append(st.casterDistMin.ToString("F1", ci)).Append("..").Append(st.casterDistMax.ToString("F1", ci))
                .Append(" | pipeline msaa=").Append(AssetValue("m_MSAA")).Append(" hdr=").Append(AssetValue("m_SupportsHDR")).Append(" scale=").Append(AssetValue("m_RenderScale"))
                .Append(" shadowDist=").Append(AssetValue("m_ShadowDistance")).Append(" shadowRes=").Append(AssetValue("m_MainLightShadowmapResolution"))
                .Append(" cascades=").Append(AssetValue("m_ShadowCascadeCount")).Append(" addMode=").Append(AssetValue("m_AdditionalLightsRenderingMode"))
                .Append(" depthTex=").Append(AssetValue("m_RequireDepthTexture")).Append(" opaqueTex=").Append(AssetValue("m_RequireOpaqueTexture"))
                .Append(" reflectionErrors=").Append(reflectionErrors.Length == 0 ? "none" : reflectionErrors)
                .Append(" | recorders valid gc=").Append(gcRec.Valid).Append(" setPass=").Append(setPassRec.Valid).Append(" draw=").Append(drawRec.Valid)
                .Append(" tris=").Append(triRec.Valid).Append(" batches=").Append(batchRec.Valid).Append(" casters=").Append(casterRec.Valid)
                .Append(" devBuild=").Append(Debug.isDebugBuild)
                .Append(" | screen=").Append(Screen.width).Append('x').Append(Screen.height).Append(" api=").Append(SystemInfo.graphicsDeviceType);
            if (cfg.errors.Length > 0)
            {
                sb.Append(" | COMMAND ERRORS: ").Append(cfg.errors);
            }
            if (materialStride == LegacyVariantsPerRenderer && (cfg.mat == X4IsoConfig.MaterialSet.Baked || cfg.mat == X4IsoConfig.MaterialSet.BakedToon
                || cfg.lights == X4IsoConfig.LightSource.Baked || cfg.contact == X4IsoConfig.ContactMode.Blob))
            {
                sb.Append(" | COMMAND ERRORS: baked materials, pools and contacts require a rebuilt X4 scene");
            }

            return sb.ToString();
        }

        // ------------------------------------------------------------------ device runs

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

                cfg.Parse(line.Substring(0, eq).Trim(), line.Substring(eq + 1).Trim());
            }
        }

        /// <summary>Tests: start the sampling window now (warm-up 0) for <paramref name="seconds"/>.</summary>
        public void StartSampling(float seconds)
        {
            cfg.warmup = 0f;
            cfg.sample = seconds;
            sampling = false;
            done = false;
            stillFrame = 0;
            frames = 0;
        }

        /// <summary>The per-frame recording path (public so a test can drive and measure it without the player loop). Allocates nothing.</summary>
        public void Sample(float now, float deltaSeconds)
        {
            if (cfg.warmup < 0f || done)
            {
                return;
            }

            if (!sampling && now >= cfg.warmup)
            {
                sampling = true;
                frames = 0;
                sampleStart = now;
                slow33Count = slowStored = over25 = over33 = over50 = 0;
                Array.Clear(winSum, 0, MaxWindows);
                Array.Clear(winN, 0, MaxWindows);
                Array.Clear(winMax, 0, MaxWindows);
                Debug.Log(LogTag + " warmup-done");
            }

            if (!sampling)
            {
                return;
            }

            if (frames < MaxSamples)
            {
                var ms = deltaSeconds * 1000f;
                frameMs[frames] = ms;
                gcFrame[frames] = gcRec.CurrentValue != 0 ? gcRec.CurrentValue : gcRec.LastValue;
                setPass[frames] = setPassRec.CurrentValue != 0 ? setPassRec.CurrentValue : setPassRec.LastValue;
                drawCalls[frames] = drawRec.CurrentValue != 0 ? drawRec.CurrentValue : drawRec.LastValue;
                batches[frames] = batchRec.CurrentValue != 0 ? batchRec.CurrentValue : batchRec.LastValue;
                tris[frames] = triRec.CurrentValue != 0 ? triRec.CurrentValue : triRec.LastValue;
                casterCount[frames] = casterRec.CurrentValue != 0 ? casterRec.CurrentValue : casterRec.LastValue;
                if (!cfg.skipFtm)
                {
                    FrameTimingManager.CaptureFrameTimings();
                    gpuMs[frames] = FrameTimingManager.GetLatestTimings(1, timing) > 0 ? (float)timing[0].gpuFrameTime : 0f;
                }
                else
                {
                    gpuMs[frames] = 0f;
                }
                probe?.Commit(now, Time.frameCount, ms);
                if (ms > 25f)
                {
                    over25++;
                    if (ms > 33f)
                    {
                        over33++;
                        slow33Count++;
                        if (ms > 50f)
                        {
                            over50++;
                        }

                        if (slowStored < MaxSlow)
                        {
                            slowAt[slowStored] = now;
                            slowMs[slowStored] = ms;
                            slowStored++;
                        }
                    }
                }

                var w = Math.Min(MaxWindows - 1, (int)((now - sampleStart) / WindowSeconds));
                winSum[w] += ms;
                winN[w]++;
                if (ms > winMax[w])
                {
                    winMax[w] = ms;
                }

                frames++;
            }

            if (now >= cfg.warmup + cfg.sample || frames >= MaxSamples)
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
            double gc = 0, sp = 0, dc = 0, tr = 0, bt = 0, cs = 0;
            long gcMax = 0;
            for (var i = 0; i < frames; i++)
            {
                gc += gcFrame[i];
                gcMax = Math.Max(gcMax, gcFrame[i]);
                sp += setPass[i];
                dc += drawCalls[i];
                bt += batches[i];
                tr += tris[i];
                cs += casterCount[i];
            }

            var n = Math.Max(1, frames);
            string P(float[] a, double q) => frames == 0 ? "0" : a[Math.Min(frames - 1, Math.Max(0, (int)(q * frames)))].ToString("F2", ci);
            double sum = 0;
            for (var i = 0; i < frames; i++)
            {
                sum += frameMs[i];
            }

            Debug.Log(LogTag + " result style=" + StyleNames[style] + " compare=" + compare + " close=" + closeUp + " frames=" + frames
                + " frameMs p50=" + P(frameMs, 0.5) + " p95=" + P(frameMs, 0.95) + " p99=" + P(frameMs, 0.99) + " max=" + P(frameMs, 1.0)
                + " ftmGpuMs p50=" + P(gpuMs, 0.5) + " p99=" + P(gpuMs, 0.99)
                + " gcPerFrame mean=" + (gc / n).ToString("F1", ci) + " max=" + gcMax
                + " setPass mean=" + (sp / n).ToString("F2", ci) + " drawCalls mean=" + (dc / n).ToString("F1", ci) + " tris mean=" + (tr / n).ToString("F0", ci)
                + " batches mean=" + (bt / n).ToString("F1", ci) + " casters mean=" + (cs / n).ToString("F1", ci)
                + " frameMsMean=" + (sum / n).ToString("F3", ci) + " over25=" + over25 + " over33=" + over33 + " over50=" + over50
                + " name=" + (cfg.name.Length == 0 ? "-" : cfg.name));
            Debug.Log(LogTag + " cfg " + Describe());
            probe?.Report(LogTag);

            var sb = new StringBuilder(2048);
            sb.Append(LogTag).Append(" windows30s (mean/max ms)");
            for (var w = 0; w < MaxWindows && winN[w] > 0; w++)
            {
                sb.Append(' ').Append(w).Append('=').Append((winSum[w] / winN[w]).ToString("F2", ci)).Append('/').Append(winMax[w].ToString("F1", ci));
            }

            Debug.Log(sb.ToString());
            sb.Length = 0;
            sb.Append(LogTag).Append(" slow33 count=").Append(slow33Count).Append(" stored=").Append(slowStored).Append(" sampleStart=").Append(sampleStart.ToString("F3", ci));
            Debug.Log(sb.ToString());
            sb.Length = 0;
            for (var i = 0; i < slowStored; i++)
            {
                if (sb.Length == 0)
                {
                    sb.Append(LogTag).Append(" slow33-list (realtimeSinceStartup:ms)");
                }

                sb.Append(' ').Append(slowAt[i].ToString("F3", ci)).Append(':').Append(slowMs[i].ToString("F1", ci));
                if (sb.Length > 2800 || i == slowStored - 1)
                {
                    Debug.Log(sb.ToString());
                    sb.Length = 0;
                }
            }
        }
    }
}
