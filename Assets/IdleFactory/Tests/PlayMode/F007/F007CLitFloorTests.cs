#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// T626 (owner decision G2, brief C section 6): the lit floor of look C, designed in chunks, proven and measured on what the workstation can measure. The floor is a grid of chunk renderers under
    /// the Universal renderer with the dev pipeline; every chunk is lit by the dusk key and the cool ambient, and a chunk that one of the (at most four) lamps reaches also reads the lamp loop.
    /// <list type="bullet">
    /// <item><description><b>No seam, no drop:</b> the chunked floor and the naive floor (every chunk reads the lamp loop, the C1 spike's variant) render the same pixels, because a lamp beyond its range adds exactly
    /// zero; and the four-lamp pool is never cut by Forward's four-lights-per-object limit.</description></item>
    /// <item><description><b>Cost (Windows, editor, D3D12, synchronised render time of a phone-height frame at 2x, not the Pixel):</b> unlit floor, key-only floor, naive lit floor, chunked lit floor, over a screen-filling floor of two layers
    /// (the W005-L baseline measured 1.65 layers per screen pixel). The result is written to <c>test-results/t626/lit-floor-cost.json</c> and logged; the report <c>C-first-machine.md</c> quotes it.
    /// The deterministic proxy for the phone is the share of floor pixels that run the lamp loop: all of them for the naive floor, the lamp-reached chunks only for the chunked floor.</description></item>
    /// </list>
    /// No <c>WaitForEndOfFrame</c> (C-spike F7).
    /// </summary>
    public sealed class F007CLitFloorTests
    {
        private const string PipelinePath = "Assets/IdleFactory/DevTools/Rendering/F007C_UniversalURP.asset";
        private const string KeyMaterialPath = "Assets/IdleFactory/Art/F007/Production/C/Rendering/F007CFloorKey.mat";
        private const string LampMaterialPath = "Assets/IdleFactory/Art/F007/Production/C/Rendering/F007CFloorLamps.mat";
        private const string UnlitMaterialPath = "Assets/IdleFactory/Art/F007/Production/C/Rendering/F007CSpriteUnlit.mat";
        private const float ChunkWidth = 5.8333335f;
        private const float ChunkHeight = 4.5f;
        private const float Range = 3.2f;

        private RenderPipelineAsset previousPipeline;
        private AmbientMode previousAmbientMode;
        private Color previousAmbient;
        private GameObject root;
        private Camera camera;
        private RenderTexture target;
        private Material keyMaterial;
        private Material lampMaterial;
        private Material unlitMaterial;
        private readonly List<SpriteRenderer> chunks = new List<SpriteRenderer>();
        private readonly List<Rect> rects = new List<Rect>();
        private readonly List<Light> lamps = new List<Light>();
        private Texture2D texture;
        private Sprite sprite;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            chunks.Clear();
            rects.Clear();
            lamps.Clear();
            var pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelinePath);
            keyMaterial = AssetDatabase.LoadAssetAtPath<Material>(KeyMaterialPath);
            lampMaterial = AssetDatabase.LoadAssetAtPath<Material>(LampMaterialPath);
            unlitMaterial = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);
            Assert.That(pipeline != null && keyMaterial != null && lampMaterial != null && unlitMaterial != null, Is.True);
            previousPipeline = QualitySettings.renderPipeline;
            previousAmbientMode = RenderSettings.ambientMode;
            previousAmbient = RenderSettings.ambientLight;
            QualitySettings.renderPipeline = pipeline;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.20f, 0.23f, 0.30f);
            root = new GameObject("F007C lit floor");

            var keyObject = new GameObject("Key light");
            keyObject.transform.SetParent(root.transform, false);
            var key = keyObject.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = DuskKeyLight.Colour;
            key.intensity = 1f;
            key.shadows = LightShadows.None;
            keyObject.transform.rotation = DuskKeyLight.LightRotation();

            // Four warm lamps (the pool), spread over a few chunks around the middle of the floor.
            var positions = new[] { new Vector2(-2.4f, 1.5f), new Vector2(2.6f, 2.0f), new Vector2(-1.5f, -2.5f), new Vector2(3.0f, -2.0f) };
            for (var i = 0; i < 4; i++)
            {
                var lampObject = new GameObject("Lamp " + i);
                lampObject.transform.SetParent(root.transform, false);
                lampObject.transform.position = new Vector3(positions[i].x, positions[i].y, -MeshMachineView.LampHover);
                var lamp = lampObject.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.color = Color.HSVToRGB(LampPool.WarmHueDegrees / 360f, 0.55f, 1f);
                lamp.intensity = 1.2f;
                lamp.range = Range;
                lamp.shadows = LightShadows.None;
                lamps.Add(lamp);
            }

            var cameraObject = new GameObject("Camera");
            cameraObject.transform.SetParent(root.transform, false);
            camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 12f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.09f, 0.11f, 0.14f, 1f);
            camera.allowMSAA = false;
            camera.allowHDR = false;
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            target = new RenderTexture(2160, 4800, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = target;

            texture = new Texture2D(8, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = Enumerable.Repeat(new Color32(54, 62, 80, 255), 64).ToArray();
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            sprite = Sprite.Create(texture, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8f / ChunkWidth);
            // Chunks cover the 21.6 x 24 world units of the view, in two layers (a base layer and a deck layer, the W005-L two-layer floor).
            foreach (var layer in new[] { "WorldBase", "WorldDeck" })
            {
                for (var row = -3; row <= 3; row++)
                {
                    for (var column = -3; column <= 3; column++)
                    {
                        var chunkObject = new GameObject("chunk " + layer + column + "," + row);
                        chunkObject.transform.SetParent(root.transform, false);
                        chunkObject.transform.position = new Vector3(column * ChunkWidth, row * ChunkHeight, 0f);
                        chunkObject.transform.localScale = new Vector3(1f, ChunkHeight / ChunkWidth, 1f);
                        var renderer = chunkObject.AddComponent<SpriteRenderer>();
                        renderer.sprite = sprite;
                        renderer.sortingLayerName = layer;
                        renderer.sharedMaterial = keyMaterial;
                        chunks.Add(renderer);
                        rects.Add(new Rect(column * ChunkWidth - ChunkWidth / 2f, row * ChunkHeight - ChunkHeight / 2f, ChunkWidth, ChunkHeight));
                    }
                }
            }

            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            camera.targetTexture = null;
            target.Release();
            Object.Destroy(target);
            Object.Destroy(sprite);
            Object.Destroy(texture);
            Object.Destroy(root);
            yield return null;
            QualitySettings.renderPipeline = previousPipeline;
            RenderSettings.ambientMode = previousAmbientMode;
            RenderSettings.ambientLight = previousAmbient;
        }

        private void Assign(Func<int, Material> pick)
        {
            for (var i = 0; i < chunks.Count; i++)
            {
                chunks[i].sharedMaterial = pick(i);
            }
        }

        private static Material Unlit(Material m) => m;

        private int[] LampMasks()
        {
            var positions = lamps.Select(l => (Vector2)l.transform.position).ToList();
            var levels = lamps.Select(l => 1f).ToList();
            return rects.Select(r => LitFloorChunkPlan.LampMask(r, positions, levels, MeshMachineView.LampHover, Range)).ToArray();
        }

        private Color32[] Read()
        {
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var read = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            RenderTexture.active = previous;
            var pixels = read.GetPixels32();
            Object.DestroyImmediate(read);
            return pixels;
        }

        // One synchronised render: the camera renders the floor into the 2160 x 4800 target and a 1 pixel readback waits for the GPU to finish.
        private double TimedRender()
        {
            var watch = Stopwatch.StartNew();
            camera.Render();
            var request = AsyncGPUReadback.Request(target, 0, 0, 1, 0, 1, 0, 1, GraphicsFormat.R8G8B8A8_UNorm, null);
            request.WaitForCompletion();
            watch.Stop();
            return watch.Elapsed.TotalMilliseconds;
        }

        private IEnumerator Measure(string name, Dictionary<string, double> results)
        {
            for (var i = 0; i < 40; i++)
            {
                TimedRender();
                yield return null;
            }

            var samples = new List<double>();
            for (var i = 0; i < 150; i++)
            {
                samples.Add(TimedRender());
                if (i % 25 == 0)
                {
                    yield return null;
                }
            }

            samples.Sort();
            results[name + ".meanMs"] = samples.Average();
            results[name + ".p50Ms"] = samples[samples.Count / 2];
            results[name + ".p95Ms"] = samples[(int)(samples.Count * 0.95)];
        }

        [UnityTest]
        public IEnumerator TheChunkedFloorRendersTheSamePixelsAsTheNaiveFloorSoThereIsNoSeamAndNoLampIsDropped()
        {
            var masks = LampMasks();
            Assert.That(masks.Max(LitFloorChunkPlan.LampCount), Is.LessThanOrEqualTo(4), "no chunk can see more than the four pool lamps: Forward's per-object limit never drops one");
            Assert.That(masks.Count(m => m != 0), Is.GreaterThan(0), "some chunks are reached");
            Assert.That(masks.Count(m => m == 0), Is.GreaterThan(masks.Count(m => m != 0)), "most of the floor is the cheap variant");

            Assign(i => lampMaterial);
            camera.Render();
            yield return null;
            var naive = Read();
            Assign(i => masks[i] != 0 ? lampMaterial : keyMaterial);
            camera.Render();
            yield return null;
            var chunked = Read();
            Assign(i => keyMaterial);
            camera.Render();
            yield return null;
            var keyOnly = Read();
            Assign(i => unlitMaterial);
            camera.Render();
            yield return null;
            var unlit = Read();

            var different = 0;
            var maxDelta = 0;
            for (var i = 0; i < naive.Length; i++)
            {
                var d = Mathf.Max(Mathf.Abs(naive[i].r - chunked[i].r), Mathf.Abs(naive[i].g - chunked[i].g), Mathf.Abs(naive[i].b - chunked[i].b));
                if (d > 0)
                {
                    different++;
                    maxDelta = Mathf.Max(maxDelta, d);
                }
            }

            Debug.Log("[F007C] chunked vs naive: " + different + " pixels differ, max channel delta " + maxDelta);
            Assert.That(maxDelta, Is.LessThanOrEqualTo(1), "chunked equals naive within one 8-bit level: a lamp beyond its range adds zero, so the variant switch at a chunk edge shows no seam");

            // Control: the lamps do light the floor (naive differs from key-only), the key and ambient do change the art (key-only differs from unlit).
            var lampPixels = 0;
            var keyPixels = 0;
            for (var i = 0; i < naive.Length; i += 11)
            {
                lampPixels += naive[i].r > keyOnly[i].r + 2 ? 1 : 0;
                keyPixels += !keyOnly[i].Equals(unlit[i]) ? 1 : 0;
            }

            Assert.That(lampPixels, Is.GreaterThan(500), "control: the warm lamps raise the floor next to them");
            Assert.That(keyPixels, Is.GreaterThan(naive.Length / 11 / 2), "control: the lit floor is not the art value any more (key and ambient multiply it)");
        }

        [UnityTest]
        public IEnumerator TheLitFloorShaderIsSrpBatcherCompatibleOnceItHasRendered()
        {
            Assign(i => lampMaterial);
            camera.Render();
            yield return null;
            Assign(i => keyMaterial);
            camera.Render();
            yield return null;
            var method = typeof(ShaderUtil).GetMethod("GetSRPBatcherCompatibilityCode", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (method == null)
            {
                Assert.Inconclusive("ShaderUtil.GetSRPBatcherCompatibilityCode is not available in this editor");
                yield break;
            }

            var shader = lampMaterial.shader;
            Assert.That(ShaderUtil.ShaderHasError(shader), Is.False);
            Assert.That((int)method.Invoke(null, new object[] { shader, 0 }), Is.EqualTo(0), "SRP Batcher compatibility code (0 is compatible)");
        }

        [UnityTest]
        public IEnumerator TheLitFloorCostIsMeasuredOnTheWorkstationAgainstTheUnlitFloor()
        {
            var masks = LampMasks();
            var results = new Dictionary<string, double>();
            var lampChunks = masks.Count(m => m != 0);
            var layers = 2;
            var visibleArea = 21.6 * 24.0;
            var chunkArea = ChunkWidth * ChunkHeight;
            // The share of floor pixels that run the lamp loop: the deterministic proxy of the extra cost on any GPU.
            results["floor.layersPerScreenPixel"] = layers;
            results["floor.chunks"] = chunks.Count;
            results["floor.lampChunks"] = lampChunks;
            results["floor.lampLoopShareNaive"] = 1.0;
            results["floor.lampLoopShareChunked"] = lampChunks / (double)chunks.Count;
            results["floor.visibleWorldUnits2"] = visibleArea;
            results["floor.chunkWorldUnits2"] = chunkArea;

            Assign(i => unlitMaterial);
            yield return Measure("unlit", results);
            Assign(i => keyMaterial);
            yield return Measure("keyOnly", results);
            Assign(i => lampMaterial);
            yield return Measure("naiveLit", results);
            Assign(i => masks[i] != 0 ? lampMaterial : keyMaterial);
            yield return Measure("chunkedLit", results);

            // The chunk grid is CPU-bound on this workstation (about 100 draws, a fast GPU), so it cannot show the fill cost. The second measurement stacks full-screen layers (40 per pixel, alpha blended, no depth write)
            // so that the GPU fill dominates, and compares the three shaders per layer. The chunked cost is then an estimate: key-only plus the lamp-reached share of the extra cost of the lamp loop.
            foreach (var chunk in chunks)
            {
                chunk.gameObject.SetActive(false);
            }

            const int overdrawLayers = 40;
            var layerRenderers = new List<SpriteRenderer>();
            for (var i = 0; i < overdrawLayers; i++)
            {
                var layerObject = new GameObject("overdraw layer " + i);
                layerObject.transform.SetParent(root.transform, false);
                layerObject.transform.localScale = new Vector3(28f / ChunkWidth, 28f / ChunkWidth, 1f);
                var renderer = layerObject.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingLayerName = "WorldBase";
                renderer.sortingOrder = i;
                renderer.sharedMaterial = unlitMaterial;
                layerRenderers.Add(renderer);
            }

            foreach (var (name, material) in new[] { ("overdrawUnlit", unlitMaterial), ("overdrawKeyOnly", keyMaterial), ("overdrawLit", lampMaterial) })
            {
                foreach (var renderer in layerRenderers)
                {
                    renderer.sharedMaterial = material;
                }

                yield return Measure(name, results);
            }

            foreach (var renderer in layerRenderers)
            {
                Object.Destroy(renderer.gameObject);
            }

            results["overdraw.layersPerPixel"] = overdrawLayers;
            results["overdraw.keyOnlyOverUnlit"] = results["overdrawKeyOnly.meanMs"] / results["overdrawUnlit.meanMs"];
            results["overdraw.litOverUnlit"] = results["overdrawLit.meanMs"] / results["overdrawUnlit.meanMs"];
            results["overdraw.litOverKeyOnly"] = results["overdrawLit.meanMs"] / results["overdrawKeyOnly.meanMs"];
            var lampExtra = Math.Max(0.0, results["overdrawLit.meanMs"] - results["overdrawKeyOnly.meanMs"]);
            results["overdraw.estimatedChunkedMs"] = results["overdrawKeyOnly.meanMs"] + results["floor.lampLoopShareChunked"] * lampExtra;
            results["overdraw.estimatedChunkedOverNaive"] = results["overdraw.estimatedChunkedMs"] / results["overdrawLit.meanMs"];

            results["ratio.naiveOverUnlit"] = results["naiveLit.meanMs"] / results["unlit.meanMs"];
            results["ratio.chunkedOverUnlit"] = results["chunkedLit.meanMs"] / results["unlit.meanMs"];
            results["ratio.keyOnlyOverUnlit"] = results["keyOnly.meanMs"] / results["unlit.meanMs"];
            results["extra.naiveMs"] = results["naiveLit.meanMs"] - results["unlit.meanMs"];
            results["extra.chunkedMs"] = results["chunkedLit.meanMs"] - results["unlit.meanMs"];
            results["extra.keyOnlyMs"] = results["keyOnly.meanMs"] - results["unlit.meanMs"];

            var builder = new StringBuilder("{\n");
            builder.Append("  \"host\": \"" + SystemInfo.graphicsDeviceName + " (" + SystemInfo.graphicsDeviceType + "), editor Play Mode, " + target.width + "x" + target.height + " target\",\n");
            builder.Append("  \"note\": \"synchronised camera render of a screen-filling two-layer floor; not the Pixel; the ratios and the lamp-loop share are what transfers\",\n");
            var keys = results.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
            for (var i = 0; i < keys.Length; i++)
            {
                builder.Append("  \"" + keys[i] + "\": " + results[keys[i]].ToString("0.####", CultureInfo.InvariantCulture) + (i < keys.Length - 1 ? ",\n" : "\n"));
            }

            builder.Append("}\n");
            Directory.CreateDirectory("test-results/t626");
            File.WriteAllText("test-results/t626/lit-floor-cost.json", builder.ToString());
            Debug.Log("[F007C] lit floor cost: " + builder.ToString().Replace("\n", " "));

            Assert.That(results["floor.lampLoopShareChunked"], Is.LessThan(0.25), "the chunked floor runs the lamp loop on less than a quarter of the floor");
            Assert.That(results["unlit.meanMs"], Is.GreaterThan(0.0));
            Assert.That(results["chunkedLit.meanMs"], Is.LessThan(results["naiveLit.meanMs"] * 1.10), "the chunked floor is not slower than the naive one (within measurement noise)");
        }
    }
}
#endif
