using System;
using System.Collections;
using System.IO;
using IdleFactory.DevTools.SpikeX3;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace IdleFactory.Tests.DevTools.X3
{
    /// <summary>
    /// Evidence capture for the X3.1 slice (runs only with <c>X3_CAPTURE=1</c>; otherwise ignored): PNG screenshots of small and dense at Full, Reduced and Off,
    /// 100 % and 200 % text, with the dock open, and MP4 clips at the default zoom. World and UI render into separate textures (camera target texture, panel
    /// target texture) and are composited on the CPU: <c>out = ui + world * (1 - ui.a)</c> (the panel writes premultiplied colour).
    /// Output: <c>specs/007-stylized-industrial-visual-reboot/mockups/x3-1/unity/editor/</c>. <c>X3_CAPTURE_ONLY</c> (comma list) narrows the set.
    /// </summary>
    [Category("X3Capture")]
    public sealed class X3SliceCapture
    {
        private const int W = 1080, H = 2280;
        private const int ClipW = 540, ClipH = 1140;

        private static string OutDir => Path.GetFullPath("specs/007-stylized-industrial-visual-reboot/mockups/x3-1/unity/editor");

        private RenderTexture world, ui;
        private Texture2D worldTex, uiTex, outTex;
        private X3SliceDriver driver;
        private Camera cam;

        private static bool Wanted(string name)
        {
            var only = Environment.GetEnvironmentVariable("X3_CAPTURE_ONLY");
            if (string.IsNullOrEmpty(only))
            {
                return true;
            }

            foreach (var o in only.Split(','))
            {
                if (name.StartsWith(o.Trim(), StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private IEnumerator Setup(int w, int h)
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(X3SlicePlayTests.ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            driver = Object.FindFirstObjectByType<X3SliceDriver>();
            cam = driver.CameraRig.Camera;
            world = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            world.Create();
            ui = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            ui.Create();
            cam.targetTexture = world;
            var doc = Object.FindFirstObjectByType<UIDocument>();
            var panel = Object.Instantiate(doc.panelSettings);   // never write the asset
            panel.targetTexture = ui;
            panel.clearColor = true;
            panel.colorClearValue = new Color(0f, 0f, 0f, 0f);
            doc.panelSettings = panel;
            worldTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            uiTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            outTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            driver.UseManualTime(true);
            for (var i = 0; i < 4; i++)
            {
                yield return null;
            }

            driver.CameraRig.Calibrate();
        }

        private void Teardown()
        {
            cam.targetTexture = null;
            RenderTexture.active = null;
            world.Release();
            ui.Release();
            Object.DestroyImmediate(world);
            Object.DestroyImmediate(ui);
            Object.DestroyImmediate(worldTex);
            Object.DestroyImmediate(uiTex);
            Object.DestroyImmediate(outTex);
        }

        private Texture2D Grab(bool withUi)
        {
            cam.Render();
            RenderTexture.active = world;
            worldTex.ReadPixels(new Rect(0, 0, world.width, world.height), 0, 0, false);
            worldTex.Apply(false);
            var wp = worldTex.GetPixels32();
            if (withUi)
            {
                RenderTexture.active = ui;
                uiTex.ReadPixels(new Rect(0, 0, ui.width, ui.height), 0, 0, false);
                uiTex.Apply(false);
                var up = uiTex.GetPixels32();
                for (var i = 0; i < wp.Length; i++)
                {
                    var a = up[i].a / 255f;
                    wp[i] = new Color32((byte)Mathf.Min(255, up[i].r + wp[i].r * (1f - a)), (byte)Mathf.Min(255, up[i].g + wp[i].g * (1f - a)), (byte)Mathf.Min(255, up[i].b + wp[i].b * (1f - a)), 255);
                }
            }

            RenderTexture.active = null;
            outTex.SetPixels32(wp);
            outTex.Apply(false);
            return outTex;
        }

        private IEnumerator Run(float seconds)
        {
            const float dt = 1f / 30f;
            for (var t = 0f; t < seconds; t += dt)
            {
                driver.Advance(dt);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Screenshots()
        {
            if (Environment.GetEnvironmentVariable("X3_CAPTURE") != "1")
            {
                Assert.Ignore("evidence capture: set X3_CAPTURE=1");
            }

            Directory.CreateDirectory(OutDir);
            yield return Setup(W, H);
            try
            {
                foreach (var preset in new[] { X3FactoryPreset.Dense, X3FactoryPreset.Small })
                {
                    foreach (var motion in new[] { X3Motion.Full, X3Motion.Reduced, X3Motion.Off })
                    {
                        foreach (var text in new[] { 1f, 2f })
                        {
                            var name = (preset == X3FactoryPreset.Dense ? "dense" : "small") + "-" + motion.ToString().ToLowerInvariant() + "-text" + (text > 1.5f ? "200" : "100");
                            if (!Wanted(name))
                            {
                                continue;
                            }

                            driver.LoadPreset(preset, X3SliceDriver.DefaultPrestige(preset), true);
                            driver.SetMotion(motion);
                            driver.SetTextScale(text);
                            yield return Run(1.2f);
                            File.WriteAllBytes(Path.Combine(OutDir, name + "-world.png"), Grab(false).EncodeToPNG());
                            driver.Select(preset == X3FactoryPreset.Dense ? 4 : 0);
                            yield return Run(0.6f);
                            driver.Select(preset == X3FactoryPreset.Dense ? 4 : 0);   // re-place after the dock's first layout
                            yield return Run(0.6f);
                            File.WriteAllBytes(Path.Combine(OutDir, name + "-dock.png"), Grab(true).EncodeToPNG());
                            Debug.Log("X3SLICE capture " + name + " zoom=" + driver.CameraRig.Zoom.ToString("F3") + " dock=" + driver.DockSide);
                        }
                    }
                }

                // the free slot and a locked slot (build row, expansion)
                if (Wanted("small-free"))
                {
                    driver.LoadPreset(X3FactoryPreset.Small, 0, true);
                    driver.SetMotion(X3Motion.Full);
                    driver.SetTextScale(1f);
                    driver.Select(3);
                    yield return Run(0.6f);
                    driver.Select(3);
                    yield return Run(0.6f);
                    File.WriteAllBytes(Path.Combine(OutDir, "small-free-build-dock.png"), Grab(true).EncodeToPNG());
                }

                // the era axis: dense at every era, Off (no wave in flight)
                for (var era = 0; era < 4; era++)
                {
                    if (!Wanted("era" + era))
                    {
                        continue;
                    }

                    driver.LoadPreset(X3FactoryPreset.Dense, era, true);
                    driver.SetMotion(X3Motion.Off);
                    yield return Run(0.4f);
                    File.WriteAllBytes(Path.Combine(OutDir, "era" + era + "-dense-world.png"), Grab(false).EncodeToPNG());
                }
            }
            finally
            {
                Teardown();
            }
        }

        [UnityTest]
        public IEnumerator Clips()
        {
            if (Environment.GetEnvironmentVariable("X3_CAPTURE") != "1")
            {
                Assert.Ignore("evidence capture: set X3_CAPTURE=1");
            }

            Directory.CreateDirectory(OutDir);
            yield return Setup(ClipW, ClipH);
            try
            {
                foreach (var (name, preset, motion, seconds, script) in new[]
                         {
                             ("clip-dense-full", X3FactoryPreset.Dense, X3Motion.Full, 10f, 0),
                             ("clip-small-full", X3FactoryPreset.Small, X3Motion.Full, 8f, 0),
                             ("clip-dense-reduced", X3FactoryPreset.Dense, X3Motion.Reduced, 6f, 0),
                             ("clip-small-buy-build", X3FactoryPreset.Small, X3Motion.Full, 10f, 1),
                         })
                {
                    if (!Wanted(name))
                    {
                        continue;
                    }

                    driver.LoadPreset(preset, X3SliceDriver.DefaultPrestige(preset), true);
                    driver.SetMotion(motion);
                    driver.SetTextScale(1f);
                    yield return Run(0.5f);
                    const int fps = 30;
                    var attr = new VideoTrackAttributes { frameRate = new MediaRational(fps), width = ClipW, height = ClipH, includeAlpha = false, bitRateMode = VideoBitrateMode.High };
                    var frames = Mathf.RoundToInt(seconds * fps);
                    using (var encoder = new MediaEncoder(Path.Combine(OutDir, name + ".mp4"), attr))
                    {
                        for (var f = 0; f < frames; f++)
                        {
                            if (script == 1)
                            {
                                // select the first miner, buy one step, then build a miner on the free slot (the cash covers both)
                                if (f == 30) driver.Select(0);
                                if (f == 70) driver.BuyStep();
                                if (f == 140) driver.Select(3);
                                if (f == 170) driver.BuildOn(3, driver.Game.TypeIndexOf(X3SliceGame.Miner));
                                if (f == 260) driver.CloseDock();
                            }

                            driver.Advance(1f / fps);
                            yield return null;
                            encoder.AddFrame(Grab(true));
                        }
                    }

                    Debug.Log("X3SLICE clip " + name + " frames=" + frames);
                }
            }
            finally
            {
                Teardown();
            }
        }
    }
}
