using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using IdleFactory.Run.Application;
using IdleFactory.Unity.Bootstrap;
using IdleFactory.Unity.Presentation;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.UIElements;

namespace IdleFactory.DevTools
{
    /// <summary>
    /// The dev-only W007-D performance driver (F007 T632, PERF-8). It is added by <see cref="DevToolsRuntime"/> only when an options file or the <c>-w007d</c> argument is present
    /// (see <see cref="W007DOptions"/>), so an ordinary dev build is unchanged, and this assembly exists only with <c>IDLEFACTORY_DEV</c>. It decides nothing in the game: it dismisses the
    /// Welcome back sheet, hides the DevTools overlay, steps the camera zoom and pans through the public <see cref="FactoryCameraController"/> API along the fixed
    /// <see cref="W007DPath"/> (three zoom stops, a pan loop in each), discards the warm-up, and then logs per-window frame-interval statistics and the player counters
    /// (SetPass calls, draw calls, batches, triangles, vertices, GC allocation in frame, texture memory, GPU frame time when the platform reports it) as <c>[W007D]</c> lines.
    /// The lines go to the player log and to <c>w007d-result.txt</c> under the persistent data path. Counters that the player does not report (a non-development build) are logged as -1.
    /// </summary>
    public sealed class W007DDriver : MonoBehaviour
    {
        public const string ResultFileName = "w007d-result.txt";

        private const int FrameCapacity = 40000;

        private W007DOptions options;
        private CoreGameFoundationBootstrap bootstrap;
        private FactoryCameraController cameraController;
        private float readySince = -1f;
        private bool overlayHidden;
        private float loopStart = -1f;
        private float[] stops = Array.Empty<float>();
        private int currentStop = -1;
        private Vector2 lastPan;
        private float phaseStart;
        private bool warmingUp = true;
        private int window;
        private bool finished;
        private bool skipNextFrame;
        private string resultPath;

        private readonly W007DStats stats = new W007DStats(FrameCapacity);
        private ProfilerRecorder setPass;
        private ProfilerRecorder drawCalls;
        private ProfilerRecorder batches;
        private ProfilerRecorder triangles;
        private ProfilerRecorder vertices;
        private ProfilerRecorder gcBytes;
        private ProfilerRecorder gcCount;
        private readonly FrameTiming[] timing = new FrameTiming[1];

        private long setPassSum, drawSum, batchSum, triSum, vertSum, gcBytesSum, gcFrames, gcCountSum;
        private long setPassMax, drawMax, batchMax, triMax, vertMax;
        private double gpuSum, cpuSum;
        private int gpuSamples;
        private float nextVariantRefresh;
        private float gpuMax;

        public static W007DDriver Attach(GameObject host, W007DOptions driverOptions)
        {
            var driver = host.AddComponent<W007DDriver>();
            driver.options = driverOptions;
            return driver;
        }

        private void Start()
        {
            resultPath = Path.Combine(Application.persistentDataPath, ResultFileName);
            try
            {
                File.WriteAllText(resultPath, string.Empty);
            }
            catch (Exception)
            {
                resultPath = null;
            }

            setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count", 1);
            drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", 1);
            batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count", 1);
            triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count", 1);
            vertices = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Vertices Count", 1);
            gcBytes = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1);
            gcCount = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocation In Frame Count", 1);
            var names = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(names);
            var render = new StringBuilder();
            foreach (var handle in names)
            {
                var description = ProfilerRecorderHandle.GetDescription(handle);
                if (description.Category == ProfilerCategory.Render && (description.Name.Contains("Draw") || description.Name.Contains("Batch") || description.Name.Contains("SetPass")))
                {
                    render.Append(description.Name).Append("; ");
                }
            }

            Emit("[W007D] render counters: " + render);
            Emit($"[W007D] start cam={options.DriveCamera} warmup={options.WarmupSeconds.ToString(CultureInfo.InvariantCulture)} window={options.WindowSeconds.ToString(CultureInfo.InvariantCulture)} windows={options.Windows} "
                + $"overlayHidden={options.HideOverlay} device={SystemInfo.deviceModel} gpu={SystemInfo.graphicsDeviceName} api={SystemInfo.graphicsDeviceType} "
                + $"screen={Screen.width}x{Screen.height} dev={Debug.isDebugBuild} counters={(setPass.Valid ? "yes" : "no")} gpuTiming={FrameTimingManager.IsFeatureEnabled()}");
        }

        private void OnDestroy()
        {
            setPass.Dispose();
            drawCalls.Dispose();
            batches.Dispose();
            triangles.Dispose();
            vertices.Dispose();
            gcBytes.Dispose();
            gcCount.Dispose();
        }

