using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using IdleFactory.Run.Application;
using IdleFactory.Unity.Bootstrap;
using IdleFactory.Unity.Persistence;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using IdleFactory.Unity.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// T603 (Feature 007, research R03, R08, R18): the CAPTURE-ONLY driver that records the shipped F006 look as comparison evidence. It asserts nothing about the game; without the two
    /// environment variables it passes without doing anything, so the tagged player suite stays unchanged.
    ///
    ///   IDLEFACTORY_T603_SPEC  capture plan written by <c>tools/art-pipeline/metrics/capture_plan.py</c> (jobs per screen class, text scale and factory state, from <c>fixtures.json</c>)
    ///   IDLEFACTORY_T603_OUT   scratch output folder (outside the repository): per job <c>stem.png</c>, <c>stem-bodymask.png</c>, <c>stem-layout.json</c>, <c>stem-raw.json</c>
    ///
    /// Method (the T545 real-scene pattern, no host input): the packaged scene starts from the committed W005-L checkpoint, the window is set with <see cref="Screen.SetResolution(int,int,FullScreenMode)"/>,
    /// the device class is applied through the shipped <see cref="RunShellDocument.ApplyDeviceProfile"/> (touch profile with the class's dpi, so the panel scale is the device's own) and
    /// <see cref="RunShellDocument.ApplyTextScale"/>, and per job the per-slot visuals of the fixture are forced the way T545 forces them. Capture builds only: the world camera clears to the reserved key
    /// colour (<c>metrics.common.KEY_COLOUR</c>), animation is frozen (reduced motion on, time scale 0) so a repeat capture is pixel-identical, and a second frame draws only the machine body renderers
    /// on the key colour (the SC-003 and SC-004 input: no plate, deck, shadow, cue or interface). The layout dump holds the UI Toolkit world bounds of every visible painted element, the card rectangle,
    /// the safe area, the framing rectangle and each machine's cell and body bounds in capture pixels (top-left origin).
    /// </summary>
    [Category("StandalonePlayer")]
    public sealed class F007BaselineCapturePlayerTests
    {
        private const string ScenePath = "Assets/IdleFactory/Scenes/CoreGameFoundation.unity";
        private const string FixtureResource = "W005PlayerFixtures/01-w005-l";
        private const string SpecVariable = "IDLEFACTORY_T603_SPEC";
        private const string OutVariable = "IDLEFACTORY_T603_OUT";
        private const string CaptureSpecVariable = "IDLEFACTORY_CAPTURE_SPEC";
        private const string CaptureOutVariable = "IDLEFACTORY_CAPTURE_OUT";
        private static readonly Color32 KeyColour = new Color32(0, 255, 0, 255); // metrics.common.KEY_COLOUR

        [Serializable]
        private sealed class SpecSlot
        {
            public string cond;
            public string machine;
            public string state;
            public int level;
            public bool boosted;
            public bool overdrive;
            public bool upgrade;
        }

        [Serializable]
        private sealed class Job
        {
            public string stem;
            public string look;
            public string geometry;
            public string cls;
            public int w;
            public int h;
            public float dpi;
            public string input;
            public int textScale;
            public string state;
            public int seed;
            public int stage;
            public int cardSlot;
            public string commit;
            public string profile;
            public string route;
            public string notes;
            public SpecSlot[] slots;
            // T629 motion jobs (kind "motion"): a frame sequence from the same real run camera, reduced motion per job, sampled by the animation clock at a fixed frame rate.
            public string kind;
            public string variant;
            public int frames;
            public int fps;
            public int sampleEvery;
            public bool motionReduced;
        }

        [Serializable]
        private sealed class Spec
        {
            public Job[] jobs;
        }

        [Serializable]
        private sealed class R
        {
            public float x;
            public float y;
            public float w;
            public float h;
            public string name;
        }

        [Serializable]
        private sealed class MachineRect
        {
            public int slot;
            public string machine;
            public R cell;
            public R body;
        }

        [Serializable]
        private sealed class Layout
        {
            public int schema = 1;
            public int width;
            public int height;
            public float pixelsPerPoint;
            public R safeArea;
            public R framingRect;
            public List<R> uiRects = new List<R>();
            public List<R> cardHiddenRects = new List<R>();
            public List<MachineRect> machines = new List<MachineRect>();
        }

        [Serializable]
        private sealed class Raw
        {
            public string look;
            public string geometry;
            public string @class;
            public int textScale;
            public string factoryState;
            public int seed;
            public string commit;
            public string buildKind = "editor-playmode";
            public string device;
            public RawRes resolution;
            public string capturedAt;
            public string profile;
            public string buildId;
            public R framingRect;
            public string route;
            public string layout;
            public string bodyMask;
            public string notes;
            public float pixelsPerPoint;
            public float dpi;
            public string scaleReason;
            public int columns;
            public string cardOpen;
            public int realStage;
            // T629 motion jobs.
            public string kind;
            public string variant;
            public int fps;
            public int frames;
            public int sampleEvery;
            public int framesWritten;
            public bool reducedMotionRequested;
            public bool reducedMotionEffective;
            public long clockStartMs;
            public long clockEndMs;
            public float timeScale;
            public string rig;
            public string frameFiles;
            public string frameMs;
            public int frameWidth;
            public int frameHeight;
            public int downscale;
            public float realSeconds;
        }

        [Serializable]
        private sealed class RawRes
        {
            public int w;
            public int h;
        }

        private static void Log(string line)
        {
            TestContext.Out.WriteLine(line);
            Debug.Log(line);
        }

        [UnityTest]
        public IEnumerator TheF006BaselineIsCapturedPerClassAndFactoryState() => CaptureAll(SpecVariable, OutVariable);

        /// <summary>
        /// T615: the comparison-matrix driver, the same machinery with the plan's look and geometry applied per job (<see cref="ApplyLook"/>). Variables
        /// IDLEFACTORY_CAPTURE_SPEC (plan from <c>tools/art-pipeline/metrics/capture_plan.py --matrix</c>) and IDLEFACTORY_CAPTURE_OUT. A look other than F006 needs a build with the
        /// IDLEFACTORY_DEV define (the resolver ignores every look source otherwise, ARCH-11), for example <c>scripts/test-unity.ps1 -DevTools</c>-style editor runs.
        /// </summary>
        [UnityTest]
        [Timeout(5400000)] // T629: 78 still jobs and the motion plan take longer than the 180 s default of a UnityTest
        public IEnumerator TheComparisonMatrixIsCapturedPerLookGeometryClassAndFactoryState() => CaptureAll(CaptureSpecVariable, CaptureOutVariable);

        private static IEnumerator CaptureAll(string specVariable, string outVariable)
        {
            var specPath = Environment.GetEnvironmentVariable(specVariable);
            var outDir = Environment.GetEnvironmentVariable(outVariable);
            if (string.IsNullOrEmpty(specPath) || string.IsNullOrEmpty(outDir))
            {
                Log("T603 capture driver: " + specVariable + " and " + outVariable + " are not set; nothing captured.");
                yield break;
            }

            var spec = JsonUtility.FromJson<Spec>(File.ReadAllText(specPath));
            Assert.That(spec.jobs, Is.Not.Null.And.Not.Empty, "the capture plan has jobs");
            Directory.CreateDirectory(outDir);

            // The real scene reads the player's persistence folder: move an existing save aside and put it back (the T545 protection).
            var checkpoints = Path.Combine(Application.persistentDataPath, "IdleFactory", "Checkpoints", "v1");
            var runCheckpoints = Path.Combine(Application.persistentDataPath, "IdleFactory", "Checkpoints", "v2");
            var backup1 = MoveAside(checkpoints);
            var backup2 = MoveAside(runCheckpoints);
            Exception failure = null;
            var previousTimeScale = Time.timeScale;

            var catalog = RunPlayerFixtures.IronCatalog();
            var asset = Resources.Load<TextAsset>(FixtureResource);
            Assert.That(asset, Is.Not.Null, "the packaged W005-L fixture");
            var decoded = new SaveV2CheckpointCodec(catalog).Deserialize(asset.bytes);
            Assert.That(decoded.Succeeded, Is.True, decoded.Message);
            var dataRoot = Application.persistentDataPath;
            IDisposable clockOverride = null;
#if UNITY_EDITOR
            // Editor route: the run lives under an isolated root with FIXED clocks (the Feature 003 composition seam), so the simulation never advances and every HUD readout
            // (Store bar, cash, attention count) is the same in every capture and every run.
            dataRoot = RunSceneRun.NewRoot();
            var fixedNow = new DateTimeOffset(2026, 11, 27, 12, 0, 0, TimeSpan.Zero);
            clockOverride = CoreGameFoundationBootstrap.OverrideRunCompositionForTests(dataRoot, () => fixedNow, () => 0.0);
#endif
            Assert.That(new JsonRunCheckpointStore(dataRoot, catalog).Promote(decoded.Checkpoint).Succeeded, Is.True);

            // Text raster must not depend on which glyphs earlier jobs or sessions asked for first: a throw-away scene load creates the dynamic font assets, then their atlases are
            // cleared and refilled from one fixed, sorted character set (runtime data only; no asset on disk is written).
            // T615: a plan with a look other than F006, or the proposed geometry, selects its look through a capture-only look source (installed before the scene composes).
            var previousSource = CoreGameFoundationBootstrap.DefaultLookProfileSource;
            CaptureLookSource lookSource = null;
            if (spec.jobs.Any(j => j.look != "F006" || j.geometry != "same"))
            {
                lookSource = new CaptureLookSource();
                yield return lookSource.Collect();
                CoreGameFoundationBootstrap.DefaultLookProfileSource = lookSource;
            }

            CaptureSource = lookSource;
            yield return PrewarmFonts();

            // T629: a build with IDLEFACTORY_DEV (needed for every look but F006) adds the development overlay (time-scale buttons, look picker) over the game. It is no part of the look under
            // capture and would sit on every frame, so the capture hides its host object for the whole run (the F006 baseline was captured without the define).
            var devHost = GameObject.Find("IdleFactory DevTools");
            if (devHost != null) devHost.SetActive(false);

            foreach (var group in spec.jobs.GroupBy(j => j.w + "x" + j.h))
            {
                var first = group.First();
#if UNITY_EDITOR
                // The Windows window cannot exceed the 1920 x 1080 display, so the editor's Game view renders at the class size (custom rendering resolution).
                PlayModeWindow.SetCustomRenderingResolution((uint)first.w, (uint)first.h, "T603 " + first.w + "x" + first.h);
#else
                Screen.SetResolution(first.w, first.h, FullScreenMode.Windowed);
#endif
                // T629: every scene starts with the shipped F006 selection. A selection left over from the last job of the previous group (look C) would be applied at start-up, where the
                // start-up content-key check refuses it and disables the bootstrap.
                lookSource?.Reset();
                for (var i = 0; i < 90; i++) yield return null;
                Log("T603 window " + first.w + "x" + first.h + " requested; Screen=" + Screen.width + "x" + Screen.height + " dpi=" + Screen.dpi.ToString(CultureInfo.InvariantCulture) + " display=" + Screen.currentResolution);

#if UNITY_EDITOR
                EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
                while (!SceneManager.GetSceneByPath(ScenePath).isLoaded) yield return null;
#else
                var load = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Additive);
                Assert.That(load, Is.Not.Null);
                while (!load.isDone) yield return null;
#endif
                yield return null;
                var scene = SceneManager.GetSceneByPath(ScenePath);
                foreach (var lifecycle in UnityEngine.Object.FindObjectsByType<RunLifecycleAdapter>(FindObjectsInactive.Include)) lifecycle.AutosaveEnabled = false;

                var body = RunGroup(scene, group.ToList(), outDir);
                while (true)
                {
                    bool moved;
                    try
                    {
                        moved = body.MoveNext();
                    }
                    catch (Exception exception)
                    {
                        failure = exception;
                        break;
                    }

                    if (!moved) break;
                    yield return body.Current;
                }

                Time.timeScale = previousTimeScale;
                var unload = SceneManager.UnloadSceneAsync(scene);
                while (unload != null && !unload.isDone) yield return null;
                if (failure != null) break;
            }

            try
            {
                clockOverride?.Dispose();
            }
            finally
            {
#if UNITY_EDITOR
                RunSceneRun.DeleteRoot(dataRoot);
#endif
            }

            if (devHost != null) devHost.SetActive(true);
            DeleteIfExists(checkpoints);
            DeleteIfExists(runCheckpoints);
#if !UNITY_EDITOR
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
#endif
            MoveBack(backup1, checkpoints);
            MoveBack(backup2, runCheckpoints);
            Time.timeScale = previousTimeScale;
            CoreGameFoundationBootstrap.DefaultLookProfileSource = previousSource;
            CaptureSource = null;
            lookSource?.Dispose();
            if (failure != null) throw failure;
        }

        private const string WarmCharacters = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~ °·×–—‘’“”•…‹›←↑→↓";

        private static IEnumerator PrewarmFonts()
        {
            var first = SceneManager.GetActiveScene();
#if UNITY_EDITOR
            EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            while (!SceneManager.GetSceneByPath(ScenePath).isLoaded) yield return null;
#else
            var load = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Additive);
            while (!load.isDone) yield return null;
