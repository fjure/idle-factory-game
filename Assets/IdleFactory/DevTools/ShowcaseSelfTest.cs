using System;
using System.Collections;
using System.IO;
using System.Linq;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IdleFactory.DevTools
{
    /// <summary>
    /// S5 (C-spike safeguard, F007 T626): a no-input self-test of the first-machine showcase for a Windows development player started as
    /// <c>IdleFactory.exe -batchmode -f007-showcase-selftest -logFile &lt;file&gt;</c>. It never injects input (gate agents never drive the host mouse or keyboard): after the game scene has settled it loads the
    /// showcase scene, visits A, C (clay on and off, the six states, reduced motion), B and A again, renders the showcase camera into a texture for each step, checks that C drew a mesh under the dev
    /// pipeline and that leaving C restored the shipped renderer, writes the frames next to the log and quits with exit code 0 (pass) or 1 (fail). The log is then scanned by
    /// <c>scripts/f007-c/check-dev-player-log.ps1</c> for shader and resource errors: the dev pipeline asset is in no quality level, so URP prefilters the player's shaders by the shipped asset
    /// (finding F5) and a dev player could lose a variant silently; this run proves it does not. The component exists only when the argument is given and only in a DevTools build.
    /// </summary>
    public sealed class ShowcaseSelfTest : MonoBehaviour
    {
        public const string Argument = "-f007-showcase-selftest";
        public const string LogTag = "[F007Selftest]";

        public static bool Requested(string[] arguments) => arguments != null && Array.IndexOf(arguments, Argument) >= 0;

        private bool failed;

        private IEnumerator Start()
        {
            for (var i = 0; i < 120; i++)
            {
                yield return null;
            }

            Debug.Log(LogTag + " loading " + FirstMachineShowcase.SceneName);
            SceneManager.LoadScene(FirstMachineShowcase.SceneName);
            FirstMachineShowcase showcase = null;
            for (var i = 0; i < 600 && showcase == null; i++)
            {
                yield return null;
                showcase = FindFirstObjectByType<FirstMachineShowcase>();
            }

            if (showcase == null)
            {
                Finish("no first-machine showcase in the scene");
                yield break;
            }

            const int width = 540;
            const int height = 1205;
            showcase.SetViewport(width, height, 495f / 160f / 2f, new Rect(0, 0, width, height));
            var shipped = QualitySettings.renderPipeline;
            Debug.Log(LogTag + " shipped pipeline " + (shipped != null ? shipped.name : "none"));
            var target = new RenderTexture(width, height, 24);
            showcase.WorldCamera.targetTexture = target;
            var read = new Texture2D(width, height, TextureFormat.RGBA32, false);

            yield return Visit(showcase, 0, "A", target, read, false);
            Expect(QualitySettings.renderPipeline == shipped, "A runs on the shipped pipeline");
            yield return Visit(showcase, 2, "C", target, read, true);
            Expect(DevRenderPipelineSwitch.IsApplied && QualitySettings.renderPipeline != shipped, "C runs on the dev pipeline");
            Expect(showcase.MeshLookActive && showcase.MeshView.IsConfigured, "C drew the mesh look");
            Expect(showcase.Lamps.ActiveCount == 1, "C has its lamp");
            Expect(showcase.FloorChunks.Count > 20, "C has the lit floor");
            foreach (var state in FirstMachineShowcaseModel.StateOrder)
            {
                showcase.SetState(state);
                yield return Frames(3);
                Expect(showcase.IndicatorKeyShown == IndicatorGlyphs.KeyOf(state), "C indicator for " + state);
            }

            showcase.SetState(MachineVisualState.Running);
            showcase.SetClay(true);
            yield return Visit(showcase, 2, "C-clay", target, read, true);
            showcase.SetClay(false);
            showcase.SetReducedMotion(true);
            yield return Visit(showcase, 2, "C-reduced", target, read, true);
            showcase.SetReducedMotion(false);
            yield return Visit(showcase, 1, "B", target, read, false);
            Expect(!DevRenderPipelineSwitch.IsApplied && QualitySettings.renderPipeline == shipped, "leaving C restored the shipped pipeline");
            Expect(!showcase.MeshLookActive, "C is off for B");
            yield return Visit(showcase, 0, "A-again", target, read, false);

            // The synthetic whole-world fixture, every floor variant (A is the 2D control, B to D the Universal dev pipeline).
            foreach (var variant in new[] { FloorVariant.A2DUnlit, FloorVariant.BKeyOnly, FloorVariant.CNaiveLit, FloorVariant.DChunkedLit })
            {
                showcase.SetFixtureVariant(variant);
                yield return Visit(showcase, 2, "fixture-" + variant, target, read, false);
                Expect(showcase.FixtureActive && showcase.Fixture.Variant == variant, "the fixture shows variant " + variant);
                Expect(variant == FloorVariant.A2DUnlit ? !DevRenderPipelineSwitch.IsApplied : DevRenderPipelineSwitch.IsApplied, "the fixture renderer of " + variant);
                if (variant == FloorVariant.DChunkedLit)
                {
                    Expect(showcase.Fixture.LampChunkCount > 0 && showcase.Fixture.LampChunkCount < showcase.Fixture.Chunks.Count, "D reads the lamp loop on some chunks only");
                }
            }

            showcase.SetFixtureVariant(FloorVariant.None);
            yield return Visit(showcase, 0, "A-final", target, read, false);
            Expect(!DevRenderPipelineSwitch.IsApplied && QualitySettings.renderPipeline == shipped && !showcase.FixtureActive, "leaving the fixture restored the shipped pipeline");

            showcase.WorldCamera.targetTexture = null;
            target.Release();
            Finish(null);
        }

        private IEnumerator Visit(FirstMachineShowcase showcase, int direction, string label, RenderTexture target, Texture2D read, bool mesh)
        {
            showcase.SelectDirection(direction);
            yield return Frames(20);
            Expect(showcase.MachineShown, label + " shows its machine: " + showcase.StatusMessage);
            showcase.WorldCamera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            read.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            RenderTexture.active = previous;
            var background = showcase.WorldCamera.backgroundColor;
            var pixels = read.GetPixels32();
            var covered = 0;
            for (var i = 0; i < pixels.Length; i += 5)
            {
                var c = pixels[i];
                covered += Mathf.Abs(c.r / 255f - background.r) + Mathf.Abs(c.g / 255f - background.g) + Mathf.Abs(c.b / 255f - background.b) > 0.06f ? 1 : 0;
            }

            var path = Path.Combine(Application.persistentDataPath, "f007-selftest-" + label + ".png");
            File.WriteAllBytes(path, read.EncodeToPNG());
            Debug.Log(LogTag + " " + label + " machineShown=" + showcase.MachineShown + " meshLook=" + showcase.MeshLookActive + " pipeline="
                + (QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline.name : "none") + " coveredSamples=" + covered + " png=" + path);
            Expect(covered > pixels.Length / 5 / 100, label + " covers a visible part of the frame");
            if (mesh)
            {
                Expect(showcase.MeshView != null && showcase.MeshView.MeshRenderers.Length == 3, label + " has the three mesh renderers");
            }
        }

        private static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private void Expect(bool condition, string what)
        {
            if (!condition)
            {
                failed = true;
                Debug.LogError(LogTag + " FAIL: " + what);
            }
        }

        private void Finish(string reason)
        {
            if (reason != null)
            {
                failed = true;
                Debug.LogError(LogTag + " FAIL: " + reason);
            }

            Debug.Log(LogTag + (failed ? " fail" : " pass"));
            Application.Quit(failed ? 1 : 0);
        }
    }
}
