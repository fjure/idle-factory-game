#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using IdleFactory.Run.Application;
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
    /// T655 (F007 R1, "V2 colours, V1 light" on look C; FR-020, FR-021, FR-030, FR-031). The colour and light of the C look in the engine:
    ///  * the lit deck is V2's warm grey-tan (mean Y 0.12 to 0.21, warm hue; the owner's pick overrides the cool WB 9 ground band, recorded in C.md section 20) and above the void floor, and the machines separate from the pads they stand on by at least 1.3 (Y + 0.05 ratio);
    ///  * the lamp lenses glow A's lit_0 while the machine runs and are dark when it is stopped, through the real grid path.
    /// The ramp rows, the materials, the warm key and the pace are checked in Edit Mode by <c>IdleFactory.Tests.EditMode.F007.F007CR1RampsTests</c>.
    /// The measuring test also writes the R1 early-look frames to <c>test-results/f007-r1/</c> (the phone portrait and the 640 x 360 landscape of the whole loop). Editor Play Mode only (it needs the profile assets).
    /// </summary>
    public sealed class F007CR1LookTests
    {
        private const string ProfilePath = "Assets/IdleFactory/Art/F007/Profiles/F007-C.asset";
        private static readonly string[] Machines = { "F003-MACHINE-MINER", "F003-MACHINE-SMELTER", "F003-MACHINE-PRESS", "F003-MACHINE-ASSEMBLER" };

        private readonly List<Object> owned = new List<Object>();
        private RenderPipelineAsset previousPipeline;
        private Func<LookProfile, Action<string>, bool> previousApplier;
        private AmbientMode previousAmbientMode;
        private Color previousAmbient;

        private sealed class World
        {
            public SlotGridView Grid;
            public SiteEnvironmentView Site;
            public FactoryWorldLayout Layout;
            public LookProfile Profile;
        }

        [SetUp]
        public void SetUp()
        {
            previousPipeline = QualitySettings.renderPipeline;
            previousApplier = LookRendererHook.Applier;
            previousAmbientMode = RenderSettings.ambientMode;
            previousAmbient = RenderSettings.ambientLight;
            LookRendererHook.Applier = (p, log) =>
            {
                QualitySettings.renderPipeline = p.WorldRendererAsset as RenderPipelineAsset;
                return QualitySettings.renderPipeline != null;
            };
        }

        [TearDown]
        public void TearDown()
        {
            Clean();
            LookRendererHook.Applier = previousApplier;
            QualitySettings.renderPipeline = previousPipeline;
            RenderSettings.ambientMode = previousAmbientMode;
            RenderSettings.ambientLight = previousAmbient;
            SpriteMaterialPolicy.Explicit = null;
        }

        private void Clean()
        {
            foreach (var item in owned)
            {
                if (item != null)
                {
                    Object.DestroyImmediate(item);
                }
            }

            owned.Clear();
        }

        private static SlotVisual[] Visuals(MachineVisualState state, int occupied)
        {
            var visuals = new SlotVisual[12];
            for (var i = 0; i < visuals.Length; i++)
            {
                visuals[i] = i < occupied
                    ? new SlotVisual(i, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, Machines[i % Machines.Length], SlotGridModel.BadgeKeyOf(state), state.ToString(), false, false, false, 0, "Slot " + (i + 1))
                    : new SlotVisual(i, SlotCondition.Empty, SlotGridModel.SlotEmptyKey, null, null, null, false, false, false, 0, "Slot " + (i + 1));
            }

            return visuals;
        }

        private World Build(int columns, MachineVisualState state, int occupied)
        {
            var profile = AssetDatabase.LoadAssetAtPath<LookProfile>(ProfilePath);
            Assert.That(profile, Is.Not.Null);
            profile.SpriteCatalog.UseRequirementTable(profile.RequirementTable);
            Assert.That(profile.SpriteCatalog.Validate(), Is.True, profile.SpriteCatalog.Error);
            var layout = DenseLayouts.Shipped(columns, profile.LayoutPitch);
            var gridHost = new GameObject("r1-grid");
            owned.Add(gridHost);
            var grid = gridHost.AddComponent<SlotGridView>();
            grid.Configure(profile.SpriteCatalog);
            grid.SetLayout(layout);
            var siteHost = new GameObject("r1-site");
            owned.Add(siteHost);
            var site = siteHost.AddComponent<SiteEnvironmentView>();
            var linkHost = new GameObject("r1-links");
            owned.Add(linkHost);
            var links = linkHost.AddComponent<DepotLinkView>();
            var depositHost = new GameObject("r1-deposit");
            owned.Add(depositHost);
            var deposit = depositHost.AddComponent<DepositView>();
            var indicatorHost = new GameObject("r1-indicators");
            owned.Add(indicatorHost);
            var indicators = indicatorHost.AddComponent<MachineIndicatorView>();
            var views = new LookProfileWorldViews(grid, null, null, null, null, links, deposit, null, null);
            views.UseSiteView(site);
            views.UseIndicatorView(indicators);
            views.Apply(profile, profile.SpriteCatalog);
            Assert.That(views.MeshWorld, Is.Not.Null, "the C profile draws meshes");
            site.SetStage(2);
            site.SetFinishTier(0);
            links.SetStage(2);
            deposit.SetStage(2);
            var model = new DepotLinkModel();
            model.Refresh(layout.LocationCount, new MachineStateView[0], 0, null, 60, 100);
            links.Present(model, 0, false);
            deposit.Present(false, 0, false);
            grid.SetProjectedPixelsPerCell(24f);
            grid.Render(Visuals(state, occupied));
            return new World { Grid = grid, Site = site, Layout = layout, Profile = profile };
        }

        private Texture2D Render(int width, int height, Vector2 centre, float orthographicSize)
        {
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default) { antiAliasing = 1, filterMode = FilterMode.Point };
            target.Create();
            var cameraObject = new GameObject("r1-camera");
            owned.Add(cameraObject);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = orthographicSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(17, 24, 39, 255);
            camera.allowMSAA = false;
            camera.allowHDR = false;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 60f;
            camera.targetTexture = target;
            camera.enabled = false;
            cameraObject.transform.position = new Vector3(centre.x, centre.y, -10f);
            camera.Render();
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, false);
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
            texture.Apply(false);
            RenderTexture.active = previous;
            camera.targetTexture = null;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(cameraObject);
            owned.Remove(cameraObject);
            return texture;
        }

        private static Rect Union(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

        private static Rect SiteExtent(FactoryWorldLayout layout, SiteArtSet art)
        {
            var plan = SiteEnvironmentPlan.Build(layout, 2, 0, art);
            Rect? union = null;
            foreach (var element in plan.Elements)
            {
                if (element.Kind == SiteElementKind.Ground)
                {
                    continue;
                }

                var rect = element.Rect;
                if (element.Kind == SiteElementKind.SkyZenith)
                {
                    rect = new Rect(rect.xMin, rect.yMin, rect.width, element.Art.Height);
                }

                if (element.Kind == SiteElementKind.SkyZenith || element.Kind == SiteElementKind.SkyBand || element.Kind == SiteElementKind.Silhouette)
                {
                    rect = new Rect(plan.Deck.xMin, rect.yMin, plan.Deck.width, rect.height);
                }

                union = union.HasValue ? Union(union.Value, rect) : rect;
            }

            var deck = plan.Deck;
            return Union(union.Value, new Rect(deck.xMin - 0.6f, deck.yMin - 0.3f, deck.width + 1.2f, 0.3f));
        }

        /// <summary>Relative luminance of a display colour (sRGB decoded), the Y of the WB anchors.</summary>
        private static float Luminance(Color c) => 0.2126f * Mathf.GammaToLinearSpace(c.r) + 0.7152f * Mathf.GammaToLinearSpace(c.g) + 0.0722f * Mathf.GammaToLinearSpace(c.b);

        private static Color MeanColour(Color[] pixels, Func<int, bool> take)
        {
            var sum = Vector3.zero;
            var count = 0;
            for (var i = 0; i < pixels.Length; i++)
            {
                if (take(i))
                {
                    sum += new Vector3(pixels[i].r, pixels[i].g, pixels[i].b);
                    count++;
                }
            }

            Assert.That(count, Is.GreaterThan(0), "the sampled region is empty");
            sum /= count;
            return new Color(sum.x, sum.y, sum.z, 1f);
        }

        private static string OutDir()
        {
            var dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "test-results", "f007-r1");
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static void Save(Texture2D texture, string name) => File.WriteAllBytes(Path.Combine(OutDir(), name + ".png"), texture.EncodeToPNG());

        /// <summary>Frames the loop (the deck with its walls and a margin) in a frame of the given aspect: the deck rectangle plus the site extent in height, so the sky and the ground above and below show.</summary>
        private static (Vector2 Centre, float Size) FrameOf(World world, int width, int height)
        {
            var extent = SiteExtent(world.Layout, world.Profile.SiteArt);
            var deck = world.Site.Plan.Deck;
            var fitWidth = (deck.width + 1.6f) * 0.5f * height / width;      // the whole deck width plus its walls fits the frame width
            var size = Mathf.Max(fitWidth, 0.5f * extent.width * height / width);
            size = Mathf.Max(size, deck.height * 0.5f);
            return (new Vector2(extent.center.x, deck.center.y + 0.35f * size), size);
        }

        [UnityTest]
        public IEnumerator TheDeckSitsInTheWbGroundBandUnderTheWarmKeyAndTheMachinesSeparateFromThePadsByAtLeastOnePointThree()
        {
            var world = Build(3, MachineVisualState.Running, 9);
            for (var i = 0; i < 4; i++)
            {
                world.Grid.AdvanceFrames(500 + i * 125L, false);
                yield return null;
            }

            world.Grid.AdvanceFrames(1000, false);
            const int width = 1280;
            const int height = 960;
            var extent = SiteExtent(world.Layout, world.Profile.SiteArt);
            var size = Mathf.Max(extent.height * 0.5f, extent.width * 0.5f * height / width) * 1.04f;
            var centre = extent.center;
            var withMachines = Render(width, height, centre, size);
            var withMachinesPixels = withMachines.GetPixels();
            for (var slot = 0; slot < 9; slot++)
            {
                world.Grid.MeshViewOf(slot).SetVisible(false);
            }

            var bare = Render(width, height, centre, size);
            var barePixels = bare.GetPixels();
            Save(withMachines, "r1-site-1280x960");

            // The deck field: the first cell's corner of the deck, as the T628 engine capture samples it (a 0.8 x 0.8 unit patch).
            var deck = world.Site.Plan.Deck;
            var camera = new Rect(0, 0, width, height);
            Vector2Int Pixel(float x, float y) => new Vector2Int(Mathf.RoundToInt((x - centre.x) / size * height * 0.5f + width * 0.5f), Mathf.RoundToInt((y - centre.y) / size * height * 0.5f + height * 0.5f));
            var a = Pixel(deck.xMin + 0.4f, deck.yMin + 0.4f);
            var b = Pixel(deck.xMin + 1.2f, deck.yMin + 1.2f);
            var x0 = Mathf.Min(a.x, b.x);
            var y0 = Mathf.Min(a.y, b.y);
            var w = Mathf.Abs(b.x - a.x);
            var h = Mathf.Abs(b.y - a.y);
            Assert.That(camera.Contains(new Vector2(x0, y0)) && camera.Contains(new Vector2(x0 + w, y0 + h)), Is.True, "the deck sample lies inside the frame");
            bool InDeck(int index) => index % width >= x0 && index % width < x0 + w && index / width >= y0 && index / width < y0 + h;
            var deckColour = MeanColour(barePixels, InDeck);
            var deckY = Luminance(deckColour);
            Color.RGBToHSV(deckColour, out var hue, out _, out _);
            var deckHue = hue * 360f;
            var belowVoid = 0;
            var counted = 0;
            for (var i = 0; i < barePixels.Length; i++)
            {
                if (InDeck(i))
                {
                    counted++;
                    belowVoid += Luminance(barePixels[i]) < 0.028f ? 1 : 0;
                }
            }

            Debug.Log("T655 deck field: RGB " + (deckColour * 255f) + " Y " + deckY.ToString("F4") + " hue " + deckHue.ToString("F1") + " below-void-floor " + belowVoid + "/" + counted);
            Assert.That(deckY, Is.InRange(0.12f, 0.21f), "the deck field is the V2 warm grey-tan, lighter than the old WB band and under the mood cap 0.30 (Y " + deckY.ToString("F4") + ")");
            Assert.That(Mathf.Min(deckHue, 360f - deckHue), Is.LessThanOrEqualTo(40f), "and warm: red above blue under the warm key (hue " + deckHue.ToString("F1") + ")");
            Assert.That(deckColour.r, Is.GreaterThan(deckColour.b), "red above blue on the deck");
            Assert.That(deckY, Is.LessThanOrEqualTo(0.30f), "mood cap: no region mean above 0.30 outside the lamps");
            Assert.That(belowVoid / (float)counted, Is.LessThanOrEqualTo(0.005f), "at least 99.5 percent of the deck is at or above the void floor Y 0.028");

            // Machine against pad: the pixels the nine machines (and their blobs) change are the machine pixels; the same pixels without the machines are the pad (and deck) behind them.
            var machineMask = new bool[barePixels.Length];
            var machinePixels = 0;
            for (var i = 0; i < barePixels.Length; i++)
            {
                var d = Mathf.Abs(withMachinesPixels[i].r - barePixels[i].r) + Mathf.Abs(withMachinesPixels[i].g - barePixels[i].g) + Mathf.Abs(withMachinesPixels[i].b - barePixels[i].b);
                machineMask[i] = d > 0.12f;
                machinePixels += machineMask[i] ? 1 : 0;
            }

            Assert.That(machinePixels, Is.GreaterThan(width * height / 40), "the machines cover a visible part of the frame");
            var machineY = Luminance(MeanColour(withMachinesPixels, i => machineMask[i]));
            var padY = Luminance(MeanColour(barePixels, i => machineMask[i]));
            var separation = (machineY + 0.05f) / (padY + 0.05f);
            var rawSeparation = machineY / padY;
            Debug.Log("T655 machine pixels " + machinePixels + " machine Y " + machineY.ToString("F4") + " pad Y " + padY.ToString("F4") + " separation (Y+0.05) " + separation.ToString("F3") + " raw " + rawSeparation.ToString("F3"));
            Assert.That(separation, Is.GreaterThanOrEqualTo(1.3f), "machine-to-pad value separation (Y + 0.05 ratio) is at least 1.3");

            // The early look for the owner: the whole loop at phone portrait and at 640 x 360, with the machines running.
            for (var slot = 0; slot < 9; slot++)
            {
                world.Grid.MeshViewOf(slot).SetVisible(true);
            }

            world.Grid.AdvanceFrames(1000, false);
            var portrait = FrameOf(world, 1080, 2400);
            Save(Render(1080, 2400, portrait.Centre, portrait.Size), "r1-early-look-phoneP-1080x2400");
            Clean();

            var landscape = Build(4, MachineVisualState.Running, 9);
            landscape.Grid.AdvanceFrames(1000, false);
            yield return null;
            var wide = FrameOf(landscape, 640, 360);
            Save(Render(640, 360, wide.Centre, wide.Size), "r1-early-look-640x360");
            Object.DestroyImmediate(withMachines);
            Object.DestroyImmediate(bare);
        }

        private static readonly Color32 Lit0 = new Color32(0xff, 0xd3, 0x6b, 0xff);

        private static float Distance(Color a, Color32 b) => Mathf.Abs(a.r * 255f - b.r) + Mathf.Abs(a.g * 255f - b.g) + Mathf.Abs(a.b * 255f - b.b);

        [UnityTest]
        public IEnumerator TheLampLensesGlowLit0WhileTheMachineRunsAndGoDarkWhenItStopsThroughTheRealGridPath()
        {
            var world = Build(3, MachineVisualState.Running, 1);
            world.Grid.AdvanceFrames(1000, false);
            yield return null;
            var view = world.Grid.MeshViewOf(0);
            Assert.That(view, Is.Not.Null, view != null ? view.Problem : "no mesh view in slot 0");
            Assert.That(view.LampLevel, Is.EqualTo(MachineLampLevel.Full));
            Assert.That(view.ToonMaterialInstance.GetFloat("_EmissiveIntensity"), Is.EqualTo(1f), "running: the emissive lamp lens is on");
            var tint = view.ToonMaterialInstance.GetColor("_EmissiveColor");
            Assert.That(Distance(tint, Lit0), Is.LessThanOrEqualTo(3f), "the lens glows A's lit_0 (#ffd36b)");
            var lamp = view.LampWorldPosition;

            Texture2D Close() => Render(192, 192, new Vector2(lamp.x, lamp.y), 0.3f);
            // The camera is centred on the lamp, so the lens fills the middle 32 x 32 px. A lit lens clamps to a bright warm yellow (lit_0 added on the glass: red and green high, blue lower); the dark glass, the copper plate and the warm key on the rail all stay below that.
            bool AnyLit(Texture2D texture) => texture.GetPixels(80, 80, 32, 32).Count(p => p.r >= 0.94f && p.g >= 0.85f && p.r - p.b >= 0.25f) >= 100;

            var on = Close();
            Save(on, "r1-lamp-running");
            Assert.That(AnyLit(on), Is.True, "a running machine shows lit_0 on its lamp lens");

            world.Grid.Render(Visuals(MachineVisualState.Waiting, 1));
            world.Grid.AdvanceFrames(2000, false);
            yield return null;
            Assert.That(view.LampLevel, Is.EqualTo(MachineLampLevel.For(MachineVisualState.Waiting)).Within(1e-4f));
            Assert.That(view.LampLevel, Is.EqualTo(0f), "a stopped (waiting) machine has its lamp off");
            Assert.That(view.ToonMaterialInstance.GetFloat("_EmissiveIntensity"), Is.EqualTo(0f).Within(1e-4f));
            var off = Close();
            Save(off, "r1-lamp-stopped");
            Assert.That(AnyLit(off), Is.False, "a stopped machine shows no lit_0 on its lamp lens");

            world.Grid.Render(Visuals(MachineVisualState.Running, 1));
            world.Grid.AdvanceFrames(3000, false);
            yield return null;
            Assert.That(view.LampLevel, Is.EqualTo(1f), "and the lamp comes back when the machine runs again");
            var again = Close();
            Assert.That(AnyLit(again), Is.True);
            Object.DestroyImmediate(on);
            Object.DestroyImmediate(off);
            Object.DestroyImmediate(again);
        }
    }
}
#endif