#endif
            for (var i = 0; i < 120; i++) yield return null;
            var scene = SceneManager.GetSceneByPath(ScenePath);
            foreach (var lifecycle in UnityEngine.Object.FindObjectsByType<RunLifecycleAdapter>(FindObjectsInactive.Include)) lifecycle.AutosaveEnabled = false;
            var unload = SceneManager.UnloadSceneAsync(scene);
            while (unload != null && !unload.isDone) yield return null;
            for (var i = 0; i < 10; i++) yield return null;

            var assets = Resources.FindObjectsOfTypeAll<UnityEngine.TextCore.Text.FontAsset>().OrderBy(f => f.name, StringComparer.Ordinal).ToArray();
            foreach (var font in assets)
            {
                font.ClearFontAssetData(true);
                var ok = font.TryAddCharacters(WarmCharacters, out var missing);
                Log("T603 font warm-up: " + font.name + " populationMode=" + font.atlasPopulationMode + " ok=" + ok + " missing=" + (missing ?? string.Empty).Length + " glyphs=" + font.glyphTable.Count);
            }

            Log("T603 font warm-up: " + assets.Length + " font assets");
            for (var i = 0; i < 10; i++) yield return null;
            if (first.IsValid()) SceneManager.SetActiveScene(first);
        }

        private static IEnumerator RunGroup(Scene scene, List<Job> jobs, string outDir)
        {
            CoreGameFoundationBootstrap bootstrap = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                bootstrap = root.GetComponentInChildren<CoreGameFoundationBootstrap>(true);
                if (bootstrap != null) break;
            }

            Assert.That(bootstrap, Is.Not.Null, "the bootstrap is in the packaged scene");
            Assert.That(bootstrap.IsInitialized, Is.True, bootstrap.InitializationError);
            for (var frame = 0; frame < 300 && !(bootstrap.RunShell != null && bootstrap.RunShell.IsReady && bootstrap.ShellPresenter != null); frame++) yield return null;
            var shell = bootstrap.RunShell;
            Assert.That(shell.IsReady, Is.True, shell.Error);
            for (var i = 0; i < 120; i++) yield return null;
            if (bootstrap.OfflinePanel != null && bootstrap.OfflinePanel.IsOpen)
            {
                bootstrap.OfflinePanel.Dismiss();
                for (var i = 0; i < 30; i++) yield return null;
            }

            for (var back = 0; back < 6 && (shell.IsSheetOpen || shell.IsCardOpen); back++)
            {
                shell.HandleBack();
                yield return null;
                yield return null;
            }

            // The simulation stops advancing (the runtime host drives the run from real time), so the attention count and the HUD values are the same in every capture of the group.
            if (bootstrap.RuntimeHost != null) bootstrap.RuntimeHost.enabled = false;
            for (var i = 0; i < 20; i++) yield return null;
            // Frozen presentation: reduced motion on (animation clock stops) and no simulation advance, so HUD numbers and frames do not change between two captures.
            var reducedBefore = bootstrap.DisplayPreferences.Preference;
            bootstrap.DisplayPreferences.TrySave(ReducedMotionPreference.On);
            for (var i = 0; i < 30; i++) yield return null;
            shell.AutoProbeDevice = false;
            var camera = bootstrap.FactoryCamera;
            var clearFlags = camera.clearFlags;
            var background = camera.backgroundColor;
            try
            {
                foreach (var job in jobs)
                {
                    yield return CaptureJob(bootstrap, job, outDir);
                }
            }
            finally
            {
                camera.clearFlags = clearFlags;
                camera.backgroundColor = background;
                bootstrap.DisplayPreferences.TrySave(reducedBefore);
                shell.AutoProbeDevice = true;
            }
        }

        private static IEnumerator CaptureJob(CoreGameFoundationBootstrap bootstrap, Job job, string outDir)
        {
            var shell = bootstrap.RunShell;
            var presenter = bootstrap.ShellPresenter;
            var motion = job.kind == "motion";
            Assert.That(Screen.width, Is.EqualTo(job.w), job.stem + ": the window width is the class width");
            Assert.That(Screen.height, Is.EqualTo(job.h), job.stem + ": the window height is the class height");

            // The class: a touch profile with the class's dpi gives the device's own panel scale (the 7 mm rule), then the text scale.
            var profile = job.input == "pointer" ? ShellDeviceProfile.Pointer(job.w, job.h, job.dpi) : ShellDeviceProfile.Touch(job.w, job.h, job.dpi);
            yield return ApplyLook(bootstrap, job);
            var decision = shell.ApplyDeviceProfile(profile);
            shell.ApplyTextScale(job.textScale / 100f);
            for (var i = 0; i < 40; i++) yield return null;
            for (var back = 0; back < 6 && (shell.IsSheetOpen || shell.IsCardOpen); back++)
            {
                shell.HandleBack();
                yield return null;
                yield return null;
            }

            if (job.cardSlot >= 0)
            {
                presenter.OpenSlot(job.cardSlot);
                for (var i = 0; i < 300 && !shell.IsCardOpen; i++) yield return null;
                for (var i = 0; i < 60; i++) yield return null;
            }

            if (motion)
            {
                yield return CaptureMotion(bootstrap, job, outDir, profile, decision);
                if (job.cardSlot >= 0)
                {
                    shell.HandleBack();
                    for (var i = 0; i < 20; i++) yield return null;
                }

                yield break;
            }

            var camera = bootstrap.FactoryCamera;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = KeyColour;
            if (bootstrap.MarkerView != null) bootstrap.MarkerView.gameObject.SetActive(false); // the W005-L session's markers are not the fixture's states

            var stage = job.stage;
            var visuals = Visuals(bootstrap, job.slots, job.cardSlot);
            var development = Development(job.slots, stage);
            Time.timeScale = 0f;
            bootstrap.AnimationClock.SetSuspended(true); // presentation time stops: world frames repeat exactly
            for (var pass = 0; pass < 4; pass++)
            {
                yield return null;
                bootstrap.SlotGrid.Render(visuals);
                bootstrap.DeckView.SetDevelopment(development);
            }

            // T661: the last Render of the fixture happens in this very frame, after the live session's Update, so no live refresh can draw between it and the capture; the log
            // line records the legacy upgrade marker per slot (the fixture's flag and the renderer state) so a differing repeat can be traced.
            bootstrap.SlotGrid.Render(visuals);
            LogCueState(bootstrap, job.stem, visuals);
            yield return new WaitForEndOfFrame();
            var width = Screen.width;
            var height = Screen.height;
            var texture = ScreenCapture.CaptureScreenshotAsTexture();
            RenderTexture target = null;
            Texture2D mask = null;
            try
            {
                Assert.That(texture.width, Is.EqualTo(job.w), job.stem + ": captured width");
                Assert.That(texture.height, Is.EqualTo(job.h), job.stem + ": captured height");
                var layout = BuildLayout(bootstrap, job, camera);

                // The body-mask frame: the same camera and framing, every renderer off except the machine bodies, drawn on the key colour (in this same frame, before anything can re-enable them).
                var disabled = new List<Renderer>();
                var keep = new HashSet<Renderer>();
                for (var slot = 0; slot < job.slots.Length; slot++)
                {
                    if (job.slots[slot].cond != "occupied") continue;
                    foreach (var renderer in MachineBodyRenderers(bootstrap, slot)) keep.Add(renderer);
                }

                target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default) { antiAliasing = 1, filterMode = FilterMode.Point };
                target.Create();
                var previousTarget = camera.targetTexture;
                var previousActive = RenderTexture.active;
                foreach (var renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
                {
                    if (renderer.enabled && !keep.Contains(renderer))
                    {
                        renderer.enabled = false;
                        disabled.Add(renderer);
                    }
                }

                try
                {
                    camera.targetTexture = target;
                    camera.Render();
                    RenderTexture.active = target;
                    mask = new Texture2D(width, height, TextureFormat.RGB24, false, false);
                    mask.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                    mask.Apply(false);
                }
                finally
                {
                    camera.targetTexture = previousTarget;
                    RenderTexture.active = previousActive;
                    foreach (var renderer in disabled)
                    {
                        if (renderer != null) renderer.enabled = true;
                    }
                }

                File.WriteAllBytes(Path.Combine(outDir, job.stem + ".png"), texture.EncodeToPNG());
                File.WriteAllBytes(Path.Combine(outDir, job.stem + "-bodymask.png"), mask.EncodeToPNG());
                File.WriteAllText(Path.Combine(outDir, job.stem + "-layout.json"), JsonUtility.ToJson(layout, true));
                var raw = new Raw
                {
                    look = job.look,
                    geometry = job.geometry,
                    @class = job.cls,
                    textScale = job.textScale,
                    factoryState = job.state,
                    seed = job.seed,
                    commit = job.commit,
                    device = (Application.isEditor ? "unity-editor-playmode | " : "") + SystemInfo.operatingSystem + " | " + SystemInfo.graphicsDeviceName + " | " + Screen.width + "x" + Screen.height + " window, class dpi " + job.dpi.ToString(CultureInfo.InvariantCulture),
                    resolution = new RawRes { w = job.w, h = job.h },
                    capturedAt = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
                    profile = job.profile + " (" + profile + ")",
                    buildId = (Application.isEditor ? "editor-playmode " : "windows-test-player ") + Application.unityVersion + " " + Application.version + " " + job.commit.Substring(0, 8),
                    framingRect = layout.framingRect,
                    route = job.route,
                    layout = job.stem + "-layout.json",
                    bodyMask = job.stem + "-bodymask.png",
                    notes = job.notes + LookNote(job) + " | reducedMotion=on timeScale=0 markersHidden=true clear=key(0,255,0) cardSlot=" + job.cardSlot,
                    pixelsPerPoint = layout.pixelsPerPoint,
                    dpi = job.dpi,
                    scaleReason = decision.ToString(),
                    columns = SlotGridLayout.ColumnsFor(Screen.width, Screen.height),
                    cardOpen = shell.IsCardOpen ? "yes" : "no",
                    realStage = presenter.Development.Stage,
                };
                File.WriteAllText(Path.Combine(outDir, job.stem + "-raw.json"), JsonUtility.ToJson(raw, true));
                Log("T603 captured " + job.stem + " " + texture.width + "x" + texture.height + " ppp=" + layout.pixelsPerPoint.ToString(CultureInfo.InvariantCulture) + " cardOpen=" + shell.IsCardOpen + " columns=" + raw.columns
                    + " ui=" + layout.uiRects.Count + " machines=" + layout.machines.Count);
            }
            finally
            {
                UnityEngine.Object.Destroy(texture);
                if (mask != null) UnityEngine.Object.Destroy(mask);
                if (target != null)
                {
                    target.Release();
                    UnityEngine.Object.Destroy(target);
                }

                Time.timeScale = 1f;
                bootstrap.AnimationClock.SetSuspended(false);
                if (bootstrap.MarkerView != null) bootstrap.MarkerView.gameObject.SetActive(true);
            }

            if (job.cardSlot >= 0)
            {
                shell.HandleBack();
                for (var i = 0; i < 20; i++) yield return null;
            }
        }

        // ---- motion (T629) ----------------------------------------------------------------------------------------------------------------

        /// <summary>
        /// T629 (rubric D7, SC-010): a frame sequence of one fixture from the REAL run camera (<c>bootstrap.FactoryCamera</c> with the shipped framing of the class), with the animation clock
        /// running (not suspended), real time, reduced motion per job (<c>motionReduced</c>: off for the D7 clips and strips, on for the SC-010 captures). The bootstrap drives the clock from
        /// <c>Time.unscaledTimeAsDouble</c>, which <c>Time.captureFramerate</c> does not fix, so the frames are sampled by the clock: frame j is the first rendered frame whose
        /// presentation time is at least j * sampleEvery * 1000 / fps ms after the first one; the measured times go to the sidecar and the finalizer refuses a sequence that missed its schedule.
        /// The capture is cheap per frame (a GPU copy, at half resolution when many frames are kept, held in memory) and written after the loop, so the loop keeps the frame rate of the rig.
        /// The simulation stays stopped, so every machine keeps the state the fixture forces; the camera keeps its real clear colour (no key colour). Variant "one-stopped" keeps the first occupied slot as
        /// the fixture has it (stopped) and runs every other machine. The first kept frame is also written at full resolution (<c>stem-f0000-full.png</c>) as the reference of the downscale check.
        /// </summary>
        private static IEnumerator CaptureMotion(CoreGameFoundationBootstrap bootstrap, Job job, string outDir, ShellDeviceProfile profile, ShellScaleDecision decision)
        {
            var shell = bootstrap.RunShell;
            var presenter = bootstrap.ShellPresenter;
            var camera = bootstrap.FactoryCamera;
            Assert.That(job.frames, Is.GreaterThan(0), job.stem + ": a motion job has frames");
            Assert.That(job.fps, Is.GreaterThan(0), job.stem + ": a motion job has a frame rate");
            var every = Math.Max(1, job.sampleEvery);
            if (job.variant == "one-stopped")
            {
                var first = true;
                foreach (var slot in job.slots)
                {
                    if (slot.cond != "occupied") continue;
                    if (first)
                    {
                        first = false;
                        continue;
                    }

                    slot.state = "running";
                }
            }

            var requested = job.motionReduced ? ReducedMotionPreference.On : ReducedMotionPreference.Off;
            bootstrap.DisplayPreferences.TrySave(requested);
            for (var i = 0; i < 30; i++) yield return null;
            if (bootstrap.MarkerView != null) bootstrap.MarkerView.gameObject.SetActive(false);
            var visuals = Visuals(bootstrap, job.slots, job.cardSlot);
            var development = Development(job.slots, job.stage);
            Time.timeScale = 1f;
            bootstrap.AnimationClock.SetSuspended(false);
            for (var pass = 0; pass < 4; pass++)
            {
                yield return null;
                bootstrap.SlotGrid.Render(visuals);
                bootstrap.DeckView.SetDevelopment(development);
            }

            // Two updates after the last Render: the clock applies its state (frame 0 under reduced motion) before the first kept frame. Without them frame 0 of a reduced-motion capture
            // still showed the frames the forced Render chose and differed from every later frame.
            yield return null;
            yield return null;
            bootstrap.SlotGrid.Render(visuals);
            bootstrap.DeckView.SetDevelopment(development);
            var effective = bootstrap.AnimationClock.ReducedMotion;
            Assert.That(effective, Is.EqualTo(job.motionReduced), job.stem + ": the effective reduced-motion state is the requested one");
            var kept = (job.frames + every - 1) / every; // frames 0, every, 2 * every, ... below job.frames
            var down = kept > 8 ? 2 : 1;
            var shots = new List<Texture2D>();
            var shotMs = new List<long>();
            var shotWidth = job.w / down;
            var shotHeight = job.h / down;
            var small = down == 1 ? null : new RenderTexture(shotWidth, shotHeight, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default) { antiAliasing = 1, filterMode = FilterMode.Bilinear };
            if (small != null) small.Create();
            Texture2D reference = null;
            long clockStart = 0;
            long clockEnd = 0;
            var started = Time.realtimeSinceStartupAsDouble;
            var limit = started + 60.0 + 4.0 * (job.frames / (double)job.fps);
            try
            {
                while (shots.Count < kept)
                {
                    // The presenter rebuilds the slot visuals from the live session (the W005-L checkpoint: every machine running, upgrade chevrons) every few frames of real time, which a still never
                    // sees (time scale 0, one frame). So the fixture's visuals are forced again after every update, before the frame renders; Render keeps the animation frame (it advances with the stored clock).
                    yield return null;
                    bootstrap.SlotGrid.Render(visuals);
                    bootstrap.DeckView.SetDevelopment(development);
                    yield return new WaitForEndOfFrame();
                    Assert.That(Time.realtimeSinceStartupAsDouble, Is.LessThan(limit), job.stem + ": the motion capture missed its schedule (" + shots.Count + " of " + kept + " frames)");
                    var now = bootstrap.AnimationClock.Milliseconds;
                    if (shots.Count == 0) clockStart = now;
                    var due = shots.Count * (long)every * 1000L / job.fps;
                    if (now - clockStart < due) continue;
                    var full = ScreenCapture.CaptureScreenshotAsTexture();
                    Assert.That(full.width, Is.EqualTo(job.w), job.stem + ": captured width");
                    Assert.That(full.height, Is.EqualTo(job.h), job.stem + ": captured height");
                    if (shots.Count == 0) reference = full;
                    if (down == 1)
                    {
                        shots.Add(full);
                    }
                    else
                    {
                        Graphics.Blit(full, small);
                        var previousActive = RenderTexture.active;
                        RenderTexture.active = small;
                        var shot = new Texture2D(shotWidth, shotHeight, TextureFormat.RGB24, false, false);
                        shot.ReadPixels(new Rect(0, 0, shotWidth, shotHeight), 0, 0, false);
                        shot.Apply(false);
                        RenderTexture.active = previousActive;
                        shots.Add(shot);
                        if (shots.Count > 1) UnityEngine.Object.Destroy(full);
                    }

                    shotMs.Add(now - clockStart);
                    clockEnd = now;
                }
            }
            finally
            {
                if (small != null)
                {
                    small.Release();
                    UnityEngine.Object.Destroy(small);
                }
            }

            var files = new List<string>();
            var written = 0;
            try
            {
                if (reference != null && down > 1)
                {
                    File.WriteAllBytes(Path.Combine(outDir, job.stem + "-f0000-full.png"), reference.EncodeToPNG());
                }

                for (var index = 0; index < shots.Count; index++)
                {
                    var name = job.stem + "-f" + (index * every).ToString("0000", CultureInfo.InvariantCulture) + ".png";
                    File.WriteAllBytes(Path.Combine(outDir, name), shots[index].EncodeToPNG());
                    files.Add(name);
                    written++;
                }
            }
            finally
            {
                foreach (var shot in shots) if (shot != null) UnityEngine.Object.Destroy(shot);
                if (reference != null) UnityEngine.Object.Destroy(reference);
            }

            var layout = BuildLayout(bootstrap, job, camera);
            var raw = new Raw
            {
                look = job.look,
                geometry = job.geometry,
                @class = job.cls,
                textScale = job.textScale,
                factoryState = job.state,
                seed = job.seed,
                commit = job.commit,
                device = (Application.isEditor ? "unity-editor-playmode | " : "") + SystemInfo.operatingSystem + " | " + SystemInfo.graphicsDeviceName + " | " + Screen.width + "x" + Screen.height + " window, class dpi " + job.dpi.ToString(CultureInfo.InvariantCulture),
                resolution = new RawRes { w = job.w, h = job.h },
                capturedAt = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
                profile = job.profile + " (" + profile + ")",
                buildId = (Application.isEditor ? "editor-playmode " : "windows-test-player ") + Application.unityVersion + " " + Application.version + " " + job.commit.Substring(0, 8),
                framingRect = layout.framingRect,
                route = job.route,
                notes = job.notes + LookNote(job) + " | motion " + job.frames + " frames at " + job.fps + " fps sampled by the animation clock, every " + every + ", " + kept + " kept at 1/" + down + " size, reducedMotion=" + (job.motionReduced ? "on" : "off") + " timeScale=1 markersHidden=true clear=real cardSlot=" + job.cardSlot + " variant=" + job.variant,
                pixelsPerPoint = layout.pixelsPerPoint,
                dpi = job.dpi,
                scaleReason = decision.ToString(),
                columns = SlotGridLayout.ColumnsFor(Screen.width, Screen.height),
                cardOpen = shell.IsCardOpen ? "yes" : "no",
                realStage = presenter.Development.Stage,
                kind = "motion",
                variant = job.variant ?? string.Empty,
                fps = job.fps,
                frames = job.frames,
                sampleEvery = every,
                framesWritten = written,
                reducedMotionRequested = job.motionReduced,
                reducedMotionEffective = effective,
                clockStartMs = clockStart,
                clockEndMs = clockEnd,
                frameMs = string.Join(",", shotMs.Select(ms => ms.ToString(CultureInfo.InvariantCulture))),
                frameWidth = shotWidth,
                frameHeight = shotHeight,
                downscale = down,
                realSeconds = (float)(Time.realtimeSinceStartupAsDouble - started),
                timeScale = Time.timeScale,
                rig = "real-run-camera",
                frameFiles = string.Join(",", files),
            };
            File.WriteAllText(Path.Combine(outDir, job.stem + "-motion.json"), JsonUtility.ToJson(raw, true));
            Log("T629 motion " + job.stem + " frames=" + job.frames + " written=" + written + " reduced=" + effective + " clockMs=" + clockStart + ".." + clockEnd + " cardOpen=" + shell.IsCardOpen);
            bootstrap.AnimationClock.SetSuspended(true);
            Time.timeScale = 1f;
            if (bootstrap.MarkerView != null) bootstrap.MarkerView.gameObject.SetActive(true);
            bootstrap.DisplayPreferences.TrySave(ReducedMotionPreference.On);
            for (var i = 0; i < 10; i++) yield return null;
        }

        // ---- look and geometry (T615) ---------------------------------------------------------------------------------------------------

        private static CaptureLookSource CaptureSource;

        private static string ProfileIdOf(string look)
        {
            switch (look)
            {
                case "F006": return LookProfile.F006Id;
                case "A": return LookProfile.PrototypeAId;
                case "B": return LookProfile.PrototypeBId;
                case "C": return LookProfile.PrototypeCId;
                default: throw new ArgumentException("unknown look '" + look + "' (F006, A, B or C)");
            }
        }

        /// <summary>
        /// Puts the job's look and geometry in place through the one resolver (ARCH-6): F006 in the same geometry is the shipped default (no source selection). Another look selects its
        /// profile; "same" geometry draws it on the F006 lattice, "proposed" on the profile's own lattice (research R08). Fails the job, never falls back, when the look does not become active.
        /// </summary>
        private static IEnumerator ApplyLook(CoreGameFoundationBootstrap bootstrap, Job job)
        {
            var id = ProfileIdOf(job.look);
            var shipped = job.look == "F006";
            Assert.That(job.geometry, Is.EqualTo("same").Or.EqualTo("proposed"), job.stem + ": geometry");
            if (shipped) Assert.That(job.geometry, Is.EqualTo("same"), job.stem + ": F006 has one geometry (the same-geometry column is its only cell)");
            if (CaptureSource == null)
            {
                Assert.That(shipped, Is.True, job.stem + ": the plan has a prototype look but no look source was installed");
                yield break;
            }

            Assert.That(shipped || LookProfileResolver.DevelopmentBuild, Is.True,
                job.stem + ": a look other than F006 needs a build with the IDLEFACTORY_DEV define (the resolver ignores look sources otherwise, ARCH-11)");
            Assert.That(shipped || CaptureSource.Has(id), Is.True, job.stem + ": no profile '" + id + "' was found (the dev holder scene or Assets/IdleFactory/Art/F007)");
            CaptureSource.Select(shipped ? string.Empty : id, job.geometry);
            for (var i = 0; i < 40; i++) yield return null;
            AssertShippedLookCLighting(job);

            var resolver = bootstrap.LookProfiles;
            Assert.That(resolver, Is.Not.Null, job.stem);
            Assert.That(resolver.Active, Is.Not.Null, job.stem + ": " + resolver.Error);
            Assert.That(resolver.Active.Id, Is.EqualTo(id), job.stem + ": the look is active (" + resolver.Error + ")");
            if (job.geometry == "same") Assert.That(resolver.LayoutPitch.Equals(LayoutPitch.F006), Is.True, job.stem + ": the same geometry is the F006 lattice");
        }

        /// <summary>
        /// T650/T629: look C owns its key light and ambient in the real scene (<see cref="MeshLookLighting"/>, acquired by the mesh world). The capture adds nothing: a C capture must run on exactly
        /// one shipped key light and the shipped flat ambient, and fails instead of capturing a dark scene when either is missing.
        /// </summary>
        private static void AssertShippedLookCLighting(Job job)
        {
            if (job.look != "C") return;
            var shipped = 0;
            foreach (var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (light.gameObject.name == MeshLookLighting.KeyLightName) shipped++;
            }

            Assert.That(shipped, Is.EqualTo(1), job.stem + ": look C needs exactly one '" + MeshLookLighting.KeyLightName + "' light from the shipped look path");
            Assert.That(MeshLookLighting.Active, Is.True, job.stem + ": the look C light is held by a mesh world");
            Assert.That(RenderSettings.ambientMode, Is.EqualTo(AmbientMode.Flat), job.stem + ": flat ambient");
            Assert.That(RenderSettings.ambientLight, Is.EqualTo(DuskKeyLight.AmbientColour), job.stem + ": the ambient equals DuskKeyLight.AmbientColour");
        }

        private static string LookNote(Job job) => job.look == "C"
            ? " | lookC: shipped key light and ambient (MeshLookLighting, T650), shipped content-key check (LookPresentationKeyResolver, T651); the capture injects and clears nothing"
            : string.Empty;

        /// <summary>
        /// The capture-only look source (installed before the scene composes): the profiles come from the project (editor: the LookProfile assets; player: the dev holder scene), and each
        /// is offered twice, as the asset ("proposed" geometry, its own lattice) and as a runtime copy on the F006 lattice ("same" geometry). Nothing is written to disk.
        /// </summary>
        private sealed class CaptureLookSource : ILookProfileSource, IDisposable
        {
            private readonly Dictionary<string, LookProfile> proposed = new Dictionary<string, LookProfile>(StringComparer.Ordinal);
            private readonly Dictionary<string, LookProfile> same = new Dictionary<string, LookProfile>(StringComparer.Ordinal);
            private string geometry = "same";

            public event Action Changed;

            public bool IsReady => true;

            public string SelectedProfileId { get; private set; } = string.Empty;

            public bool Has(string id) => proposed.ContainsKey(id);

            /// <summary>Back to the shipped F006 selection without telling a resolver (the next scene reads it at start-up).</summary>
            public void Reset()
            {
                geometry = "same";
                SelectedProfileId = string.Empty;
            }

            public bool TryGetProfile(string id, out LookProfile profile) =>
                (geometry == "same" ? same : proposed).TryGetValue(id, out profile);

            public void Select(string id, string geometryKey)
            {
                geometry = geometryKey;
                SelectedProfileId = id;
                Changed?.Invoke();
            }

            public IEnumerator Collect()
            {
                var found = new List<LookProfile>();
#if UNITY_EDITOR
                foreach (var guid in AssetDatabase.FindAssets("t:LookProfile", new[] { "Assets/IdleFactory" }))
                {
                    var profile = AssetDatabase.LoadAssetAtPath<LookProfile>(AssetDatabase.GUIDToAssetPath(guid));
                    if (profile != null) found.Add(profile);
                }

#else
                // The development player holds the prototype profiles in the dev-only holder scene; loading it keeps its profile assets alive.
                if (Application.CanStreamedLevelBeLoaded("F007LookProfiles"))
                {
                    var load = SceneManager.LoadSceneAsync("F007LookProfiles", LoadSceneMode.Additive);
                    while (load != null && !load.isDone) yield return null;
                }

                found.AddRange(Resources.FindObjectsOfTypeAll<LookProfile>());
#endif
                Register(found);
                yield break;
            }

            public void Register(List<LookProfile> profiles)
            {
                foreach (var profile in profiles)
                {
                    if (profile == null || profile.IsPrototype == false && profile.Id == LookProfile.F006Id || proposed.ContainsKey(profile.Id)) continue;
                    proposed[profile.Id] = profile;
                    var copy = UnityEngine.Object.Instantiate(profile);
                    copy.name = profile.name + "-same-geometry";
                    copy.ConfigureLayoutPitch(LayoutPitchSettings.F006());
                    same[profile.Id] = copy;
                }
            }

            public void Dispose()
            {
                foreach (var copy in same.Values)
                {
                    if (copy != null) UnityEngine.Object.Destroy(copy);
                }

                same.Clear();
                proposed.Clear();
            }
        }

        // ---- layout dump-----------------------------------------------------------------------------------------------------------------

        private static R TopLeft(Rect bottomLeft, int height, string name = null) =>
            new R { x = bottomLeft.xMin, y = height - bottomLeft.yMax, w = bottomLeft.width, h = bottomLeft.height, name = name };

        private static Layout BuildLayout(CoreGameFoundationBootstrap bootstrap, Job job, Camera camera)
        {
            var shell = bootstrap.RunShell;
            var width = Screen.width;
            var height = Screen.height;
            var root = shell.Root;
            var ppp = root.panel != null ? root.panel.scaledPixelsPerPoint : 1f;
            var layout = new Layout { width = width, height = height, pixelsPerPoint = ppp };
            layout.safeArea = TopLeft(Screen.safeArea, height, "safe-area");
            layout.framingRect = shell.TryGetUnobstructedScreenRect(height, out var world)
                ? TopLeft(world, height, "unobstructed-world-rect")
                : TopLeft(new Rect(0, 0, width, height), height, "unobstructed-world-rect-unavailable");

            foreach (var element in root.Query<VisualElement>().ToList())
            {
                if (!IsPainted(element)) continue;
                var bound = element.worldBound; // panel points, top-left origin
                if (bound.width <= 0f || bound.height <= 0f) continue;
                var px = new R { x = bound.x * ppp, y = bound.y * ppp, w = bound.width * ppp, h = bound.height * ppp, name = string.IsNullOrEmpty(element.name) ? element.GetType().Name : element.name };
                if (px.w >= 0.9f * width && px.h >= 0.9f * height) continue; // a full-screen container is not an interface element
                layout.uiRects.Add(px);
            }

            var card = shell.CardRoot;
            if (shell.IsCardOpen && card != null && card.worldBound.width > 0f)
            {
                var b = card.worldBound;
                layout.cardHiddenRects.Add(new R { x = b.x * ppp, y = b.y * ppp, w = b.width * ppp, h = b.height * ppp, name = "machine-card" });
            }

            var columns = SlotGridLayout.ColumnsFor(width, height);
            for (var slot = 0; slot < job.slots.Length; slot++)
            {
                if (job.slots[slot].cond != "occupied") continue;
                var cell = SlotGridLayout.SlotRect(slot, columns);
                var cellPx = WorldToScreenRect(camera, new Vector3(cell.xMin, cell.yMin, 0f), new Vector3(cell.xMax, cell.yMax, 0f), height);
                var body = MachineBodyRenderers(bootstrap, slot);
                if (body.Count == 0) continue;
                var b = body[0].bounds;
                for (var part = 1; part < body.Count; part++) b.Encapsulate(body[part].bounds);
                var bodyPx = WorldToScreenRect(camera, b.min, b.max, height);
                layout.machines.Add(new MachineRect { slot = slot, machine = job.slots[slot].machine, cell = cellPx, body = bodyPx });
            }

            return layout;
        }

        /// <summary>
        /// T629: the renderers that draw the machine body of one slot, whatever the look draws it with: the one sprite of look A and F006, the layers of look B (base, overlay and emissive; the contact
        /// shadow is not the body), the meshes of look C. T615 used the sprite renderer only, so B and C would have had no body mask (machines=0).
        /// </summary>
        private static List<Renderer> MachineBodyRenderers(CoreGameFoundationBootstrap bootstrap, int slot)
        {
            var list = new List<Renderer>();
            var layered = bootstrap.SlotGrid.LayeredViewOf(slot);
            if (layered != null)
            {
                foreach (var layer in new[] { layered.BaseRenderer, layered.OverlayRenderer, layered.EmissiveRenderer })
                {
                    if (layer != null && layer.enabled && layer.sprite != null) list.Add(layer);
                }

                return list;
            }

            var mesh = bootstrap.SlotGrid.MeshViewOf(slot);
            if (mesh != null)
            {
                foreach (var renderer in mesh.MeshRenderers)
                {
                    if (renderer != null && renderer.enabled) list.Add(renderer);
                }

                return list;
            }

            var sprite = bootstrap.SlotGrid.RendererOf(slot, SlotGridView.SlotRendererRole.Machine);
            if (sprite != null && sprite.enabled && sprite.sprite != null) list.Add(sprite);
            return list;
        }

        private static R WorldToScreenRect(Camera camera, Vector3 a, Vector3 b, int height)
        {
            var low = camera.WorldToScreenPoint(new Vector3(a.x, a.y, a.z));
            var high = camera.WorldToScreenPoint(new Vector3(b.x, b.y, b.z));
            var minX = Mathf.Min(low.x, high.x);
            var maxX = Mathf.Max(low.x, high.x);
            var minY = Mathf.Min(low.y, high.y);
            var maxY = Mathf.Max(low.y, high.y);
            return new R { x = minX, y = height - maxY, w = maxX - minX, h = maxY - minY };
        }

        /// <summary>True when the element draws something: a background colour or image, or text; and it and its ancestors are displayed and not fully transparent.</summary>
        private static bool IsPainted(VisualElement element)
        {
            for (var e = element; e != null; e = e.parent)
            {
                var style = e.resolvedStyle;
                if (style.display == DisplayStyle.None || style.visibility == Visibility.Hidden || style.opacity <= 0.01f) return false;
            }

            var own = element.resolvedStyle;
            if (own.backgroundColor.a > 0.05f) return true;
            if (own.backgroundImage.texture != null || own.backgroundImage.sprite != null || own.backgroundImage.vectorImage != null || own.backgroundImage.renderTexture != null) return true;
            return element is TextElement text && !string.IsNullOrEmpty(text.text);
        }

        private static void LogCueState(CoreGameFoundationBootstrap bootstrap, string stem, SlotVisual[] visuals)
        {
            var parts = new List<string>();
            for (var i = 0; i < visuals.Length; i++)
            {
                if (!visuals[i].UpgradeMarker) continue;
                var renderer = bootstrap.SlotGrid.RendererOf(i, SlotGridView.SlotRendererRole.UpgradeMarker);
                parts.Add(i.ToString(CultureInfo.InvariantCulture) + ":fixture=1,legacyMarker=" + (renderer != null && renderer.enabled && renderer.sprite != null ? "on" : "off"));
            }

            Debug.Log("CAPTURE_CUES " + stem + " upgradable=[" + string.Join(" ", parts) + "] legacyFlag=" + bootstrap.SlotGrid.LegacyUpgradeMarker);
        }

        // ---- forcing (the T545 method) ---------------------------------------------------------------------------------------------------

        private static SlotVisual[] Visuals(CoreGameFoundationBootstrap bootstrap, SpecSlot[] slots, int selected)
        {
            var catalog = bootstrap.RunSession.Catalog;
            var visuals = new SlotVisual[slots.Length];
            for (var i = 0; i < visuals.Length; i++)
            {
                var s = slots[i];
                var label = "Location " + (i + 1).ToString(CultureInfo.InvariantCulture);
                if (s.cond == "locked")
                {
                    var level = Mathf.Clamp(s.level, 2, 5);
                    visuals[i] = new SlotVisual(i, SlotCondition.Locked, SlotGridModel.LockedKey(level), null, null, null, false, false, false, level, label + ", locked");
                }
                else if (s.cond == "occupied")
                {
                    var blocker = s.state == "missing-input" ? MachineBlocker.MissingInput : s.state == "storage-full" ? MachineBlocker.StorageFull : s.state == "inactive" ? MachineBlocker.Inactive : MachineBlocker.None;
                    var phase = s.state == "paused" ? MachinePhase.Paused : s.state == "waiting" ? MachinePhase.Waiting : s.state == "running" ? MachinePhase.Running : MachinePhase.Paused;
                    var active = s.state != "inactive";
                    var badge = SlotGridModel.BadgeFor(active, blocker, phase, out var text, out var word);
                    var machineKey = catalog.Machines["machine." + s.machine].PresentationKey;
                    var upgrade = s.upgrade && !s.boosted && blocker == MachineBlocker.None && active;
                    visuals[i] = new SlotVisual(i, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, machineKey, badge, text, s.boosted, s.overdrive, i == selected, 0,
                        label + ", " + word + (upgrade ? ", upgrade available" : string.Empty), upgrade, upgrade ? 10L : SlotGridModel.NoUpgradeCost);
                }
                else
                {
                    visuals[i] = new SlotVisual(i, SlotCondition.Empty, SlotGridModel.SlotEmptyKey, null, null, null, false, false, i == selected, 0, label + ", empty");
                }
            }

            return visuals;
        }

        private static DevelopmentStageValue Development(SpecSlot[] slots, int stage)
        {
            var unlocked = slots.Count(s => s.cond != "locked");
            var machines = slots.Where(s => s.cond == "occupied").ToArray();
            var activity = DevelopmentStage.BinOf(machines.Count(s => s.state == "running"), Math.Max(1, unlocked));
            var level = DevelopmentStage.BinOf(machines.Sum(s => (long)s.level), Math.Max(1, machines.Length * 5L));
            return new DevelopmentStageValue(stage, activity, level);
        }

        // ---- save folder protection (the T545 helpers) -------------------------------------------------------------------------------------

        private static void DeleteIfExists(string path)
        {
            try
            {
                if (Directory.Exists(path)) Directory.Delete(path, true);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private static string MoveAside(string path)
        {
            if (!Directory.Exists(path)) return null;
            var backup = path + ".t603-backup";
            DeleteIfExists(backup);
            Directory.Move(path, backup);
            return backup;
        }

        private static void MoveBack(string backup, string path)
        {
            if (backup == null || !Directory.Exists(backup)) return;
            DeleteIfExists(path);
            Directory.Move(backup, path);
        }
    }
}