        private void Update()
        {
            if (finished)
            {
                return;
            }

            if (!Prepare())
            {
                return;
            }

            var now = Time.unscaledTime;
            if (options.DriveCamera)
            {
                DriveCamera(now - loopStart);
            }


            if (options.Variants.Length > 0 && Time.unscaledTime >= nextVariantRefresh)
            {
                nextVariantRefresh = Time.unscaledTime + 1f; // a renderer that appears during the window follows within a second
                ApplyVariant(options.Variants[window % options.Variants.Length]);
            }

            if (skipNextFrame)
            {
                skipNextFrame = false;
                return;
            }

            if (warmingUp)
            {
                if (now - phaseStart >= options.WarmupSeconds)
                {
                    warmingUp = false;
                    phaseStart = now;
                    if (options.Variants.Length > 0)
                    {
                        EmitInventory();
                    }

                    ResetWindow();
                    if (!string.IsNullOrEmpty(options.ProfilerLogPath))
                    {
                        UnityEngine.Profiling.Profiler.logFile = options.ProfilerLogPath;
                        UnityEngine.Profiling.Profiler.enableBinaryLog = true;
                        UnityEngine.Profiling.Profiler.enabled = true;
                    }

                    Emit($"[W007D] warmup done at loop {now - loopStart:F1} s; {DescribeMachines()}");
                }

                return;
            }

            var interval = Time.unscaledDeltaTime * 1000f;
            stats.Add(interval);
            Accumulate(setPass, ref setPassSum, ref setPassMax);
            Accumulate(drawCalls, ref drawSum, ref drawMax);
            Accumulate(batches, ref batchSum, ref batchMax);
            Accumulate(triangles, ref triSum, ref triMax);
            Accumulate(vertices, ref vertSum, ref vertMax);
            if (gcBytes.Valid)
            {
                var bytes = gcBytes.LastValue;
                gcBytesSum += bytes;
                if (bytes > 0)
                {
                    gcFrames++;
                }
            }

            if (gcCount.Valid)
            {
                gcCountSum += gcCount.LastValue;
            }

            if (options.CaptureTimings)
            {
                FrameTimingManager.CaptureFrameTimings();
            }

            if (options.CaptureTimings && FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].gpuFrameTime > 0)
            {
                gpuSum += timing[0].gpuFrameTime;
                cpuSum += timing[0].cpuFrameTime;
                gpuMax = Mathf.Max(gpuMax, (float)timing[0].gpuFrameTime);
                gpuSamples++;
            }

            if (now - phaseStart >= options.WindowSeconds)
            {
                window++;
                if (!string.IsNullOrEmpty(options.ProfilerLogPath))
                {
                    UnityEngine.Profiling.Profiler.enabled = false;
                    UnityEngine.Profiling.Profiler.enableBinaryLog = false;
                }

                EmitWindow(now);
                if (options.Variants.Length > 0)
                {
                    var end = BootNanoseconds();
                    Emit($"[W007D] variant {options.Variants[(window - 1) % options.Variants.Length]} window {window} boot_ns={end - (long)((now - phaseStart) * 1e9)}..{end}");
                    nextVariantRefresh = 0f;
                }

                ResetWindow();
                phaseStart = now;
                skipNextFrame = true;
                if (window >= options.Windows)
                {
                    finished = true;
                    Emit("[W007D] done");
                    if (options.QuitAtEnd)
                    {
                        Application.Quit();
                    }
                }
            }
        }

        private static void Accumulate(ProfilerRecorder recorder, ref long sum, ref long max)
        {
            if (!recorder.Valid)
            {
                return;
            }

            var value = recorder.LastValue;
            sum += value;
            if (value > max)
            {
                max = value;
            }
        }

        // The clock of the ftrace events in a Perfetto trace, so a trace of the whole session can be cut into the windows.
        private static long BootNanoseconds()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var clock = new AndroidJavaClass("android.os.SystemClock");
            return clock.CallStatic<long>("elapsedRealtimeNanos");
#else
            return (long)(Time.realtimeSinceStartupAsDouble * 1e9);
