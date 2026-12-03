#if UNITY_EDITOR
using System;
using IdleFactory.Run.Application;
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
    /// T628 evidence capture (editor only, not a gate): renders the F007-C world through the real path (<see cref="LookProfileWorldViews.Apply(LookProfile, PresentationSpriteCatalog)"/> over the saved C profile: its real
    /// catalog, the mesh machines, the lit floor, the lamp pool, the site view and the depot) at 1280 x 960 to <c>test-results/t628-shots/</c>: normal, stopped machines, reduced motion and finish tier 1 at stage 2, stages 0 and 1,
    /// a site dump, the SC-007 purpose-line crops, the deck-edge and skyline crops, a lamps-lit crop and the Press phases 0, 4.5, 6 and 10.5 (T627 F7).
    /// </summary>
    public sealed class F007CWorldCaptureTests
    {
        private const int Width = 1280;
        private const int Height = 960;
        private const float Scale = 60f;
        private const string ProfilePath = "Assets/IdleFactory/Art/F007/Profiles/F007-C.asset";
        private static readonly string[] Machines = { "F003-MACHINE-MINER", "F003-MACHINE-SMELTER", "F003-MACHINE-PRESS", "F003-MACHINE-ASSEMBLER" };

        private readonly List<Object> owned = new List<Object>();
        private RenderPipelineAsset previousPipeline;
        private Func<LookProfile, Action<string>, bool> previousApplier;
        private AmbientMode previousAmbientMode;
        private Color previousAmbient;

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
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.20f, 0.23f, 0.30f);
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

        private static SlotVisual[] Visuals(bool running)
        {
            var state = running ? MachineVisualState.Running : MachineVisualState.Waiting;
            var visuals = new SlotVisual[12];
            for (var i = 0; i < visuals.Length; i++)
            {
                visuals[i] = i < 9
                    ? new SlotVisual(i, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, Machines[i % Machines.Length], SlotGridModel.BadgeKeyOf(state), state.ToString(), false, i == 4, false, 0, "Slot " + (i + 1))
                    : new SlotVisual(i, SlotCondition.Empty, SlotGridModel.SlotEmptyKey, null, null, null, false, false, false, 0, "Slot " + (i + 1));
            }

            return visuals;
        }

        private static string OutDir()
        {
            var dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "test-results", "t628-shots");
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static void Save(Texture2D texture, string name) => File.WriteAllBytes(Path.Combine(OutDir(), name + ".png"), texture.EncodeToPNG());

        private Texture2D Crop(Texture2D source, Camera camera, Rect world, float margin, string name)
        {
            var a = camera.WorldToScreenPoint(new Vector3(world.xMin - margin, world.yMin - margin, 0f));
            var b = camera.WorldToScreenPoint(new Vector3(world.xMax + margin, world.yMax + margin, 0f));
            var x = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(a.x, b.x)), 0, Width - 1);
            var y = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(a.y, b.y)), 0, Height - 1);
            var w = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(b.x - a.x)), 8, Width - x);
            var h = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(b.y - a.y)), 8, Height - y);
            var crop = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
            crop.SetPixels(source.GetPixels(x, y, w, h));
            crop.Apply(false);
            Save(crop, name);
            Object.DestroyImmediate(crop);
            return null;
        }

        private IEnumerator Shoot(string name, int stage, int tier, bool running, bool reduced, long ms = 1000, bool crops = false)
        {
            var profile = AssetDatabase.LoadAssetAtPath<LookProfile>(ProfilePath);
            Assert.That(profile, Is.Not.Null);
            profile.SpriteCatalog.UseRequirementTable(profile.RequirementTable);
            Assert.That(profile.SpriteCatalog.Validate(), Is.True, profile.SpriteCatalog.Error);
            var catalog = profile.SpriteCatalog;

            var layout = DenseLayouts.Shipped(3, profile.LayoutPitch);
            var gridHost = new GameObject("capture-grid");
            owned.Add(gridHost);
            var grid = gridHost.AddComponent<SlotGridView>();
            grid.Configure(catalog);
            grid.SetLayout(layout);
            var siteHost = new GameObject("capture-site");
            owned.Add(siteHost);
            var site = siteHost.AddComponent<SiteEnvironmentView>();
            var depotHost = new GameObject("capture-depot");
            owned.Add(depotHost);
            var links = depotHost.AddComponent<DepotLinkView>();
            var depositHost = new GameObject("capture-deposit");
            owned.Add(depositHost);
            var deposit = depositHost.AddComponent<DepositView>();
            var indicatorHost = new GameObject("capture-indicators");
            owned.Add(indicatorHost);
            var indicators = indicatorHost.AddComponent<MachineIndicatorView>();
            var views = new LookProfileWorldViews(grid, null, null, null, null, links, deposit, null, null);
            views.UseSiteView(site);
            views.UseIndicatorView(indicators);
            views.Apply(profile, catalog);
            Assert.That(views.MeshWorld, Is.Not.Null, "the C profile draws meshes");
            site.SetStage(stage);
            site.SetFinishTier(tier);
            links.SetStage(stage);
            deposit.SetStage(stage);
            var model = new DepotLinkModel();
            model.Refresh(layout.LocationCount, new MachineStateView[0], 0, null, 60, 100);
            links.Present(model, 0, reduced);
            deposit.Present(false, 0, reduced);
            grid.SetProjectedPixelsPerCell(Scale);
            grid.Render(Visuals(running));

            var keyObject = new GameObject("capture-key");
            owned.Add(keyObject);
            var key = keyObject.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = DuskKeyLight.Colour;
            key.intensity = 1f;
            key.shadows = LightShadows.None;
            keyObject.transform.rotation = DuskKeyLight.LightRotation();

            if (name == "c-normal-stage2")
            {
                var dump = new StringBuilder();
                foreach (var r in site.Renderers)
                {
                    if (r.enabled)
                    {
                        dump.AppendLine(r.sprite.name + " " + r.drawMode + " size=" + r.size + " bounds=" + r.bounds + " order=" + r.sortingOrder + " layer=" + r.sortingLayerName + " flip=" + r.flipX + " material=" + (r.sharedMaterial != null ? r.sharedMaterial.name : "none"));
                    }
                }

                dump.AppendLine("depot " + (links.MeshDepot != null ? "mesh " + links.ShownDepotKey + " " + links.MeshDepot.WorldRect : "no mesh") + " anchor=" + layout.DepotAnchor + " cell=" + layout.DepotCell + " deckBounds=" + layout.DeckBounds + " deposit=" + layout.DepositCell);
                for (var i = 0; i < 12; i++)
                {
                    var view = grid.MeshViewOf(i);
                    dump.AppendLine("slot " + i + (view != null && view.IsConfigured ? " mesh " + view.Spec.Key + " lamp=" + view.LampLevel + " rect=" + view.WorldRect : " none"));
                }

                dump.AppendLine("lit floor chunks reading lamps " + (site.LitFloor != null ? site.LitFloor.LampChunkCount.ToString() : "n/a"));
                File.WriteAllText(Path.Combine(OutDir(), "site-dump.txt"), dump.ToString());
            }

            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default) { antiAliasing = 1, filterMode = FilterMode.Point };
            target.Create();
            var cameraObject = new GameObject("capture-camera");
            owned.Add(cameraObject);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = Height / (2f * Scale);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(17, 24, 39, 255);
            camera.allowMSAA = false;
            camera.allowHDR = false;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 60f;
            camera.targetTexture = target;
            camera.enabled = false;
            var centre = layout.DeckBounds.center;
            cameraObject.transform.position = new Vector3(centre.x, centre.y + 1.4f, -10f);

            for (var i = 0; i < 4; i++)
            {
                grid.AdvanceFrames(ms - 500 + i * 125L, reduced);
                yield return null;
            }

            grid.AdvanceFrames(ms, reduced);
            camera.Render();
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false, false);
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
            texture.Apply(false);
            RenderTexture.active = previous;
            Save(texture, name);

            if (crops)
            {
                var plan = site.Plan;
                foreach (var element in plan.Elements.Where(e => e.Art.IsInfrastructure))
                {
                    Crop(texture, camera, element.Rect, 0.2f, "sc007-" + element.Kind.ToString().ToLowerInvariant());
                }

                var deck = plan.Deck;
                Crop(texture, camera, new Rect(deck.xMin - 0.5f, deck.yMin - 0.4f, 4.2f, 2.2f), 0f, "crop-deck-edge");
                Crop(texture, camera, new Rect(deck.xMin, plan.HorizonY - 0.6f, deck.width, 1.8f), 0f, "crop-skyline");
                var lamp = grid.MeshViewOf(4);
                if (lamp != null && lamp.IsConfigured)
                {
                    var p = lamp.LampWorldPosition;
                    Crop(texture, camera, new Rect(p.x - 2.2f, p.y - 2.2f, 4.4f, 4.4f), 0f, "crop-lamps-lit");
                }
            }

            Object.DestroyImmediate(texture);
            target.Release();
            Object.DestroyImmediate(target);
        }

        [UnityTest]
        public IEnumerator CaptureTheCWorld()
        {
            yield return Shoot("c-normal-stage2", 2, 0, true, false, 1000, true);
            Clean();
            yield return Shoot("c-stopped-stage2", 2, 0, false, false);
            Clean();
            yield return Shoot("c-reduced-motion-stage2", 2, 0, true, true);
            Clean();
            yield return Shoot("c-finish-tier1-stage2", 2, 1, true, false);
            Clean();
            yield return Shoot("c-stage0", 0, 0, true, false);
            Clean();
            yield return Shoot("c-stage1", 1, 0, true, false);
            foreach (var phase in new[] { 0f, 4.5f, 6f, 10.5f })
            {
                Clean();
                yield return Shoot("c-press-phase-" + phase.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', '_'), 2, 0, true, false, Mathf.RoundToInt(phase * 125f) + 1500 * 4);
            }
        }
    }
}
#endif
