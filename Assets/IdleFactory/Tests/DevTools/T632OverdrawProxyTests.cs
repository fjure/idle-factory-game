using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using IdleFactory.Run.Application;
using IdleFactory.DevTools;
using IdleFactory.Unity.Presentation.Look;
using IdleFactory.Tests.PlayMode;
using IdleFactory.Tests.PlayMode.F007;
using IdleFactory.Unity.Bootstrap;
using IdleFactory.Unity.Persistence;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace IdleFactory.Tests.DevTools
{
    /// <summary>
    /// T632 overdraw proxy (PERF-1), dev-only and inert without the <c>IDLEFACTORY_T632_OUT</c> environment variable: the W005-L checkpoint in the packaged scene at 1080x2410 with the dev look switched
    /// through the shipped development source, then at the lowest, middle and highest zoom stop every world renderer is drawn once with an additive-count shader into a float target (method of T604,
    /// baseline-device.md 3.3). It counts rasterised mesh fragments of each sprite or mesh renderer and does not test alpha; world camera only; Editor D3D12, not the Pixel.
    /// </summary>
    public sealed class T632OverdrawProxyTests
    {
        private const string ScenePath = "Assets/IdleFactory/Scenes/CoreGameFoundation.unity";
        private const string FixtureResource = "W005PlayerFixtures/01-w005-l";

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

        [UnityTest]
        public IEnumerator OverdrawPerLook([Values("F006", "F007-A", "F007-B", "F007-C")] string look)
        {
            var outDir = Environment.GetEnvironmentVariable("IDLEFACTORY_T632_OUT");
            if (string.IsNullOrEmpty(outDir)) { Debug.Log("T632: IDLEFACTORY_T632_OUT not set"); yield break; }
            Directory.CreateDirectory(outDir);
            var w = 1080; var h = 2410;
            var catalog = RunPlayerFixtures.IronCatalog();
            var asset = Resources.Load<TextAsset>(FixtureResource);
            var decoded = new SaveV2CheckpointCodec(catalog).Deserialize(asset.bytes);
            Assert.That(decoded.Succeeded, Is.True, decoded.Message);
            var dataRoot = RunSceneRun.NewRoot();
            var fixedNow = new DateTimeOffset(2026, 11, 27, 12, 0, 0, TimeSpan.Zero);
            var clockOverride = CoreGameFoundationBootstrap.OverrideRunCompositionForTests(dataRoot, () => fixedNow, () => 0.0);
            Assert.That(new JsonRunCheckpointStore(dataRoot, catalog).Promote(decoded.Checkpoint).Succeeded, Is.True);
            PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, "T632 " + w + "x" + h);
            for (var i = 0; i < 90; i++) yield return null;
            // The prototype profile assets are held by a test source (the dev holder scene is not in the Editor scene list); the shipped switch path (resolver key check, bootstrap handler) applies the look.
            var source = new HeldSource();
            var previousSource = CoreGameFoundationBootstrap.DefaultLookProfileSource;
            CoreGameFoundationBootstrap.DefaultLookProfileSource = source;
            if (look != "F006")
            {
                var profile = AssetDatabase.LoadAssetAtPath<LookProfile>("Assets/IdleFactory/Art/F007/Profiles/" + look + ".asset");
                Assert.That(profile, Is.Not.Null, look);
                source.Hold(profile);
            }
            EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            while (!SceneManager.GetSceneByPath(ScenePath).isLoaded) yield return null;
            yield return null;
            var scene = SceneManager.GetSceneByPath(ScenePath);
            foreach (var lifecycle in UnityEngine.Object.FindObjectsByType<RunLifecycleAdapter>(FindObjectsInactive.Include)) lifecycle.AutosaveEnabled = false;
            CoreGameFoundationBootstrap bootstrap = null;
            foreach (var root in scene.GetRootGameObjects()) { bootstrap = root.GetComponentInChildren<CoreGameFoundationBootstrap>(true); if (bootstrap != null) break; }
            Assert.That(bootstrap, Is.Not.Null);
            for (var f = 0; f < 300 && !(bootstrap.RunShell != null && bootstrap.RunShell.IsReady && bootstrap.ShellPresenter != null); f++) yield return null;
            var shell = bootstrap.RunShell;
            for (var i = 0; i < 240; i++) yield return null;
            if (bootstrap.OfflinePanel != null && bootstrap.OfflinePanel.IsOpen) { bootstrap.OfflinePanel.Dismiss(); for (var i = 0; i < 30; i++) yield return null; }
            for (var back = 0; back < 6 && (shell.IsSheetOpen || shell.IsCardOpen); back++) { shell.HandleBack(); yield return null; yield return null; }
            if (bootstrap.RuntimeHost != null) bootstrap.RuntimeHost.enabled = false;
            bootstrap.DisplayPreferences.TrySave(ReducedMotionPreference.On);
            for (var i = 0; i < 30; i++) yield return null;
            shell.AutoProbeDevice = false;
            shell.ApplyDeviceProfile(ShellDeviceProfile.Touch(w, h, 420f));
            shell.ApplyTextScale(1f);
            for (var i = 0; i < 60; i++) yield return null;
            source.MarkReady();
            if (look != "F006") source.Select(look);
            for (var i = 0; i < 120; i++) yield return null;
            Assert.That(bootstrap.LookProfiles.Active.Id, Is.EqualTo(look == "F006" ? LookProfile.F006Id : look), "the look is active: " + bootstrap.LookProfiles.Error);
            Debug.Log("T632 look=" + look + " selected=" + source.SelectedProfileId + " Screen=" + Screen.width + "x" + Screen.height);

            var cameraController = UnityEngine.Object.FindFirstObjectByType<FactoryCameraController>();
            Assert.That(cameraController, Is.Not.Null);
            var stops = W007DPath.ZoomStopsFor(cameraController.Model);
            foreach (var stop in stops)
            {
                for (var i = 0; i < 16 && W007DPath.StepToward(cameraController, stop); i++) { yield return null; }
                for (var i = 0; i < 20; i++) yield return null;
                Time.timeScale = 0f;
                bootstrap.AnimationClock.SetSuspended(true);
                for (var i = 0; i < 4; i++) yield return null;
                yield return null;
                Capture(bootstrap, w, h, outDir, "overdraw-" + look + "-z" + stop.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture), look, stop);
                Time.timeScale = 1f; bootstrap.AnimationClock.SetSuspended(false);
                yield return null;
            }

            CoreGameFoundationBootstrap.DefaultLookProfileSource = previousSource;
            var unload = SceneManager.UnloadSceneAsync(scene); while (unload != null && !unload.isDone) yield return null;
            clockOverride.Dispose(); RunSceneRun.DeleteRoot(dataRoot);
        }

        internal static void Capture(CoreGameFoundationBootstrap bootstrap, int w, int h, string outDir, string prefix, string look, float zoom)
        {
            var camera = bootstrap.FactoryCamera;
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/IdleFactory/Tests/DevTools/T632OverdrawCount.shader");
            Assert.That(shader, Is.Not.Null);
            var count = new Material(shader);
            var renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude)
                .Where(r => r.enabled && r.gameObject.activeInHierarchy && (camera.cullingMask & (1 << r.gameObject.layer)) != 0).ToList();
            var kinds = renderers.GroupBy(r => r.GetType().Name).OrderBy(g => g.Key).Select(g => g.Key + "=" + g.Count());

            var plain = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 }; plain.Create();
            var counts = new RenderTexture(w, h, 24, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear) { antiAliasing = 1 }; counts.Create();
            var prevTarget = camera.targetTexture; var prevActive = RenderTexture.active;
            var prevFlags = camera.clearFlags; var prevBg = camera.backgroundColor;
            Texture2D plainTex = null; Texture2D countTex = null;
            var originals = new Dictionary<Renderer, Material[]>();
            try
            {
                camera.targetTexture = plain; camera.Render();
                RenderTexture.active = plain; plainTex = new Texture2D(w, h, TextureFormat.RGB24, false); plainTex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false); plainTex.Apply();
                foreach (var r in renderers) { originals[r] = r.sharedMaterials; var m = new Material[r.sharedMaterials.Length]; for (var k = 0; k < m.Length; k++) m[k] = count; r.sharedMaterials = m; }
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0, 0, 0, 0);
                camera.targetTexture = counts; camera.Render();
                RenderTexture.active = counts; countTex = new Texture2D(w, h, TextureFormat.RFloat, false, true); countTex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false); countTex.Apply();
            }
            finally
            {
                foreach (var kv in originals) if (kv.Key != null) kv.Key.sharedMaterials = kv.Value;
                camera.targetTexture = prevTarget; RenderTexture.active = prevActive; camera.clearFlags = prevFlags; camera.backgroundColor = prevBg;
            }

            var px = countTex.GetPixelData<float>(0);
            var hist = new long[64]; double total = 0; long covered = 0; int max = 0; long nonInt = 0;
            var rect = camera.pixelRect;
            long inRectPixels = 0; double inRectTotal = 0; long inRectCovered = 0;
            var falseColour = new Texture2D(w, h, TextureFormat.RGB24, false);
            var pal = new[] { new Color32(0, 0, 0, 255), new Color32(40, 90, 255, 255), new Color32(0, 200, 90, 255), new Color32(255, 230, 0, 255), new Color32(255, 130, 0, 255), new Color32(255, 0, 0, 255), new Color32(255, 0, 200, 255), new Color32(170, 0, 255, 255), new Color32(110, 0, 200, 255), new Color32(60, 0, 140, 255), new Color32(255, 255, 255, 255) };
            var cols = new Color32[w * h];
            for (var i = 0; i < px.Length; i++)
            {
                var v = px[i]; var c = Mathf.RoundToInt(v); if (Mathf.Abs(v - c) > 0.01f) nonInt++;
                if (c < 0) c = 0;
                if (c > max) max = c;
                hist[Math.Min(c, 63)]++; total += c; if (c > 0) covered++;
                var x = i % w; var y = i / w;
                if (x >= rect.xMin && x < rect.xMax && y >= rect.yMin && y < rect.yMax) { inRectPixels++; inRectTotal += c; if (c > 0) inRectCovered++; }
                cols[i] = pal[c <= 5 ? c : (c <= 7 ? 6 : (c <= 9 ? 7 : (c <= 11 ? 8 : (c <= 14 ? 9 : 10))))];
            }
            falseColour.SetPixels32(cols); falseColour.Apply();
            long px1 = (long)w * h;
            // percentiles over the covered pixels only
            double PctCovered(double p) { var need = (long)Math.Ceiling(covered * p); long acc = 0; for (var c = 1; c < hist.Length; c++) { acc += hist[c]; if (acc >= need) return c; } return hist.Length - 1; }
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine("  \"look\": \"" + look + "\", \"zoomLevel\": " + zoom.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + ",");
            sb.AppendLine("  \"resolution\": \"" + w + "x" + h + "\", \"screen\": \"" + Screen.width + "x" + Screen.height + "\", \"cameraPixelRect\": \"" + rect + "\",");
            sb.AppendLine("  \"renderers\": " + renderers.Count + ", \"kinds\": \"" + string.Join(",", kinds) + "\",");
            sb.AppendLine("  \"totalFragments\": " + total.ToString(CultureInfo.InvariantCulture) + ", \"coveredPixels\": " + covered + ", \"screenPixels\": " + px1 + ",");
            sb.AppendLine("  \"meanOverdrawScreen\": " + (total / px1).ToString("F4", CultureInfo.InvariantCulture) + ", \"meanOverdrawCovered\": " + (covered > 0 ? total / covered : 0).ToString("F4", CultureInfo.InvariantCulture) + ",");
            sb.AppendLine("  \"meanOverdrawCameraRect\": " + (inRectPixels > 0 ? inRectTotal / inRectPixels : 0).ToString("F4", CultureInfo.InvariantCulture) + ", \"cameraRectPixels\": " + inRectPixels + ", \"cameraRectCovered\": " + inRectCovered + ",");
            sb.AppendLine("  \"max\": " + max + ", \"p50Covered\": " + PctCovered(0.5) + ", \"p95Covered\": " + PctCovered(0.95) + ", \"p99Covered\": " + PctCovered(0.99) + ", \"nonIntegerSamples\": " + nonInt + ",");
            sb.AppendLine("  \"histogram\": \"" + string.Join(" ", hist.Select((n, c) => new { n, c }).Where(t => t.n > 0).Select(t => t.c + "x=" + t.n)) + "\"");
            sb.AppendLine("}");
            File.WriteAllText(Path.Combine(outDir, prefix + ".json"), sb.ToString());
            File.WriteAllBytes(Path.Combine(outDir, prefix + "-plain.png"), plainTex.EncodeToPNG());
            File.WriteAllBytes(Path.Combine(outDir, prefix + "-falsecolour.png"), falseColour.EncodeToPNG());
            Debug.Log("T632 result " + sb);

            plain.Release(); counts.Release(); UnityEngine.Object.Destroy(plainTex); UnityEngine.Object.Destroy(countTex); UnityEngine.Object.Destroy(falseColour); UnityEngine.Object.Destroy(count);
        }
    }
}
