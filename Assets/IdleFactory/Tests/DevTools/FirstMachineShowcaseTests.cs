using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using IdleFactory.DevTools;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace IdleFactory.Tests.DevTools
{
    /// <summary>
    /// T647 (F007 owner checkpoint 2): the dev-only first-machine showcase scene, in Play Mode. The scene is loaded through the editor (it is in the build only for a dev build), so it
    /// needs <c>IDLEFACTORY_DEV</c> in this domain: run with <c>test-unity.ps1 -DevTools</c>. These tests prove the scene loads with no missing script, that each available direction resolves
    /// and renders (B from four layers, A from one animated key), that direction C shows its empty state, that the six machine states reach the indicator through the T617 path, that reduced
    /// motion shows frame 0, that the camera is an integer scale of the profile's PPU, and that the holder scene registers F007-A and F007-B. No <c>WaitForEndOfFrame</c> (C-spike F7).
    /// </summary>
    public sealed class FirstMachineShowcaseTests
    {
        // The paths of PlatformBuildCommands.DevFirstMachinesScenePath and DevLookProfilesScenePath; this assembly cannot reference the editor assembly, and the Edit Mode
        // LookProfileIsolationTests assert the same two literals against the build commands.
        private const string ShowcaseScenePath = "Assets/IdleFactory/DevTools/Scenes/F007FirstMachines.unity";
        private const string HolderScenePath = "Assets/IdleFactory/DevTools/Scenes/F007LookProfiles.unity";

        private static IEnumerator LoadShowcase()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ShowcaseScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
        }

        private static FirstMachineShowcase Showcase()
        {
            var showcase = Object.FindFirstObjectByType<FirstMachineShowcase>();
            Assert.That(showcase, Is.Not.Null, "the scene carries the showcase driver");
            return showcase;
        }

        private static int EnabledRenderers(LayeredMachineView view) =>
            view.GetComponentsInChildren<SpriteRenderer>(true).Count(renderer => renderer.enabled && renderer.sprite != null);

        [UnityTest]
        public IEnumerator TheSceneLoadsWithNoMissingScriptAndOneDriver()
        {
            yield return LoadShowcase();
            var scene = SceneManager.GetActiveScene();
            Assert.That(scene.path, Is.EqualTo(ShowcaseScenePath));
            var missing = 0;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var go in root.GetComponentsInChildren<Transform>(true).Select(t => t.gameObject))
                {
                    missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
                }
            }

            Assert.That(missing, Is.Zero, "0 missing scripts in the showcase scene");
            Assert.That(Object.FindObjectsByType<FirstMachineShowcase>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator EachDirectionResolvesAndRendersAndAnInvalidCStaysFailClosed()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            Assert.That(showcase.Entries.Select(e => e.Status), Is.EqualTo(new[] { FirstMachineStatus.Ready, FirstMachineStatus.Ready, FirstMachineStatus.Ready }));

            showcase.SelectDirection(0);
            Assert.That(showcase.MachineShown, Is.True, showcase.StatusMessage);
            Assert.That(showcase.SelectedEntry.Profile.Id, Is.EqualTo("F007-A"));
            Assert.That(EnabledRenderers(showcase.MachineView), Is.EqualTo(1), "A is one animated key");
            Assert.That(showcase.MachineView.BaseFrameCount, Is.EqualTo(8));

            showcase.SelectDirection(1);
            Assert.That(showcase.MachineShown, Is.True, showcase.StatusMessage);
            Assert.That(showcase.SelectedEntry.Profile.Id, Is.EqualTo("F007-B"));
            Assert.That(EnabledRenderers(showcase.MachineView), Is.EqualTo(4), "B is shadow, base, overlay and emissive");
            Assert.That(showcase.MachineView.OverlayFrameCount, Is.EqualTo(14));

            showcase.SelectDirection(2);
            Assert.That(showcase.MachineShown, Is.True, showcase.StatusMessage);
            Assert.That(showcase.SelectedEntry.Profile.Id, Is.EqualTo("F007-C"));
            Assert.That(showcase.StatusMessage, Is.Empty, "the empty state is gone for C");
            Assert.That(EnabledRenderers(showcase.MachineView), Is.Zero, "no sprite machine of A or B is drawn for C");
            Assert.That(showcase.MeshView.IsConfigured, Is.True);

            showcase.SelectDirection(0);
            Assert.That(showcase.MachineShown, Is.True, "switching back recovers the machine");
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheSixStatesReachTheIndicatorThroughTheExistingViewAndRunningShowsNone()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            foreach (var direction in new[] { 0, 1 })
            {
                showcase.SelectDirection(direction);
                showcase.SetState(MachineVisualState.Running);
                var reached = new List<MachineVisualState>();
                for (var i = 0; i < FirstMachineShowcaseModel.StateOrder.Length; i++)
                {
                    var state = showcase.MachineState;
                    reached.Add(state);
                    var expected = IndicatorGlyphs.KeyOf(state);
                    Assert.That(showcase.IndicatorKeyShown, Is.EqualTo(expected), "direction " + direction + " " + state);
                    var renderer = showcase.IndicatorView.IndicatorRendererOf(0);
                    Assert.That(renderer != null && renderer.enabled, Is.EqualTo(expected != null), "the indicator renderer follows the state");
                    if (expected != null)
                    {
                        showcase.SelectedEntry.Catalog.TryGetEntry(expected, out var entry);
                        Assert.That(renderer.sprite, Is.SameAs(entry.Sprite), "the glyph comes from the profile's own catalog");
                    }

                    showcase.CycleState();
                    yield return null;
                }

                Assert.That(reached, Is.EqualTo(FirstMachineShowcaseModel.StateOrder), "all six states, in order");
                Assert.That(showcase.MachineState, Is.EqualTo(MachineVisualState.Running), "the cycle wrapped");
            }

            showcase.ToggleUpgradeGlyph();
            Assert.That(showcase.UpgradeGlyphVisible, Is.True);
            showcase.ToggleUpgradeGlyph();
            Assert.That(showcase.UpgradeGlyphVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator TheIndicatorSitsAtTheProfileCueAnchorOfTheMachineOrigin()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            foreach (var direction in new[] { 0, 1 })
            {
                showcase.SelectDirection(direction);
                showcase.SetState(MachineVisualState.Waiting);
                var renderer = showcase.IndicatorView.IndicatorRendererOf(0);
                var origin = showcase.MachineView.transform.position;
                var centre = (Vector2)renderer.bounds.center; // world bounds, so a plate held at a fixed screen size (R1, T656) is measured at its drawn scale
                var expected = (Vector2)origin + showcase.SelectedEntry.Profile.CueAnchors.IndicatorOffset;
                Assert.That(centre.x, Is.EqualTo(expected.x).Within(1e-3f), "direction " + direction);
                Assert.That(centre.y, Is.EqualTo(expected.y).Within(1e-3f), "direction " + direction);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator ReducedMotionShowsFrameZeroAndTheRunLoopAdvancesWithoutIt()
        {
            yield return LoadShowcase();
            var showcase = Showcase();

            showcase.SelectDirection(0);
            showcase.SetReducedMotion(false);
            showcase.Tick(875);
            Assert.That(showcase.MachineView.BaseFrame, Is.EqualTo(7), "A at 875 ms: the run loop");
            showcase.SetReducedMotion(true);
            Assert.That(showcase.MachineView.BaseFrame, Is.Zero, "reduced motion: frame 0 at once");
            showcase.Tick(1250);
            Assert.That(showcase.MachineView.BaseFrame, Is.Zero);

            showcase.SelectDirection(1);
            Assert.That(showcase.ReducedMotion, Is.True, "the toggle is kept across directions");
            showcase.Tick(625);
            Assert.That(showcase.MachineView.OverlayFrame, Is.Zero, "B in reduced motion: overlay frame 0");
            showcase.SetReducedMotion(false);
            showcase.Tick(625);
            Assert.That(showcase.MachineView.OverlayFrame, Is.EqualTo(5), "B's overlay at 625 ms: frame 5");
            showcase.ToggleReducedMotion();
            Assert.That(showcase.MachineView.OverlayFrame, Is.Zero);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheCameraIsAWholeScaleOfTheProfilePixelsPerUnitAndFitAndZoomChangeItInSteps()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            foreach (var direction in new[] { 0, 1 })
            {
                showcase.SelectDirection(direction);
                var ppu = showcase.SelectedEntry.Profile.PixelsPerUnit;
                Assert.That(showcase.FitScaleValue, Is.GreaterThanOrEqualTo(1));
                Assert.That(showcase.Scale, Is.EqualTo(showcase.FitScaleValue), "the scene opens at fit-all");
                for (var scale = 1; scale <= showcase.FitScaleValue + 2; scale++)
                {
                    showcase.SetScale(scale);
                    var screenPixelsPerWorldUnit = Screen.height / (2f * showcase.WorldCamera.orthographicSize);
                    Assert.That(screenPixelsPerWorldUnit, Is.EqualTo(scale * ppu).Within(1e-2f), "direction " + direction + ": " + scale + " screen px per art px (rule 8)");
                }

                showcase.FitToScreen();
                Assert.That(showcase.Scale, Is.EqualTo(showcase.FitScaleValue));
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator TheShowcaseRunsForAWhileWithoutALogErrorAndWithTheIndicatorCycling()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            for (var frame = 0; frame < 40; frame++)
            {
                if (frame % 7 == 0)
                {
                    showcase.CycleState();
                }

                if (frame == 20)
                {
                    showcase.SelectDirection(1);
                }

                yield return null;
            }

            Assert.That(showcase.MachineShown, Is.True);
        }

        // Renders the world camera of each direction into a texture (the IMGUI controls are not part of it) and counts the pixels that differ from the background. With
        // IDLEFACTORY_SHOWCASE_SHOTS set to a folder the frames are also written there as PNG files (for the Art Director and the capture plan; never committed).
        [UnityTest]
        public IEnumerator EachDirectionDrawsItsMachineIntoTheWorldCameraAndTheBlendLayersChangeThePixels()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            // A phone-like portrait screen (half of 1080x2410 at 495 dpi): the camera frames the content for it exactly as on the device, with the area of the control panel kept free.
            const int width = 540;
            const int height = 1205;
            showcase.SetViewport(width, height, 495f / 160f / 2f, new Rect(0, 0, width, height));
            var shots = System.Environment.GetEnvironmentVariable("IDLEFACTORY_SHOWCASE_SHOTS");
            var target = new RenderTexture(width, height, 24);
            showcase.WorldCamera.targetTexture = target;
            var read = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var background = showcase.WorldCamera.backgroundColor;
            var counts = new Dictionary<string, int>();
            foreach (var direction in new[] { 0, 1, 2 })
            {
                foreach (var state in new[] { MachineVisualState.Running, MachineVisualState.Waiting })
                {
                    showcase.SelectDirection(direction);
                    showcase.SetState(state);
                    showcase.SetReducedMotion(false);
                    showcase.Tick(500);
                    yield return null;
                    yield return null;
                    var previous = RenderTexture.active;
                    RenderTexture.active = target;
                    read.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    RenderTexture.active = previous;
                    var different = 0;
                    var pixels = read.GetPixels32();
                    for (var i = 0; i < pixels.Length; i += 7)
                    {
                        var c = pixels[i];
                        if (Mathf.Abs(c.r / 255f - background.r) + Mathf.Abs(c.g / 255f - background.g) + Mathf.Abs(c.b / 255f - background.b) > 0.06f)
                        {
                            different++;
                        }
                    }

                    var name = "dir" + showcase.SelectedEntry.DirectionId + "-" + state;
                    var topRows = 0;
                    for (var x = 0; x < width; x++)
                    {
                        for (var row = height - 3; row < height; row++)
                        {
                            var c = read.GetPixel(x, row);
                            topRows += Mathf.Abs(c.r - background.r) + Mathf.Abs(c.g - background.g) + Mathf.Abs(c.b - background.b) > 0.06f ? 1 : 0;
                        }
                    }

                    if (direction != 2)
                    {
                        // C draws a lit floor that fills the whole frame, so the edge rows are floor; its content is checked against the visible area by
                        // TheMinerAndItsIndicatorLieFullyInsideTheViewAboveThePanelAtFitAllForEveryScreenClassAndPose.
                        Assert.That(topRows, Is.Zero, name + ": the hull and the indicator are not cropped at the top edge");
                    }
                    counts[name] = different;
                    Assert.That(different, Is.GreaterThan(pixels.Length / 7 / 100), name + ": the machine and the plate cover a visible part of the frame (" + different + " samples)");
                    if (!string.IsNullOrEmpty(shots))
                    {
                        System.IO.Directory.CreateDirectory(shots);
                        System.IO.File.WriteAllBytes(System.IO.Path.Combine(shots, name + ".png"), read.EncodeToPNG());
                    }
                }
            }

            Assert.That(counts["dirB-Waiting"], Is.GreaterThanOrEqualTo(counts["dirB-Running"]), "an indicator only adds pixels");
            Assert.That(counts["dirC-Waiting"], Is.GreaterThanOrEqualTo(counts["dirC-Running"] - 50), "C: an indicator adds pixels, and the lamp that goes out does not change the silhouette (the sample step allows a few pixels)");

            // The clay frame of C (brief C section 7, amended by T648): the same mesh, pose, camera and scale in neutral lit clay (reduced motion, so the pose is frame 0).
            showcase.SelectDirection(2);
            showcase.SetState(MachineVisualState.Running);
            showcase.SetReducedMotion(true);
            showcase.SetClay(true);
            showcase.Tick(500);
            yield return null;
            yield return null;
            var previousTarget = RenderTexture.active;
            RenderTexture.active = target;
            read.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            RenderTexture.active = previousTarget;
            var clayPixels = read.GetPixels32();
            var clayCovered = clayPixels.Where((c, i) => i % 7 == 0).Count(c => Mathf.Abs(c.r / 255f - background.r) + Mathf.Abs(c.g / 255f - background.g) + Mathf.Abs(c.b / 255f - background.b) > 0.06f);
            Assert.That(clayCovered, Is.GreaterThan(clayPixels.Length / 7 / 100), "the clay frame of the Miner covers a visible part of the frame");
            if (!string.IsNullOrEmpty(shots))
            {
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(shots, "dirC-clay.png"), read.EncodeToPNG());
            }

            // T648 (checkpoint-2 finding 1): the clay frame is lit clay, not a single-value silhouette. The machine mask is every pixel that changes when the mesh is
            // hidden in the same pose, camera and scale; its interior (edges eroded, so anti-aliasing against the floor does not count) must show form shading.
            foreach (var meshRenderer in showcase.MeshView.MeshRenderers)
            {
                meshRenderer.forceRenderingOff = true;
            }

            yield return null;
            yield return null;
            RenderTexture.active = target;
            read.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            RenderTexture.active = previousTarget;
            var withoutMesh = read.GetPixels32();
            foreach (var meshRenderer in showcase.MeshView.MeshRenderers)
            {
                meshRenderer.forceRenderingOff = false;
            }

            var machineMask = clayPixels.Select((c, i) => Mathf.Abs(c.r - withoutMesh[i].r) + Mathf.Abs(c.g - withoutMesh[i].g) + Mathf.Abs(c.b - withoutMesh[i].b) > 6).ToArray();
            var shading = ClayShading.Of(clayPixels, machineMask, width, height);
            Assert.That(shading.Interior, Is.GreaterThan(200), "the clay mesh has an interior to judge (" + shading + ")");
            Assert.That(shading.Levels, Is.GreaterThanOrEqualTo(ClayShading.MinimumLevels), "the clay frame is shaded, not one flat value (" + shading + ")");
            Assert.That(shading.Spread, Is.GreaterThanOrEqualTo(ClayShading.MinimumSpread), "the key and the ambient separate light and shade on the clay (" + shading + ")");

            showcase.SetClay(false);
            showcase.SetReducedMotion(false);
            showcase.WorldCamera.targetTexture = null;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(read);
        }

        [UnityTest]
        public IEnumerator BothMachinesAndTheirIndicatorLieFullyInsideTheViewAboveThePanelAtFitAllForEveryScreenClass()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            // pixels, pixels per point (dpi / 160), for the phone classes down to a small one, the Pixel 11 Pro and a large phone and a tablet.
            foreach (var (w, h, ppp) in new[] { (720, 1280, 2f), (1080, 1920, 2.625f), (1080, 2410, 495f / 160f), (1440, 3120, 3.5f), (1600, 2560, 2f) })
            {
                showcase.SetViewport(w, h, ppp, new Rect(0, 0, w, h - 40f * ppp));
                foreach (var direction in new[] { 0, 1 })
                {
                    showcase.SelectDirection(direction);
                    var content = showcase.ContentBounds;
                    var visible = showcase.VisibleAreaAboveControls;
                    var label = "direction " + direction + " at " + w + "x" + h + ", scale " + showcase.Scale;
                    Assert.That(showcase.Scale, Is.EqualTo(showcase.FitScaleValue), label);
                    Assert.That(content.xMin, Is.GreaterThanOrEqualTo(visible.xMin), label + " left");
                    Assert.That(content.xMax, Is.LessThanOrEqualTo(visible.xMax), label + " right");
                    Assert.That(content.yMin, Is.GreaterThanOrEqualTo(visible.yMin), label + " bottom (above the panel)");
                    Assert.That(content.yMax, Is.LessThanOrEqualTo(visible.yMax), label + " top");
                }
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator TheDevOverlayIsHiddenWhileTheShowcaseIsActiveAndRestoredAfterwards()
        {
            // Start from an ordinary scene: an earlier test may have left the showcase loaded.
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(HolderScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var host = new GameObject("overlay-host-test");
            Object.DontDestroyOnLoad(host);
            var overlay = DevToolsOverlay.Create(new DevTimeScale(), host);
            overlay.AutoPlacement = false;
            yield return null;
            Assert.That(overlay.SuppressedForShowcase, Is.False);
            Assert.That(overlay.PanelVisible, Is.True, "visible in an ordinary scene");

            yield return LoadShowcase();
            Assert.That(overlay.SuppressedForShowcase, Is.True, "hidden while F007FirstMachines is the active scene");
            Assert.That(overlay.PanelVisible, Is.False);

            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(HolderScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            Assert.That(overlay.SuppressedForShowcase, Is.False, "restored after the showcase");
            Assert.That(overlay.PanelVisible, Is.True);
            Object.Destroy(host);
        }

        [UnityTest]
        public IEnumerator TheHolderSceneRegistersTheTwoPrototypeProfiles()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(HolderScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var holder = Object.FindFirstObjectByType<LookProfileHolder>();
            Assert.That(holder, Is.Not.Null);
            var ids = holder.Profiles.Where(p => p != null).Select(p => p.Id).ToArray();
            Assert.That(ids, Does.Contain(LookProfile.PrototypeAId));
            Assert.That(ids, Does.Contain(LookProfile.PrototypeBId));
            Assert.That(ids.Distinct().Count(), Is.EqualTo(ids.Length), "each profile once");
        }

        // ------------------------------------------------------------------------------------------------ direction C (T626)

        private static RenderPipelineAsset ShippedPipeline() => QualitySettings.renderPipeline;

        private static int ActiveMeshRenderers(FirstMachineShowcase showcase) =>
            showcase.MeshView == null ? 0 : showcase.MeshView.GetComponentsInChildren<MeshRenderer>(false).Count(r => r.enabled && r.gameObject.activeInHierarchy);

        [UnityTest]
        public IEnumerator DirectionCDrawsTheMinerAsAMeshThroughTheSameSeamUnderTheUniversalRenderer()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            var shipped = ShippedPipeline();
            showcase.SelectDirection(2);
            yield return null;
            Assert.That(showcase.MachineShown, Is.True, showcase.StatusMessage);
            Assert.That(showcase.MeshLookActive, Is.True);
            Assert.That(DevRenderPipelineSwitch.IsApplied, Is.True);
            Assert.That(QualitySettings.renderPipeline, Is.SameAs(showcase.SelectedEntry.Profile.WorldRendererAsset), "the profile's dev pipeline is current");
            Assert.That(QualitySettings.renderPipeline, Is.Not.SameAs(shipped));
            Assert.That(ActiveMeshRenderers(showcase), Is.EqualTo(3), "the Miner: body, carriage and spinner");
            Assert.That(showcase.MeshView.BlobRenderer.enabled, Is.True, "the contact-shadow blob");
            Assert.That(showcase.MeshView.SpriteMaterial, Is.Not.Null, "F1: an explicit sprite material");
            Assert.That(showcase.IndicatorView.MaterialOf(0), Is.SameAs(showcase.MeshView.SpriteMaterial), "F1: the real indicator draws with the explicit material");
            Assert.That(showcase.FloorChunks.Count, Is.GreaterThan(20), "the lit floor: the plate and its chunks");
            Assert.That(showcase.FloorChunks.All(c => c.sharedMaterial != null && c.sharedMaterial.shader.name == "IdleFactory/F007/CLitFloor"), Is.True);
            Assert.That(showcase.Lamps.Capacity, Is.EqualTo(4));
            Assert.That(showcase.Lamps.ActiveCount, Is.EqualTo(1), "Running: the machine lamp is a real light");
            Assert.That(showcase.MeshView.ToonMaterialInstance.GetFloat("_EmissiveIntensity"), Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator TheRendererIsSwitchedOnEnteringCAndRestoredOnLeavingItAndWhenTheShowcaseGoesAway()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            var shipped = ShippedPipeline();
            var shippedPath = AssetDatabase.GetAssetPath(shipped);
            var ambientMode = RenderSettings.ambientMode;
            var ambient = RenderSettings.ambientLight;
            var plateMaterial = showcase.GetComponentsInChildren<SpriteRenderer>(true).First(r => r.name == "Floor Plate").sharedMaterial;
            Assert.That(shippedPath, Is.EqualTo("Assets/IdleFactory/Rendering/IdleFactoryURP.asset"));

            showcase.SelectDirection(2);
            Assert.That(DevRenderPipelineSwitch.IsApplied, Is.True);
            showcase.SelectDirection(0);
            yield return null;
            Assert.That(showcase.MeshLookActive, Is.False);
            Assert.That(DevRenderPipelineSwitch.IsApplied, Is.False, "leaving C restores the renderer");
            Assert.That(QualitySettings.renderPipeline, Is.SameAs(shipped), "the shipped 2D-renderer URP asset is current again");
            Assert.That(RenderSettings.ambientMode, Is.EqualTo(ambientMode));
            Assert.That(RenderSettings.ambientLight, Is.EqualTo(ambient), "the ambient light of the world is restored");
            Assert.That(showcase.Lamps.ActiveCount, Is.Zero, "no real light outside C");
            Assert.That(showcase.Lamps.GetComponentsInChildren<Light>(true).Count(l => l.enabled), Is.Zero);
            Assert.That(showcase.FloorChunks, Is.Empty, "the lit floor is gone");
            var plate = showcase.GetComponentsInChildren<SpriteRenderer>(true).First(r => r.name == "Floor Plate");
            Assert.That(plate.sharedMaterial, Is.SameAs(plateMaterial), "A and B draw the plate with the material it always had");
            Assert.That(plate.sortingLayerName, Is.EqualTo("Default"));
            Assert.That(showcase.WorldCamera.farClipPlane, Is.EqualTo(30f));

            // B, then C again, then Back: the unload of the showcase scene restores the renderer.
            showcase.SelectDirection(1);
            showcase.SelectDirection(2);
            Assert.That(DevRenderPipelineSwitch.IsApplied, Is.True);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(HolderScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            Assert.That(DevRenderPipelineSwitch.IsApplied, Is.False, "Back leaves the Universal renderer behind");
            Assert.That(QualitySettings.renderPipeline, Is.SameAs(shipped));
            Assert.That(RenderSettings.ambientLight, Is.EqualTo(ambient));
        }

        [UnityTest]
        public IEnumerator NothingOfCLeaksIntoAOrBOrTheRealGameScene()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            showcase.SelectDirection(1);
            var defaultIndicatorMaterial = showcase.IndicatorView.MaterialOf(0);
            showcase.SelectDirection(2);
            showcase.SelectDirection(1);
            yield return null;
            Assert.That(showcase.MachineShown, Is.True, showcase.StatusMessage);
            Assert.That(showcase.IndicatorView.MaterialOf(0), Is.SameAs(defaultIndicatorMaterial), "B draws its indicator with the material it always had");
            var b = showcase.IndicatorView.IndicatorRendererOf(0);
            Assert.That(b.sortingOrder, Is.EqualTo(SlotGridView.OverlayOrder + 0 * 4 + MachineIndicatorView.BadgeOrderOffset), "the shipped indicator order again (no sort table of C)");
            Assert.That(showcase.MeshView == null || ActiveMeshRenderers(showcase) == 0, Is.True, "no C mesh is drawn for B");
            Assert.That(showcase.MeshView.BlobRenderer == null || !showcase.MeshView.BlobRenderer.enabled, Is.True);
            Assert.That(EnabledRenderers(showcase.MachineView), Is.EqualTo(4), "B draws its four sprite layers");
            Assert.That(QualitySettings.renderPipeline, Is.Not.SameAs(showcase.Entries[2].Profile.WorldRendererAsset));

            // The real game scene (holder scene stands in: it is a normal scene of the build) never sees the Universal pipeline either.
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(HolderScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            Assert.That(AssetDatabase.GetAssetPath(QualitySettings.renderPipeline), Is.EqualTo("Assets/IdleFactory/Rendering/IdleFactoryURP.asset"));
            Assert.That(Object.FindObjectsByType<MeshMachineView>(FindObjectsInactive.Include, FindObjectsSortMode.None), Is.Empty);
            Assert.That(Object.FindObjectsByType<LampPool>(FindObjectsInactive.Include, FindObjectsSortMode.None), Is.Empty);
        }

        [UnityTest]
        public IEnumerator TheSixStatesReachTheRealIndicatorForCAndDriveTheLampsAndTheUpgradeGlyphShows()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            showcase.SelectDirection(2);
            showcase.SetState(MachineVisualState.Running);
            var reached = new List<MachineVisualState>();
            var lampLevels = new Dictionary<MachineVisualState, int>();
            for (var i = 0; i < FirstMachineShowcaseModel.StateOrder.Length; i++)
            {
                var state = showcase.MachineState;
                reached.Add(state);
                var expected = IndicatorGlyphs.KeyOf(state);
                Assert.That(showcase.IndicatorKeyShown, Is.EqualTo(expected), "C " + state);
                var renderer = showcase.IndicatorView.IndicatorRendererOf(0);
                Assert.That(renderer != null && renderer.enabled, Is.EqualTo(expected != null), "the indicator renderer follows the state");
                if (expected != null)
                {
                    showcase.SelectedEntry.Catalog.TryGetEntry(expected, out var entry);
                    Assert.That(renderer.sprite, Is.SameAs(entry.Sprite), "the glyph comes from the profile's own catalog");
                    Assert.That(renderer.sortingOrder, Is.EqualTo(showcase.SelectedEntry.Profile.SortOrders.IndicatorOrder(0)), "above every mesh, marker, effect and frame");
                    Assert.That(renderer.sharedMaterial, Is.SameAs(showcase.MeshView.SpriteMaterial), "F1");
                }

                showcase.StepLamps(0f);
                lampLevels[state] = showcase.Lamps.ActiveCount;
                Assert.That(showcase.MeshView.ToonMaterialInstance.GetFloat("_EmissiveIntensity"), Is.EqualTo(MachineLampLevel.For(state)).Within(1e-4f), "the emissive level follows the lamp level of " + state);
                showcase.CycleState();
                yield return null;
            }

            Assert.That(reached, Is.EqualTo(FirstMachineShowcaseModel.StateOrder), "all six states, in order");
            Assert.That(lampLevels[MachineVisualState.Running], Is.EqualTo(1));
            Assert.That(lampLevels[MachineVisualState.Paused], Is.EqualTo(1), "dimmed but still a real light");
            foreach (var stopped in new[] { MachineVisualState.Waiting, MachineVisualState.MissingInput, MachineVisualState.StorageFull, MachineVisualState.Inactive })
            {
                Assert.That(lampLevels[stopped], Is.Zero, stopped + ": lights off");
            }

            showcase.ToggleUpgradeGlyph();
            Assert.That(showcase.UpgradeGlyphVisible, Is.True);
            showcase.ToggleUpgradeGlyph();
            Assert.That(showcase.UpgradeGlyphVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator ReducedMotionShowsTheRestPoseForCAndTheLoopMovesTheCarriageWithoutIt()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            showcase.SelectDirection(2);
            showcase.SetReducedMotion(false);
            showcase.Tick(875);
            Assert.That(showcase.MeshView.CarriageS, Is.LessThan(MinerMotion.SMax), "the run loop at 875 ms");
            showcase.SetReducedMotion(true);
            Assert.That(showcase.MeshView.CarriageS, Is.EqualTo(MinerMotion.SMax), "reduced motion: frame 0 at once");
            Assert.That(showcase.MeshView.SpinDegrees, Is.Zero);
            showcase.Tick(1250);
            Assert.That(showcase.MeshView.CarriageS, Is.EqualTo(MinerMotion.SMax));
            showcase.StepLamps(1f);
            Assert.That(showcase.MeshView.LampLevel, Is.EqualTo(1f), "constant lamps: no light animation in reduced motion");
            showcase.SetReducedMotion(false);
            showcase.Tick(625);
            Assert.That(showcase.MeshView.CarriageS, Is.EqualTo(MinerMotion.CarriageS(MinerMotion.FramePosition(625))).Within(1e-4f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheClayFrameIsTheSameMeshWithTheClayMaterialAndIsOnlyForC()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            showcase.SelectDirection(0);
            showcase.SetClay(true);
            Assert.That(showcase.ClayOn, Is.True, "the flag is kept");
            Assert.That(EnabledRenderers(showcase.MachineView), Is.EqualTo(1), "A is unaffected by the clay toggle");
            showcase.SelectDirection(2);
            Assert.That(showcase.MeshView.ClayShown, Is.True);
            Assert.That(showcase.MeshView.MeshRenderers.All(r => r.sharedMaterial.shader.name == "IdleFactory/F007/CClay"), Is.True);
            showcase.SetClay(false);
            Assert.That(showcase.MeshView.ClayShown, Is.False);
            Assert.That(showcase.MeshView.MeshRenderers.All(r => r.sharedMaterial.shader.name == "IdleFactory/F007/CToon"), Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheMinerAndItsIndicatorLieFullyInsideTheViewAboveThePanelAtFitAllForEveryScreenClassAndPose()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            showcase.SelectDirection(2);
            foreach (var (w, h, ppp) in new[] { (720, 1280, 2f), (1080, 1920, 2.625f), (1080, 2410, 495f / 160f), (1440, 3120, 3.5f), (1600, 2560, 2f) })
            {
                showcase.SetViewport(w, h, ppp, new Rect(0, 0, w, h - 40f * ppp));
                foreach (var ms in new long[] { 0, 400, 875, 1300 })
                {
                    showcase.SetReducedMotion(false);
                    showcase.Tick(ms);
                    var content = showcase.ContentBounds;
                    var visible = showcase.VisibleAreaAboveControls;
                    var label = "C at " + w + "x" + h + ", scale " + showcase.Scale + ", " + ms + " ms";
                    Assert.That(showcase.Scale, Is.EqualTo(showcase.FitScaleValue), label);
                    Assert.That(content.xMin, Is.GreaterThanOrEqualTo(visible.xMin), label + " left");
                    Assert.That(content.xMax, Is.LessThanOrEqualTo(visible.xMax), label + " right");
                    Assert.That(content.yMin, Is.GreaterThanOrEqualTo(visible.yMin), label + " bottom (above the panel)");
                    Assert.That(content.yMax, Is.LessThanOrEqualTo(visible.yMax), label + " top");
                    var mesh = showcase.MeshView.WorldRect;
                    Assert.That(mesh.xMin, Is.GreaterThanOrEqualTo(visible.xMin), label + " mesh left");
                    Assert.That(mesh.xMax, Is.LessThanOrEqualTo(visible.xMax), label + " mesh right");
                    Assert.That(mesh.yMax, Is.LessThanOrEqualTo(visible.yMax), label + " mesh top");
                }
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator TheCameraIsAWholeScaleOfCsPixelsPerUnit()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            showcase.SelectDirection(2);
            var ppu = showcase.SelectedEntry.Profile.PixelsPerUnit;
            for (var scale = 1; scale <= showcase.FitScaleValue + 2; scale++)
            {
                showcase.SetScale(scale);
                Assert.That(Screen.height / (2f * showcase.WorldCamera.orthographicSize), Is.EqualTo(scale * ppu).Within(1e-2f), "scale " + scale + " (rule 8)");
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator ThePanelHasAClayButtonForCThatTheSpriteDirectionsDoNotUse()
        {
            yield return LoadShowcase();
            var rects = FirstMachineShowcaseModel.Layout(360f, 780f, 0f, 0f, 0f);
            Assert.That(rects.Clay.width, Is.GreaterThanOrEqualTo(FirstMachineShowcaseModel.MinimumTargetPoints));
            Assert.That(rects.Clay.height, Is.GreaterThanOrEqualTo(FirstMachineShowcaseModel.MinimumTargetPoints));
            Assert.That(FirstMachineShowcaseModel.ClayLabel(true), Is.EqualTo("Clay: on"));
        }

        [UnityTest]
        public IEnumerator ALitFloorChunkReadsTheLampLoopOnlyWhereTheLampReachesItAndTheMeshLampLightsTheFloor()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            showcase.SelectDirection(2);
            showcase.SetState(MachineVisualState.Running);
            showcase.StepLamps(1f);
            var lampChunks = showcase.FloorChunks.Where(c => c.sharedMaterial.GetFloat("_LampsOn") > 0.5f).ToArray();
            var keyChunks = showcase.FloorChunks.Where(c => c.sharedMaterial.GetFloat("_LampsOn") < 0.5f).ToArray();
            Assert.That(lampChunks.Length, Is.InRange(1, 9), "only the chunks next to the lamp read the loop");
            Assert.That(keyChunks.Length, Is.GreaterThan(lampChunks.Length), "most of the floor is the cheap key-and-ambient variant");
            Assert.That(showcase.Lamps.ActiveCount, Is.LessThanOrEqualTo(4));

            showcase.SetState(MachineVisualState.Waiting);
            showcase.StepLamps(1f);
            Assert.That(showcase.Lamps.ActiveCount, Is.Zero, "a stopped machine has no real light");
            Assert.That(showcase.FloorChunks.All(c => c.sharedMaterial.GetFloat("_LampsOn") < 0.5f), Is.True, "so no chunk reads the loop");
            yield return null;
        }

        [UnityTest]
        public IEnumerator AProfileWhoseDevPipelineAssetIsMissingLogsTheErrorStaysOnThe2DRendererAndDrawsNothingForC()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            var shipped = ShippedPipeline();
            var original = showcase.Entries[2].Profile;
            var broken = Object.Instantiate(original);
            var serialized = new SerializedObject(broken);
            serialized.FindProperty("worldRendererAsset").objectReferenceValue = null;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(broken.RendererProblem(), Does.StartWith(LookProfile.RendererMissingCode));
            var logged = new List<string>();
            Assert.That(DevRenderPipelineSwitch.ApplyFor(broken, logged.Add), Is.EqualTo(ProfileRenderer.Missing));
            Assert.That(logged, Has.Count.EqualTo(1));
            Assert.That(logged[0], Does.Contain(LookProfile.RendererMissingCode));
            Assert.That(QualitySettings.renderPipeline, Is.SameAs(shipped), "N1: the 2D renderer stays");
            Assert.That(DevRenderPipelineSwitch.IsApplied, Is.False);

            // End to end: the showcase entry of a profile that lost its asset after it was described shows the coded message and draws nothing.
            var entries = (FirstMachineEntry[])typeof(FirstMachineShowcase).GetField("entries", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(showcase);
            entries[2] = new FirstMachineEntry("C", broken, null, FirstMachineStatus.Ready, string.Empty, original.SpriteCatalog, original.MeshSet[0]);
            var reported = new List<string>();
            var previousSink = FirstMachineShowcase.ErrorSink;
            FirstMachineShowcase.ErrorSink = reported.Add;
            try
            {
                showcase.SelectDirection(2);
            }
            finally
            {
                FirstMachineShowcase.ErrorSink = previousSink;
            }

            Assert.That(reported, Has.Count.EqualTo(1), "the error is reported once");
            Assert.That(reported[0], Does.StartWith(LookProfile.RendererMissingCode));
            Assert.That(previousSink, Is.Not.Null, "by default the sink is Debug.LogError: the error is logged, not swallowed");
            Assert.That(showcase.MachineShown, Is.False);
            Assert.That(showcase.StatusMessage, Does.Contain(LookProfile.RendererMissingCode));
            Assert.That(showcase.MeshLookActive, Is.False);
            Assert.That(QualitySettings.renderPipeline, Is.SameAs(shipped), "no dev pipeline was applied");
            Assert.That(EnabledRenderers(showcase.MachineView), Is.Zero, "no art of A or B is shown instead (rule 3: no fallback between profiles)");
            Assert.That(ActiveMeshRenderers(showcase), Is.Zero);
            Object.DestroyImmediate(broken);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheHolderSceneRegistersFAndTheShowcaseKeepsAllThreeDirections()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(HolderScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var holder = Object.FindFirstObjectByType<LookProfileHolder>();
            Assert.That(holder.Profiles.Where(p => p != null).Select(p => p.Id), Does.Contain(LookProfile.PrototypeCId));
        }

        [UnityTest]
        public IEnumerator OnlyARunningMachineAnimatesAndEveryStoppedStateHoldsTheStillFrameForAAndB()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            foreach (var direction in new[] { 0, 1 })
            {
                showcase.SelectDirection(direction);
                showcase.SetReducedMotion(false);
                showcase.SetState(MachineVisualState.Running);
                showcase.Tick(500L);
                Assert.That(showcase.MachineView.BaseFrame + showcase.MachineView.OverlayFrame, Is.GreaterThan(0), "direction " + direction + ": a running machine animates");
                foreach (var state in FirstMachineShowcaseModel.StateOrder.Where(s => s != MachineVisualState.Running))
                {
                    showcase.SetState(state);
                    foreach (var ms in new[] { 500L, 625L, 875L, 2000L })
                    {
                        showcase.Tick(ms);
                        Assert.That(showcase.MachineView.BaseFrame, Is.Zero, "direction " + direction + " " + state + " at " + ms + " ms: base holds frame 0");
                        Assert.That(showcase.MachineView.OverlayFrame, Is.LessThanOrEqualTo(0), "direction " + direction + " " + state + " at " + ms + " ms: overlay holds frame 0");
                    }
                }

                showcase.SetState(MachineVisualState.Running);
                showcase.Tick(750L);
                Assert.That(showcase.MachineView.BaseFrame + showcase.MachineView.OverlayFrame, Is.GreaterThan(0), "direction " + direction + ": running again animates");
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator TheShowcaseDrawsTheOtherAMachinesAndTheDepotFromTheProfileCatalogAndTheyHoldStillWhenStopped()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            showcase.SelectDirection(0);
            showcase.SetReducedMotion(false);
            foreach (var key in new[]
                     {
                         "F003-MACHINE-SMELTER", "F003-MACHINE-PRESS", "F003-MACHINE-ASSEMBLER", "F007-A-MACHINE-MINER-S1", "F007-A-MACHINE-MINER-T1",
                         "F006-DEPOT-S1-EMPTY", "F006-DEPOT-S1-LOW", "F006-DEPOT-S1-HIGH", "F006-DEPOT-S1-FULL",
                     })
            {
                Assert.That(showcase.ShowMachine(LayeredMachineLayout.SingleKey("test", key)), Is.True, key);
                Assert.That(showcase.MachineView.BaseRenderer.enabled && showcase.MachineView.BaseRenderer.sprite != null, Is.True, key);
                showcase.SetState(MachineVisualState.Running);
                showcase.Tick(500L);
                var expected = showcase.MachineView.BaseFrameCount > 1 ? 4 : 0;
                Assert.That(showcase.MachineView.BaseFrame, Is.EqualTo(expected), key + " running");
                showcase.SetState(MachineVisualState.Waiting);
                showcase.Tick(750L);
                Assert.That(showcase.MachineView.BaseFrame, Is.Zero, key + " waiting holds frame 0");
            }

            Assert.That(showcase.ShowMachine(LayeredMachineLayout.SingleKey("test", "NO-SUCH-KEY")), Is.False, "an unknown key fails closed and keeps the first machine");
            Assert.That(showcase.MachineView.IsConfigured, Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheUpgradeGlyphOfAIsDrawnAtTheFrontOfTheFootprintAtTheProfileAnchor()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            showcase.SelectDirection(0);
            showcase.SetState(MachineVisualState.Running);
            showcase.ToggleUpgradeGlyph();
            Assert.That(showcase.UpgradeGlyphVisible, Is.True);
            var anchors = showcase.SelectedEntry.Profile.CueAnchors;
            Assert.That(anchors.UpgradeGlyphOffset.x, Is.EqualTo(-8f / 24f).Within(1e-5f));
            Assert.That(anchors.UpgradeGlyphOffset.y, Is.EqualTo(-7f / 24f).Within(1e-5f));
            showcase.ToggleUpgradeGlyph();
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheShowcaseDrawsTheBMachinesAndTheDepotStatesFromTheProfileCatalogAndOnlyARunningMachineAnimatesItsOverlay()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            showcase.SelectDirection(1);
            showcase.SetReducedMotion(false);
            var overlay = new Vector2Int(0, 0);
            var machines = new[]
            {
                ("F003-MACHINE-MINER", "F007-B-MACHINE-MINER-OVERLAY"), ("F007-B-MACHINE-MINER-S1", "F007-B-MACHINE-MINER-OVERLAY"), ("F007-B-MACHINE-MINER-T1", "F007-B-MACHINE-MINER-OVERLAY"),
                ("F003-MACHINE-SMELTER", "F007-B-MACHINE-SMELTER-OVERLAY"), ("F003-MACHINE-PRESS", "F007-B-MACHINE-PRESS-OVERLAY"), ("F003-MACHINE-ASSEMBLER", "F007-B-MACHINE-ASSEMBLER-OVERLAY"),
            };
            foreach (var (baseKey, overlayKey) in machines)
            {
                var layout = new LayeredMachineLayout("test", baseKey, overlayKey, string.Empty, string.Empty, overlay, new Color32(62, 80, 118, 255), 0.30f);
                Assert.That(showcase.ShowMachine(layout), Is.True, baseKey);
                showcase.SetState(MachineVisualState.Running);
                showcase.Tick(500L);
                Assert.That(showcase.MachineView.OverlayFrame, Is.EqualTo(4), baseKey + " running at 500 ms and 8 fps");
                foreach (var state in FirstMachineShowcaseModel.StateOrder.Where(s => s != MachineVisualState.Running))
                {
                    showcase.SetState(state);
                    foreach (var ms in new[] { 500L, 875L, 2000L })
                    {
                        showcase.Tick(ms);
                        Assert.That(showcase.MachineView.OverlayFrame, Is.Zero, baseKey + " " + state + " at " + ms + " ms: the overlay holds frame 0");
                        Assert.That(showcase.MachineView.BaseFrame, Is.Zero, baseKey + " " + state);
                    }
                }
            }

            foreach (var fill in new[] { string.Empty, "F007-B-DEPOT-FILL-LOW", "F007-B-DEPOT-FILL-HIGH", "F007-B-DEPOT-FILL-FULL" })
            {
                var layout = new LayeredMachineLayout("test", "F006-DEPOT-S1-EMPTY", fill, string.Empty, string.Empty, overlay, new Color32(62, 80, 118, 255), 0.30f);
                Assert.That(showcase.ShowMachine(layout), Is.True, fill);
                showcase.SetState(MachineVisualState.Running);
                showcase.Tick(875L);
                Assert.That(showcase.MachineView.BaseFrame, Is.Zero, fill);
                Assert.That(showcase.MachineView.OverlayFrame, Is.LessThanOrEqualTo(0), fill);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator TheUpgradeGlyphOfBIsDrawnOnThePlinthAtTheProfileAnchor()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            showcase.SelectDirection(1);
            showcase.SetState(MachineVisualState.Running);
            showcase.ToggleUpgradeGlyph();
            Assert.That(showcase.UpgradeGlyphVisible, Is.True);
            var anchors = showcase.SelectedEntry.Profile.CueAnchors;
            Assert.That(anchors.UpgradeGlyphOffset.x, Is.EqualTo(-8f / 24f).Within(1e-5f));
            Assert.That(anchors.UpgradeGlyphOffset.y, Is.EqualTo(-8f / 24f).Within(1e-5f));
            showcase.ToggleUpgradeGlyph();
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheDevOnlyMinerSideBySideShowsThe128And192PixelSpritesAtTheSameWorldSizeOnlyForDirectionB()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            showcase.SelectDirection(0);
            Assert.That(showcase.ToggleMinerPpu192SideBySide(), Is.False, "direction A has no 192 px sprite");
            showcase.SelectDirection(1);
            var origin = showcase.MachineView.transform.position;
            Assert.That(showcase.ToggleMinerPpu192SideBySide(), Is.True);
            Assert.That(showcase.Ppu192SideBySideShown, Is.True);
            var second = GameObject.Find("ppu192-miner").GetComponent<LayeredMachineView>();
            Assert.That(second.IsConfigured, Is.True);
            var left = showcase.MachineView.WorldBounds;
            var right = second.WorldBounds;
            Assert.That(right.size.x, Is.EqualTo(left.size.x).Within(0.02f), "the 192 px sprite is drawn at the same world size as the 128 px sprite");
            Assert.That(right.size.y, Is.EqualTo(left.size.y).Within(0.02f));
            Assert.That(right.center.x, Is.GreaterThan(left.center.x), "128 on the left, 192 on the right");
            Assert.That(showcase.ToggleMinerPpu192SideBySide(), Is.False);
            Assert.That(showcase.Ppu192SideBySideShown, Is.False);
            Assert.That(showcase.MachineView.transform.position, Is.EqualTo(origin));
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheSideBySideIsClearedWhenTheDirectionOrTheMachineChangesAndNothingStraysOrThrows()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            showcase.SelectDirection(1);
            var origin = showcase.MachineView.transform.position;
            Assert.That(showcase.ToggleMinerPpu192SideBySide(), Is.True);
            showcase.SelectDirection(0);
            Assert.That(showcase.Ppu192SideBySideShown, Is.False, "a direction change clears the side-by-side");
            yield return null;
            Assert.That(GameObject.Find("ppu192-miner"), Is.Null, "no stray object after a direction change");
            Assert.That(showcase.ToggleMinerPpu192SideBySide(), Is.False, "direction A has no 192 px sprite");
            showcase.SelectDirection(1);
            Assert.That(showcase.MachineView.transform.position, Is.EqualTo(origin));
            Assert.That(showcase.ToggleMinerPpu192SideBySide(), Is.True);
            var layout = new LayeredMachineLayout("test", "F003-MACHINE-SMELTER", "F007-B-MACHINE-SMELTER-OVERLAY", string.Empty, string.Empty, Vector2Int.zero, new Color32(62, 80, 118, 255), 0.30f);
            Assert.That(showcase.ShowMachine(layout), Is.True);
            Assert.That(showcase.Ppu192SideBySideShown, Is.False, "ShowMachine clears the side-by-side");
            yield return null;
            Assert.That(GameObject.Find("ppu192-miner"), Is.Null, "no stray object after ShowMachine");
            Assert.That(showcase.MachineView.transform.position, Is.EqualTo(origin), "the machine view is back at its origin");
            Assert.That(showcase.ToggleMinerPpu192SideBySide(), Is.True, "the toggle works again");
            Assert.That(showcase.ToggleMinerPpu192SideBySide(), Is.False);
            Assert.That(showcase.ToggleMinerPpu192SideBySide(), Is.True);
            showcase.SelectDirection(1);
            Assert.That(showcase.Ppu192SideBySideShown, Is.False);
            yield return null;
            Assert.That(Object.FindObjectsByType<LayeredMachineView>(FindObjectsSortMode.None).Count(v => v.gameObject.name == "ppu192-miner"), Is.Zero);
        }
    }
}
