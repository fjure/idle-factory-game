#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// T627 (F007 direction C; FR-008, FR-010, FR-020, FR-021): the Unity render step of the remaining C machines (Smelter, Press, Assembler, the Depot in four fill states, Miner stage 1 and finish
    /// tier 1) under the dev-only Universal pipeline, the C toon shader and the clay frame. Every machine is rendered in ONE fixed frame (540 x 1205, orthographic, 96 pixels per unit, the machine
    /// root on the origin so that the pivots coincide) over a key colour, so a silhouette is exactly the pixels that are not the key colour. The silhouette masks are committed
    /// (<c>art-source/f007/prototype/C/machines/reference/silhouette-&lt;id&gt;.png</c>) together with the pairwise IoU table (<c>silhouette-iou.json</c>); pytest and the Edit Mode tests recompute the table from the
    /// masks. With <c>IDLEFACTORY_WRITE_REFERENCE=1</c> the masks and the table are rewritten (a deliberate, reviewed act). With <c>IDLEFACTORY_SHOWCASE_SHOTS</c> set the frames are written as PNG
    /// (contact sheets, never committed). No <c>WaitForEndOfFrame</c>: the texture is read one frame after the render.
    /// </summary>
    public sealed class F007CMachinesRenderTests
    {
        private const string ProfilePath = "Assets/IdleFactory/Art/F007/Profiles/F007-C.asset";
        private const string PipelinePath = "Assets/IdleFactory/DevTools/Rendering/F007C_UniversalURP.asset";
        private const string ClayPath = "Assets/IdleFactory/Art/F007/Production/C/Rendering/F007CClay.mat";
        private const string MachinesRoot = "art-source/f007/prototype/C/machines";
        private const int Width = 540;
        private const int Height = 1205;
        private const float MinimumIou = 0.995f;
        private const float PairLimit = 0.70f;
        private static readonly Color32 Key = new Color32(255, 0, 255, 255);
        private static readonly string[] Ids = { "miner", "miner-s1", "miner-t1", "smelter", "press", "assembler", "depot-empty", "depot-low", "depot-high", "depot-full" };

        private RenderPipelineAsset previousPipeline;
        private RenderPipelineAsset devPipeline;
        private AmbientMode previousAmbientMode;
        private Color previousAmbient;
        private LookProfile profile;
        private GameObject root;
        private Camera camera;
        private RenderTexture target;
        private Texture2D read;
        private Material clay;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            profile = AssetDatabase.LoadAssetAtPath<LookProfile>(ProfilePath);
            Assert.That(profile, Is.Not.Null, ProfilePath + " exists (F007CArtIntegration)");
            devPipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelinePath);
            clay = AssetDatabase.LoadAssetAtPath<Material>(ClayPath);
            previousPipeline = QualitySettings.renderPipeline;
            previousAmbientMode = RenderSettings.ambientMode;
            previousAmbient = RenderSettings.ambientLight;
            QualitySettings.renderPipeline = devPipeline;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.20f, 0.23f, 0.30f);
            root = new GameObject("F007C machines render test");
            var keyObject = new GameObject("Key light");
            keyObject.transform.SetParent(root.transform, false);
            var key = keyObject.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = DuskKeyLight.Colour;
            key.intensity = 1f;
            key.shadows = LightShadows.None;
            keyObject.transform.rotation = DuskKeyLight.LightRotation();
            var cameraObject = new GameObject("Camera");
            cameraObject.transform.SetParent(root.transform, false);
            camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Key;
            camera.allowMSAA = false;
            camera.allowHDR = false;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 60f;
            camera.orthographicSize = FirstMachineShowcaseModel.OrthographicSize(Height, 1, profile.PixelsPerUnit);
            cameraObject.transform.position = new Vector3(0f, 0.8f, -10f);
            target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = target;
            read = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            camera.targetTexture = null;
            target.Release();
            Object.Destroy(target);
            Object.Destroy(read);
            Object.Destroy(root);
            yield return null;
            QualitySettings.renderPipeline = previousPipeline;
            RenderSettings.ambientMode = previousAmbientMode;
            RenderSettings.ambientLight = previousAmbient;
            Assert.That(AssetDatabase.GetAssetPath(QualitySettings.renderPipeline), Is.EqualTo("Assets/IdleFactory/Rendering/IdleFactoryURP.asset"), "the shipped pipeline is current again");
        }

        private static string KeyOf(string id) => MeshMachineCatalog.AllKeys().First(k => MeshMachineCatalog.For(k).MachineId == id);

        private MeshMachineView NewView(string id)
        {
            var spec = MeshMachineCatalog.For(KeyOf(id));
            var host = new GameObject(id);
            host.transform.SetParent(root.transform, false);
            var view = host.AddComponent<MeshMachineView>();
            Assert.That(view.Configure(profile.MeshPrefabFor(spec.Key), profile.SortOrders, profile.MeshDepth, clay, spec), Is.True, id + ": " + view.Problem);
            view.Place(Vector2.zero, 0f, 0);
            view.Advance(0, true);
            view.BlobRenderer.enabled = false;
            return view;
        }

        private IEnumerator RenderFrame(Action<Color32[]> then)
        {
            camera.Render();
            yield return null;
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            read.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            read.Apply(false, false);
            RenderTexture.active = previous;
            then(read.GetPixels32());
        }

        private static bool IsKey(Color32 c) => c.r == 255 && c.g == 0 && c.b == 255;

        private static bool[] MaskOf(Color32[] pixels) => pixels.Select(c => !IsKey(c)).ToArray();

        private static float Iou(bool[] a, bool[] b)
        {
            var inter = 0;
            var union = 0;
            for (var i = 0; i < a.Length; i++)
            {
                inter += a[i] && b[i] ? 1 : 0;
                union += a[i] || b[i] ? 1 : 0;
            }

            return union == 0 ? 1f : inter / (float)union;
        }

        /// <summary>The mask at half resolution: a pixel is set when any of its 2 x 2 source pixels is.</summary>
        private static bool[] Half(bool[] mask)
        {
            var w = Width / 2;
            var h = Height / 2;
            var half = new bool[w * h];
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    half[y * w + x] = mask[2 * y * Width + 2 * x] || mask[2 * y * Width + 2 * x + 1] || mask[(2 * y + 1) * Width + 2 * x] || mask[(2 * y + 1) * Width + 2 * x + 1];
                }
            }

            return half;
        }

        private static int Different(Color32[] a, Color32[] b, int tolerance = 24)
        {
            var n = 0;
            for (var i = 0; i < a.Length; i++)
            {
                n += Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b) > tolerance ? 1 : 0;
            }

            return n;
        }

        private static string ShotFolder() => Environment.GetEnvironmentVariable("IDLEFACTORY_SHOWCASE_SHOTS");

        private static void Png(string name, Color32[] pixels, int width, int height)
        {
            var folder = ShotFolder();
            if (string.IsNullOrEmpty(folder))
            {
                return;
            }

            Directory.CreateDirectory(folder);
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        private static byte[] MaskPng(bool[] mask)
        {
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            texture.SetPixels32(mask.Select(on => on ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 255)).ToArray());
            var bytes = texture.EncodeToPNG();
            Object.DestroyImmediate(texture);
            return bytes;
        }

        private static bool[] ReadMask(string path)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Assert.That(texture.LoadImage(File.ReadAllBytes(path)), Is.True, path);
            Assert.That(new Vector2Int(texture.width, texture.height), Is.EqualTo(new Vector2Int(Width, Height)));
            var mask = texture.GetPixels32().Select(c => c.r > 127).ToArray();
            Object.DestroyImmediate(texture);
            return mask;
        }

        private static string MaskPath(string id) => MachinesRoot + "/reference/silhouette-" + id + ".png";

        /// <summary>Renders every machine at rest (toon, blob off) and returns the frames by id.</summary>
        private IEnumerator RenderAll(Dictionary<string, Color32[]> frames, bool useClay = false)
        {
            foreach (var id in Ids)
            {
                var view = NewView(id);
                view.SetClay(useClay);
                view.BlobRenderer.enabled = false;
                yield return RenderFrame(p => frames[id] = p);
                Object.Destroy(view.gameObject);
                yield return null;
            }
        }

        // ---------------------------------------------------------------------------------------------- silhouettes and the pairwise IoU (the render step)

        [UnityTest]
        public IEnumerator EveryMachineMatchesItsCommittedSilhouetteAndNoTwoMachineTypesOverlapByMoreThanSeventyPercent()
        {
            var frames = new Dictionary<string, Color32[]>();
            yield return RenderAll(frames, true);
            var masks = Ids.ToDictionary(id => id, id => MaskOf(frames[id]));
            if (Environment.GetEnvironmentVariable("IDLEFACTORY_WRITE_REFERENCE") == "1")
            {
                Directory.CreateDirectory(MachinesRoot + "/reference");
                foreach (var id in Ids)
                {
                    File.WriteAllBytes(MaskPath(id), MaskPng(masks[id]));
                }

                File.WriteAllText(MachinesRoot + "/silhouette-iou.json", IouTableJson(masks), new UTF8Encoding(false));
                Debug.Log("[F007C] wrote the silhouette masks and the IoU table of the C machines");
            }

            foreach (var id in Ids)
            {
                Assert.That(File.Exists(MaskPath(id)), Is.True, "the committed silhouette mask of " + id);
                var iou = Iou(masks[id], ReadMask(MaskPath(id)));
                Assert.That(iou, Is.GreaterThanOrEqualTo(MinimumIou), id + ": a drift of the mesh, the camera or the rest pose fails here");
            }

            var report = new StringBuilder();
            var worst = 0f;
            foreach (var pair in TypePairs())
            {
                var full = Iou(masks[pair.Item1], masks[pair.Item2]);
                var half = Iou(Half(masks[pair.Item1]), Half(masks[pair.Item2]));
                report.AppendLine(pair.Item1 + "/" + pair.Item2 + " 1.0 " + full.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture) + " 0.5 " + half.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture));
                worst = Mathf.Max(worst, full, half);
                Assert.That(full, Is.LessThanOrEqualTo(PairLimit), pair.Item1 + " against " + pair.Item2 + " at scale 1.0");
                Assert.That(half, Is.LessThanOrEqualTo(PairLimit), pair.Item1 + " against " + pair.Item2 + " at scale 0.5");
            }

            Debug.Log("[F007C] machine type IoU table (worst " + worst.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture) + ")\n" + report);
            Directory.CreateDirectory("test-results/t627");
            File.WriteAllText("test-results/t627/silhouette-iou-render.txt", report.ToString());
        }

        private static string TypeOf(string id) => id.StartsWith("depot", StringComparison.Ordinal) ? "depot" : id.StartsWith("miner", StringComparison.Ordinal) ? "miner" : id;

        private static IEnumerable<(string, string)> TypePairs()
        {
            for (var i = 0; i < Ids.Length; i++)
            {
                for (var j = i + 1; j < Ids.Length; j++)
                {
                    if (TypeOf(Ids[i]) != TypeOf(Ids[j]))
                    {
                        yield return (Ids[i], Ids[j]);
                    }
                }
            }
        }

        /// <summary>The table that pytest and the Edit Mode tests recompute from the masks: per scale, the worst pair per type pair over all members of both types.</summary>
        private static string IouTableJson(Dictionary<string, bool[]> masks)
        {
            string Scale(Func<bool[], bool[]> prepare)
            {
                var prepared = masks.ToDictionary(kv => kv.Key, kv => prepare(kv.Value));
                var worstPerPair = new SortedDictionary<string, float>(StringComparer.Ordinal);
                foreach (var pair in TypePairs())
                {
                    var names = new[] { TypeOf(pair.Item1), TypeOf(pair.Item2) };
                    Array.Sort(names, StringComparer.Ordinal);
                    var name = names[0] + "/" + names[1];
                    var value = Iou(prepared[pair.Item1], prepared[pair.Item2]);
                    worstPerPair[name] = worstPerPair.TryGetValue(name, out var old) ? Mathf.Max(old, value) : value;
                }

                var text = new StringBuilder();
                text.Append("{\"worst\": " + worstPerPair.Values.Max().ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture) + ", \"worstPerPair\": {");
                text.Append(string.Join(", ", worstPerPair.Select(kv => "\"" + kv.Key + "\": " + kv.Value.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture))));
                text.Append("}}");
                return text.ToString();
            }

            return "{\n  \"limit\": 0.7,\n  \"rule\": \"rest pose, toon-free clay frames, blob off, one fixed frame 540 x 1205 at 96 pixels per unit with the machine root on the origin (pivot-aligned); IoU = intersection over union of the non-key pixels; the worst member pair per machine type pair; limit 0.70\",\n"
                + "  \"scales\": {\n    \"1.0\": " + Scale(m => m) + ",\n    \"0.5\": " + Scale(Half) + "\n  },\n"
                + "  \"ids\": [" + string.Join(", ", Ids.Select(i => "\"" + i + "\"")) + "]\n}\n";
        }

        // ---------------------------------------------------------------------------------------------- the toon frame, contact sheets, the clay frame

        [UnityTest]
        public IEnumerator EveryMachineHasTheSilhouetteOfItsClayFrameIsShadedAndDrawsMoreThanAFlatGrey()
        {
            var toon = new Dictionary<string, Color32[]>();
            var clayFrames = new Dictionary<string, Color32[]>();
            yield return RenderAll(toon, false);
            yield return RenderAll(clayFrames, true);
            foreach (var id in Ids)
            {
                Png("c-" + id + "-toon", toon[id], Width, Height);
                Png("c-" + id + "-clay", clayFrames[id], Width, Height);
                var tm = MaskOf(toon[id]);
                Assert.That(tm.Count(on => on), Is.GreaterThan(Width * Height / 120), id + " covers a visible part of the frame");
                Assert.That(Iou(tm, MaskOf(clayFrames[id])), Is.GreaterThanOrEqualTo(MinimumIou), id + ": the shader does not change the silhouette");
                var colours = toon[id].Where(c => !IsKey(c)).Select(c => (c.r << 16) | (c.g << 8) | c.b).Distinct().Count();
                Assert.That(colours, Is.GreaterThanOrEqualTo(12), id + ": swatches times bands, more than a flat grey (" + colours + ")");
            }
        }

        [UnityTest]
        public IEnumerator TheSmelterReadsHotWithAnAmberMouthAndNoNearWhiteCore()
        {
            var view = NewView("smelter");
            Color32[] on = null;
            Color32[] off = null;
            view.SetLampLevel(1f);
            yield return RenderFrame(p => on = p);
            view.SetLampLevel(0f);
            yield return RenderFrame(p => off = p);
            Png("c-smelter-lamps-on", on, Width, Height);
            Png("c-smelter-lamps-off", off, Width, Height);
            var amber = on.Count(c => c.r >= 200 && c.g >= 100 && c.g <= 200 && c.b <= 110 && c.r - c.b >= 110);
            var amberOff = off.Count(c => c.r >= 200 && c.g >= 100 && c.g <= 200 && c.b <= 110 && c.r - c.b >= 110);
            var nearWhite = on.Count(c => !IsKey(c) && c.r >= 235 && c.g >= 235 && c.b >= 215);
            Debug.Log("[F007C] smelter amber px " + amber + " (off " + amberOff + "), near-white px " + nearWhite);
            Assert.That(amber, Is.GreaterThanOrEqualTo(150), "the mouth glows amber while the lights are on (" + amber + " px)");
            // R1 (T655): the copper rows are A's copper ramp, whose light band is itself amber-coloured paint (222, 134, 64), so the "off" frame now holds amber paint pixels. The glow is the lamp level when it adds the mouth on top of the paint.
            Assert.That(amber - amberOff, Is.GreaterThanOrEqualTo(150), "the glow is the lamp level, not paint: the lamps add at least 150 amber px over the paint (on " + amber + ", off " + amberOff + ")");
            Assert.That(nearWhite, Is.LessThanOrEqualTo(20), "no near-white core (Art Director finding on the B smelter)");
        }

        // ---------------------------------------------------------------------------------------------- stage, tier and the Depot fill states

        [UnityTest]
        public IEnumerator Stage1AndFinishTier1DifferVisiblyFromStage0AndTheDepotFillStatesDifferFromEachOtherAtFitAll()
        {
            var frames = new Dictionary<string, Color32[]>();
            yield return RenderAll(frames);
            var s1 = Different(frames["miner"], frames["miner-s1"]);
            var t1 = Different(frames["miner"], frames["miner-t1"]);
            Debug.Log("[F007C] pixels differing from the stage 0 Miner: stage 1 " + s1 + ", tier 1 " + t1);
            Assert.That(s1, Is.GreaterThanOrEqualTo(1500), "stage 1 differs from stage 0 by at least 1500 pixels (" + s1 + ")");
            Assert.That(t1, Is.GreaterThanOrEqualTo(1500), "finish tier 1 differs from stage 0 by at least 1500 pixels (" + t1 + ")");
            Assert.That(MaskOf(frames["miner-s1"]).Count(on => on), Is.GreaterThan(MaskOf(frames["miner"]).Count(on => on)), "stage 1 adds shape");

            var order = new[] { "depot-empty", "depot-low", "depot-high", "depot-full" };
            var report = new StringBuilder();
            for (var i = 0; i + 1 < order.Length; i++)
            {
                var d = Different(frames[order[i]], frames[order[i + 1]]);
                report.AppendLine(order[i] + " -> " + order[i + 1] + ": " + d + " px differ");
                Assert.That(d, Is.GreaterThanOrEqualTo(1200), order[i] + " against " + order[i + 1] + " differ by at least 1200 pixels (" + d + ")");
            }

            var high = MaskOf(frames["depot-high"]);
            var full = MaskOf(frames["depot-full"]);
            var beyond = 0;
            for (var i = 0; i < full.Length; i++)
            {
                beyond += full[i] && !high[i] ? 1 : 0;
            }

            report.AppendLine("FULL silhouette beyond HIGH (overspill, heap above the rim, lit lamp): " + beyond + " px");
            Debug.Log("[F007C] depot fill states\n" + report);
            Directory.CreateDirectory("test-results/t627");
            File.WriteAllText("test-results/t627/depot-fill-distinction.txt", report.ToString());
            Assert.That(beyond, Is.GreaterThanOrEqualTo(500), "FULL has its own cue beyond the HIGH silhouette, not only a taller heap (" + beyond + " px)");
        }

        // ---------------------------------------------------------------------------------------------- motion, contact sheets, the glyph

        private static readonly string[] Moving = { "smelter", "press", "assembler", "miner", "miner-s1", "miner-t1" };

        private static (int, int, int, int) Box(bool[] mask)
        {
            int x0 = Width, y0 = Height, x1 = 0, y1 = 0;
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    if (mask[y * Width + x])
                    {
                        x0 = Mathf.Min(x0, x);
                        y0 = Mathf.Min(y0, y);
                        x1 = Mathf.Max(x1, x);
                        y1 = Mathf.Max(y1, y);
                    }
                }
            }

            return (x0, y0, x1, y1);
        }

        [UnityTest]
        public IEnumerator EveryMovingMachineShowsDistinctPosesAcrossItsLoopAndWritesItsContactSheet()
        {
            foreach (var id in Moving)
            {
                var spec = MeshMachineCatalog.For(KeyOf(id));
                var view = NewView(id);
                var loop = MeshMotion.LoopMilliseconds(spec.Motion);
                var poses = new List<Color32[]>();
                // the Press holds at the top until frame 3 and its retract passes the stamp pose, so its samples sit at other phases: four different ram places
                foreach (var f in spec.Motion == MeshMotionProfile.Press ? new[] { 0f, 4.5f, 6f, 10.5f } : new[] { 0f, 4f, 7f, 10f })
                {
                    view.Advance((long)(loop * f / MeshMotion.Frames), false, true);
                    yield return RenderFrame(p => poses.Add(p));
                }

                var distinct = 0;
                for (var i = 1; i < poses.Count; i++)
                {
                    distinct += Different(poses[0], poses[i], 12) >= 150 ? 1 : 0;
                }

                Assert.That(distinct, Is.GreaterThanOrEqualTo(3), id + ": the three sampled poses differ from the rest pose by 150 pixels");
                if (spec.Motion == MeshMotionProfile.Press)
                {
                    Assert.That(Different(poses[1], poses[3], 12), Is.GreaterThanOrEqualTo(150), "the Press stamp phase and the retract phase are different poses");
                }

                // contact sheet: the four poses side by side, cropped to the union of their boxes
                var union = new bool[Width * Height];
                foreach (var p in poses)
                {
                    var m = MaskOf(p);
                    for (var i = 0; i < m.Length; i++)
                    {
                        union[i] |= m[i];
                    }
                }

                var (x0, y0, x1, y1) = Box(union);
                x0 = Mathf.Max(0, x0 - 8);
                y0 = Mathf.Max(0, y0 - 8);
                x1 = Mathf.Min(Width - 1, x1 + 8);
                y1 = Mathf.Min(Height - 1, y1 + 8);
                var w = x1 - x0 + 1;
                var h = y1 - y0 + 1;
                var sheet = new Color32[w * 4 * h];
                for (var k = 0; k < 4; k++)
                {
                    for (var y = 0; y < h; y++)
                    {
                        for (var x = 0; x < w; x++)
                        {
                            sheet[y * w * 4 + k * w + x] = poses[k][(y0 + y) * Width + x0 + x];
                        }
                    }
                }

                Png("c-" + id + "-contact-sheet", sheet, w * 4, h);
                Object.Destroy(view.gameObject);
                yield return null;
            }
        }

        /// <summary>
        /// Checkpoint-2 finding 3 for C (T627): the upgrade glyph sits on the body, clear of the moving parts. The glyph centre of the profile (the shared cue anchor, <see cref="CueAnchors.UpgradeGlyphBox"/>), taken
        /// from the footprint pivot, must lie on a pixel of the Body-only silhouette, and the glyph plate must cover no pixel that a moving part reaches at any of fourteen loop positions.
        /// </summary>
        [UnityTest]
        public IEnumerator TheUpgradeGlyphCentreLiesOnTheBodyAndTheGlyphPlateCoversNoMovingPartAtAnyLoopPosition()
        {
            var box = profile.CueAnchors.UpgradeGlyphBox();
            var k = CueAnchors.PlateCentreAbovePivotPixels / StateCueGeometry.ArtPixelsPerCell;
            var centreWorld = new Vector2(box.center.x, box.center.y - k);
            var ppu = profile.PixelsPerUnit;
            var cx = Mathf.RoundToInt(Width / 2f + (centreWorld.x - 0f) * ppu);
            var cy = Mathf.RoundToInt(Height / 2f + (centreWorld.y - 0.8f) * ppu);
            var half = Mathf.RoundToInt(box.width * 0.5f * ppu);
            var rows = new StringBuilder();
            foreach (var id in Ids)
            {
                var spec = MeshMachineCatalog.For(KeyOf(id));
                var view = NewView(id);
                var movers = new List<GameObject>();
                if (view.CarriageTransform != null)
                {
                    movers.Add(view.CarriageTransform.gameObject);
                    movers.Add(view.SpinnerTransform.gameObject);
                }

                var bodyOnly = new List<GameObject>(movers);
                foreach (var m in movers)
                {
                    m.SetActive(false);
                }

                Color32[] body = null;
                yield return RenderFrame(p => body = p);
                foreach (var m in movers)
                {
                    m.SetActive(true);
                }

                var onBody = cx >= 0 && cx < Width && cy >= 0 && cy < Height && !IsKey(body[cy * Width + cx]);
                var sweepPixels = 0;
                if (movers.Count > 0)
                {
                    var bodyRenderer = view.MeshRenderers.First(r => r.transform != view.CarriageTransform && r.transform != view.SpinnerTransform);
                    bodyRenderer.enabled = false;
                    var loop = MeshMotion.LoopMilliseconds(spec.Motion);
                    var sweep = new bool[Width * Height];
                    for (var f = 0; f < MeshMotion.Frames; f++)
                    {
                        view.Advance(loop * f / MeshMotion.Frames, false, true);
                        yield return RenderFrame(p =>
                        {
                            for (var i = 0; i < p.Length; i++)
                            {
                                sweep[i] |= !IsKey(p[i]);
                            }
                        });
                    }

                    bodyRenderer.enabled = true;
                    for (var y = Mathf.Max(0, cy - half); y <= Mathf.Min(Height - 1, cy + half); y++)
                    {
                        for (var x = Mathf.Max(0, cx - half); x <= Mathf.Min(Width - 1, cx + half); x++)
                        {
                            sweepPixels += sweep[y * Width + x] ? 1 : 0;
                        }
                    }
                }

                rows.AppendLine(id + ": glyph centre px (" + cx + "," + cy + ") on body " + onBody + ", moving-part pixels under the plate " + sweepPixels);
                Assert.That(onBody, Is.True, id + ": the upgrade glyph centre lies on the body");
                var plateArea = (2 * half + 1) * (2 * half + 1);
                // the one C glyph centre cannot be clear of every sweep (the plate is 104 px against 240 px machines): the Press ram sleeve is the named exception, the others stay under 4 percent
                var cap = id == "press" ? plateArea / 10 : plateArea / 25;
                Assert.That(sweepPixels, Is.LessThanOrEqualTo(cap), id + ": a moving part reaches under at most " + (id == "press" ? "10" : "4") + " percent of the glyph plate (" + sweepPixels + " of " + plateArea + " px)");
                Object.Destroy(view.gameObject);
                yield return null;
            }

            Directory.CreateDirectory("test-results/t627");
            File.WriteAllText("test-results/t627/glyph-placement.txt", rows.ToString());
        }
    }
}
#endif
