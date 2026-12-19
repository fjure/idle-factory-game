using System;
using System.Collections;
using System.IO;
using System.Linq;
using IdleFactory.DevTools.SpikeX4;
using NUnit.Framework;
using UnityEditor.Media;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace IdleFactory.Tests.DevTools.X4
{
    /// <summary>F007-X4 art slice (SPIKE ONLY): the built scene loads, swaps in its shadowed dev pipeline, switches the three styles and the X3 comparison, animates.</summary>
    [Category("X4Slice")]
    public sealed class X4SliceTests
    {
        public const string ScenePath = "Assets/IdleFactory/DevTools/SpikeX4/F007X4Slice.unity";

        public static IEnumerator Load()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator SceneLoadsWithShadowedDevPipeline()
        {
            yield return Load();
            var d = Object.FindFirstObjectByType<X4SliceDriver>();
            Assert.That(d, Is.Not.Null, "driver");
            var urp = QualitySettings.renderPipeline;
            Assert.That(urp, Is.Not.Null, "the driver swaps in the X4 dev URP asset at runtime");
            Assert.That(urp.name, Does.Contain("X4"));
            Assert.That((bool)urp.GetType().GetProperty("supportsMainLightShadows").GetValue(urp), Is.True, "main light shadows");
            Assert.That(d.Styled.Length, Is.GreaterThan(60));
            Assert.That(d.Movers.Length, Is.EqualTo(30), "12 machine roots: 6 Miners x 2 + 6 Smelters x 3 movers");
            Assert.That(d.Movers.Count(m => m.machine < 2), Is.EqualTo(5), "the original Miner and Smelter");
            Assert.That(d.Styled.All(r => r.sharedMaterial != null), Is.True);
        }

        [UnityTest]
        public IEnumerator StylesSwitchEveryRendererAndKeepGeometry()
        {
            yield return Load();
            var d = Object.FindFirstObjectByType<X4SliceDriver>();
            var meshes = d.Styled.Select(r => r.GetComponent<MeshFilter>().sharedMesh).ToArray();
            string[] shaders = { "IdleFactory/Spike/X4/Toon", "IdleFactory/Spike/X4/Soft", "IdleFactory/Spike/X4/Pbr" };
            for (var s = 0; s < 3; s++)
            {
                d.SetStyle(s);
                yield return null;
                Assert.That(d.Styled.All(r => r.sharedMaterial.shader.name == shaders[s]), Is.True, "style " + s);
                Assert.That(d.Styled.Select(r => r.GetComponent<MeshFilter>().sharedMesh).SequenceEqual(meshes), Is.True, "same geometry in every style");
                Assert.That(d.Styled.All(r => r.sharedMaterial.shader.isSupported), Is.True, "shader compiles on this device");
            }
        }

        [UnityTest]
        public IEnumerator CompareModesShowTheRightMachines()
        {
            yield return Load();
            var d = Object.FindFirstObjectByType<X4SliceDriver>();
            int Active(string prefix) => Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t => t.name.StartsWith(prefix, StringComparison.Ordinal) && t.parent != null
                && t.parent.name == "X3 machines");
            d.SetCompare(X4SliceDriver.Compare.X3);
            yield return null;
            Assert.That(GameObject.Find("X4 miner"), Is.Null, "X4 machines hidden in X3 mode");
            Assert.That(Active("X3 miner place"), Is.EqualTo(1));
            d.SetCompare(X4SliceDriver.Compare.SideBySide);
            yield return null;
            Assert.That(GameObject.Find("X4 miner"), Is.Not.Null);
            Assert.That(Active("X3 smelter side"), Is.EqualTo(1));
            d.SetCompare(X4SliceDriver.Compare.X4);
            yield return null;
            Assert.That(Active("X3 "), Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator MovingPartsAnimate()
        {
            yield return Load();
            var d = Object.FindFirstObjectByType<X4SliceDriver>();
            var before = d.Movers.Select(m => (m.part.localRotation, m.part.localScale)).ToArray();
            d.Advance(0.7f);
            yield return null;
            for (var i = 0; i < 5; i++)   // the two active machines; the copies animate only while active
            {
                var m = d.Movers[i];
                var moved = Quaternion.Angle(before[i].localRotation, m.part.localRotation) > 0.5f || (before[i].localScale - m.part.localScale).sqrMagnitude > 1e-5f;
                Assert.That(moved, Is.True, m.part.name + " moves");
            }
        }
    }

    /// <summary>
    /// Evidence capture (runs only with <c>X4_CAPTURE=1</c>): per style the phone view (1080 x 2400, X3.1 default zoom) and the close-up (1080 x 1350), the X3
    /// machines in place and side by side, and one MP4 per style. Output: <c>X4_CAPTURE_DIR</c> or <c>specs/.../mockups/x4/unity/editor</c>.
    /// </summary>
    [Category("X4Capture")]
    public sealed class X4SliceCapture
    {
        private static string OutDir => Path.GetFullPath(Environment.GetEnvironmentVariable("X4_CAPTURE_DIR") ?? "specs/007-stylized-industrial-visual-reboot/mockups/x4/unity/editor");

        private static Texture2D Grab(Camera cam, int w, int h, Texture2D tex = null)
        {
            var rt = RenderTexture.GetTemporary(new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGB32, 24) { msaaSamples = 4, sRGB = false });
            var old = cam.targetTexture;
            var wasEnabled = cam.enabled;
            cam.targetTexture = rt;
            cam.enabled = true;
            cam.Render();
            cam.targetTexture = old;
            cam.enabled = wasEnabled;
            RenderTexture.active = rt;
            tex = tex != null ? tex : new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            tex.Apply(false);
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(rt);
            return tex;
        }

        [UnityTest]
        public IEnumerator Stills()
        {
            if (Environment.GetEnvironmentVariable("X4_CAPTURE") != "1")
            {
                Assert.Ignore("evidence capture: set X4_CAPTURE=1");
            }

            Directory.CreateDirectory(OutDir);
            yield return X4SliceTests.Load();
            var d = Object.FindFirstObjectByType<X4SliceDriver>();
            d.Advance(1.3f);
            yield return null;
            var wasAsync = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;   // first use of a style must not render with placeholder or half-compiled variants
            void Shot(string name)
            {
                Grab(d.PhoneCamera, 1080, 2400);   // warm-up render (shadow map, variants), discarded
                Grab(d.CloseCamera, 1080, 1350);
                File.WriteAllBytes(Path.Combine(OutDir, "phone-" + name + ".png"), Grab(d.PhoneCamera, 1080, 2400).EncodeToPNG());
                File.WriteAllBytes(Path.Combine(OutDir, "close-" + name + ".png"), Grab(d.CloseCamera, 1080, 1350).EncodeToPNG());
            }

            for (var s = 0; s < 3; s++)
            {
                d.SetStyle(s);
                d.SetCompare(X4SliceDriver.Compare.X4);
                yield return null;
                Shot("x4-" + X4SliceDriver.StyleNames[s]);
                d.SetCompare(X4SliceDriver.Compare.SideBySide);
                yield return null;
                Shot("side-" + X4SliceDriver.StyleNames[s]);
            }

            d.SetStyle(1);
            d.SetCompare(X4SliceDriver.Compare.X3);
            yield return null;
            Shot("x3-in-x4-hall");
            ShaderUtil.allowAsyncCompilation = wasAsync;
            Debug.Log("X4SLICE stills -> " + OutDir);
        }

        [UnityTest, Category("X5Variants")]
        public IEnumerator CompareLightingVariants()
        {
            if (Environment.GetEnvironmentVariable("X5_CAPTURE") != "1")
                Assert.Ignore("evidence capture: set X5_CAPTURE=1 and X4_CAPTURE_DIR");

            Directory.CreateDirectory(OutDir);
            yield return X4SliceTests.Load();
            var driver = Object.FindFirstObjectByType<X4SliceDriver>();
            var wasAsync = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            try
            {
                var variants = new[]
                {
                    ("baseline", ""),
                    ("r1", "mat=baked;shadows=off;addlights=0"),
                    ("toon", "mat=bakedtoon;shadows=off;addlights=0"),
                    ("r2", "mat=baked;lights=baked;shadows=off"),
                    ("hard", "mat=baked;lights=baked;shadows=hard;shadowres=1024;casters=machines;shadowfit=1"),
                    ("blob", "mat=baked;lights=baked;shadows=off;contact=blob")
                };
                foreach (var (label, keys) in variants)
                {
                    var config = new X4IsoConfig();
                    foreach (var pair in keys.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        var kv = pair.Split('=');
                        Assert.IsTrue(config.Parse(kv[0], kv[1]), pair);
                    }
                    driver.ApplyConfig(config);
                    // Allow texture uploads and variant selection to settle before the evidence frame.
                    for (int i = 0; i < 30; i++) yield return null;
                    driver.Advance(1.3f);
                    var warm = Grab(driver.PhoneCamera, 540, 1200);
                    Object.DestroyImmediate(warm);
                    yield return null;
                    var tex = Grab(driver.PhoneCamera, 540, 1200);
                    File.WriteAllBytes(Path.Combine(OutDir, label + ".png"), tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                }
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = wasAsync;
            }
        }

        [UnityTest]
        public IEnumerator Clips()
        {
            if (Environment.GetEnvironmentVariable("X4_CAPTURE") != "1")
            {
                Assert.Ignore("evidence capture: set X4_CAPTURE=1");
            }

            Directory.CreateDirectory(OutDir);
            yield return X4SliceTests.Load();
            var d = Object.FindFirstObjectByType<X4SliceDriver>();
            const int w = 540, h = 1200, fps = 30, frames = 6 * fps;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);   // MediaEncoder wants RGBA32
            for (var s = 0; s < 3; s++)
            {
                d.SetStyle(s);
                d.SetCompare(X4SliceDriver.Compare.X4);
                var attr = new VideoTrackAttributes { frameRate = new MediaRational(fps), width = w, height = h, includeAlpha = false, bitRateMode = VideoBitrateMode.High };
                using (var encoder = new MediaEncoder(Path.Combine(OutDir, "clip-x4-" + X4SliceDriver.StyleNames[s] + ".mp4"), attr))
                {
                    for (var f = 0; f < frames; f++)
                    {
                        d.Advance(1f / fps);
                        yield return null;
                        encoder.AddFrame(Grab(d.PhoneCamera, w, h, tex));
                    }
                }
            }

            Object.DestroyImmediate(tex);
        }
    }
}
