using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using IdleFactory.DevTools;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace IdleFactory.Tests.DevTools
{
    /// <summary>
    /// T627 (F007 direction C): the remaining machines in the dev-only first-machine showcase, in Play Mode (run with <c>test-unity.ps1 -DevTools</c>). Every mesh machine of the profile (Miner, its stage 1 and
    /// finish tier 1, Smelter, Press, Assembler, the Depot in four fill states) is selectable through <see cref="FirstMachineShowcase.ShowMeshMachine"/> (the info block is the button on the device) and drawn by
    /// the world camera; a machine that is not running and reduced motion hold the rest pose (checkpoint-2 finding 2, <c>FirstMachineShowcase.AdvanceMesh</c> respects <c>running</c> as the layered view does);
    /// the captures (never committed) go to <c>test-results/t627/</c>: every machine at its fit-all scale, the four machine types and the Depot states side by side at 1.0 and 0.5, the Miner stage and tier, the glyph
    /// placement, stopped against running. No <c>WaitForEndOfFrame</c> (C-spike F7).
    /// </summary>
    public sealed class F007CMachinesShowcaseTests
    {
        private const string ShowcaseScenePath = "Assets/IdleFactory/DevTools/Scenes/F007FirstMachines.unity";
        private const int Width = 540;
        private const int Height = 1205;
        private const string Out = "test-results/t627";

        private static readonly string[] Keys =
        {
            "F003-MACHINE-MINER", "F007-C-MACHINE-MINER-S1", "F007-C-MACHINE-MINER-T1", "F003-MACHINE-SMELTER", "F003-MACHINE-PRESS", "F003-MACHINE-ASSEMBLER",
            "F007-C-DEPOT-EMPTY", "F007-C-DEPOT-LOW", "F007-C-DEPOT-HIGH", "F007-C-DEPOT-FULL",
        };

        private static readonly string[] MovingKeys = { "F003-MACHINE-MINER", "F007-C-MACHINE-MINER-S1", "F007-C-MACHINE-MINER-T1", "F003-MACHINE-SMELTER", "F003-MACHINE-PRESS", "F003-MACHINE-ASSEMBLER" };

        private RenderTexture target;
        private Texture2D read;

        private static IEnumerator LoadShowcase()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ShowcaseScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
        }

        private FirstMachineShowcase Prepare()
        {
            var showcase = Object.FindFirstObjectByType<FirstMachineShowcase>();
            Assert.That(showcase, Is.Not.Null);
            showcase.SetViewport(Width, Height, 495f / 160f / 2f, new Rect(0, 0, Width, Height));
            target = new RenderTexture(Width, Height, 24);
            showcase.WorldCamera.targetTexture = target;
            read = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            return showcase;
        }

        private void Release(FirstMachineShowcase showcase)
        {
            showcase.WorldCamera.targetTexture = null;
            target.Release();
            Object.Destroy(target);
            Object.Destroy(read);
        }

        private Color32[] Grab()
        {
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            read.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            read.Apply(false, false);
            RenderTexture.active = previous;
            return read.GetPixels32();
        }

        private static void Png(string name, Color32[] pixels, int width, int height)
        {
            Directory.CreateDirectory(Out);
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            File.WriteAllBytes(Path.Combine(Out, name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        private static Color32[] SideBySide(IReadOnlyList<Color32[]> frames)
        {
            var sheet = new Color32[Width * frames.Count * Height];
            for (var k = 0; k < frames.Count; k++)
            {
                for (var y = 0; y < Height; y++)
                {
                    System.Array.Copy(frames[k], y * Width, sheet, y * Width * frames.Count + k * Width, Width);
                }
            }

            return sheet;
        }

        private static Color32[] HalfSize(Color32[] pixels, int width, int height)
        {
            var half = new Color32[(width / 2) * (height / 2)];
            for (var y = 0; y < height / 2; y++)
            {
                for (var x = 0; x < width / 2; x++)
                {
                    var a = pixels[2 * y * width + 2 * x];
                    var b = pixels[2 * y * width + 2 * x + 1];
                    var c = pixels[(2 * y + 1) * width + 2 * x];
                    var d = pixels[(2 * y + 1) * width + 2 * x + 1];
                    half[y * (width / 2) + x] = new Color32((byte)((a.r + b.r + c.r + d.r) / 4), (byte)((a.g + b.g + c.g + d.g) / 4), (byte)((a.b + b.b + c.b + d.b) / 4), 255);
                }
            }

            return half;
        }

        private IEnumerator ShowAndGrab(FirstMachineShowcase showcase, string key, System.Action<Color32[]> then)
        {
            Assert.That(showcase.ShowMeshMachine(key), Is.True, key + " is selectable: " + showcase.StatusMessage);
            showcase.Tick(500);
            yield return null;
            yield return null;
            then(Grab());
        }

        [UnityTest]
        public IEnumerator EveryMeshMachineOfTheProfileIsSelectableInTheCShowcaseDrawsItsOwnPrefabAndIsCaptured()
        {
            yield return LoadShowcase();
            var showcase = Prepare();
            showcase.SelectDirection(2);
            Assert.That(showcase.MeshLookActive, Is.True);
            Assert.That(showcase.MeshMachineKey, Is.EqualTo("F003-MACHINE-MINER"), "C starts on the Miner");
            var prefabs = new HashSet<Object>();
            foreach (var key in Keys)
            {
                Color32[] frame = null;
                yield return ShowAndGrab(showcase, key, f => frame = f);
                Assert.That(showcase.MeshMachineKey, Is.EqualTo(key));
                Assert.That(showcase.MachineShown, Is.True, key);
                Assert.That(showcase.MeshView.Spec.Key, Is.EqualTo(key));
                Assert.That(showcase.MeshView.IsConfigured, Is.True, showcase.MeshView.Problem);
                Assert.That(prefabs.Add(showcase.SelectedEntry.Profile.MeshPrefabFor(key)), Is.True, key + " has a prefab of its own");
                var id = MeshMachineCatalog.For(key).MachineId;
                Png("showcase-" + id, frame, Width, Height);
                var mesh = showcase.MeshView.WorldRect;
                var area = showcase.VisibleAreaAboveControls;
                Assert.That(mesh.xMin, Is.GreaterThanOrEqualTo(area.xMin - 0.01f), key + " is not cropped left");
                Assert.That(mesh.xMax, Is.LessThanOrEqualTo(area.xMax + 0.01f), key + " is not cropped right");
                Assert.That(mesh.yMax, Is.LessThanOrEqualTo(area.yMax + 0.01f), key + " is not cropped at the top");
                Assert.That(showcase.ContentBounds.width, Is.GreaterThan(1f), key);
            }

            Assert.That(showcase.ShowMeshMachine("F003-MACHINE-NOT-A-MACHINE"), Is.False, "an unknown key shows nothing else");
            Assert.That(showcase.MeshMachineKey, Is.EqualTo("F007-C-DEPOT-FULL"));
            Assert.That(showcase.CycleMeshMachine(), Is.True);
            Assert.That(showcase.MeshMachineKey, Is.EqualTo("F003-MACHINE-MINER"), "the cycle wraps to the Miner");
            showcase.SelectDirection(0);
            Assert.That(showcase.ShowMeshMachine("F003-MACHINE-SMELTER"), Is.False, "outside direction C there is no mesh machine to show");
            Release(showcase);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ANonRunningMachineAndReducedMotionHoldTheRestPoseOnEveryMovingMachineThroughTheShowcase()
        {
            yield return LoadShowcase();
            var showcase = Prepare();
            showcase.SelectDirection(2);
            foreach (var key in MovingKeys)
            {
                Assert.That(showcase.ShowMeshMachine(key), Is.True, key);
                var view = showcase.MeshView;
                showcase.SetReducedMotion(true);
                showcase.SetState(MachineVisualState.Running);
                showcase.Tick(0);
                var rest = (view.CarriageTransform.localPosition, view.SpinnerTransform.localRotation);
                showcase.SetReducedMotion(false);
                var mid = MeshMotion.LoopMilliseconds(view.Spec.Motion) * 6 / MeshMotion.Frames;
                showcase.Tick(mid);
                Assert.That(view.CarriageTransform.localPosition, Is.Not.EqualTo(rest.Item1), key + ": running moves the carriage");
                foreach (var state in new[] { MachineVisualState.Waiting, MachineVisualState.MissingInput, MachineVisualState.StorageFull, MachineVisualState.Paused, MachineVisualState.Inactive })
                {
                    showcase.SetState(state);
                    showcase.Tick(mid);
                    Assert.That(view.CarriageTransform.localPosition, Is.EqualTo(rest.Item1), key + " " + state + ": the mesh rail is held at the rest place");
                    Assert.That(view.SpinnerTransform.localRotation, Is.EqualTo(rest.Item2), key + " " + state + ": the spin is held still");
                    showcase.Tick(mid + 400);
                    Assert.That(view.CarriageTransform.localPosition, Is.EqualTo(rest.Item1), key + " " + state + " later");
                }

                showcase.SetState(MachineVisualState.Running);
                Assert.That(view.CarriageTransform.localPosition, Is.Not.EqualTo(rest.Item1), key + ": the state change itself moves the mesh again at once");
                showcase.SetReducedMotion(true);
                Assert.That(view.CarriageTransform.localPosition, Is.EqualTo(rest.Item1), key + ": reduced motion holds the rail");
                Assert.That(view.SpinnerTransform.localRotation, Is.EqualTo(rest.Item2), key + ": reduced motion holds the spin");
                showcase.SetReducedMotion(false);
                showcase.SetState(MachineVisualState.Running);
            }

            Release(showcase);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FourMachineTypesTheMinerStageAndTierAndTheDepotStatesAreCapturedSideBySideAndTheGlyphAndTheStoppedFrameAreShown()
        {
            yield return LoadShowcase();
            var showcase = Prepare();
            showcase.SelectDirection(2);
            showcase.SetState(MachineVisualState.Running);
            showcase.SetReducedMotion(true);
            showcase.SetScale(2);

            var types = new List<Color32[]>();
            foreach (var key in new[] { "F003-MACHINE-MINER", "F003-MACHINE-SMELTER", "F003-MACHINE-PRESS", "F003-MACHINE-ASSEMBLER" })
            {
                yield return ShowAndGrab(showcase, key, f => types.Add(f));
            }

            var sheet = SideBySide(types);
            Png("sheet-four-types-1.0", sheet, Width * 4, Height);
            Png("sheet-four-types-0.5", HalfSize(sheet, Width * 4, Height), Width * 2, Height / 2);

            var depot = new List<Color32[]>();
            foreach (var key in new[] { "F007-C-DEPOT-EMPTY", "F007-C-DEPOT-LOW", "F007-C-DEPOT-HIGH", "F007-C-DEPOT-FULL" })
            {
                yield return ShowAndGrab(showcase, key, f => depot.Add(f));
            }

            var depotSheet = SideBySide(depot);
            Png("sheet-depot-states-1.0", depotSheet, Width * 4, Height);
            Png("sheet-depot-states-0.5", HalfSize(depotSheet, Width * 4, Height), Width * 2, Height / 2);

            var stage = new List<Color32[]>();
            foreach (var key in new[] { "F003-MACHINE-MINER", "F007-C-MACHINE-MINER-S1", "F007-C-MACHINE-MINER-T1" })
            {
                yield return ShowAndGrab(showcase, key, f => stage.Add(f));
            }

            Png("sheet-miner-stage-tier-1.0", SideBySide(stage), Width * 3, Height);

            // the upgrade glyph on the body of every moving machine (the glyph plate is the sprite of the indicator path)
            showcase.ToggleUpgradeGlyph();
            Assert.That(showcase.UpgradeGlyphShown, Is.True);
            var glyphs = new List<Color32[]>();
            foreach (var key in new[] { "F003-MACHINE-MINER", "F003-MACHINE-SMELTER", "F003-MACHINE-PRESS", "F003-MACHINE-ASSEMBLER", "F007-C-DEPOT-FULL" })
            {
                yield return ShowAndGrab(showcase, key, f => glyphs.Add(f));
                Assert.That(showcase.UpgradeGlyphVisible, Is.True, key);
                Png("showcase-glyph-" + MeshMachineCatalog.For(key).MachineId, glyphs.Last(), Width, Height);
            }

            showcase.ToggleUpgradeGlyph();

            // stopped against running: the smelter at a loop time where the door is open, and the same time stopped
            showcase.SetReducedMotion(false);
            Assert.That(showcase.ShowMeshMachine("F003-MACHINE-SMELTER"), Is.True);
            showcase.SetState(MachineVisualState.Running);
            showcase.Tick(MeshMotion.LoopMilliseconds(MeshMotionProfile.Smelter) * 4 / MeshMotion.Frames);
            yield return null;
            yield return null;
            Png("showcase-smelter-running", Grab(), Width, Height);
            showcase.SetState(MachineVisualState.Waiting);
            showcase.Tick(MeshMotion.LoopMilliseconds(MeshMotionProfile.Smelter) * 4 / MeshMotion.Frames);
            yield return null;
            yield return null;
            Png("showcase-smelter-stopped", Grab(), Width, Height);
            Release(showcase);
            yield return null;
        }
    }
}
