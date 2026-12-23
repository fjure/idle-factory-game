#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using IdleFactory.Tests.PlayMode.F006;
using IdleFactory.Unity.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// The shipped 3D machines as one world in the real scene: what is drawn is what a tap selects (measured on the picture), machines of one type run out of step, a machine without work stops with its lamps out,
    /// and the pads, the build preview, the depot and the production lines follow the state of the site.
    /// </summary>
    [Category("F007Shipped")]
    public sealed class F007MachineWorldTests
    {
        private static readonly string[] Keys = { DeckTestRig.MinerKey, "F003-MACHINE-SMELTER", "F003-MACHINE-PRESS", "F003-MACHINE-ASSEMBLER" };
        private static readonly int[] Levels = { 1, 10, 25, 50 };

        private RunSceneRun run;
        private string root;

        private SlotGridView Grid => run.Bootstrap.SlotGrid;
        private F007R3BlobMachineAdapter Adapter => run.Bootstrap.SlotGrid.R3BlobAdapter;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            run = null;
            yield return ScreenShape.Set(1080, 2400); // the camera frames the site for the screen, and the pictures of these tests have this shape
            root = RunSceneRun.NewRoot();
            run = new RunSceneRun(root, new RunSceneClock());
            yield return run.Start(RunSceneRun.IronBytes);
            for (var i = 0; i < 4; i++)
            {
                yield return null;
            }

            Assert.That(run.Bootstrap.IsInitialized, Is.True, run.Bootstrap.InitializationError);
            run.Bootstrap.RuntimeHost.enabled = false;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return ScreenShape.Restore();
            if (run != null)
            {
                yield return run.Stop();
                RunSceneRun.DeleteRoot(root);
            }

            SpriteMaterialPolicy.Explicit = null;
        }

        // The grid's own clock, so a later render of the grid goes on from the same moment.
        private void Advance(float seconds, bool frozen) => Grid.AdvanceFrames(Mathf.RoundToInt(seconds * 1000f), frozen);

        private static SlotVisual Machine(int slot, int type, int level, bool running = true) =>
            new SlotVisual(slot, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, Keys[type], running ? SlotGridModel.BadgeRunningKey : SlotGridModel.BadgeMissingInputKey, "x", false, false, false, 0,
                "Slot " + (slot + 1), machineLevel: level);

        private static SlotVisual Bare(int slot, SlotCondition condition) =>
            new SlotVisual(slot, condition, condition == SlotCondition.Empty ? SlotGridModel.SlotEmptyKey : "F003-SLOT-LOCKED-L2", null, null, null, false, false, false, 0, "Slot " + (slot + 1));

        private static SlotVisual[] Twelve(System.Func<int, SlotVisual> of) => Enumerable.Range(0, 12).Select(of).ToArray();

        // ---------------------------------------------------------------------------------------------- taps

        /// <summary>
        /// Draws every machine and pad in its own flat colour with the factory camera and asks the tap rule about the drawn pixels: each belongs to the location it shows. All 12 locations, every type at every stage and in
        /// every row, chimneys and wheels included.
        /// </summary>
        [UnityTest]
        public IEnumerator EveryDrawnPixelOfAMachineSelectsThatMachine([Values(0, 1, 2, 3)] int typeShift, [Values(1, 10, 25, 50, 0)] int level)
        {
            const int Width = 1080;
            const int Height = 2400;
            const int Step = 4;
            const float Border = 0.17f; // the padding of a silhouette plus one grid cell
            Grid.Render(Twelve(slot => slot < 10 || level != 1
                ? Machine(slot, (slot + slot / 4 + typeShift) % 4, level > 0 ? level : Levels[(slot * 5 + typeShift) % 4])
                : Bare(slot, slot == 10 ? SlotCondition.Empty : SlotCondition.Locked)));
            Advance(0f, true);
            var camera = run.Bootstrap.FactoryCamera;
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var flat = new Dictionary<int, Material>();
            var restore = new List<System.Action>();
            foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                var r = renderer;
                if (r.enabled)
                {
                    r.enabled = false;
                    restore.Add(() => r.enabled = true);
                }
            }

            for (var slot = 0; slot < 12; slot++)
            {
                var material = new Material(shader);
                material.SetColor("_BaseColor", new Color32((byte)(20 + slot * 18), 0, 0, 255));
                flat[slot] = material;
                foreach (var r in Adapter.ShownViewOf(slot).GetComponentsInChildren<MeshRenderer>())
                {
                    if (r.name == "BlobShadow")
                    {
                        continue;
                    }

                    var renderer = r;
                    var before = r.sharedMaterials;
                    var block = new MaterialPropertyBlock();
                    r.GetPropertyBlock(block);
                    r.SetPropertyBlock(null);
                    r.sharedMaterials = before.Select(_ => material).ToArray();
                    r.enabled = true;
                    restore.Add(() =>
                    {
                        renderer.sharedMaterials = before;
                        renderer.SetPropertyBlock(block);
                    });
                }
            }

            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            var flags = camera.clearFlags;
            var background = camera.backgroundColor;
            var active = RenderTexture.active;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            var pixels = image.GetPixels32();
            var unit = 2f * camera.orthographicSize / Height;
            var origin = (Vector2)camera.transform.position - new Vector2(Width, Height) * 0.5f * unit;
            camera.targetTexture = null;
            camera.clearFlags = flags;
            camera.backgroundColor = background;
            RenderTexture.active = active;
            restore.ForEach(undo => undo());

            int Drawn(int x, int y)
            {
                if (x < 0 || y < 0 || x >= Width || y >= Height)
                {
                    return -1;
                }

                var red = pixels[y * Width + x].r;
                var slot = Mathf.RoundToInt((red - 20) / 18f);
                return red > 10 && Mathf.Abs(red - 20 - slot * 18) <= 2 ? slot : -1;
            }

            var border = Mathf.CeilToInt(Border / unit);
            bool Near(int x, int y, int slot)
            {
                for (var dy = -border; dy <= border; dy++)
                {
                    for (var dx = -border; dx <= border; dx++)
                    {
                        if (dx * dx + dy * dy <= border * border && Drawn(x + dx, y + dy) == slot)
                        {
                            return true;
                        }
                    }
                }

                return false;
            }

            var layout = Grid.Layout;
            var seen = new int[12];
            var wrong = new List<string>();
            for (var y = 0; y < Height; y += Step)
            {
                for (var x = 0; x < Width; x += Step)
                {
                    var drawn = Drawn(x, y);
                    var world = origin + new Vector2(x + 0.5f, y + 0.5f) * unit;
                    var source = WorldTapResolver.Resolve(layout, null, world, out var hit, Adapter);
                    if (drawn >= 0)
                    {
                        seen[drawn]++;
                        // At the seam of two machines the small border of one may cover the rim of the other; anywhere else the drawn machine wins.
                        if (source != WorldTapSource.Machine || (hit.Value != drawn && !Near(x, y, hit.Value)))
                        {
                            wrong.Add("drawn " + (drawn + 1) + " at " + world + " selects " + (source == WorldTapSource.Machine ? (hit.Value + 1).ToString() : "nothing"));
                        }
                    }
                    else if (source == WorldTapSource.Machine && !Near(x, y, hit.Value))
                    {
                        var centre = layout.PlateCentreOf(hit);
                        if (Mathf.Abs(world.x - centre.x) > layout.CellWidth * 0.5f + 0.01f || Mathf.Abs(world.y - centre.y) > layout.CellHeight * 0.5f + 0.01f)
                        {
                            wrong.Add("empty floor at " + world + " selects " + (hit.Value + 1) + " outside its own cell");
                        }
                    }
                }
            }

            foreach (var material in flat.Values)
            {
                Object.DestroyImmediate(material);
            }

            Object.DestroyImmediate(target);
            Object.DestroyImmediate(image);
            Assert.That(seen.Min(), Is.GreaterThan(100), "every location is in the picture: " + string.Join(",", seen));
            Assert.That(wrong, Is.Empty, wrong.Count + " points; " + string.Join("\n", wrong.Take(12)));
            yield return null;
        }

        // ---------------------------------------------------------------------------------------------- contrast

        /// <summary>Every type at every stage in the picture of the factory camera: the median contrast of its pixels to the pad and floor behind them, (Y + 0.05) ratio, lighter or darker, is at least 1.3.</summary>
        [UnityTest]
        public IEnumerator EveryMachineSeparatesFromThePadAndFloorBehindIt([Values(0, 1, 2, 3)] int type)
        {
            const int Width = 540;
            const int Height = 1200;
            Grid.Render(Twelve(slot => Machine(slot, type, Levels[slot % 4])));
            Advance(1f, true);
            yield return null;
            var camera = run.Bootstrap.FactoryCamera;
            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            var all = Picture(camera, target, image);
            var report = new List<string>();
            var weakest = float.MaxValue;
            for (var slot = 0; slot < 4; slot++)
            {
                var body = Adapter.BoundViewOf(slot).GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled && r.name != "BlobShadow" && !UnderPlinth(r.transform)).ToArray();
                foreach (var r in body)
                {
                    r.enabled = false;
                }

                var without = Picture(camera, target, image);
                foreach (var r in body)
                {
                    r.enabled = true;
                }

                var ratios = new List<float>();
                for (var i = 0; i < all.Length; i++)
                {
                    if (Mathf.Abs(all[i].r - without[i].r) + Mathf.Abs(all[i].g - without[i].g) + Mathf.Abs(all[i].b - without[i].b) > 6)
                    {
                        var a = Luminance(all[i]) + 0.05f;
                        var b = Luminance(without[i]) + 0.05f;
                        ratios.Add(Mathf.Max(a, b) / Mathf.Min(a, b));
                    }
                }

                Assert.That(ratios.Count, Is.GreaterThan(1500), Keys[type] + " level " + Levels[slot] + " is a visible part of the picture");
                ratios.Sort();
                var median = ratios[ratios.Count / 2];
                weakest = Mathf.Min(weakest, median);
                report.Add(Keys[type] + " level " + Levels[slot] + ": " + ratios.Count + " px, median contrast " + median.ToString("F2"));
            }

            Object.DestroyImmediate(target);
            Object.DestroyImmediate(image);
            Debug.Log("F007 contrast " + string.Join("; ", report));
            Assert.That(weakest, Is.GreaterThanOrEqualTo(1.3f), string.Join("\n", report));
        }

        private static bool UnderPlinth(Transform part)
        {
            for (var t = part; t != null; t = t.parent)
            {
                if (t.name == "Plinth")
                {
                    return true;
                }
            }

            return false;
        }

        private static float Luminance(Color32 c) => 0.2126f * Mathf.GammaToLinearSpace(c.r / 255f) + 0.7152f * Mathf.GammaToLinearSpace(c.g / 255f) + 0.0722f * Mathf.GammaToLinearSpace(c.b / 255f);

        private static Color32[] Picture(Camera camera, RenderTexture target, Texture2D image)
        {
            var active = RenderTexture.active;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            camera.targetTexture = null;
            RenderTexture.active = active;
            return image.GetPixels32();
        }

        // ---------------------------------------------------------------------------------------------- motion

        private static Quaternion[] Pose(GameObject machine) => machine.GetComponentsInChildren<Transform>(true).Select(t => t.localRotation).ToArray();
        private static Vector3[] Places(GameObject machine) => machine.GetComponentsInChildren<Transform>(true).Select(t => t.localPosition).ToArray();

        private static bool Same(GameObject a, GameObject b)
        {
            var ra = Pose(a);
            var rb = Pose(b);
            var pa = Places(a);
            var pb = Places(b);
            return Enumerable.Range(0, ra.Length).All(i => Quaternion.Angle(ra[i], rb[i]) < 1f && (i == 0 || (pa[i] - pb[i]).sqrMagnitude < 1e-6f));
        }

        [UnityTest]
        public IEnumerator TwelveMachinesOfOneTypeAreNeverInStepAndKeepTheirOffset([Values(0, 1, 2, 3)] int type)
        {
            Grid.Render(Twelve(slot => Machine(slot, type, 50)));
            foreach (var time in new[] { 100f, 100.7f, 103.1f })
            {
                Advance(time, false);
                for (var a = 0; a < 12; a++)
                {
                    for (var b = a + 1; b < 12; b++)
                    {
                        Assert.That(Same(Adapter.BoundViewOf(a), Adapter.BoundViewOf(b)), Is.False, "machines " + (a + 1) + " and " + (b + 1) + " at " + time + " s");
                    }
                }
            }

            var before = Pose(Adapter.BoundViewOf(5));
            Grid.Render(Twelve(slot => Machine(slot, type, 50)));
            Advance(103.1f, false);
            Assert.That(Pose(Adapter.BoundViewOf(5)).Zip(before, Quaternion.Angle).Max(), Is.LessThan(0.01f), "a new render of the same site does not jump");
            yield return null;
        }

        [UnityTest]
        public IEnumerator AMachineThatRunsDryComesToRestWithItsLampsOutAndGoesOnFromThere()
        {
            Grid.Render(new[] { Machine(0, 0, 50) });
            Advance(10f, false);
            Advance(10.1f, false);
            Assert.That(Adapter.SlotGlowOf(0), Is.EqualTo(1f));
            var running = Pose(Adapter.BoundViewOf(0));
            Grid.Render(new[] { Machine(0, 0, 50, running: false) });
            var time = 10.1f;
            var glow = 1f;
            for (var i = 0; i < 45; i++)
            {
                time += 1f / 60f;
                Advance(time, false);
                Assert.That(Adapter.SlotGlowOf(0), Is.LessThanOrEqualTo(glow), "the glow only falls");
                glow = Adapter.SlotGlowOf(0);
            }

            Assert.That(glow, Is.Zero, "the lamps are out");
            var block = new MaterialPropertyBlock();
            Adapter.BoundViewOf(0).GetComponentInChildren<LODGroup>().GetLODs()[0].renderers[0].GetPropertyBlock(block);
            Assert.That(block.GetFloat("_EmissionStrength"), Is.Zero, "and the shader gets no emission");
            var stopped = Pose(Adapter.BoundViewOf(0));
            Assert.That(stopped.Zip(running, Quaternion.Angle).Max(), Is.GreaterThan(0.1f), "it slowed down instead of snapping to a pose");
            Advance(time + 5f, false);
            Assert.That(Pose(Adapter.BoundViewOf(0)).Zip(stopped, Quaternion.Angle).Max(), Is.LessThan(0.001f), "nothing moves on a stopped machine");

            Grid.Render(new[] { Machine(0, 0, 50) });
            time += 5f + 1f / 60f;
            Advance(time, false);
            Assert.That(Pose(Adapter.BoundViewOf(0)).Zip(stopped, Quaternion.Angle).Max(), Is.LessThan(3.5f), "it starts from where it stood");
            for (var i = 0; i < 45; i++)
            {
                time += 1f / 60f;
                Advance(time, false);
            }

            Assert.That(Adapter.SlotGlowOf(0), Is.EqualTo(1f));
            Assert.That(Pose(Adapter.BoundViewOf(0)).Zip(stopped, Quaternion.Angle).Max(), Is.GreaterThan(2f), "and runs again");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ReducedMotionHoldsEveryPartAndStillShowsWhichMachineRuns()
        {
            Grid.Render(new[] { Machine(0, 0, 50), Machine(1, 0, 50, running: false) });
            Advance(1f, true);
            var first = Pose(Adapter.BoundViewOf(0));
            Assert.That(Adapter.SlotGlowOf(0), Is.EqualTo(1f));
            Assert.That(Adapter.SlotGlowOf(1), Is.Zero);
            for (var i = 1; i < 60; i++)
            {
                Advance(1f + i / 7f, true);
                Assert.That(Pose(Adapter.BoundViewOf(0)).Zip(first, Quaternion.Angle).Max(), Is.LessThan(0.001f));
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryReasonToStandStillStopsTheMachineAndItsLamps()
        {
            var reasons = new[] { SlotGridModel.BadgeMissingInputKey, SlotGridModel.BadgeStorageFullKey, SlotGridModel.BadgePausedKey, SlotGridModel.BadgeWaitingKey };
            foreach (var reason in reasons)
            {
                Grid.Render(Twelve(slot => Machine(slot, slot % 4, Levels[slot / 4 % 4])));
                Advance(30f, false);
                Grid.Render(Twelve(slot => new SlotVisual(slot, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, Keys[slot % 4], reason, "x", false, false, false, 0, "Slot", machineLevel: Levels[slot / 4 % 4])));
                var time = 30f;
                for (var i = 0; i < 60; i++)
                {
                    time += 1f / 60f;
                    Advance(time, false);
                }

                var poses = Enumerable.Range(0, 12).Select(slot => Pose(Adapter.BoundViewOf(slot)).ToArray()).ToArray();
                var allPlaces = Enumerable.Range(0, 12).Select(slot => Places(Adapter.BoundViewOf(slot)).ToArray()).ToArray();
                Advance(time + 3f, false);
                for (var slot = 0; slot < 12; slot++)
                {
                    var pose = poses[slot];
                    var places = allPlaces[slot];
                    Assert.That(Adapter.SlotGlowOf(slot), Is.Zero, reason + ": the lamps of location " + (slot + 1));
                    Assert.That(Pose(Adapter.BoundViewOf(slot)).Zip(pose, Quaternion.Angle).Max(), Is.LessThan(0.001f), reason + ": location " + (slot + 1) + " turns");
                    Assert.That(Places(Adapter.BoundViewOf(slot)).Zip(places, Vector3.Distance).Max(), Is.LessThan(0.0001f), reason + ": location " + (slot + 1) + " moves");
                    Assert.That(run.Bootstrap.LookViews.IndicatorView.IndicatorRendererOf(slot).enabled, Is.True, reason + ": the warning stays, location " + (slot + 1));
                }
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator ReducedMotionHoldsTheWholeSite()
        {
            Grid.Render(Twelve(slot => Machine(slot, slot % 4, Levels[(slot + slot / 4) % 4])));
            Advance(12.3f, false);
            Advance(12.4f, true);
            var site = Adapter.GetComponentsInChildren<Transform>();
            var turns = site.Select(t => t.rotation).ToArray();
            var places = site.Select(t => t.position).ToArray();
            for (var i = 1; i < 40; i++)
            {
                Advance(12.4f + i / 6f, true);
                Assert.That(site.Select(t => t.rotation).Zip(turns, Quaternion.Angle).Max(), Is.LessThan(0.001f), "something turns");
                Assert.That(site.Select(t => t.position).Zip(places, Vector3.Distance).Max(), Is.LessThan(0.0001f), "something moves");
            }

            Assert.That(Enumerable.Range(0, 12).Select(Adapter.SlotGlowOf), Is.All.EqualTo(1f), "the lamps still say that the machines work");
            yield return null;
        }

        [UnityTest]
        public IEnumerator MachinesBuiltOneAfterAnotherDoNotRunInStep()
        {
            for (var count = 1; count <= 4; count++)
            {
                var built = count;
                Grid.Render(Twelve(slot => slot < built ? Machine(slot, 0, 1) : Bare(slot, SlotCondition.Empty)));
                Advance(5f, false); // built at the same moment of the clock, so only the offset of the location can part them
            }

            Advance(21.7f, false);
            for (var a = 0; a < 4; a++)
            {
                for (var b = a + 1; b < 4; b++)
                {
                    Assert.That(Same(Adapter.BoundViewOf(a), Adapter.BoundViewOf(b)), Is.False, "Miners " + (a + 1) + " and " + (b + 1));
                }
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator AnUpgradeToTheNextStageKeepsTheRhythmAndLeavesNoSecondMachine()
        {
            Grid.Render(new[] { Machine(0, 0, 9) });
            Advance(20f, false);
            Advance(20.4f, false);
            var wheel = Wheel();
            Grid.Render(new[] { Machine(0, 0, 10) });
            Advance(20.4f, false);
            Assert.That(Quaternion.Angle(Wheel(), wheel), Is.LessThan(0.5f), "the wheel does not jump at the upgrade");
            foreach (var level in new[] { 25, 50, 24, 1 })
            {
                Grid.Render(new[] { Machine(0, 0, level) });
                Assert.That(Adapter.ActiveCount, Is.EqualTo(1), "level " + level);
                Assert.That(Adapter.GetComponentsInChildren<F007MachineAnimator>().Count(a => a.name.Contains("miner")), Is.EqualTo(1), "one Miner in the scene at level " + level);
            }

            yield return null;

            Quaternion Wheel() => Adapter.BoundViewOf(0).GetComponentsInChildren<Transform>().First(t => t.name.EndsWith("Wheel")).localRotation;
        }

        // ---------------------------------------------------------------------------------------------- pads, preview, depot, lines

        [UnityTest]
        public IEnumerator EveryLocationWithoutAMachineShowsItsPadAndTheChosenMachineStandsOnItAsAPreview()
        {
            Grid.Render(Twelve(slot => slot < 3 ? Machine(slot, slot, 1) : Bare(slot, slot < 6 ? SlotCondition.Empty : SlotCondition.Locked)));
            Assert.That(Adapter.ActiveCount, Is.EqualTo(3));
            for (var slot = 0; slot < 12; slot++)
            {
                Assert.That(Adapter.ShownViewOf(slot).name, Does.StartWith(slot < 3 ? "F007_" : "F007_pad"), "location " + (slot + 1));
                Assert.That(Grid.RendererOf(slot, SlotGridView.SlotRendererRole.Plate).enabled, Is.False, "no flat plate under a 3D pad, location " + (slot + 1));
            }

            Assert.That(Adapter.PreviewView, Is.Null);
            Grid.ShowAvailable(new[] { 3, 4, 5 });
            Grid.ShowPreview(4, Keys[1]);
            Assert.That(Adapter.PreviewView.name, Does.StartWith("F007_smelter"), "the chosen type stands at the chosen location");
            Assert.That((Vector2)Adapter.PreviewView.transform.position, Is.EqualTo((Vector2)Adapter.ShownViewOf(4).transform.position));
            Grid.ShowPreview(4, Keys[2]);
            Assert.That(Adapter.PreviewView.name, Does.StartWith("F007_press"));
            Grid.ClearBuildPreview();
            Assert.That(Adapter.PreviewView, Is.Null, "closing the card removes it");
            Assert.That(Adapter.GetComponentsInChildren<F007MachineAnimator>().Count(a => a.name.Contains("press")), Is.EqualTo(1), "only the real Press is left");
            yield return null;
        }

        [UnityTest]
        public IEnumerator LockedPadsDimWithTheBuildCardAndPadsLeaveWithTheirLocation()
        {
            Grid.Render(Twelve(slot => slot < 3 ? Machine(slot, slot, 1) : Bare(slot, slot < 6 ? SlotCondition.Empty : SlotCondition.Locked)));
            var locked = Adapter.SlotTintOf(9);
            var free = Adapter.SlotTintOf(4);
            Grid.ShowAvailable(new[] { 3, 4, 5 });
            Assert.That(Adapter.SlotTintOf(9).maxColorComponent, Is.LessThan(locked.maxColorComponent * 0.9f), "a locked pad steps back");
            Assert.That(Adapter.SlotTintOf(4), Is.EqualTo(free), "a free pad stays");
            Grid.ClearBuildPreview();
            Assert.That(Adapter.SlotTintOf(9), Is.EqualTo(locked), "exactly as before");
            var pad = Adapter.ShownViewOf(9);
            Grid.Render(Twelve(slot => slot < 3 ? Machine(slot, slot, 1) : Bare(slot, SlotCondition.Empty)).Take(6).ToArray());
            Assert.That(Adapter.ShownViewOf(9), Is.Null, "no pad stays behind for a location that is gone");
            Assert.That(pad.activeInHierarchy, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryMachineAtLevel50AndTheDepotStandInsideTheViewAtEveryScreenShape()
        {
            var outside = new List<string>();
            foreach (var size in new[] { new Vector2Int(1080, 1920), new Vector2Int(1080, 2400), new Vector2Int(1080, 2640), new Vector2Int(1536, 2048) })
            {
                yield return ScreenShape.Set(size.x, size.y);
                ScreenShape.ApplyDensity(run.Bootstrap.RunShell, size.x == 1080 ? 420f : 264f);
                for (var i = 0; i < 20; i++)
                {
                    yield return null;
                }

                Grid.Render(Twelve(slot => Machine(slot, (slot + slot / 4) % 4, 50)));
                var camera = run.Bootstrap.FactoryCamera;
                if (size.y >= 2400)
                {
                    // Tall phones: the group of 12 pads stands around the middle of the picture, not in its upper half above an empty yard.
                    var layout = Grid.Layout;
                    var middle = Enumerable.Range(0, 12).Select(slot => layout.PlateCentreOf(new BuildingLocationId(slot)).y).ToArray();
                    var share = camera.WorldToViewportPoint(new Vector3(0f, (middle.Min() + middle.Max()) * 0.5f, 0f)).y;
                    Assert.That(share, Is.InRange(0.46f, 0.60f), "the middle of the group at " + size);
                }

                foreach (var thing in Enumerable.Range(0, 12).Select(Adapter.ShownViewOf).Append(Adapter.DepotView))
                {
                    foreach (var renderer in thing.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled && r.name != "BlobShadow"))
                    {
                        var low = camera.WorldToViewportPoint(renderer.bounds.min);
                        var high = camera.WorldToViewportPoint(renderer.bounds.max);
                        if (Mathf.Min(low.x, high.x) < 0f || Mathf.Max(low.x, high.x) > 1f || Mathf.Min(low.y, high.y) < 0f || Mathf.Max(low.y, high.y) > 1f)
                        {
                            outside.Add(size + ": " + thing.name + "/" + renderer.name + " " + low + " " + high);
                        }
                    }
                }

                // The painted loading bay lies in the open: no button or bar of the interface covers it.
                var shellRoot = run.Bootstrap.RunShell.Root;
                var bay = run.Bootstrap.SiteView.Pipes.BayCorners.Select(c => UnityEngine.UIElements.RuntimePanelUtils.CameraTransformWorldToPanel(shellRoot.panel, new Vector3(c.x, c.y, 0f), camera)).ToArray();
                var bayArea = Rect.MinMaxRect(bay.Min(p => p.x), bay.Min(p => p.y), bay.Max(p => p.x), bay.Max(p => p.y));
                Assert.That(bayArea.width, Is.GreaterThan(20f), "the bay is painted");
                var world = UnityEngine.UIElements.UQueryExtensions.Q(shellRoot, "world-column").worldBound;
                if (bayArea.yMin < world.yMin || bayArea.yMax > world.yMax || bayArea.xMin < world.xMin || bayArea.xMax > world.xMax)
                {
                    outside.Add(size + ": the loading bay " + bayArea + " leaves the world view " + world);
                }

                var mine = UnityEngine.UIElements.UQueryExtensions.Q(shellRoot, "factory-ore-vein");
                Assert.That(mine.resolvedStyle.display, Is.EqualTo(UnityEngine.UIElements.DisplayStyle.Flex), "the Mine button is on show");
                foreach (var control in new[] { mine, UnityEngine.UIElements.UQueryExtensions.Q(shellRoot, "zoom-column") })
                {
                    if (control.resolvedStyle.display != UnityEngine.UIElements.DisplayStyle.None && control.worldBound.Overlaps(bayArea))
                    {
                        outside.Add(size + ": " + control.name + " " + control.worldBound + " covers the loading bay " + bayArea);
                    }
                }

                var floors = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude).Where(r => r.enabled && r.sprite != null && r.sprite.name.Contains("env-floor")).ToArray();
                Assert.That(floors.Length, Is.GreaterThan(1));
                foreach (var a in floors)
                {
                    var right = a.bounds.max.x;
                    var next = floors.Where(b => b != a && b.bounds.center.x > a.bounds.center.x + 0.1f && Mathf.Abs(b.bounds.center.y - a.bounds.center.y) < 0.1f).OrderBy(b => b.bounds.center.x).FirstOrDefault();
                    if (next != null)
                    {
                        Assert.That(next.bounds.min.x, Is.LessThan(right - 0.01f), "the pieces of the deck overlap, so no hairline shows between them");
                    }
                }
            }

            Assert.That(outside, Is.Empty, string.Join("\n", outside.Take(8)));
        }

        [UnityTest]
        public IEnumerator TheProductionLinesOfTheLiveSiteFollowTheMachines()
        {
            var site = run.Bootstrap.SiteView;
            foreach (var machines in new[] { 0, 1, 7, 12 })
            {
                Grid.Render(Twelve(slot => slot < machines ? Machine(slot, slot % 4, 1) : Bare(slot, SlotCondition.Empty)));
                yield return null;
                Assert.That(site.Pipes.ShownBranches, Is.EqualTo(machines));
                Assert.That(site.Pipes.Renderer.sharedMaterial, Is.SameAs(Adapter.PipeMaterial), "the shared material, no copy");
                foreach (var animator in Object.FindObjectsByType<F007MachineAnimator>(FindObjectsInactive.Exclude))
                {
                    Assert.That(site.Pipes.Renderer.bounds.min.z, Is.GreaterThan(animator.transform.position.z), "the lines lie behind " + animator.name + " and never cover it");
                }
            }
        }

        [UnityTest]
        public IEnumerator TheDepotComesToRestAndGoesOnFromThere()
        {
            var place = Adapter.DepotView.transform.position;
            Adapter.ShowDepot(place, 1, true);
            Advance(10f, false);
            var first = Pose(Adapter.DepotView);
            Advance(10.7f, false);
            Assert.That(Pose(Adapter.DepotView).Zip(first, Quaternion.Angle).Max(), Is.GreaterThan(1f), "the depot works while a machine runs");
            Adapter.ShowDepot(place, 1, false);
            var time = 10.7f;
            for (var i = 0; i < 60; i++)
            {
                time += 1f / 60f;
                Advance(time, false);
            }

            var stopped = Pose(Adapter.DepotView);
            Advance(time + 5f, false);
            Assert.That(Pose(Adapter.DepotView).Zip(stopped, Quaternion.Angle).Max(), Is.LessThan(0.001f), "nothing moves on a stopped depot");
            Adapter.ShowDepot(place, 1, true);
            time += 5f + 1f / 60f;
            Advance(time, false);
            Assert.That(Pose(Adapter.DepotView).Zip(stopped, Quaternion.Angle).Max(), Is.LessThan(3.5f), "it starts from where it stood");
            Advance(time + 1.3f, false);
            Assert.That(Pose(Adapter.DepotView).Zip(stopped, Quaternion.Angle).Max(), Is.GreaterThan(1f), "and works again");
            yield return null;
        }

        [Test]
        public void TheDepotShowsMoreCratesWithEveryFillStep()
        {
            var stock = Adapter.DepotView.GetComponent<F007DepotStock>();
            Assert.That(stock.StepCount, Is.EqualTo(3));
            var place = Adapter.DepotView.transform.position;
            for (var fill = 0; fill <= 3; fill++)
            {
                Adapter.ShowDepot(place, fill, true);
                Assert.That(stock.Shown, Is.EqualTo(fill));
                Assert.That(stock.GetComponentsInChildren<MeshRenderer>().Count(r => r.name.StartsWith("Stock_")), Is.EqualTo(fill));
                Assert.That(stock.GetComponentsInChildren<MeshRenderer>().Count(r => r.name == "Bay_Pallets"), Is.EqualTo(1), "the pallets lie on the bay for good");
            }
        }

        [Test]
        public void TheGoodsOfTheDepotStandInsideThePaintedBay()
        {
            var depot = Adapter.DepotView;
            var bay = run.Bootstrap.SiteView.Pipes.BayCorners;
            Adapter.ShowDepot(depot.transform.position, 3, true);
            var onBay = 0;
            foreach (var part in depot.GetComponentsInChildren<MeshFilter>().Where(f => f.name.StartsWith("Stock_") || f.name == "Bay_Pallets"))
            {
                // The lowest points of every box: where it touches the ground.
                foreach (var vertex in part.sharedMesh.vertices.Where(v => v.y < 0.13f))
                {
                    var foot = new Vector3(vertex.x, 0f, vertex.z);
                    var seen = (Vector2)part.transform.TransformPoint(foot);
                    for (var i = 0; i < 4; i++)
                    {
                        var side = bay[(i + 1) % 4] - bay[i];
                        var turn = side.x * (seen.y - bay[i].y) - side.y * (seen.x - bay[i].x);
                        var other = side.x * (bay[(i + 2) % 4].y - bay[i].y) - side.y * (bay[(i + 2) % 4].x - bay[i].x);
                        Assert.That(turn * Mathf.Sign(other), Is.GreaterThan(0f), part.name + " leaves the painted bay at " + seen);
                    }

                    onBay++;
                }
            }

            Assert.That(onBay, Is.GreaterThan(100), "pallets and crates stand on the bay");
        }

        // ---------------------------------------------------------------------------------------------- steam and glow

        [Test]
        public void OnlyAWorkingSmelterSteamsAndGlows()
        {
            const int Puffs = 4;
            const int Glows = 2;
            var vapour = Adapter.Vapour;
            Grid.Render(Twelve(slot => Machine(slot, slot == 5 ? 1 : slot % 2 == 0 ? 0 : 2 + slot % 4 / 2, 50)));
            Advance(10f, false);
            Assert.That(vapour.Shown, Is.EqualTo(Puffs + Glows), "one Smelter among twelve machines");
            var smelter = Adapter.BoundViewOf(5).transform;
            var mouth = smelter.TransformPoint(smelter.GetComponent<F007MachineVents>().Chimney);
            for (var i = 0; i < Puffs; i++)
            {
                Assert.That(vapour.CentreOf(i).y, Is.GreaterThan(mouth.y), "steam rises above the chimney");
                Assert.That(Mathf.Abs(vapour.CentreOf(i).x - mouth.x), Is.LessThan(0.6f));
                Assert.That(vapour.ColourOf(i).a, Is.InRange(0f, 0.6f), "thin enough to see the site through it");
            }

            for (var i = Puffs; i < Puffs + Glows; i++)
            {
                Assert.That(vapour.ColourOf(i).a, Is.Zero, "a glow only adds light");
                Assert.That(vapour.ColourOf(i).r, Is.GreaterThan(0.2f));
            }

            Grid.Render(Twelve(slot => Machine(slot, slot == 5 ? 1 : 0, 50, slot != 5)));
            for (var t = 10f; t < 11.5f; t += 0.05f)
            {
                Advance(t, false);
            }

            Assert.That(vapour.Shown, Is.Zero, "a stopped Smelter is cold");
            Assert.That(vapour.Renderer.enabled, Is.False, "and nothing is drawn for it");
        }

        [Test]
        public void ANewStageShowsItselfForAMomentAndLeavesTheMachineAsItWas([Values(0, 1, 2, 3)] int type, [Values(9, 24, 49)] int below)
        {
            var vapour = Adapter.Vapour;
            Grid.Render(Twelve(slot => Machine(slot, type, below, false)));
            Advance(10f, false);
            Assert.That(vapour.Shown, Is.Zero, "nothing happens when a factory is loaded or a machine is built");
            var scale = Adapter.BoundViewOf(4).transform.localScale;
            Grid.Render(Twelve(slot => Machine(slot, type, slot == 4 ? below + 1 : below, false)));
            Advance(10.02f, false);
            Assert.That(vapour.Shown, Is.GreaterThan(5), "dust and light around the machine that grew");
            var pad = Grid.Layout.PlateCentreOf(new BuildingLocationId(4));
            Assert.That(Enumerable.Range(0, vapour.Shown).Max(i => Vector2.Distance(vapour.CentreOf(i), pad)), Is.LessThan(2f), "and around no other");
            Advance(10.2f, false);
            Assert.That(Adapter.BoundViewOf(4).transform.localScale.x, Is.InRange(scale.x * 1.03f, scale.x * 1.1f), "it swells a little");
            Assert.That(Adapter.BoundViewOf(3).transform.localScale, Is.EqualTo(scale));
            Grid.Render(Twelve(slot => Machine(slot, type, slot == 4 ? below + 1 : below, false)));
            Assert.That(Adapter.BoundViewOf(4).transform.localScale.x, Is.GreaterThan(scale.x * 1.03f), "a render in between does not make it jump");
            Advance(10.02f + F007R3BlobMachineAdapter.StageMomentSeconds + 0.01f, false);
            Assert.That(Adapter.BoundViewOf(4).transform.localScale, Is.EqualTo(scale), "back at its size");
            Assert.That(vapour.Shown, Is.Zero);

            // A lower level (a new factory) and another level of the same stage are no such moment.
            Grid.Render(Twelve(slot => Machine(slot, type, slot == 4 ? below + 2 : 1, false)));
            Advance(12f, false);
            Assert.That(vapour.Shown, Is.Zero);
        }

        [Test]
        public void UnderReducedMotionANewStageIsSimplyThere()
        {
            Grid.Render(Twelve(slot => Machine(slot, 2, 9, false)));
            Advance(10f, true);
            var scale = Adapter.BoundViewOf(4).transform.localScale;
            Grid.Render(Twelve(slot => Machine(slot, 2, 10, false)));
            for (var t = 10.02f; t < 11f; t += 0.1f)
            {
                Advance(t, true);
                Assert.That(Adapter.Vapour.Shown, Is.Zero);
                Assert.That(Adapter.BoundViewOf(4).transform.localScale, Is.EqualTo(scale));
            }

            Advance(11.1f, false);
            Assert.That(Adapter.Vapour.Shown, Is.Zero, "nor does it come later, when motion is allowed again");
        }

        [Test]
        public void ReducedMotionKeepsTheGlowStillAndLetsNoSteamRise()
        {
            var vapour = Adapter.Vapour;
            Grid.Render(Twelve(slot => Machine(slot, 1, 25)));
            Advance(10f, true);
            Assert.That(vapour.Shown, Is.EqualTo(12 * 2), "two glows of every Smelter and no steam");
            var before = Enumerable.Range(0, vapour.Shown).Select(i => (vapour.CentreOf(i), vapour.ColourOf(i))).ToArray();
            Advance(11.3f, true);
            Assert.That(Enumerable.Range(0, vapour.Shown).Select(i => (vapour.CentreOf(i), vapour.ColourOf(i))), Is.EqualTo(before), "nothing moves or flickers");
        }

        [Test]
        public void SteamAndGlowStepBackWithAMutedSmelterAndVanishWithTheLook()
        {
            var vapour = Adapter.Vapour;
            Grid.Render(Twelve(slot => Machine(slot, 1, 25)));
            Advance(10f, false);
            var bright = Enumerable.Range(0, vapour.Shown).Select(vapour.ColourOf).ToArray();
            for (var slot = 0; slot < 12; slot++)
            {
                Adapter.SetSlotTint(slot, new Color(0.5f, 0.5f, 0.5f, 1f));
            }

            Advance(10f, false);
            Assert.That(vapour.Shown, Is.EqualTo(bright.Length));
            for (var i = 0; i < bright.Length; i++)
            {
                Assert.That(vapour.ColourOf(i).r, Is.EqualTo(bright[i].r * 0.5f).Within(0.01f), "the build card mutes the steam and the glow like their machine");
                Assert.That(vapour.ColourOf(i).a, Is.EqualTo(bright[i].a).Within(0.01f));
            }

            Adapter.ReleaseSlots();
            Assert.That(vapour.Shown, Is.Zero, "another look finds no steam left behind");
            Assert.That(vapour.Renderer.enabled, Is.False);
        }

        [Test]
        public void SteamAndGlowOfTheWholeSiteAreOneDrawBelowEverySignAndAllocateNothing()
        {
            var vapour = Adapter.Vapour;
            Grid.Render(Twelve(slot => Machine(slot, 1, 50)));
            Advance(10f, false);
            Assert.That(vapour.Shown, Is.EqualTo(12 * 6));
            Assert.That(vapour.Shown, Is.LessThan(F007VapourView.MaxQuads));
            Assert.That(vapour.GetComponentsInChildren<Renderer>().Length, Is.EqualTo(1));
            Assert.That(vapour.Renderer.sharedMaterials.Length, Is.EqualTo(1));
            var indicators = run.Bootstrap.LookViews.IndicatorView;
            for (var slot = 0; slot < 12; slot++)
            {
                foreach (var sign in new[] { indicators.IndicatorRendererOf(slot), indicators.UpgradeRendererOf(slot) })
                {
                    Assert.That(sign.sortingLayerID, Is.EqualTo(vapour.Renderer.sortingLayerID));
                    Assert.That(sign.sortingOrder, Is.GreaterThan(vapour.Renderer.sortingOrder), "steam never veils a sign");
                }
            }

            for (var i = 0; i < 50; i++)
            {
                Adapter.AdvanceAll(10d + i * 0.016d, false);
            }

            object kept = null;
            Assert.That(GcAllocationCounter.Count(() => kept = new object[1024]), Is.GreaterThan(0), "the counter sees an allocation");
            Assert.That(kept, Is.Not.Null);
            System.Action frames = () =>
            {
                for (var i = 0; i < 500; i++)
                {
                    Adapter.AdvanceAll(11d + i * 0.016d, false);
                }
            };
            Assert.That(GcAllocationCounter.Count(frames), Is.Zero, "500 frames of steam and glow on twelve Smelters");
        }

        [UnityTest]
        public IEnumerator AFullSiteDrawsNoSupersededModelAndNoMaterialCopy()
        {
            Grid.Render(Twelve(slot => Machine(slot, slot % 4, 50)));
            yield return null;
            Assert.That(Object.FindObjectsByType<MeshMachineView>(FindObjectsInactive.Include), Is.Empty, "no superseded machine or depot mesh, not even hidden");
            Assert.That(Object.FindObjectsByType<LayeredMachineView>(FindObjectsInactive.Include), Is.Empty);
            for (var slot = 0; slot < 12; slot++)
            {
                Assert.That(Grid.RendererOf(slot, SlotGridView.SlotRendererRole.Machine).enabled, Is.False, "no sprite behind machine " + (slot + 1));
            }

            foreach (var renderer in Adapter.GetComponentsInChildren<MeshRenderer>(true))
            {
                Assert.That(renderer.sharedMaterial.name, Does.Not.Contain("Instance"), renderer.name);
            }
        }
    }
}
#endif
