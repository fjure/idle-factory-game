using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using IdleFactory.DevTools;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace IdleFactory.Tests.DevTools
{
    /// <summary>
    /// T626 remediation round 1: the clay frame of the showcase draws the mesh (the clay material sits in the same render queue as the toon material, so the floor sprites no longer cover it), a failed C leaves the
    /// scene's ambient light alone, and the synthetic whole-world fixture (twelve Miners, the depot lamp and the Q7 pool, a chunked floor, the floor variants A to D) builds, logs its counts and is measured once on the
    /// workstation. Workstation numbers go to <c>test-results/t626/whole-world-fixture.json</c>. No <c>WaitForEndOfFrame</c> (C-spike F7).
    /// </summary>
    public sealed class ShowcaseWholeWorldFixtureTests
    {
        private const string ShowcaseScenePath = "Assets/IdleFactory/DevTools/Scenes/F007FirstMachines.unity";
        private const int Width = 540;
        private const int Height = 1205;

        private AmbientMode ambientMode;
        private Color ambientLight;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            ambientMode = RenderSettings.ambientMode;
            ambientLight = RenderSettings.ambientLight;
            yield return null;
        }

        // What the overlay tests rely on: the active scene is not the showcase (the dev overlay hides itself while F007FirstMachines is active, which left every overlay layout at zero size when these
        // tests sorted first), the shipped pipeline is current and the ambient light is what it was. The showcase's OnDestroy restores the pipeline when the scene unloads.
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/IdleFactory/DevTools/Scenes/F007LookProfiles.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientLight = ambientLight;
            Assert.That(DevRenderPipelineSwitch.IsApplied, Is.False);
        }

        [UnityTest]
        public IEnumerator ZGuardAfterTheFixtureTestsTheStateOtherTestsRelyOnIsBackToItsDefault()
        {
            // The baseline is the ordinary scene's own ambient, not what an earlier test class left behind in RenderSettings.
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/IdleFactory/DevTools/Scenes/F007LookProfiles.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var baselineMode = RenderSettings.ambientMode;
            yield return LoadShowcase();
            var showcase = Showcase();
            showcase.SetFixtureVariant(FloorVariant.DChunkedLit);
            showcase.SelectDirection(2);
            yield return null;
            Assert.That(showcase.FixtureActive, Is.True);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/IdleFactory/DevTools/Scenes/F007LookProfiles.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            Assert.That(SceneManager.GetActiveScene().path, Does.Not.EndWith("F007FirstMachines.unity"), "the showcase is not left as the active scene");
            Assert.That(DevRenderPipelineSwitch.IsApplied, Is.False);
            Assert.That(UnityEditor.AssetDatabase.GetAssetPath(QualitySettings.renderPipeline), Is.EqualTo("Assets/IdleFactory/Rendering/IdleFactoryURP.asset"));
            Assert.That(RenderSettings.ambientMode, Is.EqualTo(baselineMode));
            Assert.That(Object.FindObjectsByType<MeshMachineView>(FindObjectsInactive.Include, FindObjectsSortMode.None), Is.Empty, "no fixture machine survives the scene");
            Assert.That(Object.FindObjectsByType<LampPool>(FindObjectsInactive.Include, FindObjectsSortMode.None), Is.Empty);
            Assert.That(Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(l => l.enabled), Is.Zero, "no light is left on");
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        private static IEnumerator LoadShowcase()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ShowcaseScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
        }

        private static FirstMachineShowcase Showcase()
        {
            var showcase = Object.FindFirstObjectByType<FirstMachineShowcase>();
            Assert.That(showcase, Is.Not.Null);
            return showcase;
        }

        private static Color32[] Capture(FirstMachineShowcase showcase, RenderTexture target, Texture2D read)
        {
            showcase.WorldCamera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            read.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            RenderTexture.active = previous;
            return read.GetPixels32();
        }

        private static RectInt ScreenRect(Camera camera, Rect world, int width, int height)
        {
            var a = camera.WorldToScreenPoint(new Vector3(world.xMin, world.yMin, 0f));
            var b = camera.WorldToScreenPoint(new Vector3(world.xMax, world.yMax, 0f));
            var x0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x, b.x)), 0, width - 1);
            var x1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x, b.x)), 0, width - 1);
            var y0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y, b.y)), 0, height - 1);
            var y1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y, b.y)), 0, height - 1);
            return new RectInt(x0, y0, x1 - x0, y1 - y0);
        }

        private static int Count(Color32[] pixels, int width, RectInt rect, Func<Color32, bool> predicate)
        {
            var count = 0;
            for (var y = rect.yMin; y < rect.yMax; y++)
            {
                for (var x = rect.xMin; x < rect.xMax; x++)
                {
                    count += predicate(pixels[y * width + x]) ? 1 : 0;
                }
            }

            return count;
        }

        // T648: the clay is lit, so its value varies with the form; it stays neutral grey, while the floor, the plate and the vignette are cool-tinted.
        private static bool IsClayGrey(Color32 c) => c.r >= 24 && c.r <= 250 && Mathf.Abs(c.r - c.g) <= 4 && Mathf.Abs(c.g - c.b) <= 4;

        // ---------------------------------------------------------------------------------------------- F1: the clay frame draws

        [UnityTest]
        public IEnumerator TheShowcaseClayFrameHasClayGreyMeshPixelsInsideTheMachinesScreenRectAndTheToonFramesHaveMeshPixelsToo()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            showcase.SetViewport(Width, Height, 495f / 160f / 2f, new Rect(0, 0, Width, Height));
            var target = new RenderTexture(Width, Height, 24);
            showcase.WorldCamera.targetTexture = target;
            var read = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            showcase.SelectDirection(2);
            showcase.SetReducedMotion(true);
            showcase.SetState(MachineVisualState.Running);
            showcase.SetClay(true);
            showcase.Tick(500);
            yield return null;
            yield return null;
            var clay = Capture(showcase, target, read);
            var rect = ScreenRect(showcase.WorldCamera, showcase.MeshView.WorldRect, Width, Height);
            var grey = Count(clay, Width, rect, IsClayGrey);
            Debug.Log("[F007C] showcase clay frame: " + grey + " clay grey pixels in the machine rect " + rect);
            Assert.That(grey, Is.GreaterThan(1500), "the clay mesh is drawn over the floor: clay grey pixels inside the machine's screen rect (a plate, floor and vignette alone have none)");
            Assert.That(Count(clay, Width, new RectInt(0, 0, Width, Height), IsClayGrey), Is.GreaterThan(1500));

            // The toon frames (Running and Waiting) draw the mesh too: hiding the mesh changes the pixels inside its rect.
            showcase.SetClay(false);
            foreach (var state in new[] { MachineVisualState.Running, MachineVisualState.Waiting })
            {
                showcase.SetState(state);
                yield return null;
                var withMesh = Capture(showcase, target, read);
                showcase.MeshView.SetVisible(false);
                yield return null;
                var without = Capture(showcase, target, read);
                showcase.MeshView.SetVisible(true);
                var changed = 0;
                for (var y = rect.yMin; y < rect.yMax; y++)
                {
                    for (var x = rect.xMin; x < rect.xMax; x++)
                    {
                        changed += !withMesh[y * Width + x].Equals(without[y * Width + x]) ? 1 : 0;
                    }
                }

                Assert.That(changed, Is.GreaterThan(1500), state + ": the toon mesh is visible inside its rect (" + changed + " pixels differ from the frame without the mesh)");
            }

            showcase.WorldCamera.targetTexture = null;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(read);
        }

        // ---------------------------------------------------------------------------------------------- Architect C1: ambient

        [UnityTest]
        public IEnumerator AFailedMeshConfigureLeavesTheScenesAmbientLightAlone()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            var broken = new GameObject("prefab without nodes");
            var original = showcase.Entries[2];
            var entries = (FirstMachineEntry[])typeof(FirstMachineShowcase).GetField("entries", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(showcase);
            entries[2] = new FirstMachineEntry("C", original.Profile, null, FirstMachineStatus.Ready, string.Empty, original.Catalog, broken);
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientLight = new Color(0.6f, 0.3f, 0.1f);
            var mode = RenderSettings.ambientMode;
            var light = RenderSettings.ambientLight;
            showcase.SelectDirection(2);
            Assert.That(showcase.MachineShown, Is.False);
            Assert.That(showcase.StatusMessage, Does.Contain("mesh view failed"));
            Assert.That(RenderSettings.ambientMode, Is.EqualTo(mode), "a failed C leaves the ambient mode");
            Assert.That(RenderSettings.ambientLight, Is.EqualTo(light), "a failed C leaves the ambient light");
            Assert.That(DevRenderPipelineSwitch.IsApplied, Is.False, "and the renderer is restored");
            showcase.SelectDirection(0);
            Assert.That(RenderSettings.ambientMode, Is.EqualTo(mode));
            Object.DestroyImmediate(broken);
        }

        // ---------------------------------------------------------------------------------------------- the synthetic whole-world fixture

        [UnityTest]
        public IEnumerator TheFixtureBuildsTwelveMachinesTheDepotLampAndThePoolAndTheVariantsDifferOnlyInTheFloor()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            showcase.SetViewport(1080, 2410, 495f / 160f, new Rect(0, 0, 1080, 2410));
            var counts = new Dictionary<FloorVariant, (int lamp, int chunks, float share)>();
            var lines = new List<string>();
            Application.LogCallback capture = (message, stack, type) =>
            {
                if (message.StartsWith(C1WholeWorldFixture.LogTag, StringComparison.Ordinal))
                {
                    lines.Add(message);
                }
            };
            Application.logMessageReceived += capture;
            foreach (var variant in new[] { FloorVariant.A2DUnlit, FloorVariant.BKeyOnly, FloorVariant.CNaiveLit, FloorVariant.DChunkedLit })
            {
                showcase.SetFixtureVariant(variant);
                showcase.SelectDirection(2);
                yield return null;
                var fixture = showcase.Fixture;
                Assert.That(showcase.FixtureActive, Is.True, variant.ToString());
                Assert.That(fixture.Variant, Is.EqualTo(variant));
                Assert.That(fixture.Chunks.Count, Is.GreaterThan(20));
                counts[variant] = (fixture.LampChunkCount, fixture.Chunks.Count, fixture.ReachedShare);
                if (variant == FloorVariant.A2DUnlit)
                {
                    Assert.That(DevRenderPipelineSwitch.IsApplied, Is.False, "A is the shipped 2D renderer, the control");
                    Assert.That(fixture.Machines.Count, Is.Zero, "no mesh in the control");
                    Assert.That(fixture.Chunks.All(c => c.sharedMaterial.shader.name != "IdleFactory/F007/CLitFloor"), Is.True);
                    continue;
                }

                Assert.That(DevRenderPipelineSwitch.IsApplied, Is.True);
                Assert.That(fixture.Machines.Count, Is.EqualTo(12), "twelve static machines on the 4 x 3 lattice");
                Assert.That(fixture.Machines.Select(m => m.RootDepth).Distinct().Count(), Is.GreaterThan(1), "rows lie at different depths (S3)");
                Assert.That(fixture.PoolSize, Is.EqualTo(4), "the depot lamp plus the Q7 pool");
                Assert.That(fixture.ChosenLampIds[0], Is.EqualTo(C1WholeWorldFixture.DepotLampId), "the depot lamp comes first");
                Assert.That(showcase.Lamps.ActiveCount, Is.EqualTo(4), "all lamps on (Running) in every variant");
                Assert.That(fixture.Machines.All(m => m.LampLevel == 1f), Is.True);
            }

            Application.logMessageReceived -= capture;
            Assert.That(counts[FloorVariant.BKeyOnly].lamp, Is.Zero, "B: no chunk reads the lamp loop");
            Assert.That(counts[FloorVariant.CNaiveLit].lamp, Is.EqualTo(counts[FloorVariant.CNaiveLit].chunks), "C: every chunk reads it");
            Assert.That(counts[FloorVariant.DChunkedLit].lamp, Is.GreaterThan(0).And.LessThanOrEqualTo(counts[FloorVariant.CNaiveLit].lamp));
            Assert.That(counts[FloorVariant.CNaiveLit].share, Is.GreaterThan(0.9f), "naive: the whole visible floor");
            Assert.That(counts[FloorVariant.DChunkedLit].share, Is.LessThanOrEqualTo(1f));
            Assert.That(lines.Count(l => l.Contains("variant switch")), Is.EqualTo(4), "one [F007C] line per variant switch");
            Assert.That(lines.Any(l => l.Contains("variant=DChunkedLit") && l.Contains("lampChunks=") && l.Contains("reachedShare=") && l.Contains("reachedPixelsApprox=") && l.Contains("floorRenderers=") && l.Contains("setpass=") && l.Contains("renderThreadMs=")), Is.True,
                "the line carries the lamp chunk count, the reached share (chunks and approximate pixels), the floor renderer count, SetPass and render thread time");
            Debug.Log("[F007C] fixture counts: " + string.Join("; ", counts.Select(c => c.Key + " lamp " + c.Value.lamp + "/" + c.Value.chunks + " share " + c.Value.share.ToString("0.00", CultureInfo.InvariantCulture))));

            showcase.SetFixtureVariant(FloorVariant.None);
            showcase.SelectDirection(0);
            Assert.That(showcase.FixtureActive, Is.False);
            Assert.That(showcase.Fixture.Chunks, Is.Empty, "leaving C removes the fixture floor");
            Assert.That(showcase.Fixture.Machines, Is.Empty);
            Assert.That(DevRenderPipelineSwitch.IsApplied, Is.False);
        }

        [UnityTest]
        public IEnumerator TheFixtureVariantsAreMeasuredOnTheWorkstation()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            const int w = 1080;
            const int h = 2410;
            showcase.SetViewport(w, h, 495f / 160f, new Rect(0, 0, w, h));
            var target = new RenderTexture(w, h, 24);
            showcase.WorldCamera.targetTexture = target;
            var results = new Dictionary<string, double>();
            var summary = new StringBuilder();
            foreach (var variant in new[] { FloorVariant.A2DUnlit, FloorVariant.BKeyOnly, FloorVariant.CNaiveLit, FloorVariant.DChunkedLit })
            {
                showcase.SetFixtureVariant(variant);
                showcase.SelectDirection(2);
                for (var i = 0; i < 30; i++)
                {
                    TimedRender(showcase.WorldCamera, target);
                    yield return null;
                }

                var samples = new List<double>();
                for (var i = 0; i < 120; i++)
                {
                    samples.Add(TimedRender(showcase.WorldCamera, target));
                    if (i % 20 == 0)
                    {
                        yield return null;
                    }
                }

                samples.Sort();
                var key = variant.ToString();
                results[key + ".meanMs"] = samples.Average();
                results[key + ".p50Ms"] = samples[samples.Count / 2];
                results[key + ".p95Ms"] = samples[(int)(samples.Count * 0.95)];
                results[key + ".lampChunks"] = showcase.Fixture.LampChunkCount;
                results[key + ".floorRenderers"] = showcase.Fixture.Chunks.Count;
                results[key + ".reachedShare"] = showcase.Fixture.ReachedShare;
                summary.Append(showcase.Fixture.StatusLine("measured")).Append('\n');
            }

            showcase.WorldCamera.targetTexture = null;
            target.Release();
            Object.DestroyImmediate(target);
            var builder = new StringBuilder("{\n");
            builder.Append("  \"host\": \"" + SystemInfo.graphicsDeviceName + " (" + SystemInfo.graphicsDeviceType + "), editor Play Mode, " + w + "x" + h + " target, synthetic whole-world fixture, workstation only\",\n");
            var keys = results.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
            for (var i = 0; i < keys.Length; i++)
            {
                builder.Append("  \"" + keys[i] + "\": " + results[keys[i]].ToString("0.####", CultureInfo.InvariantCulture) + (i < keys.Length - 1 ? ",\n" : "\n"));
            }

            builder.Append("}\n");
            Directory.CreateDirectory("test-results/t626");
            File.WriteAllText("test-results/t626/whole-world-fixture.json", builder.ToString());
            File.WriteAllText("test-results/t626/whole-world-fixture-lines.txt", summary.ToString());
            Debug.Log("[F007C] whole-world fixture measured: " + builder.ToString().Replace("\n", " "));
            Assert.That(results["DChunkedLit.meanMs"], Is.GreaterThan(0.0));
            Assert.That(results["DChunkedLit.lampChunks"], Is.LessThanOrEqualTo(results["CNaiveLit.lampChunks"]));
        }

        private static double TimedRender(Camera camera, RenderTexture target)
        {
            var watch = Stopwatch.StartNew();
            camera.Render();
            AsyncGPUReadback.Request(target, 0, 0, 1, 0, 1, 0, 1, GraphicsFormat.R8G8B8A8_UNorm, null).WaitForCompletion();
            watch.Stop();
            return watch.Elapsed.TotalMilliseconds;
        }
    }
}