#endif
        }

        private static void ApplyVariant(string variant)
        {
            var hidden = variant.StartsWith("-", StringComparison.Ordinal) ? variant.Substring(1) : null;
            QualitySettings.maximumLODLevel = variant == "far" ? 1 : 0;
            var place = hidden != null && hidden.StartsWith("@", StringComparison.Ordinal) ? hidden.Substring(1) : null;
            foreach (var renderer in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                var material = renderer.sharedMaterial;
                renderer.forceRenderingOff = place != null
                    ? renderer.sortingLayerName == place || renderer.name.StartsWith(place, StringComparison.Ordinal)
                    : hidden != null && material != null && material.shader.name.EndsWith(hidden, StringComparison.Ordinal);
            }
        }

        // What covers the screen: the area of every visible renderer's bounds, summed per layer, shader and name, in shares of the screen.
        private void EmitInventory()
        {
            var camera = Camera.main;
            var found = new SortedDictionary<string, (int Count, float Area)>(StringComparer.Ordinal);
            foreach (var renderer in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (camera == null || !renderer.isVisible || renderer.sharedMaterial == null)
                {
                    continue;
                }

                var low = camera.WorldToViewportPoint(renderer.bounds.min);
                var high = camera.WorldToViewportPoint(renderer.bounds.max);
                var area = Mathf.Max(0f, Mathf.Clamp01(high.x) - Mathf.Clamp01(low.x)) * Mathf.Max(0f, Mathf.Clamp01(high.y) - Mathf.Clamp01(low.y));
                var shader = renderer.sharedMaterial.shader.name;
                var key = $"{renderer.sortingLayerName}\t{shader.Substring(shader.LastIndexOf('/') + 1)}\t{renderer.name.TrimEnd(' ', '(', ')', '-', '_', '0', '1', '2', '3', '4', '5', '6', '7', '8', '9')}";
                found.TryGetValue(key, out var sum);
                found[key] = (sum.Count + 1, sum.Area + area);
            }

            foreach (var entry in found)
            {
                Emit($"[W007D] inventory\t{entry.Key}\t{entry.Value.Count}\t{entry.Value.Area:0.000}");
            }
        }

        private bool Prepare()
        {
            if (bootstrap == null)
            {
                bootstrap = FindFirstObjectByType<CoreGameFoundationBootstrap>();
            }

            if (cameraController == null)
            {
                cameraController = FindFirstObjectByType<FactoryCameraController>();
            }

            if (bootstrap == null || cameraController == null || !cameraController.HasLayout)
            {
                return false;
            }

            // The Welcome back sheet of the W005-L checkpoint is closed in process (the sheet's own Dismiss, the same call as its Continue button), not by input.
            var panel = bootstrap.OfflinePanel;
            if (panel != null && panel.IsOpen)
            {
                panel.Dismiss();
                readySince = -1f;
                return false;
            }

            if (options.HideOverlay && !overlayHidden && DevToolsRuntime.Host != null)
            {
                foreach (var document in DevToolsRuntime.Host.GetComponents<UIDocument>())
                {
                    document.enabled = false;
                }

                overlayHidden = true;
            }

            // A settle time after the look and the sheet: the world recomposes once the holder scene registered the selected profile.
            if (readySince < 0f)
            {
                readySince = Time.unscaledTime;
            }

            if (Time.unscaledTime - readySince < 4f)
            {
                return false;
            }

            if (loopStart < 0f)
            {
                loopStart = Time.unscaledTime;
                phaseStart = loopStart;
                var model = cameraController.Model;
                stops = W007DPath.ZoomStopsFor(model);
                Emit($"[W007D] zoom levels lower={model.MinZoom:0.###} upper={model.MaxZoom:0.###} fit={model.FitZoom:0.###} current={cameraController.ZoomScale:0.###} continuous={model.IsContinuous} stops={string.Join(",", stops)} "
                    + $"levelCount={model.LevelCount} look={(DevToolsRuntime.LookSource != null ? DevToolsRuntime.LookSource.SelectedProfileId ?? "F006" : "n/a")}");
            }

            return true;
        }

        private void DriveCamera(float seconds)
        {
            var stop = W007DPath.StopIndex(seconds, stops.Length);
            if (stop != currentStop)
            {
                currentStop = stop;
                var target = stops[stop];
                for (var i = 0; i < 16 && W007DPath.StepToward(cameraController, target); i++)
                {
                }

                lastPan = Vector2.zero;
            }

            var inStop = seconds - Mathf.Floor(seconds / W007DPath.StopSeconds) * W007DPath.StopSeconds;
            var pan = W007DPath.PanOffset(inStop);
            var delta = pan - lastPan;
            lastPan = pan;
            if (delta != Vector2.zero)
            {
                cameraController.PanByScreenDelta(delta);
            }
        }

        private void ResetWindow()
        {
            stats.Reset();
            setPassSum = drawSum = batchSum = triSum = vertSum = gcBytesSum = gcFrames = gcCountSum = 0;
            setPassMax = drawMax = batchMax = triMax = vertMax = 0;
            gpuSum = cpuSum = 0;
            gpuSamples = 0;
            gpuMax = 0f;
        }

        private void EmitWindow(float now)
        {
            var n = Mathf.Max(1, stats.Count);
            var sb = new StringBuilder(512);
            var inv = CultureInfo.InvariantCulture;
            sb.Append("[W007D] window ").Append(window).Append(" frames=").Append(stats.Count).Append(" dropped=").Append(stats.Dropped);
            sb.Append(" ms_mean=").Append(stats.Mean().ToString("F2", inv)).Append(" p50=").Append(stats.Percentile(0.5f).ToString("F2", inv));
            sb.Append(" p95=").Append(stats.Percentile(0.95f).ToString("F2", inv)).Append(" p99=").Append(stats.Percentile(0.99f).ToString("F2", inv));
            sb.Append(" max=").Append(stats.Max().ToString("F2", inv)).Append(" ge33=").Append(stats.CountAtLeast(33f)).Append(" ge50=").Append(stats.CountAtLeast(50f));
            var valid = setPass.Valid;
            sb.Append(" setpass_mean=").Append(valid ? ((double)setPassSum / n).ToString("F1", inv) : "-1").Append(" setpass_max=").Append(valid ? setPassMax : -1);
            sb.Append(" draws_mean=").Append(valid ? ((double)drawSum / n).ToString("F1", inv) : "-1").Append(" draws_max=").Append(valid ? drawMax : -1);
            sb.Append(" batches_mean=").Append(valid ? ((double)batchSum / n).ToString("F1", inv) : "-1").Append(" batches_max=").Append(valid ? batchMax : -1);
            sb.Append(" tris_mean=").Append(valid ? ((double)triSum / n).ToString("F0", inv) : "-1").Append(" verts_mean=").Append(valid ? ((double)vertSum / n).ToString("F0", inv) : "-1");
            sb.Append(" gc_bytes=").Append(gcBytes.Valid ? gcBytesSum : -1).Append(" gc_frames_with_alloc=").Append(gcBytes.Valid ? gcFrames : -1).Append(" gc_allocs=").Append(gcCount.Valid ? gcCountSum : -1);
            sb.Append(" gpu_ms_mean=").Append(gpuSamples > 0 ? (gpuSum / gpuSamples).ToString("F2", inv) : "-1").Append(" gpu_ms_max=").Append(gpuSamples > 0 ? gpuMax.ToString("F2", inv) : "-1");
            sb.Append(" cpu_ms_mean=").Append(gpuSamples > 0 ? (cpuSum / gpuSamples).ToString("F2", inv) : "-1").Append(" gpu_samples=").Append(gpuSamples);
            sb.Append(" tex_mb_current=").Append((Texture.currentTextureMemory / 1048576.0).ToString("F1", inv));
            sb.Append(" tex_mb_nonstreaming=").Append((Texture.nonStreamingTextureMemory / 1048576.0).ToString("F1", inv));
            sb.Append(" tex_mb_total=").Append((Texture.totalTextureMemory / 1048576.0).ToString("F1", inv));
            sb.Append(" zoom=").Append(cameraController.ZoomScale.ToString("0.###", inv)).Append(" t=").Append((now - loopStart).ToString("F0", inv));
            sb.Append(' ').Append(DescribeMachines());
            Emit(sb.ToString());
        }

        private string DescribeMachines()
        {
            var presenter = bootstrap != null ? bootstrap.ShellPresenter : null;
            var snapshot = presenter != null ? presenter.Snapshot : null;
            if (snapshot == null)
            {
                return "machines=n/a";
            }

            var counts = new Dictionary<string, int>();
            foreach (var machine in snapshot.Machines)
            {
                var key = machine.Phase + (machine.Blocker.ToString() == "None" ? string.Empty : "/" + machine.Blocker);
                counts[key] = counts.TryGetValue(key, out var c) ? c + 1 : 1;
            }

            var sb = new StringBuilder("machines=").Append(snapshot.Machines.Count).Append(" [");
            var first = true;
            foreach (var pair in counts)
            {
                sb.Append(first ? string.Empty : "; ").Append(pair.Key).Append('=').Append(pair.Value);
                first = false;
            }

            return sb.Append(']').ToString();
        }

        private void Emit(string line)
        {
            Debug.Log(line);
            if (resultPath == null)
            {
                return;
            }

            try
            {
                File.AppendAllText(resultPath, line + "\n");
            }
            catch (Exception)
            {
                // The player log still has the line.
            }
        }
    }
}
