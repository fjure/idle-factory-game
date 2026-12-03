#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using IdleFactory.Tests.PlayMode.F006;
using IdleFactory.Unity.Bootstrap;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// T650 (F007-C): the look owns its light in the REAL game scene. The scene has no key light and no ambient for lit meshes, so before T650 the C machines drew black there (found while capturing T629 through the shipped path).
    /// The suite loads <c>CoreGameFoundation.unity</c>, applies the F007-C profile through the shipped look views (<see cref="LookProfileWorldViews.Apply(LookProfile, PresentationSpriteCatalog)"/>, the switch path of the bootstrap) and checks that
    /// the machines render lit, that exactly one key light exists while C is active, and that leaving C restores the ambient of the look before it. The development look source and the renderer hook exist only in a development build,
    /// so the test reads the scene's view object and registers the renderer applier by hand, like <see cref="F007CWorldMeshTests"/>. Editor Play Mode only (it needs the profile assets).
    /// </summary>
    public sealed class F007CRealSceneLightTests
    {
        private const string ProfileC = "Assets/IdleFactory/Art/F007/Profiles/F007-C.asset";
        private const string ProfileA = "Assets/IdleFactory/Art/F007/Profiles/F007-A.asset";
        private static readonly Color Key = new Color(1f, 0f, 1f, 1f);

        private RunSceneRun run;
        private string root;
        private LookProfileWorldViews views;
        private LookProfile profileC;
        private RenderPipelineAsset previousPipeline;
        private Func<LookProfile, Action<string>, bool> previousApplier;
        private AmbientMode sceneAmbientMode;
        private Color sceneAmbient;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            root = RunSceneRun.NewRoot();
            run = new RunSceneRun(root, new RunSceneClock());
            profileC = AssetDatabase.LoadAssetAtPath<LookProfile>(ProfileC);
            Assert.That(profileC, Is.Not.Null);
            profileC.SpriteCatalog.UseRequirementTable(profileC.RequirementTable);
            Assert.That(profileC.SpriteCatalog.Validate(), Is.True, profileC.SpriteCatalog.Error);
            previousPipeline = QualitySettings.renderPipeline;
            previousApplier = LookRendererHook.Applier;
            LookRendererHook.Applier = (p, log) =>
            {
                QualitySettings.renderPipeline = p.WorldRendererAsset as RenderPipelineAsset;
                return QualitySettings.renderPipeline != null;
            };
            yield return run.Start(RunSceneRun.IronBytes);
            var bootstrap = run.Bootstrap;
            Assert.That(bootstrap.IsInitialized, Is.True, bootstrap.InitializationError);
            for (var frame = 0; frame < 300 && !(bootstrap.RunShell != null && bootstrap.RunShell.IsReady); frame++)
            {
                yield return null;
            }

            if (bootstrap.RuntimeHost != null)
            {
                bootstrap.RuntimeHost.enabled = false;
            }

            var field = typeof(CoreGameFoundationBootstrap).GetField("lookViews", BindingFlags.Instance | BindingFlags.NonPublic);
            views = (LookProfileWorldViews)field.GetValue(bootstrap);
            Assert.That(views, Is.Not.Null, "the real scene composes the look views");
            sceneAmbientMode = RenderSettings.ambientMode;
            sceneAmbient = RenderSettings.ambientLight;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return run.Stop();
            RunSceneRun.DeleteRoot(root);
            LookRendererHook.Applier = previousApplier;
            QualitySettings.renderPipeline = previousPipeline;
            SpriteMaterialPolicy.Explicit = null;
        }

        private static SlotVisual[] Machines(int count)
        {
            var visuals = new SlotVisual[LatticeLayoutBuilder.ShippedLocationCount];
            for (var i = 0; i < visuals.Length; i++)
            {
                visuals[i] = i < count
                    ? new SlotVisual(i, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, DeckTestRig.MinerKey, SlotGridModel.BadgeKeyOf(MachineVisualState.Running), "Running", false, false, false, 0, "Slot " + (i + 1))
                    : new SlotVisual(i, SlotCondition.Empty, SlotGridModel.SlotEmptyKey, null, null, null, false, false, false, 0, "Slot " + (i + 1));
            }

            return visuals;
        }

        private static int KeyLightCount() => UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Count(l => l.name == MeshLookLighting.KeyLightName);

        private static int DirectionalLightCount() => UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Count(l => l.type == LightType.Directional);

        [UnityTest]
        public IEnumerator TheMachinesOfLookCRenderLitInTheRealSceneNotBlack()
        {
            var bootstrap = run.Bootstrap;
            views.Apply(profileC, profileC.SpriteCatalog);
            Assert.That(views.MeshWorld, Is.Not.Null);
            var grid = bootstrap.SlotGrid;
            grid.SetProjectedPixelsPerCell(24f);
            grid.Render(Machines(3));
            for (var i = 0; i < 3; i++)
            {
                yield return null;
            }

            var view = grid.MeshViewOf(0);
            Assert.That(view, Is.Not.Null, "a Miner in the real grid draws as a mesh");
            var machineRenderers = new List<Renderer>();
            for (var slot = 0; slot < 3; slot++)
            {
                machineRenderers.AddRange(grid.MeshViewOf(slot).GetComponentsInChildren<Renderer>(false));
            }

            var camera = bootstrap.FactoryCamera;
            var bounds = machineRenderers[0].bounds;
            foreach (var renderer in machineRenderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }

            camera.orthographic = true;
            camera.transform.position = new Vector3(bounds.center.x, bounds.center.y, camera.transform.position.z);
            camera.orthographicSize = Mathf.Max(bounds.extents.y * 1.3f, bounds.extents.x * 1.3f / Mathf.Max(0.1f, camera.aspect));
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Key;
            var keep = new HashSet<Renderer>(machineRenderers);
            var disabled = new List<Renderer>();
            foreach (var renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (renderer.enabled && !keep.Contains(renderer))
                {
                    renderer.enabled = false;
                    disabled.Add(renderer);
                }
            }

            const int size = 256;
            var target = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            var texture = new Texture2D(size, size, TextureFormat.RGB24, false, false);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            Color[] pixels;
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, size, size), 0, 0, false);
                pixels = texture.GetPixels();
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                foreach (var renderer in disabled)
                {
                    if (renderer != null)
                    {
                        renderer.enabled = true;
                    }
                }

                UnityEngine.Object.Destroy(target);
                UnityEngine.Object.Destroy(texture);
            }

            // The machine pixels are every pixel that is not the key colour. Their luminance: mean and the spread of the 5th to the 95th percentile.
            var luminance = new List<float>();
            foreach (var pixel in pixels)
            {
                if (Mathf.Abs(pixel.r - Key.r) + Mathf.Abs(pixel.g - Key.g) + Mathf.Abs(pixel.b - Key.b) > 0.06f)
                {
                    luminance.Add(0.2126f * pixel.r + 0.7152f * pixel.g + 0.0722f * pixel.b);
                }
            }

            luminance.Sort();
            Assert.That(luminance.Count, Is.GreaterThan(size * size / 50), "the machines cover a visible part of the frame");
            var mean = luminance.Average();
            var spread = luminance[(int)(luminance.Count * 0.95f)] - luminance[(int)(luminance.Count * 0.05f)];
            Debug.Log("T650 machine pixels: n=" + luminance.Count + " meanLuminance=" + mean.ToString("F3") + " p5-p95 spread=" + spread.ToString("F3"));
            Assert.That(mean, Is.GreaterThan(0.12f), "the machines are lit, not black (mean luminance " + mean.ToString("F3") + ")");
            Assert.That(spread, Is.GreaterThan(0.10f), "light, mid and shade separate on the machines (p5-p95 spread " + spread.ToString("F3") + ")");
        }

        [UnityTest]
        public IEnumerator SwitchingCToAToCKeepsExactlyOneKeyLightWhileCIsActiveAndRestoresTheAmbientOfTheLookBeforeIt()
        {
            var profileA = AssetDatabase.LoadAssetAtPath<LookProfile>(ProfileA);
            Assert.That(profileA, Is.Not.Null);
            profileA.SpriteCatalog.UseRequirementTable(profileA.RequirementTable);
            Assert.That(profileA.SpriteCatalog.Validate(), Is.True, profileA.SpriteCatalog.Error);
            var directionalBefore = DirectionalLightCount();
            Assert.That(KeyLightCount(), Is.EqualTo(0), "the real scene itself has no look C key light");

            views.Apply(profileC, profileC.SpriteCatalog);
            Assert.That(KeyLightCount(), Is.EqualTo(1));
            Assert.That(DirectionalLightCount(), Is.EqualTo(directionalBefore + 1));
            Assert.That(RenderSettings.ambientMode, Is.EqualTo(AmbientMode.Flat));
            Assert.That(RenderSettings.ambientLight, Is.EqualTo(DuskKeyLight.AmbientColour));
            var key = MeshLookLighting.KeyLight;
            Assert.That(key.type, Is.EqualTo(LightType.Directional));
            Assert.That(key.shadows, Is.EqualTo(LightShadows.None));
            Assert.That(key.color, Is.EqualTo(DuskKeyLight.Colour));

            views.Apply(profileC, profileC.SpriteCatalog);
            Assert.That(KeyLightCount(), Is.EqualTo(1), "a repeated C apply does not duplicate the light");

            views.Apply(profileA, profileA.SpriteCatalog);
            Assert.That(KeyLightCount(), Is.EqualTo(0), "no key light after switching to a sprite look");
            Assert.That(RenderSettings.ambientMode, Is.EqualTo(sceneAmbientMode));
            Assert.That(RenderSettings.ambientLight, Is.EqualTo(sceneAmbient), "the ambient of the look before C is back");

            views.Apply(profileC, profileC.SpriteCatalog);
            Assert.That(KeyLightCount(), Is.EqualTo(1));
            Assert.That(RenderSettings.ambientLight, Is.EqualTo(DuskKeyLight.AmbientColour));

            views.Apply(run.Bootstrap.LookProfiles.ActiveCatalog);
            Assert.That(KeyLightCount(), Is.EqualTo(0), "the catalog overload (F006) also restores");
            Assert.That(RenderSettings.ambientMode, Is.EqualTo(sceneAmbientMode));
            Assert.That(RenderSettings.ambientLight, Is.EqualTo(sceneAmbient));
            Assert.That(DirectionalLightCount(), Is.EqualTo(directionalBefore));
            yield return null;
            Assert.That(UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Count(l => l.name == MeshLookLighting.KeyLightName), Is.EqualTo(0), "the replaced lights are destroyed, not only hidden");
        }

        [UnityTest]
        public IEnumerator TheKeyLightIsDestroyedWithTheMeshWorldWhenTheSceneUnloads()
        {
            views.Apply(profileC, profileC.SpriteCatalog);
            Assert.That(KeyLightCount(), Is.EqualTo(1));
            yield return run.Stop();
            yield return null;
            Assert.That(KeyLightCount(), Is.EqualTo(0), "the light goes with the world");
            Assert.That(RenderSettings.ambientLight, Is.EqualTo(sceneAmbient), "and the ambient is restored");
            // TearDown calls Stop again; it is safe on an unloaded scene.
        }
    }
}
#endif
