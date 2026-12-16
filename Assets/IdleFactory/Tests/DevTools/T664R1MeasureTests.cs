using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using IdleFactory.Run.Application;
using IdleFactory.DevTools;
using IdleFactory.Unity.Presentation.Look;
using IdleFactory.Tests.PlayMode;
using IdleFactory.Unity.Bootstrap;
using IdleFactory.Unity.Persistence;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.UI;
using NUnit.Framework;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace IdleFactory.Tests.DevTools
{
    /// <summary>
    /// T664 (F007 #904) measurement hooks, dev-only and inert without <c>IDLEFACTORY_T664_OUT</c>. Editor Play Mode on the Windows host (D3D12), the packaged scene at 1080x2410, the dev look switched
    /// through the held-source path of T632. <see cref="StatsAndOverdraw"/> records per look and state: the renderer inventory, batches and SetPass calls (editor stats) and GC allocation per frame at the
    /// fit, the middle and the capped zoom, then the overdraw of T632 (frozen frame, the T632 method) at those stops and at what-if zooms beyond the cap (camera size set directly, never reachable in the game).
    /// <see cref="AllocationAttribution"/> records a binary profiler log of a live run and names the GC.Alloc sources by their sample path. Measurement code only; no production code is touched.
    /// </summary>
    [Category("T664")]
    public sealed class T664R1MeasureTests
    {
        private const string ScenePath = "Assets/IdleFactory/Scenes/CoreGameFoundation.unity";
        private const string FixtureResource = "W005PlayerFixtures/01-w005-l";
        private const int W = 1080;
        private const int H = 2410;
        private const int Wc = 1080;

        private sealed class HeldSource : ILookProfileSource
        {
            private readonly Dictionary<string, LookProfile> held = new Dictionary<string, LookProfile>(StringComparer.Ordinal);
            public bool IsReady { get; private set; }
            public string SelectedProfileId { get; private set; }
            public event Action Changed;
            public void Hold(LookProfile profile) => held[profile.Id] = profile;
            public bool TryGetProfile(string id, out LookProfile profile) => held.TryGetValue(id ?? string.Empty, out profile);
            public void MarkReady() { IsReady = true; Changed?.Invoke(); }
            public void Select(string id) { SelectedProfileId = id; Changed?.Invoke(); }
        }

        private sealed class Ctx
        {
            public CoreGameFoundationBootstrap Bootstrap;
            public RunShellDocument Shell;
            public FactoryCameraController Camera;
            public Scene Scene;
            public HeldSource Source;
            public ILookProfileSource PreviousSource;
            public IDisposable ClockOverride;
            public string DataRoot;
        }

        private static string OutDir()
        {
            var dir = Environment.GetEnvironmentVariable("IDLEFACTORY_T664_OUT");
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            return dir;
        }

        private static IEnumerator Boot(string look, string state, Ctx ctx, int W = W, int H = H, float dpi = 420f)
        {
            var catalog = RunPlayerFixtures.IronCatalog();
            var dataRoot = RunSceneRun.NewRoot();
            ctx.DataRoot = dataRoot;
            var fixedNow = new DateTimeOffset(2026, 11, 27, 12, 0, 0, TimeSpan.Zero);
            var started = Time.realtimeSinceStartupAsDouble;
            ctx.ClockOverride = CoreGameFoundationBootstrap.OverrideRunCompositionForTests(dataRoot, () => fixedNow.AddSeconds(Time.realtimeSinceStartupAsDouble - started), () => Time.realtimeSinceStartupAsDouble - started);
            if (state == "w005l")
            {
                var asset = Resources.Load<TextAsset>(FixtureResource);
                var decoded = new SaveV2CheckpointCodec(catalog).Deserialize(asset.bytes);
                Assert.That(decoded.Succeeded, Is.True, decoded.Message);
                Assert.That(new JsonRunCheckpointStore(dataRoot, catalog).Promote(decoded.Checkpoint).Succeeded, Is.True);
            }

            PlayModeWindow.SetCustomRenderingResolution((uint)W, (uint)H, "T664 " + W + "x" + H);
            for (var i = 0; i < 90; i++) yield return null;
            ctx.Source = new HeldSource();
            ctx.PreviousSource = CoreGameFoundationBootstrap.DefaultLookProfileSource;
            CoreGameFoundationBootstrap.DefaultLookProfileSource = ctx.Source;
            if (look != "F006")
            {
                var profile = AssetDatabase.LoadAssetAtPath<LookProfile>("Assets/IdleFactory/Art/F007/Profiles/" + look + ".asset");
                Assert.That(profile, Is.Not.Null, look);
                ctx.Source.Hold(profile);
            }

            EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            while (!SceneManager.GetSceneByPath(ScenePath).isLoaded) yield return null;
            yield return null;
            ctx.Scene = SceneManager.GetSceneByPath(ScenePath);
            foreach (var lifecycle in UnityEngine.Object.FindObjectsByType<RunLifecycleAdapter>(FindObjectsInactive.Include)) lifecycle.AutosaveEnabled = false;
            foreach (var root in ctx.Scene.GetRootGameObjects()) { ctx.Bootstrap = root.GetComponentInChildren<CoreGameFoundationBootstrap>(true); if (ctx.Bootstrap != null) break; }
            Assert.That(ctx.Bootstrap, Is.Not.Null);
            for (var f = 0; f < 300 && !(ctx.Bootstrap.RunShell != null && ctx.Bootstrap.RunShell.IsReady && ctx.Bootstrap.ShellPresenter != null); f++) yield return null;
            ctx.Shell = ctx.Bootstrap.RunShell;
            for (var i = 0; i < 240; i++) yield return null;
            if (ctx.Bootstrap.OfflinePanel != null && ctx.Bootstrap.OfflinePanel.IsOpen) { ctx.Bootstrap.OfflinePanel.Dismiss(); for (var i = 0; i < 30; i++) yield return null; }
            for (var back = 0; back < 6 && (ctx.Shell.IsSheetOpen || ctx.Shell.IsCardOpen); back++) { ctx.Shell.HandleBack(); yield return null; yield return null; }
            ctx.Shell.AutoProbeDevice = false;
            ctx.Shell.ApplyDeviceProfile(ShellDeviceProfile.Touch(W, H, dpi));
            ctx.Shell.ApplyTextScale(1f);
            for (var i = 0; i < 60; i++) yield return null;
            ctx.Source.MarkReady();
            if (look != "F006") ctx.Source.Select(look);
            for (var i = 0; i < 120; i++) yield return null;
            Assert.That(ctx.Bootstrap.LookProfiles.Active.Id, Is.EqualTo(look == "F006" ? LookProfile.F006Id : look), "the look is active: " + ctx.Bootstrap.LookProfiles.Error);
            ctx.Camera = UnityEngine.Object.FindFirstObjectByType<FactoryCameraController>();
            Assert.That(ctx.Camera, Is.Not.Null);
        }

        private static IEnumerator Teardown(Ctx ctx)
        {
            CoreGameFoundationBootstrap.DefaultLookProfileSource = ctx.PreviousSource;
            var unload = SceneManager.UnloadSceneAsync(ctx.Scene);
            while (unload != null && !unload.isDone) yield return null;
            ctx.ClockOverride.Dispose();
            RunSceneRun.DeleteRoot(ctx.DataRoot);
        }

        private static string F(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        private static string Inventory(FactoryCameraController cameraController, CoreGameFoundationBootstrap bootstrap)
        {
            var camera = bootstrap.FactoryCamera;
            var renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude)
                .Where(r => r.enabled && r.gameObject.activeInHierarchy && (camera.cullingMask & (1 << r.gameObject.layer)) != 0).ToList();
            var sb = new StringBuilder();
            sb.Append("{\"renderers\":" + renderers.Count);
            sb.Append(",\"byType\":{" + string.Join(",", renderers.GroupBy(r => r.GetType().Name).OrderBy(g => g.Key).Select(g => "\"" + g.Key + "\":" + g.Count())) + "}");
            string Norm(string n) => new string(n.Where(c => !char.IsDigit(c)).ToArray()).Replace("(Clone)", string.Empty).Trim(' ', '_', '-', '.');
            string Key(Renderer r) { var p = r.transform.parent; return (p != null ? Norm(p.name) + "/" : string.Empty) + Norm(r.gameObject.name); }
            sb.Append(",\"byName\":{" + string.Join(",", renderers.GroupBy(Key).OrderByDescending(g => g.Count()).Take(40).Select(g => "\"" + g.Key.Replace("\"", "'") + "\":" + g.Count())) + "}");
            sb.Append(",\"distinctMaterials\":" + renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().Count());
            sb.Append(",\"distinctShaders\":" + renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null && m.shader != null).Select(m => m.shader).Distinct().Count());
            sb.Append("}");
            return sb.ToString();
        }

        [UnityTest]
        public IEnumerator StatsAndOverdraw([Values("F006", "F007-C")] string look, [Values("w005l", "fresh")] string state)
        {
            var outDir = OutDir();
            if (string.IsNullOrEmpty(outDir)) { Debug.Log("T664: IDLEFACTORY_T664_OUT not set"); yield break; }
            var ctx = new Ctx();
            yield return Boot(look, state, ctx);
            var stops = W007DPath.ZoomStopsFor(ctx.Camera.Model);
            var json = new StringBuilder();
            json.AppendLine("{\"look\":\"" + look + "\",\"state\":\"" + state + "\",\"resolution\":\"" + W + "x" + H + "\",\"isContinuous\":" + (ctx.Camera.Model.IsContinuous ? "true" : "false") + ",\"min\":" + F(ctx.Camera.Model.MinZoom) + ",\"max\":" + F(ctx.Camera.Model.MaxZoom) + ",\"stops\":[");
            var first = true;
            var gcBytes = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1);
            var gcCount = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocation In Frame Count", 1);
            var rBatches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count", 1);
            var rSetPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count", 1);
            var rDraw = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", 1);
            var rTri = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count", 1);
            var rVert = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Vertices Count", 1);
            try
            {
                foreach (var stop in stops)
                {
                    for (var i = 0; i < 24 && W007DPath.StepToward(ctx.Camera, stop); i++) yield return null;
                    for (var i = 0; i < 60; i++) yield return null;
                    double b = 0, sp = 0, dc = 0, tr = 0, v = 0, gb = 0, gc = 0; var bMax = 0; var spMax = 0; var n = 0;
                    for (var i = 0; i < 120; i++)
                    {
                        yield return null;
                        var batches = (int)rBatches.LastValue; var setPasses = (int)rSetPass.LastValue;
                        b += batches; sp += setPasses; dc += rDraw.LastValue; tr += rTri.LastValue; v += rVert.LastValue;
                        bMax = Math.Max(bMax, batches); spMax = Math.Max(spMax, setPasses);
                        gb += gcBytes.LastValue; gc += gcCount.LastValue; n++;
                    }

                    var statsDump = new StringBuilder();
                    foreach (var pr in typeof(UnityStats).GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
                    {
                        try { if (pr.PropertyType == typeof(int) || pr.PropertyType == typeof(float)) statsDump.Append(pr.Name + "=" + pr.GetValue(null) + ";"); } catch (Exception) { }
                    }

                    var inv = Inventory(ctx.Camera, ctx.Bootstrap);
                    if (!first) json.AppendLine(",");
                    first = false;
                    json.Append("{\"zoom\":" + F(ctx.Camera.ZoomScale) + ",\"liveFrames\":" + n
                        + ",\"batchesMean\":" + F(b / n) + ",\"batchesMax\":" + bMax + ",\"setPassMean\":" + F(sp / n) + ",\"setPassMax\":" + spMax + ",\"drawCallsMean\":" + F(dc / n)
                        + ",\"trianglesMean\":" + F(tr / n) + ",\"verticesMean\":" + F(v / n) + ",\"gcBytesPerFrameMean\":" + F(gb / n) + ",\"gcAllocsPerFrameMean\":" + F(gc / n) + ",\"unityStatsLast\":\"" + statsDump + "\",\"inventory\":" + inv + "}");
                }
            }
            finally
            {
                gcBytes.Dispose(); gcCount.Dispose(); rBatches.Dispose(); rSetPass.Dispose(); rDraw.Dispose(); rTri.Dispose(); rVert.Dispose();
            }

            json.AppendLine("]}");
            File.WriteAllText(Path.Combine(outDir, "stats-" + look + "-" + state + ".json"), json.ToString());
            Debug.Log("T664 stats " + json);

            // Frozen overdraw (the T632 method), only for the W005-L state.
            if (state == "w005l")
            {
                if (ctx.Bootstrap.RuntimeHost != null) ctx.Bootstrap.RuntimeHost.enabled = false;
                ctx.Bootstrap.DisplayPreferences.TrySave(ReducedMotionPreference.On);
                for (var i = 0; i < 30; i++) yield return null;
                var cam = ctx.Bootstrap.FactoryCamera;
                var extra = new List<float>();
                if (ctx.Camera.Model.IsContinuous) { extra.Add(3f); extra.Add(4f); }
                foreach (var stop in stops)
                {
                    for (var i = 0; i < 24 && W007DPath.StepToward(ctx.Camera, stop); i++) yield return null;
                    for (var i = 0; i < 20; i++) yield return null;
                    Time.timeScale = 0f; ctx.Bootstrap.AnimationClock.SetSuspended(true);
                    for (var i = 0; i < 4; i++) yield return null;
                    yield return null;
                    T632OverdrawProxyTests.Capture(ctx.Bootstrap, W, H, outDir, "overdraw-" + look + "-z" + F(stop), look, stop);
                    Time.timeScale = 1f; ctx.Bootstrap.AnimationClock.SetSuspended(false);
                    yield return null;
                }

                if (extra.Count > 0)
                {
                    // What-if zooms beyond the cap: orthographic size = pixelHeight / (2 zoom D); camera position kept (the pan centre of the capped view). Not reachable in the game.
                    var model = ctx.Camera.Model;
                    
                    foreach (var z in extra)
                    {
                        var before = cam.orthographicSize;
                        cam.orthographicSize = CameraScaleModel.OrthographicSize(H, z, model.Settings.ArtPixelsPerCell);
                        Time.timeScale = 0f; ctx.Bootstrap.AnimationClock.SetSuspended(true);
                        yield return null; yield return null;
                        T632OverdrawProxyTests.Capture(ctx.Bootstrap, W, H, outDir, "overdraw-" + look + "-whatif-z" + F(z), look, z);
                        Time.timeScale = 1f; ctx.Bootstrap.AnimationClock.SetSuspended(false);
                        cam.orthographicSize = before;
                        yield return null;
                    }
                }
            }

            yield return Teardown(ctx);
        }

        private struct Ext { public int x0, y0, x1, y1; public int W => x1 >= x0 ? x1 - x0 + 1 : 0; public int Hh => y1 >= y0 ? y1 - y0 + 1 : 0; }

        private static float Dist(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);

        private static Ext Bbox(Color32[] px, int w, int h, Func<int, int, Color32, bool> pred)
        {
            var e = new Ext { x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1 };
            for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) if (pred(x, y, px[y * w + x])) { e.x0 = Math.Min(e.x0, x); e.y0 = Math.Min(e.y0, y); e.x1 = Math.Max(e.x1, x); e.y1 = Math.Max(e.y1, y); }
            return e;
        }

        /// <summary>Reads a sprite's pixels (also from a non-readable atlas page) through a render texture.</summary>
        private static Color32[] SpritePixels(Sprite sprite, out int w, out int h)
        {
            var r = sprite.textureRect; w = (int)r.width; h = (int)r.height;
            var rt = RenderTexture.GetTemporary(sprite.texture.width, sprite.texture.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            Graphics.Blit(sprite.texture, rt);
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(r.x, r.y, w, h), 0, 0, false); tex.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            var px = tex.GetPixels32();
            UnityEngine.Object.Destroy(tex);
            return px;
        }

        [UnityTest]
        public IEnumerator CueSizeInEngine([Values("emuP", "phoneP-card")] string cls, [Values(100, 200)] int textScale)
        {
            var outDir = OutDir();
            if (string.IsNullOrEmpty(outDir)) { Debug.Log("T664: IDLEFACTORY_T664_OUT not set"); yield break; }
            var w = cls == "emuP" ? 1080 : 720; var h = cls == "emuP" ? 2400 : 1280; var dpi = cls == "emuP" ? 420f : 320f;
            var ctx = new Ctx();
            yield return Boot("F007-C", "w005l", ctx, w, h, dpi);
            ctx.Shell.ApplyTextScale(textScale / 100f);
            for (var i = 0; i < 40; i++) yield return null;
            if (cls == "phoneP-card") { ctx.Bootstrap.ShellPresenter.OpenSlot(0); for (var i = 0; i < 60; i++) yield return null; }
            var view = UnityEngine.Object.FindFirstObjectByType<MachineIndicatorView>();
            Assert.That(view, Is.Not.Null); Assert.That(view.HasFixedScreenSize, Is.True, "R1 holds the plate at a fixed size");
            var catalog = ctx.Bootstrap.LookProfiles.ActiveCatalog;
            var sb = new StringBuilder();
            sb.AppendLine("{\"class\":\"" + cls + "\",\"textScale\":" + textScale + ",\"resolution\":\"" + w + "x" + h + "\",\"dpi\":" + dpi + ",\"screen\":\"" + Screen.width + "x" + Screen.height + "\",\"cardOpen\":" + (ctx.Shell.IsCardOpen ? "true" : "false") + ",\"stops\":[");
            var firstStop = true;
            foreach (var stop in new[] { ctx.Camera.Model.MinZoom, ctx.Camera.Model.MaxZoom })
            {
                for (var i = 0; i < 24 && W007DPath.StepToward(ctx.Camera, stop); i++) yield return null;
                for (var i = 0; i < 30; i++) yield return null;
                view.RefreshScale();
                var ppu = ctx.Bootstrap.CurrentPixelsPerCell;
                if (!firstStop) sb.AppendLine(","); firstStop = false;
                sb.Append("{\"zoom\":" + F(ctx.Camera.ZoomScale) + ",\"pointsPerWorldUnit\":" + F(ppu) + ",\"indicatorWorldScale\":" + F(view.IndicatorWorldScale) + ",\"upgradeWorldScale\":" + F(view.UpgradeWorldScale) + ",\"cues\":[");
                var firstCue = true;
                foreach (var key in IndicatorGlyphs.AllKeys)
                {
                    Assert.That(catalog.TryGet(key, out var sprite), Is.True, key);
                    var px = SpritePixels(sprite, out var sw, out var sh);
                    var opaque = Bbox(px, sw, sh, (x, y, c) => c.a >= 128);
                    var midRow = (opaque.y0 + opaque.y1) / 2;
                    var outlineColour = px[midRow * sw + opaque.x0];
                    var fill = Bbox(px, sw, sh, (x, y, c) => c.a >= 128 && Dist(c, outlineColour) > 48);
                    var fillColour = fill.x1 >= 0 ? px[((fill.y0 + fill.y1) / 2) * sw + fill.x0] : outlineColour;
                    var glyph = Bbox(px, sw, sh, (x, y, c) => c.a >= 128 && fill.x1 >= 0 && x > fill.x0 + 1 && x < fill.x1 - 1 && y > fill.y0 + 1 && y < fill.y1 - 1 && Dist(c, fillColour) > 60);
                    var scale = key == IndicatorGlyphs.UpgradeKey ? view.UpgradeWorldScale : view.IndicatorWorldScale;
                    var ptPerPx = sprite.bounds.size.x / sprite.rect.width * scale * ppu;
                    if (!firstCue) sb.Append(","); firstCue = false;
                    sb.AppendLine("{\"key\":\"" + key + "\",\"spritePx\":\"" + sw + "x" + sh + "\",\"ppu\":" + F(sprite.pixelsPerUnit) + ",\"spriteBoundsPt\":" + F(sprite.bounds.size.x * scale * ppu)
                        + ",\"ptPerSpritePx\":" + F(ptPerPx) + ",\"plateOutlinePx\":\"" + opaque.W + "x" + opaque.Hh + "\",\"plateOutlinePt\":" + F(opaque.W * ptPerPx) + "," + "\"plateOutlinePtH\":" + F(opaque.Hh * ptPerPx)
                        + ",\"fillPx\":\"" + fill.W + "x" + fill.Hh + "\",\"fillPt\":" + F(fill.W * ptPerPx) + ",\"fillPtH\":" + F(fill.Hh * ptPerPx)
                        + ",\"glyphPx\":\"" + glyph.W + "x" + glyph.Hh + "\",\"glyphPt\":" + F(glyph.W * ptPerPx) + ",\"glyphPtH\":" + F(glyph.Hh * ptPerPx) + "}");
                    var dump = new Texture2D(sw, sh, TextureFormat.RGBA32, false); dump.SetPixels32(px); dump.Apply();
                    File.WriteAllBytes(Path.Combine(outDir, "cue-sprite-" + key + ".png"), dump.EncodeToPNG()); UnityEngine.Object.Destroy(dump);
                }

                sb.Append("],\"shownRenderers\":[");
                var firstR = true;
                for (var i = 0; i < 16; i++)
                {
                    foreach (var r in new[] { view.IndicatorRendererOf(i), view.UpgradeRendererOf(i) })
                    {
                        if (r == null || !r.enabled || r.sprite == null) continue;
                        if (!firstR) sb.Append(","); firstR = false;
                        sb.Append("{\"slot\":" + i + ",\"sprite\":\"" + r.sprite.name + "\",\"boundsPt\":" + F(r.bounds.size.x * ppu) + "}");
                    }
                }

                sb.Append("]}");
            }

            sb.AppendLine("]}");
            File.WriteAllText(Path.Combine(outDir, "cue-" + cls + "-t" + textScale + ".json"), sb.ToString());
            Debug.Log("T664 cue " + sb);
            yield return Teardown(ctx);
        }

        [UnityTest]
        public IEnumerator AllocationAttribution([Values("F006", "F007-C")] string look)
        {
            var outDir = OutDir();
            if (string.IsNullOrEmpty(outDir)) { Debug.Log("T664: IDLEFACTORY_T664_OUT not set"); yield break; }
            var ctx = new Ctx();
            yield return Boot(look, "w005l", ctx);
            var stops = W007DPath.ZoomStopsFor(ctx.Camera.Model);
            for (var i = 0; i < 300; i++) yield return null;
            var raw = Path.Combine(outDir, "alloc-" + look + ".raw");
            if (File.Exists(raw)) File.Delete(raw);
            var gcBytes = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1);
            var gcCount = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocation In Frame Count", 1);
            double sumB = 0, sumC = 0; var frames = 0;
            Profiler.logFile = raw;
            Profiler.enableBinaryLog = true;
            Profiler.enableAllocationCallstacks = true;
            Profiler.enabled = true;
            // 3 stops x 100 frames, one frame per yield
            foreach (var stop in stops)
            {
                for (var i = 0; i < 24 && W007DPath.StepToward(ctx.Camera, stop); i++) yield return null;
                for (var i = 0; i < 100; i++) { yield return null; sumB += gcBytes.LastValue; sumC += gcCount.LastValue; frames++; }
            }

            Profiler.enabled = false;
            Profiler.enableAllocationCallstacks = false;
            Profiler.enableBinaryLog = false;
            Profiler.logFile = string.Empty;
            gcBytes.Dispose(); gcCount.Dispose();
            File.WriteAllText(Path.Combine(outDir, "alloc-" + look + "-recorder.txt"), "look=" + look + " frames=" + frames + " gcBytesPerFrameMean=" + F(sumB / frames) + " gcAllocsPerFrameMean=" + F(sumC / frames) + "\n");
            yield return Teardown(ctx);
        }

        /// <summary>Loads a binary profiler log and writes the GC.Alloc sources (by sample path, with allocation callstacks when recorded) to a text file.</summary>
        [Test]
        public void AnalyseAllocationLogs([Values("F006", "F007-C")] string look)
        {
            var outDir = OutDir();
            if (string.IsNullOrEmpty(outDir)) { Debug.Log("T664: IDLEFACTORY_T664_OUT not set"); return; }
            var raw = Path.Combine(outDir, "alloc-" + look + ".raw");
            var envRaw = Environment.GetEnvironmentVariable("IDLEFACTORY_T664_RAW_" + look.Replace('-', '_'));
            var tag = "alloc-";
            if (!string.IsNullOrEmpty(envRaw)) { raw = envRaw; tag = "alloc-win-deep-"; }
            if (!File.Exists(raw)) { Debug.Log("T664: no log " + raw); return; }
            var maxFrames = int.TryParse(Environment.GetEnvironmentVariable("IDLEFACTORY_T664_MAXFRAMES"), out var mf) ? mf : 100000;
            Assert.That(ProfilerDriver.LoadProfile(raw, false), Is.True);
            var first = ProfilerDriver.firstFrameIndex; var last = ProfilerDriver.lastFrameIndex;
            var byPath = new Dictionary<string, long[]>(); // bytes, count
            var byStack = new Dictionary<string, long[]>();
            long totalBytes = 0, totalCount = 0; var frames = 0;
            var stack = new List<string>(); var ends = new List<int>();
            var cs = new List<ulong>();
            var byOwner = new Dictionary<string, long[]>(); var byOuter = new Dictionary<string, long[]>();
            for (var frame = first; frame <= last && frame < first + maxFrames; frame++)
            {
                using (var view = ProfilerDriver.GetRawFrameDataView(frame, 0))
                {
                    if (view == null || !view.valid) continue;
                    frames++;
                    stack.Clear(); ends.Clear();
                    for (var i = 0; i < view.sampleCount; i++)
                    {
                        var name = view.GetSampleName(i);
                        while (ends.Count > 0 && ends[ends.Count - 1] == 0) { ends.RemoveAt(ends.Count - 1); stack.RemoveAt(stack.Count - 1); }
                        if (ends.Count > 0) ends[ends.Count - 1]--;
                        stack.Add(name); ends.Add(view.GetSampleChildrenCount(i)); // direct children remaining
                        if (name != "GC.Alloc") continue;
                        var bytes = view.GetSampleMetadataAsLong(i, 0);
                        totalBytes += bytes; totalCount++;
                        // Parent chain without the GC.Alloc leaf, last 6 levels.
                        var parent = string.Join(" > ", stack.Skip(Math.Max(0, stack.Count - 7)).Take(Math.Min(6, stack.Count - 1)));
                        string owner = null;
                        for (var k = stack.Count - 2; k >= 0 && owner == null; k--) if (stack[k].Contains("IdleFactory.") || stack[k].Contains("UnityEngine.UIElements") || stack[k].Contains("UnityEngine.")) owner = stack[k];
                        owner = owner ?? "(none)";
                        var outer = string.Join(" > ", stack.Where(n => n.Contains("IdleFactory.")).Select(n => { var b = n.IndexOf("::", StringComparison.Ordinal); return b >= 0 ? n.Substring(b + 2) : n; }).Take(4));
                        if (!byOuter.TryGetValue(outer, out var ou)) byOuter[outer] = ou = new long[2];
                        ou[0] += bytes; ou[1]++;
                        if (!byOwner.TryGetValue(owner, out var ow)) byOwner[owner] = ow = new long[2];
                        ow[0] += bytes; ow[1]++;
                        if (!byPath.TryGetValue(parent, out var a)) byPath[parent] = a = new long[2];
                        a[0] += bytes; a[1]++;
                        cs.Clear();
                        view.GetSampleCallstack(i, cs);
                        if (cs.Count > 0)
                        {
                            var names = new List<string>();
                            var isGame = parent.Contains("IdleFactory"); if (!isGame) continue;
                            foreach (var addr in Enumerable.Reverse(cs).Take(14)) { var m = view.ResolveMethodInfo(addr); names.Add(string.IsNullOrEmpty(m.methodName) ? "?" : m.methodName); }
                            var key = string.Join(" < ", names);
                            if (!byStack.TryGetValue(key, out var s)) byStack[key] = s = new long[2];
                            s[0] += bytes; s[1]++;
                        }
                    }
                }
            }

            var sb = new StringBuilder();
            sb.AppendLine("look=" + look + " frames=" + frames + " (frame " + first + ".." + last + ") GC.Alloc samples=" + totalCount + " bytes=" + totalBytes
                + " per frame: " + F(frames > 0 ? (double)totalBytes / frames : 0) + " B, " + F(frames > 0 ? (double)totalCount / frames : 0) + " allocs");
            sb.AppendLine("--- by innermost game/engine owner frame (bytes, allocs, share, per frame B, per frame allocs)");
            foreach (var kv in byOwner.OrderByDescending(k => k.Value[0]).Take(40))
                sb.AppendLine(kv.Value[0] + "\t" + kv.Value[1] + "\t" + F(100.0 * kv.Value[0] / Math.Max(1, totalBytes)) + "%\t" + F((double)kv.Value[0] / Math.Max(1, frames)) + "\t" + F((double)kv.Value[1] / Math.Max(1, frames)) + "\t" + kv.Key);
            sb.AppendLine("--- by outer chain: the first four IdleFactory.* frames from the player loop inwards (bytes, allocs, share, per frame B, per frame allocs)");
            foreach (var kv in byOuter.OrderByDescending(k => k.Value[0]).Take(45))
                sb.AppendLine(kv.Value[0] + "\t" + kv.Value[1] + "\t" + F(100.0 * kv.Value[0] / Math.Max(1, totalBytes)) + "%\t" + F((double)kv.Value[0] / Math.Max(1, frames)) + "\t" + F((double)kv.Value[1] / Math.Max(1, frames)) + "\t" + kv.Key);
            sb.AppendLine("--- by parent path (bytes, allocs, share, per frame B, per frame allocs)");
            foreach (var kv in byPath.OrderByDescending(k => k.Value[0]).Take(60))
                sb.AppendLine(kv.Value[0] + "\t" + kv.Value[1] + "\t" + F(100.0 * kv.Value[0] / Math.Max(1, totalBytes)) + "%\t" + F((double)kv.Value[0] / Math.Max(1, frames)) + "\t" + F((double)kv.Value[1] / Math.Max(1, frames)) + "\t" + kv.Key);
            sb.AppendLine("--- by managed callstack, GC.Alloc samples under IdleFactory.* sample paths only (innermost frame first, 14 frames)");
            foreach (var kv in byStack.OrderByDescending(k => k.Value[0]).Take(60))
                sb.AppendLine(kv.Value[0] + "\t" + kv.Value[1] + "\t" + F((double)kv.Value[0] / Math.Max(1, frames)) + "\t" + kv.Key);
            File.WriteAllText(Path.Combine(outDir, tag + look + "-sources.txt"), sb.ToString());
            Debug.Log("T664 alloc " + sb);
        }
    }
}
