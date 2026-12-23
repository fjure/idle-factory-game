#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    /// T626 (F007 direction C; FR-008, FR-010, FR-020): the Miner mesh rendered for real in Unity under the dev-only Universal pipeline (the Unity render step of the silhouette IoU that the
    /// <c>mesh-export</c> route leaves to the engine, contracts/art-pipeline-v2.md), the C toon shader and the clay frame (brief C section 7), the emissive lenses, the reduced-motion pose, and the
    /// order of the mesh against a front neighbour, its overhang and the state indicator (brief C section 8, C1 spike section 3). Frames are rendered into a RenderTexture over a key colour background,
    /// so a silhouette is exactly the pixels that are not the key colour. No <c>WaitForEndOfFrame</c> (C-spike F7): the texture is read one frame after the render. With
    /// <c>IDLEFACTORY_SHOWCASE_SHOTS</c> set to a folder the frames are also written there as PNG (for the Art Director; never committed). With <c>IDLEFACTORY_WRITE_REFERENCE=1</c> the
    /// silhouette reference mask is (re)written to <c>art-source/f007/prototype/C/miner/reference/silhouette-mask.png</c>: it is a deliberate, reviewed act, never part of a normal run.
    /// </summary>
    public sealed class F007CMinerRenderTests
    {
        private const string ProfilePath = "Assets/IdleFactory/Art/F007/Profiles/F007-C.asset";
        private const string PipelinePath = "Assets/IdleFactory/DevTools/Rendering/F007C_UniversalURP.asset";
        private const string ClayPath = "Assets/IdleFactory/Art/F007/Production/C/Rendering/F007CClay.mat";
        private const string ReferencePath = "art-source/f007/prototype/C/miner/reference/silhouette-mask.png";
        private const int Width = 540;
        private const int Height = 1205;

        /// <summary>The least intersection over union of a rendered silhouette against the committed reference, and of the toon frame against the clay frame of the same pose.</summary>
        private const float MinimumIou = 0.995f;

        private static readonly Color32 Key = new Color32(255, 0, 255, 255);

        private RenderPipelineAsset previousPipeline;
        private RenderPipelineAsset devPipeline;
        private AmbientMode previousAmbientMode;
        private Color previousAmbient;
        private LookProfile profile;
        private GameObject root;
        private Camera camera;
        private RenderTexture target;
        private Texture2D read;
        private Light key;
        private Material clay;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            profile = AssetDatabase.LoadAssetAtPath<LookProfile>(ProfilePath);
            Assert.That(profile, Is.Not.Null, ProfilePath + " exists (F007CArtIntegration)");
            devPipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelinePath);
            Assert.That(devPipeline, Is.Not.Null);
            clay = AssetDatabase.LoadAssetAtPath<Material>(ClayPath);
            previousPipeline = QualitySettings.renderPipeline;
            previousAmbientMode = RenderSettings.ambientMode;
            previousAmbient = RenderSettings.ambientLight;
            QualitySettings.renderPipeline = devPipeline;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.20f, 0.23f, 0.30f);
            root = new GameObject("F007C render test");
            var keyObject = new GameObject("Key light");
            keyObject.transform.SetParent(root.transform, false);
            key = keyObject.AddComponent<Light>();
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
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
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

        private MeshMachineView NewView(string name, Vector2 plate, float yFront, int sortKey)
        {
            var host = new GameObject(name);
            host.transform.SetParent(root.transform, false);
            var view = host.AddComponent<MeshMachineView>();
            Assert.That(view.Configure(profile.MeshSet[0], profile.SortOrders, profile.MeshDepth, clay), Is.True, view.Problem);
            view.Place(plate, yFront, sortKey);
            view.Advance(0, true);
            return view;
        }

        // Frames the world rectangle at a whole screen scale of the profile's 96 pixels per unit (look-profile rule 8), as the showcase does at fit-all above its panel.
        private void Frame(Rect world)
        {
            var scale = FirstMachineShowcaseModel.FitScale(Width, Height * 0.58f, profile.PixelsPerUnit, world.width, world.height);
            camera.orthographicSize = FirstMachineShowcaseModel.OrthographicSize(Height, scale, profile.PixelsPerUnit);
            var pixel = 1f / (scale * profile.PixelsPerUnit);
            camera.transform.position = new Vector3(Mathf.Round(world.center.x / pixel) * pixel, Mathf.Round(world.center.y / pixel) * pixel, -10f);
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

        /// <summary>T648: distinct 8-bit luma levels and the 10th-to-90th percentile spread over the mask pixels whose four neighbours are also in the mask (edges eroded).</summary>
        private static (int Interior, int Levels, int Spread) ClayShading(Color32[] pixels, bool[] mask)
        {
            var lumas = new List<int>();
            for (var y = 1; y < Height - 1; y++)
            {
                for (var x = 1; x < Width - 1; x++)
                {
                    var i = y * Width + x;
                    if (mask[i] && mask[i - 1] && mask[i + 1] && mask[i - Width] && mask[i + Width])
                    {
                        lumas.Add(Mathf.RoundToInt(0.2126f * pixels[i].r + 0.7152f * pixels[i].g + 0.0722f * pixels[i].b));
                    }
                }
            }

            if (lumas.Count == 0)
            {
                return (0, 0, 0);
            }

            lumas.Sort();
            return (lumas.Count, lumas.Distinct().Count(), lumas[(lumas.Count - 1) * 9 / 10] - lumas[(lumas.Count - 1) / 10]);
        }

        private static float LinearY(Color32 c)
        {
            float L(byte v)
            {
                var s = v / 255f;
                return s <= 0.04045f ? s / 12.92f : Mathf.Pow((s + 0.055f) / 1.055f, 2.4f);
            }

            return 0.2126f * L(c.r) + 0.7152f * L(c.g) + 0.0722f * L(c.b);
        }

        private static void Shot(string name, Color32[] pixels)
        {
            var folder = Environment.GetEnvironmentVariable("IDLEFACTORY_SHOWCASE_SHOTS");
            if (string.IsNullOrEmpty(folder))
            {
                return;
            }

            Directory.CreateDirectory(folder);
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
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

        // ---------------------------------------------------------------------------------------------- the Miner on its own

        [UnityTest]
        public IEnumerator TheMinerRendersWithTheRampBandsAndTheCoolFloorAndItsClayFrameHasTheSameSilhouette()
        {
            var view = NewView("miner", Vector2.zero, 0f, 0);
            view.BlobRenderer.enabled = false;
            Frame(view.WorldRect);
            Color32[] toon = null;
            Color32[] clayFrame = null;
            yield return RenderFrame(p => toon = p);
            view.SetClay(true);
            Assert.That(view.ClayShown, Is.True);
            yield return RenderFrame(p => clayFrame = p);
            view.SetClay(false);
            Shot("c-miner-toon", toon);
            Shot("c-miner-clay", clayFrame);

            var toonMask = MaskOf(toon);
            var clayMask = MaskOf(clayFrame);
            var covered = toonMask.Count(on => on);
            Assert.That(covered, Is.GreaterThan(Width * Height / 40), "the Miner covers a visible part of the frame (" + covered + " pixels)");
            Assert.That(Iou(toonMask, clayMask), Is.GreaterThanOrEqualTo(MinimumIou), "the shader does not change the silhouette: the clay frame of the exact mesh in the same pose, camera and scale");

            var meshPixels = toon.Where(c => !IsKey(c)).ToArray();
            Assert.That(meshPixels.Select(c => (c.r << 16) | (c.g << 8) | c.b).Distinct().Count(), Is.GreaterThanOrEqualTo(12), "swatches times bands: more than a flat grey");
            Assert.That(meshPixels.Min(LinearY), Is.GreaterThanOrEqualTo(0.040f), "the shade band never goes below the cool floor of Y 0.045 (WB 14), with a rounding margin");
            // T648 (checkpoint-2 finding 1): the clay frame is neutral lit clay (key plus ambient, no ramp, rim, emissive, lamps or shadow), not one flat value.
            var clayMesh = clayFrame.Where(c => !IsKey(c)).ToArray();
            Assert.That(clayMesh.All(c => Mathf.Abs(c.r - c.g) <= 2 && Mathf.Abs(c.g - c.b) <= 2), Is.True, "the clay is neutral grey: no hue from the key, the ambient or a swatch");
            var (interior, levels, spread) = ClayShading(clayFrame, clayMask);
            var shading = interior + " px, " + levels + " luma levels, p10-p90 spread " + spread;
            Assert.That(interior, Is.GreaterThan(200), "the clay mesh has an interior to judge (" + shading + ")");
            Assert.That(levels, Is.GreaterThanOrEqualTo(8), "the clay frame is shaded, not one flat value (" + shading + ")");
            Assert.That(spread, Is.GreaterThanOrEqualTo(20), "the key and the ambient separate light and shade on the clay (" + shading + ")");
        }

        [UnityTest]
        public IEnumerator TheRenderedSilhouetteMatchesTheCommittedReferenceMaskWithAnIouOfAtLeast995PerMille()
        {
            var view = NewView("miner", Vector2.zero, 0f, 0);
            view.BlobRenderer.enabled = false;
            Frame(view.WorldRect);
            view.SetClay(true);
            Color32[] frame = null;
            yield return RenderFrame(p => frame = p);
            var mask = MaskOf(frame);
            if (Environment.GetEnvironmentVariable("IDLEFACTORY_WRITE_REFERENCE") == "1")
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ReferencePath));
                File.WriteAllBytes(ReferencePath, MaskPng(mask));
                Debug.Log("[F007C] wrote the silhouette reference " + ReferencePath);
            }

            Assert.That(File.Exists(ReferencePath), Is.True, "the committed reference mask (the approved silhouette of the first C machine)");
            var iou = Iou(mask, ReadMask(ReferencePath));
            Debug.Log("[F007C] silhouette IoU against the reference: " + iou.ToString("0.00000", System.Globalization.CultureInfo.InvariantCulture));
            Assert.That(iou, Is.GreaterThanOrEqualTo(MinimumIou), "a silhouette drift of the Miner mesh, the camera scale or the pose (frame 0) fails here");
        }

        [UnityTest]
        public IEnumerator TheLampLensesGlowThroughTheEmissiveMaskOnlyAndGoDarkWhenTheLightsAreOff()
        {
            var view = NewView("miner", Vector2.zero, 0f, 0);
            view.BlobRenderer.enabled = false;
            Frame(view.WorldRect);
            Color32[] on = null;
            Color32[] off = null;
            view.SetLampLevel(1f);
            yield return RenderFrame(p => on = p);
            view.SetLampLevel(0f);
            yield return RenderFrame(p => off = p);
            Shot("c-miner-lamp-on", on);
            Shot("c-miner-lamp-off", off);
            var changed = 0;
            for (var i = 0; i < on.Length; i++)
            {
                changed += on[i].r != off[i].r || on[i].g != off[i].g || on[i].b != off[i].b ? 1 : 0;
            }

            var covered = MaskOf(on).Count(m => m);
            Assert.That(changed, Is.GreaterThan(20), "the two lamp lenses glow");
            Assert.That(changed, Is.LessThan(covered / 20), "only the lenses glow (emissive mask): at most 5 per cent of the Miner changes");
            Assert.That(Iou(MaskOf(on), MaskOf(off)), Is.EqualTo(1f), "the lamp never changes the silhouette");
        }

        [UnityTest]
        public IEnumerator ReducedMotionShowsFrameZeroAtAnyTimeAndTheLoopMovesTheCarriageWithoutIt()
        {
            var view = NewView("miner", Vector2.zero, 0f, 0);
            view.BlobRenderer.enabled = false;
            Frame(view.WorldRect);
            Color32[] rest = null;
            Color32[] later = null;
            Color32[] moving = null;
            view.Advance(0, true);
            yield return RenderFrame(p => rest = p);
            view.Advance(875, true);
            yield return RenderFrame(p => later = p);
            view.Advance(875, false);
            yield return RenderFrame(p => moving = p);
            Shot("c-miner-frame0", rest);
            Shot("c-miner-frame875", moving);
            Assert.That(rest.SequenceEqual(later), Is.True, "reduced motion: the frame at 875 ms is the frame at 0 ms");
            Assert.That(rest.SequenceEqual(moving), Is.False, "without reduced motion the carriage has moved at 875 ms");
            Assert.That(view.CarriageS, Is.LessThan(MinerMotion.SMax));
        }

        [UnityTest]
        public IEnumerator TheToonAndTheClayShaderAreSrpBatcherCompatibleOnceTheyHaveRendered()
        {
            var view = NewView("miner", Vector2.zero, 0f, 0);
            Frame(view.WorldRect);
            yield return RenderFrame(p => { });
            view.SetClay(true);
            yield return RenderFrame(p => { });
            var method = typeof(ShaderUtil).GetMethod("GetSRPBatcherCompatibilityCode", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (method == null)
            {
                Assert.Inconclusive("ShaderUtil.GetSRPBatcherCompatibilityCode is not available in this editor");
                yield break;
            }

            foreach (var path in new[]
            {
                "Assets/IdleFactory/Art/F007/Production/C/Rendering/F007CToon.shader", "Assets/IdleFactory/Art/F007/Production/C/Rendering/F007CClay.shader",
            })
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
                Assert.That(ShaderUtil.ShaderHasError(shader), Is.False, path + " compiles");
                Assert.That((int)method.Invoke(null, new object[] { shader, 0 }), Is.EqualTo(0), path + " SRP Batcher compatibility code (0 is compatible)");
            }
        }

        // ---------------------------------------------------------------------------------------------- order with a neighbour, overhang and the indicator

        [UnityTest]
        public IEnumerator TheFrontMeshCoversItsBackNeighbourAndTheBackIndicatorStaysOverTheFrontMeshOverhang()
        {
            // Two machines one tight row apart: the front one (sort key 1, the nearer row) overhangs the back one (sort key 0; the sort key counts from the back).
            var frontPlate = new Vector2(0f, 0f);
            var backPlate = new Vector2(0.45f, 1.15f);
            var front = NewView("front", frontPlate, frontPlate.y, 1);
            var back = NewView("back", backPlate, frontPlate.y, 0);
            Assert.That(back.RootDepth, Is.GreaterThan(front.RootDepth), "S3: the back row lies deeper");
            front.BlobRenderer.enabled = false;
            back.BlobRenderer.enabled = false;
            var union = Rect.MinMaxRect(Mathf.Min(front.WorldRect.xMin, back.WorldRect.xMin), Mathf.Min(front.WorldRect.yMin, back.WorldRect.yMin),
                Mathf.Max(front.WorldRect.xMax, back.WorldRect.xMax), Mathf.Max(front.WorldRect.yMax, back.WorldRect.yMax));
            Frame(union);

            Color32[] both = null;
            Color32[] frontOnly = null;
            Color32[] backOnly = null;
            yield return RenderFrame(p => both = p);
            back.SetVisible(false);
            yield return RenderFrame(p => frontOnly = p);
            back.SetVisible(true);
            back.BlobRenderer.enabled = false;
            front.SetVisible(false);
            yield return RenderFrame(p => backOnly = p);
            front.SetVisible(true);
            front.BlobRenderer.enabled = false;
            Shot("c-sorting-both", both);

            var frontMask = MaskOf(frontOnly);
            var backMask = MaskOf(backOnly);
            var overlap = Enumerable.Range(0, frontMask.Length).Where(i => frontMask[i] && backMask[i]).ToArray();
            Assert.That(overlap.Length, Is.GreaterThan(200), "the two meshes overlap on screen (overhang): " + overlap.Length + " pixels");
            var mismatch = overlap.Count(i => !both[i].Equals(frontOnly[i]));
            Assert.That(mismatch, Is.Zero, "where both overlap the front machine is what shows, by the row order and the row-consistent depth (" + mismatch + " pixels differ)");
            Assert.That(overlap.Count(i => !both[i].Equals(backOnly[i])), Is.GreaterThan(0), "control: the same pixels are not the back machine");

            // The state indicator stays visible over a mesh (the overhang case of a neighbour's indicator): the real indicator view with the profile's sort table and the explicit sprite material.
            var catalog = profile.SpriteCatalog;
            catalog.UseRequirementTable(profile.RequirementTable);
            Assert.That(catalog.Validate(), Is.True, catalog.Error);
            var layout = new FactoryWorldLayout("c-sorting", new[] { Vector2Int.zero }, WorldOrientation.Portrait);
            var gridObject = new GameObject("grid");
            gridObject.transform.SetParent(root.transform, false);
            var grid = gridObject.AddComponent<SlotGridView>();
            grid.SetLayout(layout);
            var empty = new PresentationSpriteCatalog();
            empty.Configure(Array.Empty<PresentationSpriteEntry>());
            grid.Configure(empty);
            var indicatorObject = new GameObject("indicator");
            indicatorObject.transform.SetParent(root.transform, false);
            var indicators = indicatorObject.AddComponent<MachineIndicatorView>();
            indicators.Configure(catalog, profile.CueAnchors);
            indicators.Bind(grid);
            indicators.SetSpriteMaterial(back.SpriteMaterial);
            indicators.SetSortOrders(profile.SortOrders);
            grid.Render(new[] { FirstMachineShowcaseModel.VisualFor(MachineVisualState.Waiting, false) });
            Assert.That(indicators.IndicatorRendererOf(0).enabled, Is.True, "the Waiting glyph is shown");
            Assert.That(indicators.MaterialOf(0), Is.SameAs(back.SpriteMaterial), "F1: an explicit sprite material under the Universal renderer");
            var glyph = indicators.IndicatorRendererOf(0);
            Assert.That(glyph.sortingOrder, Is.EqualTo(profile.SortOrders.IndicatorOrder(layout.SortKeyOf(new BuildingLocationId(0)))));
            Assert.That(glyph.sortingOrder, Is.GreaterThan(profile.SortOrders.MeshOrder(1)), "the indicator order lies above every mesh order");
            // Move the glyph so that it sits over the front mesh's body pixels (the anchor itself is the cue anchor of the lattice; here the overhang case is forced).
            var bodyCentre = new Vector3(front.WorldRect.center.x, front.WorldRect.center.y, 0f);
            glyph.transform.position = bodyCentre - glyph.sprite.bounds.center;
            Color32[] withGlyph = null;
            yield return RenderFrame(p => withGlyph = p);
            Shot("c-sorting-indicator", withGlyph);
            var glyphPixels = 0;
            for (var i = 0; i < both.Length; i++)
            {
                if (frontMask[i] && !both[i].Equals(withGlyph[i]))
                {
                    glyphPixels++;
                }
            }

            Assert.That(glyphPixels, Is.GreaterThan(100), "the indicator is drawn over the front mesh (" + glyphPixels + " pixels): marker, effect, frame and indicator are above every mesh");
        }
    }
}
#endif
