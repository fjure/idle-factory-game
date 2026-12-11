#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using IdleFactory.Run.Application;
using IdleFactory.Tests.PlayMode;
using IdleFactory.Unity.Bootstrap;
using IdleFactory.Unity.Persistence;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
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
    /// T659 remediation (item 2): the location hit height in points measured on the real camera and <see cref="FactoryCameraController"/> after the real bootstrap fit of look C, per screen class and text
    /// scale, against the model's own figure. It settles the dispute about the T661 sidecar cell rect (that rect is the 70 x 35 plate footprint; the hit diamond is 90 x 45 art px, so 45/35 taller).
    /// The projection goes through the camera (<see cref="Camera.WorldToScreenPoint(Vector3)"/>), not through the model, so a model-vs-engine discrepancy (view bounds, margin, overhang framing, refit) shows as a
    /// difference. The numbers are logged and written to <c>test-results/f007-t659/hit-heights.txt</c>. Editor Play Mode only, in the DevTools assembly because the look resolver ignores a look source without the IDLEFACTORY_DEV define: run it with `scripts/test-unity.ps1 -DevTools -Category T659Engine`.
    /// </summary>
    [Category("T659Engine")]
    public sealed class ContinuousCameraEnginePlayTests
    {
        private const string ScenePath = "Assets/IdleFactory/Scenes/CoreGameFoundation.unity";
        private const string FixtureResource = "W005PlayerFixtures/01-w005-l";
        private const string LookId = LookProfile.PrototypeCId;
        private const float MinHitPoints = 44f;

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

        private static readonly (string name, int w, int h, float dpi, int text, bool card, bool knownConflict)[] Table =
        {
            ("phoneL640", 640, 360, 160f, 100, false, false),
            ("phoneL640", 640, 360, 160f, 200, false, true),
            ("phoneP-card", 720, 1280, 320f, 100, true, false),
            ("phoneP-card", 720, 1280, 320f, 200, true, false),
            ("emuP", 1080, 2400, 420f, 100, false, false),
            ("tabL", 2560, 1600, 304f, 100, false, false),
        };

        private IDisposable clockOverride;
        private string dataRoot;
        private ILookProfileSource previousSource;
        private Func<LookProfile, Action<string>, bool> previousApplier;
        private UnityEngine.Rendering.RenderPipelineAsset previousPipeline;
        private bool stateSaved;
        private bool resolutionChanged;
        private int previousWidth;
        private int previousHeight;

        // Everything the case changed is put back here, also when an assertion failed: the scene is unloaded (its bootstrap, shell and overlay would otherwise stay in the next tests' world),
        // the look source, applier and pipeline are restored, the run composition override and the temp save root are released and the Game view returns to its own resolution.
        [UnityTearDown]
        public IEnumerator RestoreEverythingTheCaseChanged()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (scene.isLoaded)
            {
                var unload = SceneManager.UnloadSceneAsync(scene);
                while (unload != null && !unload.isDone) yield return null;
            }

            if (stateSaved)
            {
                CoreGameFoundationBootstrap.DefaultLookProfileSource = previousSource;
                LookRendererHook.Applier = previousApplier;
                QualitySettings.renderPipeline = previousPipeline;
                stateSaved = false;
            }

            clockOverride?.Dispose();
            clockOverride = null;
            if (dataRoot != null)
            {
                RunSceneRun.DeleteRoot(dataRoot);
                dataRoot = null;
            }

            Time.timeScale = 1f;
            if (resolutionChanged)
            {
                PlayModeWindow.SetCustomRenderingResolution((uint)previousWidth, (uint)previousHeight, "T659 restore");
                resolutionChanged = false;
            }

            for (var i = 0; i < 10; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator TheRealCameraKeepsTheWholeLoopAndTheLocationHitHeightMatchesTheModel([Values(0, 1, 2, 3, 4, 5)] int caseIndex)
        {
            var (name, w, h, dpi, text, card, knownConflict) = Table[caseIndex];
            var catalog = RunPlayerFixtures.IronCatalog();
            var asset = Resources.Load<TextAsset>(FixtureResource);
            var decoded = new SaveV2CheckpointCodec(catalog).Deserialize(asset.bytes);
            Assert.That(decoded.Succeeded, Is.True, decoded.Message);
            dataRoot = RunSceneRun.NewRoot();
            var fixedNow = new DateTimeOffset(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);
            clockOverride = CoreGameFoundationBootstrap.OverrideRunCompositionForTests(dataRoot, () => fixedNow, () => 0.0);
            previousSource = CoreGameFoundationBootstrap.DefaultLookProfileSource;
            previousApplier = LookRendererHook.Applier;
            previousPipeline = QualitySettings.renderPipeline;
            stateSaved = true;
            // The dev assembly registers the applier in the packaged player; this assembly sets the same renderer-asset swap the other look tests use.
            LookRendererHook.Applier = (p, log) =>
            {
                QualitySettings.renderPipeline = p.WorldRendererAsset as UnityEngine.Rendering.RenderPipelineAsset;
                return QualitySettings.renderPipeline != null;
            };
            {
                Assert.That(new JsonRunCheckpointStore(dataRoot, catalog).Promote(decoded.Checkpoint).Succeeded, Is.True);
                previousWidth = Screen.width;
                previousHeight = Screen.height;
                resolutionChanged = true;
                PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, "T659 " + w + "x" + h);
                for (var i = 0; i < 90; i++) yield return null;
                var source = new HeldSource();
                CoreGameFoundationBootstrap.DefaultLookProfileSource = source;
                var profile = AssetDatabase.LoadAssetAtPath<LookProfile>("Assets/IdleFactory/Art/F007/Profiles/" + LookId + ".asset");
                Assert.That(profile, Is.Not.Null);
                source.Hold(profile);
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
                shell.AutoProbeDevice = false;
                shell.ApplyDeviceProfile(ShellDeviceProfile.Touch(w, h, dpi));
                shell.ApplyTextScale(text / 100f);
                for (var i = 0; i < 60; i++) yield return null;
                source.MarkReady();
                source.Select(LookId);
                for (var i = 0; i < 120; i++) yield return null;
                Assert.That(bootstrap.LookProfiles.Active.Id, Is.EqualTo(LookId), "look C is active: error=[" + bootstrap.LookProfiles.Error + "] devBuild=" + LookProfileResolver.DevelopmentBuild + " sourceReady=" + source.IsReady + " selected=" + source.SelectedProfileId + " profileId=" + profile.Id);
                if (card)
                {
                    bootstrap.ShellPresenter.OpenSlot(0);
                    for (var i = 0; i < 300 && !shell.IsCardOpen; i++) yield return null;
                    for (var i = 0; i < 60; i++) yield return null;
                }

                var controller = UnityEngine.Object.FindFirstObjectByType<FactoryCameraController>();
                Assert.That(controller, Is.Not.Null);
                var model = controller.Model;
                var camera = bootstrap.FactoryCamera;
                var layout = bootstrap.SlotGrid.Layout;
                var ppp = model.Layout.PixelsPerPoint;
                Assert.That(model.IsContinuous, Is.True, "the C look runs the continuous camera");
                Assert.That(Screen.width, Is.EqualTo(w));
                Assert.That(Screen.height, Is.EqualTo(h));

                // The hit height of every location through the real camera, in points: the hit diamond's top and bottom corners.
                var minHeight = float.MaxValue;
                var maxHeight = 0f;
                var allInside = true;
                var view = model.Layout.UnobstructedRect;
                for (var i = 0; i < layout.LocationCount; i++)
                {
                    var shape = layout.HitShapeOf(new IdleFactory.Unity.Presentation.BuildingLocationId(i));
                    var top = camera.WorldToScreenPoint(new Vector3(shape.Centre.x, shape.Centre.y + shape.HalfHeight, 0f));
                    var bottom = camera.WorldToScreenPoint(new Vector3(shape.Centre.x, shape.Centre.y - shape.HalfHeight, 0f));
                    var left = camera.WorldToScreenPoint(new Vector3(shape.Centre.x - shape.HalfWidth, shape.Centre.y, 0f));
                    var right = camera.WorldToScreenPoint(new Vector3(shape.Centre.x + shape.HalfWidth, shape.Centre.y, 0f));
                    var height = Mathf.Abs(top.y - bottom.y) / ppp;
                    minHeight = Mathf.Min(minHeight, height);
                    maxHeight = Mathf.Max(maxHeight, height);
                    const float tolerance = 1.5f;
                    allInside &= left.x >= view.xMin - tolerance && right.x <= view.xMax + tolerance && bottom.y >= view.yMin - tolerance && top.y <= view.yMax + tolerance;
                }

                var modelHeight = CameraScaleModel.FootprintPoints(layout, model.ZoomScale, model.Settings.ArtPixelsPerCell, ppp);
                var plateHeight = SlotGridLayout.PlateHeightPixels / (float)SlotGridLayout.Density;
                var report = string.Format(CultureInfo.InvariantCulture,
                    "T659 {0} text{1}{2}: zoom={3:0.###} fit={4:0.###} belowFloor={5} ppp={6:0.####} engineHitHeight={7:0.##} pt (min over {8} locations, max {9:0.##}) modelHitHeight={10:0.##} pt plateFootprintHeight={11:0.##} pt allLocationsInUnobstructedRect={12} view={13}",
                    name, text, card ? " card-open" : string.Empty, model.ZoomScale, model.FitZoom, model.BelowFloor, ppp, minHeight, layout.LocationCount, maxHeight, modelHeight,
                    plateHeight * model.ZoomScale * model.Settings.ArtPixelsPerCell / ppp, allInside, view);
                Debug.Log(report);
                var outDir = Path.Combine(Directory.GetCurrentDirectory(), "test-results", "f007-t659");
                Directory.CreateDirectory(outDir);
                File.AppendAllText(Path.Combine(outDir, "hit-heights.txt"), report + Environment.NewLine, Encoding.UTF8);

                Assert.That(minHeight, Is.EqualTo(modelHeight).Within(0.75f), "the engine's hit height equals the model's (no view-bounds, margin, overhang or refit discrepancy)");
                Assert.That(model.ZoomScale, Is.EqualTo(controller.ZoomScale).Within(1e-5f));
                Assert.That(allInside, Is.True, "the whole loop (every hit diamond) is inside the unobstructed rectangle on the real camera");
                if (knownConflict)
                {
                    Assert.That(model.BelowFloor, Is.True, "where the loop and the 44 pt floor conflict, the loop wins and BelowFloor is flagged");
                }
                else
                {
                    Assert.That(minHeight, Is.GreaterThanOrEqualTo(MinHitPoints - 0.5f), name + " text" + text + ": hit height at least 44 pt");
                }
            }
        }
    }
}
#endif
