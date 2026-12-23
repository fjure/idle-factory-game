#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using IdleFactory.Run.Application;
using IdleFactory.Unity.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// The acceptance pictures of the shipped look: the real authored scene, driven by real run commands (build, upgrade, expand) and captured as the player sees it, HUD and cards included, at phone and tablet
    /// screen sizes. Explicit: it writes pictures to <c>test-results/f007-final/</c> (or <c>IDLEFACTORY_CAPTURE_DIR</c>) and asserts only that the states were reached.
    /// </summary>
    [Explicit("Writes the acceptance pictures; run it by name.")]
    [Category("F007Acceptance")]
    public sealed class F007AcceptanceCaptureTests
    {
        private static readonly string[] Types = { "machine.miner", "machine.smelter", "machine.press", "machine.assembler" };

        private RunSceneRun run;
        private string root;
        private IDisposable platform;

        // The tests of this assembly play the phone, where another window in front suspends the run. A picture session on a PC in use must not stop for that.
        [SetUp]
        public void PlayAsDesktop() => platform = IdleFactory.Unity.Bootstrap.LifecyclePlatform.Override(false);

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            platform?.Dispose();
            Time.timeScale = 1f;
            yield return ScreenShape.Restore();
            yield return run.Stop();
            RunSceneRun.DeleteRoot(root);
            SpriteMaterialPolicy.Explicit = null;
        }

        private static string Folder => Environment.GetEnvironmentVariable("IDLEFACTORY_CAPTURE_DIR") is { Length: > 0 } folder ? folder : "test-results/f007-final";

        private static byte[] Content(bool rich)
        {
            var text = Encoding.UTF8.GetString(RunSceneRun.IronBytes());
            if (rich)
            {
                text = new Regex("\"initialUnlocks\"\\s*:\\s*\\[[^\\]]*\\]").Replace(text,
                    "\"initialUnlocks\": [\"iron.ore\", \"iron.bar\", \"iron.plate\", \"iron.gear\", \"machine.miner\", \"machine.smelter\", \"machine.press\", \"machine.assembler\"]", 1);
            }

            text = new Regex("\"startingCash\"\\s*:\\s*\\d+").Replace(text, "\"startingCash\": " + (rich ? "4000000000000" : "400"), 1);
            return Encoding.UTF8.GetBytes(text);
        }

        private static IEnumerator Resolution(int width, int height) => ScreenShape.Set(width, height);

        private IEnumerator Start(bool rich)
        {
            root = RunSceneRun.NewRoot();
            run = new RunSceneRun(root, new RunSceneClock());
            yield return run.Start(() => Content(rich));
            yield return Frames(6);
            Assert.That(run.Bootstrap.IsInitialized, Is.True, run.Bootstrap.InitializationError);
        }

        // The run clock moves with the frames, so machines really produce, stall and fill the store.
        private IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                run.Clock.CumulativeActiveSeconds += 1d / 60d;
                run.Clock.UtcNow = run.Clock.UtcNow.AddSeconds(1d / 60d);
                yield return null;
            }
        }

        // The size the interface has on a real device of this resolution: a phone of 420 dpi, a tablet of 264.
        private void AsDevice() =>
            ScreenShape.ApplyDensity(run.Bootstrap.RunShell, DeviceDensity);

        private static float DeviceDensity => Screen.width * 4 > Screen.height * 2.6f ? 264f : 420f;

        private IEnumerator Shot(string name, float textScale = 0f)
        {
            Assert.That(run.Bootstrap.RunPersistence.Lifecycle, Is.EqualTo(IdleFactory.Core.Application.LifecycleState.Running), "the run goes on while picture " + name + " is taken");
            AsDevice();
            for (var i = 0; i < 20; i++)
            {
                if (textScale > 0f)
                {
                    run.Bootstrap.RunShell.ApplyTextScale(textScale); // the shell asks the system for the scale again after a change of the device
                }

                yield return Frames(1);
            }

            Assert.That(run.Bootstrap.RunShell.DeviceProfile.Dpi, Is.EqualTo(DeviceDensity), "picture " + name + " shows the interface of the device");
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(Path.Combine(Folder, name + ".png"), image.EncodeToPNG());
            UnityEngine.Object.Destroy(image);
        }

        // Builds machines and raises them to their level with the player's own commands.
        private IEnumerator Fill(int count, Func<int, int> levelOf, Func<int, int> typeOf = null)
        {
            var commands = run.Bootstrap.RunCommands;
            while (commands.UpgradeFactory().IsSuccess || commands.UpgradeStorage().IsSuccess)
            {
            }

            for (var slot = 0; slot < count; slot++)
            {
                var type = Types[typeOf == null ? slot % 4 : typeOf(slot)];
                var built = commands.Build(slot, type);
                Assert.That(built.IsSuccess, Is.True, type + " at " + slot + ": " + built.ReasonCode);
                for (var level = 1; level < levelOf(slot); level++)
                {
                    Assert.That(commands.Upgrade(built.Value.InstanceId).IsSuccess, Is.True, type + " level " + level);
                }
            }

            yield return Frames(200); // banners and build effects end
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator A_Start()
        {
            yield return Resolution(1080, 2400);
            yield return Start(false);
            Assert.That(run.Bootstrap.RunCommands.Build(0, Types[0]).IsSuccess, Is.True);
            yield return Frames(120);
            yield return Shot("start");
            yield return Resolution(1536, 2048);
            yield return Shot("start-1536x2048");
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator B_Factory([Values(1, 10, 25, 50, 0)] int level)
        {
            yield return Resolution(1080, 2400);
            yield return Start(true);
            var mixed = new[] { 1, 10, 25, 50 };
            yield return Fill(12, slot => level > 0 ? level : mixed[(slot + slot / 4) % 4]);
            var name = level > 0 ? "level-" + level : "mixed";
            yield return Shot(name);
            if (level != 0 && level != 50)
            {
                yield break;
            }

            foreach (var size in new[] { new Vector2Int(1080, 1920), new Vector2Int(1080, 2640), new Vector2Int(1536, 2048) })
            {
                yield return Resolution(size.x, size.y);
                yield return Frames(20);
                yield return Shot(name + "-" + size.x + "x" + size.y);
            }

            yield return Resolution(1080, 2400);
            yield return Frames(20);
            var shell = run.Bootstrap.ShellPresenter;
            shell.OpenSlot(4);
            yield return Frames(60);
            yield return Shot(name + "-card");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator C_BuildModeAndStoppedMachines()
        {
            yield return Resolution(1080, 2400);
            yield return Start(true);
            var levels = new[] { 50, 25, 10, 1 };
            // Smelters, presses and assemblers without a Miner: every one of them misses its input.
            yield return Fill(9, slot => levels[slot % 4], slot => 1 + slot % 3);
            yield return Shot("stopped");
            run.Bootstrap.ShellPresenter.OpenSlot(4);
            yield return Frames(60);
            yield return Shot("stopped-card");
            run.Bootstrap.ShellPresenter.OpenSlot(9);
            yield return Frames(60);
            yield return Shot("build-mode");
        }

        /// <summary>The same full factory for players with other settings: the largest text, and reduced motion.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator E_LargeTextAndReducedMotion()
        {
            yield return Resolution(1080, 2400);
            yield return Start(true);
            var mixed = new[] { 1, 10, 25, 50 };
            yield return Fill(12, slot => mixed[(slot + slot / 4) % 4]);
            var bootstrap = run.Bootstrap;
            bootstrap.DisplayPreferences.TrySave(IdleFactory.Unity.Persistence.ReducedMotionPreference.On);
            bootstrap.RefreshReducedMotion();
            yield return Shot("reduced-motion");
            yield return Shot("large-text", 2f);
            bootstrap.ShellPresenter.OpenSlot(4);
            yield return Frames(60);
            yield return Shot("large-text-card", 2f);
        }

        /// <summary>Two seconds of the running factory in twelve pictures: the evidence of the motion for a reviewer who cannot run the game.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator F_MotionClip([Values("motion", "motion-reduced", "motion-card")] string clip)
        {
            var reducedMotion = clip == "motion-reduced";
            // Ten seconds of the running site at 30 pictures a second in real time (rubric D7), with the moment of every picture and every sign that changed.
            yield return Resolution(1080, 2400);
            yield return Start(true);
            var types = new[] { 0, 1, 2, 0, 0, 1, 3, 0, 0, 1, 0, 2 }; // enough Miners, so every type works in the clip
            yield return Fill(12, slot => 50, slot => types[slot]);
            // One Miner is switched off, so the clip shows a stopped machine among running ones.
            Assert.That(run.Bootstrap.RunCommands.SetActive(run.Bootstrap.RunSession.State.Machines[7].InstanceId, false).IsSuccess, Is.True);
            yield return Frames(90);
            if (reducedMotion)
            {
                run.Bootstrap.DisplayPreferences.TrySave(IdleFactory.Unity.Persistence.ReducedMotionPreference.On);
                run.Bootstrap.RefreshReducedMotion();
            }

            AsDevice();
            if (clip == "motion-card")
            {
                Assert.That(run.Bootstrap.ShellPresenter.OpenSlot(4), Is.True);
                yield return Frames(60);
                Assert.That(run.Bootstrap.RunShell.IsCardOpen, Is.True);
            }

            yield return Frames(20);
            var folder = Path.Combine(Folder, clip);
            Directory.CreateDirectory(folder);
            var log = new StringBuilder();
            var signs = run.Bootstrap.LookViews.IndicatorView;
            var shown = new string[12];
            var region = new Rect(0f, 560f, 1080f, 1460f);
            var target = new Texture2D(1080, 1460, TextureFormat.RGB24, false);
            var start = Time.realtimeSinceStartupAsDouble;
            var saved = 0;
            while (Time.realtimeSinceStartupAsDouble - start < 10d)
            {
                yield return new WaitForEndOfFrame();
                var now = Time.realtimeSinceStartupAsDouble - start;
                for (var slot = 0; slot < shown.Length; slot++)
                {
                    var key = signs.IndicatorKeyOf(slot) ?? "none";
                    if (key != shown[slot])
                    {
                        log.AppendLine($"sign;{now:0.000};{slot};{key}");
                        shown[slot] = key;
                    }
                }

                if (now * 30d < saved)
                {
                    continue;
                }

                target.ReadPixels(region, 0, 0, false);
                File.WriteAllBytes(Path.Combine(folder, "f" + saved.ToString("000") + ".jpg"), target.EncodeToJPG(85));
                log.AppendLine($"picture;{now:0.000};{saved}");
                saved++;
            }

            UnityEngine.Object.Destroy(target);
            File.WriteAllText(Path.Combine(folder, "clip.txt"), log.ToString());
            Assert.That(saved, Is.GreaterThan(200), "pictures in 10 seconds");
        }

        /// <summary>
        /// The material of the human tests on machine states (SC-008, SC-009): four factories, each as a film of six seconds and a still, with what every machine really did in that time. The answer key is
        /// the game's own state; only the reason of a standstill is read from the sign. The ten glance scenes are stills with one to three stopped machines among running ones; their film is left out.
        /// </summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator K_StateTrial([Values("supplied", "short", "stopped", "full", "glance-0", "glance-1", "glance-2", "glance-3", "glance-4", "glance-5", "glance-6", "glance-7", "glance-8", "glance-9")] string scene)
        {
            var glance = scene.StartsWith("glance-", StringComparison.Ordinal) ? scene[scene.Length - 1] - '0' : -1;
            var random = new System.Random(20261223 + glance);

            // Assemblers without any Press never get a plate: they lack material. The others that stop are switched off.
            var hungry = new[] { 1, 2, 2, 1, 1, 1, 3, 0, 2, 0 };
            var switchedOff = new[] { 0, 1, 0, 1, 1, 2, 0, 3, 1, 2 };
            var order = Enumerable.Range(0, 12).OrderBy(_ => random.Next()).ToArray();
            yield return Resolution(1080, 2400);
            yield return Start(true);
            var types = scene switch
            {
                "supplied" => new[] { 0, 1, 0, 2, 0, 0, 1, 0, 2, 0, 0, 3 },
                "short" => new[] { 1, 0, 2, 3, 0, 1, 3, 2, 2, 3, 1, 0 },
                "stopped" => new[] { 3, 0, 1, 0, 3, 0, 1, 3, 0, 0, 1, 3 }, // no Press, so no Assembler ever gets a plate
                "full" => new[] { 0, 2, 0, 1, 2, 0, 0, 0, 1, 2, 0, 0 },
                _ => Enumerable.Range(0, 12).Select(slot => Array.IndexOf(order, slot)).Select(rank => rank < hungry[glance] ? 3 : rank < hungry[glance] + 3 ? 1 : 0).ToArray(),
            };
            yield return Fill(12, slot => types[slot] == 0 && (glance < 0 || switchedOff[glance] == 0) ? 50 : scene == "supplied" ? 30 : 25, slot => types[slot]);
            var commands = run.Bootstrap.RunCommands;
            var machines = run.Bootstrap.RunSession.State.Machines;
            var off = scene switch { "stopped" => new[] { 5, 10 }, "full" => new[] { 3, 8 }, "supplied" => new[] { 6 }, "short" => Array.Empty<int>(), _ => order.Skip(hungry[glance] + 2).Take(switchedOff[glance]).ToArray() };
            foreach (var slot in off)
            {
                Assert.That(commands.SetActive(machines[slot].InstanceId, false).IsSuccess, Is.True);
            }

            yield return Frames(scene == "full" ? 900 : glance < 0 ? 300 : 90);
            AsDevice();
            yield return Frames(30);
            var folder = Path.Combine(Folder, glance < 0 ? "trial-" + scene : scene);
            Directory.CreateDirectory(folder);
            var signs = run.Bootstrap.LookViews.IndicatorView;
            var grid = run.Bootstrap.SlotGrid;
            var works = new int[12];
            var signed = new int[12];
            var both = new int[12];
            var shown = new string[12];
            var region = new Rect(0f, 560f, 1080f, 1460f);
            var target = new Texture2D(1080, 1460, TextureFormat.RGB24, false);
            var length = glance < 0 ? 360 : 60;
            for (var frame = 0; frame < length; frame++)
            {
                yield return Frames(1);
                yield return new WaitForEndOfFrame();
                for (var slot = 0; slot < 12; slot++)
                {
                    var working = grid.Visuals[slot].BadgeKey == SlotGridModel.BadgeRunningKey;
                    var key = signs.IndicatorKeyOf(slot);
                    works[slot] += working ? 1 : 0;
                    signed[slot] += key != null ? 1 : 0;
                    both[slot] += working && key != null ? 1 : 0;
                    shown[slot] = key ?? shown[slot];
                }

                if (glance < 0 && frame % 2 == 0)
                {
                    target.ReadPixels(region, 0, 0, false);
                    File.WriteAllBytes(Path.Combine(folder, "f" + (frame / 2).ToString("000") + ".jpg"), target.EncodeToJPG(85));
                }
            }

            UnityEngine.Object.Destroy(target);
            var camera = Camera.main;
            var key2 = new StringBuilder("slot;type;level;works %;sign %;works under a sign %;sign;x;y;scale\n");
            for (var slot = 0; slot < 12; slot++)
            {
                var pad = grid.transform.TransformPoint(grid.Layout.PlateCentreOf(new BuildingLocationId(slot)));
                var at = camera.WorldToScreenPoint(pad);
                var unit = camera.WorldToScreenPoint(pad + Vector3.right).x - at.x;
                key2.AppendLine(FormattableString.Invariant(
                    $"{slot};{machines[slot].MachineId};{machines[slot].Level};{100 * works[slot] / length};{100 * signed[slot] / length};{100 * both[slot] / length};{shown[slot]};{at.x:0};{Screen.height - at.y:0};{unit:0.0}"));
            }

            File.WriteAllText(Path.Combine(folder, "key.csv"), key2.ToString());
            yield return Shot(glance < 0 ? "trial-" + scene : scene);

            // The key was measured before the picture. A machine that did the same thing all the time must still do it in the picture, or the key would be wrong.
            for (var slot = 0; slot < 12; slot++)
            {
                if ((works[slot] == 0 || works[slot] == length) && (signed[slot] == 0 || signed[slot] == length))
                {
                    Assert.That(grid.Visuals[slot].BadgeKey == SlotGridModel.BadgeRunningKey, Is.EqualTo(works[slot] > 0), "location " + (slot + 1) + " in the picture of " + scene);
                    Assert.That(signs.IndicatorKeyOf(slot), Is.EqualTo(shown[slot]), "sign of location " + (slot + 1) + " in the picture of " + scene);
                }
                else
                {
                    Assert.That(glance, Is.LessThan(0), "location " + (slot + 1) + " of " + scene + " changed its state");
                }
            }
        }

        /// <summary>A store that holds something, but less than one percent: the number beside the crates (owner 2026-12-23).</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator L_StoreBelowOnePercent()
        {
            yield return Resolution(1080, 2400);
            yield return Start(true);
            yield return Fill(1, _ => 1, _ => 0);
            Assert.That(run.Bootstrap.RunSession.State.Inventory.Total, Is.InRange(1, 159));
            yield return Shot("store-below-one");
            yield return Shot("store-below-one-large-text", 2f);
        }

        /// <summary>The smallest phone (360 points wide) with a machine card open, at normal and at the largest text size.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator M_SmallestPhoneWithCard()
        {
            yield return Resolution(720, 1280);
            yield return Start(true);
            var mixed = new[] { 1, 10, 25, 50 };
            yield return Fill(12, slot => mixed[(slot + slot / 4) % 4]);
            run.Bootstrap.ShellPresenter.OpenSlot(4);
            foreach (var scale in new[] { 1f, 2f })
            {
                for (var i = 0; i < 90; i++)
                {
                    ScreenShape.ApplyDensity(run.Bootstrap.RunShell, 320f);
                    run.Bootstrap.RunShell.ApplyTextScale(scale);
                    yield return Frames(1);
                }

                yield return new WaitForEndOfFrame();
                var picture = ScreenCapture.CaptureScreenshotAsTexture();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(Folder, scale > 1f ? "small-phone-card-large-text.png" : "small-phone-card.png"), picture.EncodeToPNG());
                UnityEngine.Object.Destroy(picture);
            }
        }

        /// <summary>The moment a machine reaches its next build-out stage, as pictures of the live game: every type goes from level 9, 24 or 49 to the next stage by the player's own command.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator J_StageMoment()
        {
            yield return Resolution(1080, 2400);
            yield return Start(true);
            var below = new[] { 9, 24, 49 };
            yield return Fill(12, slot => below[slot / 4]);
            AsDevice();
            yield return Frames(20);
            var folder = Path.Combine(Folder, "stage-moment");
            Directory.CreateDirectory(folder);
            var target = new Texture2D(1080, 1460, TextureFormat.RGB24, false);
            foreach (var slot in new[] { 0, 5, 10, 7 })
            {
                var machine = run.Bootstrap.RunSession.State.Machines[slot];
                Assert.That(run.Bootstrap.RunCommands.Upgrade(machine.InstanceId).IsSuccess, Is.True);
                var saved = 0;
                for (var i = 0; i < 72; i++)
                {
                    yield return Frames(1);
                    yield return new WaitForEndOfFrame();
                    if (i % 2 == 0)
                    {
                        target.ReadPixels(new Rect(0f, 560f, 1080f, 1460f), 0, 0, false);
                        File.WriteAllBytes(Path.Combine(folder, slot.ToString("00") + "-" + saved++.ToString("00") + ".jpg"), target.EncodeToJPG(85));
                    }
                }
            }

            UnityEngine.Object.Destroy(target);
        }

        /// <summary>Every type at every stage alone and large on the real deck of the running game: the pictures of the acceptance report and of the recognition test.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator D_Portraits()
        {
            yield return Resolution(1080, 2400);
            yield return Start(false);
            var bootstrap = run.Bootstrap;
            var adapter = bootstrap.SlotGrid.R3BlobAdapter;
            var camera = bootstrap.FactoryCamera;
            var place = (Vector3)bootstrap.SlotGrid.Layout.PlateCentreOf(new BuildingLocationId(4));
            foreach (var hidden in UnityEngine.Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>(FindObjectsInactive.Exclude))
            {
                hidden.enabled = false;
            }

            // The marks of the bare location the machine is held over do not belong into its portrait.
            foreach (var role in Enum.GetValues(typeof(SlotGridView.SlotRendererRole)).Cast<SlotGridView.SlotRendererRole>().Where(r => r != SlotGridView.SlotRendererRole.None))
            {
                bootstrap.SlotGrid.RendererOf(4, role).enabled = false;
            }

            Directory.CreateDirectory(Folder);
            foreach (var type in Types)
            {
                foreach (var level in new[] { 1, 10, 25, 50 })
                {
                    var machine = adapter.AcquireAtLevel(type, level, new Vector3(place.x, place.y, -6f), adapter.DimetricRotation, true);
                    machine.transform.localScale = Vector3.one * 0.88f;
                    adapter.AdvanceAll(10f + level * 0.01f, false);
                    Portrait(camera, place + new Vector3(0f, 1.25f, 0f), type.Substring(type.IndexOf('.') + 1) + "-" + level);
                    // The same picture without the machine's body: the difference is its silhouette, for the recognition trial.
                    foreach (var part in machine.GetComponentsInChildren<MeshRenderer>())
                    {
                        part.forceRenderingOff = !part.GetComponentsInParent<Transform>().Any(t => t.name == "Plinth") && part.name != "BlobShadow";
                    }

                    Portrait(camera, place + new Vector3(0f, 1.25f, 0f), type.Substring(type.IndexOf('.') + 1) + "-" + level + "-base");
                    foreach (var part in machine.GetComponentsInChildren<MeshRenderer>())
                    {
                        part.forceRenderingOff = false;
                    }

                    adapter.Release(machine);
                }
            }

            Portrait(camera, (Vector3)bootstrap.SlotGrid.Layout.PlateCentreAt(bootstrap.SlotGrid.Layout.DepotCell) + new Vector3(0f, 0.7f, 0f), "depot");
            for (var fill = 0; fill <= 3; fill++)
            {
                adapter.ShowDepot(adapter.DepotView.transform.position, fill, true);
                Portrait(camera, (Vector3)bootstrap.SlotGrid.Layout.PlateCentreAt(bootstrap.SlotGrid.Layout.DepotCell) + new Vector3(-0.9f, -0.75f, 0f), "depot-fill-" + fill, 3.4f);
            }
        }

        /// <summary>
        /// Editor figures of the full factory (Windows host, not a device): what the camera draws, what the scene holds and how both behave over a long run. Writes <c>performance-editor.txt</c>.
        /// </summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator G_Figures([Values(false, true)] bool onlyMiners)
        {
            yield return Resolution(1080, 2400);
            yield return Start(true);
            yield return Fill(12, _ => 50, onlyMiners ? _ => 0 : (Func<int, int>)null);
            var text = new StringBuilder();
            text.AppendLine((onlyMiners ? "12 miners" : "3 of each type") + ", level 50, 1080x2400");
            Inventory(text, "start");
            var recorders = new[]
            {
                (Name: "Main thread ms", Scale: 1e-6, Recorder: global::Unity.Profiling.ProfilerRecorder.StartNew(global::Unity.Profiling.ProfilerCategory.Internal, "Main Thread", 4096)),
                (Name: "GC allocated bytes/frame (editor code included)", Scale: 1d, Recorder: global::Unity.Profiling.ProfilerRecorder.StartNew(global::Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame", 4096)),
            };
            using var batchCounter = global::Unity.Profiling.ProfilerRecorder.StartNew(global::Unity.Profiling.ProfilerCategory.Render, "Batches Count");
            const int LongRun = 3600;
            long draws = 0, batches = 0, passes = 0, triangles = 0, vertices = 0;
            for (var i = 0; i < LongRun; i++)
            {
                yield return Frames(1);
                draws += UnityStats.drawCalls;
                batches += batchCounter.LastValue;
                passes += UnityStats.setPassCalls;
                triangles += UnityStats.triangles;
                vertices += UnityStats.vertices;
            }

            text.AppendLine($"mean of {LongRun} frames: draw calls {draws / LongRun}, batches {batches / LongRun}, SetPass {passes / LongRun}, triangles {triangles / LongRun}, vertices {vertices / LongRun}");
            foreach (var recorder in recorders)
            {
                var samples = new System.Collections.Generic.List<global::Unity.Profiling.ProfilerRecorderSample>(4096);
                recorder.Recorder.CopyTo(samples);
                var values = samples.Select(sample => sample.Value * recorder.Scale).OrderBy(value => value).ToArray();
                text.AppendLine($"{recorder.Name}: median {values[values.Length / 2]:0.##}, p95 {values[values.Length * 95 / 100]:0.##}, p99 {values[values.Length * 99 / 100]:0.##}, max {values[values.Length - 1]:0.##} ({values.Length} frames)");
                recorder.Recorder.Dispose();
            }

            Inventory(text, "after " + LongRun + " frames");
            Directory.CreateDirectory(Folder);
            File.AppendAllText(Path.Combine(Folder, "performance-editor.txt"), text + Environment.NewLine);
        }

        /// <summary>What the other states of the site cost to draw: only pads, stopped machines (their own tint and glow) and the open build card (everything dimmed). Appends to the same file.</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator H_FiguresOfTheOtherStates()
        {
            yield return Resolution(1080, 2400);
            yield return Start(true);
            var text = new StringBuilder();
            yield return Frames(120);
            yield return Cost(text, "empty site, pads only");
            yield return Fill(11, _ => 50, slot => 1 + slot % 3);
            yield return Cost(text, "11 machines at level 50 without input, stopped");
            run.Bootstrap.ShellPresenter.OpenSlot(11);
            yield return Frames(60);
            yield return Cost(text, "the same with the build card open, dimmed");
            Directory.CreateDirectory(Folder);
            File.AppendAllText(Path.Combine(Folder, "performance-editor.txt"), text + Environment.NewLine);
        }

        private IEnumerator Cost(StringBuilder text, string state)
        {
            const int Count = 300;
            long draws = 0, passes = 0, triangles = 0;
            using var time = global::Unity.Profiling.ProfilerRecorder.StartNew(global::Unity.Profiling.ProfilerCategory.Internal, "Main Thread", Count);
            for (var i = 0; i < Count; i++)
            {
                yield return Frames(1);
                draws += UnityStats.drawCalls;
                passes += UnityStats.setPassCalls;
                triangles += UnityStats.triangles;
            }

            var samples = new System.Collections.Generic.List<global::Unity.Profiling.ProfilerRecorderSample>(Count);
            time.CopyTo(samples);
            var values = samples.Select(sample => sample.Value * 1e-6).OrderBy(value => value).ToArray();
            text.AppendLine($"{state}: draw calls {draws / Count}, SetPass {passes / Count}, triangles {triangles / Count}, main thread median {values[values.Length / 2]:0.##} ms, p95 {values[values.Length * 95 / 100]:0.##} ms");
        }

        private static void Inventory(StringBuilder text, string when)
        {
            GC.Collect();
            var renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
            text.AppendLine($"{when}: enabled renderers {renderers.Length} (mesh {renderers.Count(r => r is MeshRenderer)}, sprite {renderers.Count(r => r is SpriteRenderer)}), shared materials {renderers.SelectMany(r => r.sharedMaterials).Distinct().Count()}, "
                + $"objects: material {Resources.FindObjectsOfTypeAll<Material>().Length}, mesh {Resources.FindObjectsOfTypeAll<Mesh>().Length}, texture {Resources.FindObjectsOfTypeAll<Texture>().Length}, game object {Resources.FindObjectsOfTypeAll<GameObject>().Length}, "
                + $"managed heap {UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() / 1048576d:0.0} MB, allocated {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576d:0.0} MB");
        }

        private static void Portrait(Camera camera, Vector3 centre, string name, float half = 2.6f)
        {
            const int Size = 640;
            var target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var position = camera.transform.position;
            var size = camera.orthographicSize;
            var active = RenderTexture.active;
            camera.transform.position = new Vector3(centre.x, centre.y, position.z);
            camera.targetTexture = target;
            camera.orthographicSize = half;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(Folder, "portrait-" + name + ".png"), image.EncodeToPNG());
            camera.targetTexture = null;
            camera.orthographicSize = size;
            camera.transform.position = position;
            RenderTexture.active = active;
            UnityEngine.Object.Destroy(image);
            UnityEngine.Object.Destroy(target);
        }
    }
}
#endif
