using System.Collections;
using System.Collections.Generic;
using System.Linq;
using IdleFactory.DevTools;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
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
        public IEnumerator EachAvailableDirectionResolvesAndRendersAndCShowsItsEmptyState()
        {
            yield return LoadShowcase();
            var showcase = Showcase();
            Assert.That(showcase.Entries.Select(e => e.Status), Is.EqualTo(new[] { FirstMachineStatus.Ready, FirstMachineStatus.Ready, FirstMachineStatus.NoFirstMachine }));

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
            Assert.That(showcase.MachineShown, Is.False);
            Assert.That(showcase.StatusMessage, Is.EqualTo("Direction C has no first machine yet."));
            Assert.That(EnabledRenderers(showcase.MachineView), Is.Zero, "nothing of another direction is drawn");
            Assert.That(showcase.IndicatorKeyShown, Is.Null);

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
                var sprite = renderer.sprite;
                var centre = (Vector2)renderer.transform.position + (Vector2)sprite.bounds.center;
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
            foreach (var direction in new[] { 0, 1 })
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

                    Assert.That(topRows, Is.Zero, name + ": the hull and the indicator are not cropped at the top edge");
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
    }
}
