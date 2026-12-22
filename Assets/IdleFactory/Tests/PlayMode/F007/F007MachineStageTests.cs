#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using IdleFactory.Tests.PlayMode.F006;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// The build-out stages of the shipped 3D machines (FR-027a) in the real scene: levels 1, 10, 25 and 50 draw four different models of every machine type, a level that drops back drops the model back, and every
    /// drawn part moves at every level of detail. Writes the stage frames to <c>test-results/f007-shipped/</c>.
    /// </summary>
    [Category("F007Shipped")]
    public sealed class F007MachineStageTests
    {
        private static readonly string[] Keys = { DeckTestRig.MinerKey, "F003-MACHINE-SMELTER", "F003-MACHINE-PRESS", "F003-MACHINE-ASSEMBLER" };
        private static readonly string[] Families = { "miner", "smelter", "press", "assembler" };
        private static readonly int[] Levels = { 1, 10, 25, 50 };

        private RunSceneRun run;
        private string root;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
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
            yield return run.Stop();
            RunSceneRun.DeleteRoot(root);
            SpriteMaterialPolicy.Explicit = null;
        }

        private static SlotVisual Machine(int slot, int family, int level) =>
            new SlotVisual(slot, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, Keys[family], SlotGridModel.BadgeRunningKey, "Running", false, false, false, 0, "Slot " + (slot + 1), machineLevel: level);

        private static string ModelOf(GameObject machine) => machine.name.Replace("(Clone)", string.Empty);

        [UnityTest]
        public IEnumerator EveryMachineTypeDrawsItsOwnModelAtLevels1And10And25And50AndDropsBackWithTheLevel()
        {
            var grid = run.Bootstrap.SlotGrid;
            for (var family = 0; family < Keys.Length; family++)
            {
                for (var stage = 0; stage < Levels.Length; stage++)
                {
                    grid.Render(new[] { Machine(0, family, Levels[stage]) });
                    var expected = "F007_" + Families[family] + (stage == 0 ? string.Empty : "_s" + stage);
                    Assert.That(ModelOf(grid.R3BlobAdapter.BoundViewOf(0)), Is.EqualTo(expected), "level " + Levels[stage]);
                    Assert.That(grid.R3BlobAdapter.ActiveCount, Is.EqualTo(1), "the model of the stage before went back to its pool");
                }

                grid.Render(new[] { Machine(0, family, 24) });
                Assert.That(ModelOf(grid.R3BlobAdapter.BoundViewOf(0)), Is.EqualTo("F007_" + Families[family] + "_s1"), "level 24 is still stage 1, and a lower level drops the look back");
            }

            yield return null;
        }

        [Test]
        public void EveryMovingPartMovesAtEveryLevelOfDetail([Values("miner", "smelter", "press", "assembler", "depot")] string family, [Values(0, 1, 2, 3)] int stage)
        {
            if (family == "depot" && stage > 0)
            {
                return; // the depot has no level
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/IdleFactory/Art/F007/Prefabs/F007_" + family + (stage == 0 ? string.Empty : "_s" + stage) + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var machine = Object.Instantiate(prefab);
            try
            {
                var lods = machine.GetComponent<LODGroup>().GetLODs();
                Assert.That(lods.Length, Is.EqualTo(2));
                var before = machine.GetComponentsInChildren<Renderer>(true).ToDictionary(r => r, Pose);
                var animator = machine.GetComponent<F007MachineAnimator>();
                animator.Advance(0f, true, false);
                animator.Advance(0.37f, true, false);
                var moved = lods.Select(lod => new HashSet<string>(lod.renderers.Where(r => Pose(r) != before[r]).Select(r => r.name.Replace("_LOD1", string.Empty)))).ToArray();
                Assert.That(moved[0], Is.Not.Empty, "parts move");
                Assert.That(moved[1], Is.EquivalentTo(moved[0]), "the far model, which the play distance draws, moves the same parts");
                machine.GetComponent<F007MachineAnimator>().Advance(0.61f, true, true);
                Assert.That(before.Keys.Where(r => Pose(r) != before[r]).Select(r => r.name), Is.Empty, "reduced motion stops the running machine (FR-030, SC-010)");
            }
            finally
            {
                Object.DestroyImmediate(machine);
            }
        }

        private static string Pose(Renderer renderer) => renderer.transform.localToWorldMatrix.ToString("F5");

        [UnityTest]
        public IEnumerator EveryStageGrowsKeepsTheMachineTypesApartAndFitsTheFramedMachineHeight()
        {
            const int Size = 384;
            const float View = 6f;
            var grid = run.Bootstrap.SlotGrid;
            var maxHeight = run.Bootstrap.LookProfiles.Active.MeshDepth.MaxMeshHeight;
            var masks = new Dictionary<string, bool[]>();
            var tallest = 0f;
            var target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            var previousActive = RenderTexture.active;
            try
            {
                // The factory camera itself: it carries the renderer that draws the machine shader. The scene is unloaded after the test, so nothing is restored.
                var camera = run.Bootstrap.FactoryCamera;
                camera.orthographic = true;
                camera.orthographicSize = View * 0.5f;
                camera.aspect = 1f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.magenta;
                camera.cullingMask = 1 << 31;
                camera.targetTexture = target;
                for (var family = 0; family < Families.Length; family++)
                {
                    var below = 0f;
                    for (var stage = 0; stage < Levels.Length; stage++)
                    {
                        grid.Render(new[] { Machine(0, family, Levels[stage]) });
                        var view = grid.R3BlobAdapter.BoundViewOf(0);
                        var layers = view.GetComponentsInChildren<Transform>(true).ToDictionary(t => t, t => t.gameObject.layer);
                        // The shadow blob and the ground plate are the same under every machine, so they carry no shape of the type.
                        var shared = view.transform.Find("Plinth").GetComponentsInChildren<Renderer>(true).Append(view.transform.Find("BlobShadow").GetComponent<Renderer>()).ToArray();
                        foreach (var t in layers.Keys)
                        {
                            t.gameObject.layer = 31;
                        }

                        foreach (var renderer in shared)
                        {
                            renderer.enabled = false;
                        }

                        var up = view.transform.up;
                        var height = 0f;
                        foreach (var filter in view.GetComponent<LODGroup>().GetLODs()[0].renderers.Select(r => r.GetComponent<MeshFilter>()))
                        {
                            foreach (var corner in Corners(filter.sharedMesh.bounds))
                            {
                                height = Mathf.Max(height, Vector3.Dot(filter.transform.TransformPoint(corner) - view.transform.position, up));
                            }
                        }

                        camera.transform.position = view.transform.position + camera.transform.up * (View * 0.35f) - camera.transform.forward * ((camera.nearClipPlane + camera.farClipPlane) * 0.5f);
                        camera.Render();
                        RenderTexture.active = target;
                        image.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                        var name = Families[family] + "_s" + stage;
                        masks[name] = image.GetPixels32().Select(c => !(c.r > 240 && c.g < 15 && c.b > 240)).ToArray();
                        Assert.That(masks[name].Count(on => on), Is.GreaterThan(1000), name + " is drawn");
                        Debug.Log("F007-STAGE " + name + " height " + height.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
                        Assert.That(height, Is.GreaterThan(below), name + ": the machine grows at every stage (owner, 2026-12-22)");
                        below = height;
                        tallest = Mathf.Max(tallest, height);
                        foreach (var entry in layers)
                        {
                            entry.Key.gameObject.layer = entry.Value;
                        }

                        foreach (var renderer in shared)
                        {
                            renderer.enabled = true;
                        }
                    }
                }

                Assert.That(tallest, Is.LessThanOrEqualTo(maxHeight), "the camera framing reserves the height of the tallest machine");
                var worst = 0f;
                var report = new System.Text.StringBuilder();
                foreach (var a in masks)
                {
                    foreach (var b in masks.Where(m => string.CompareOrdinal(a.Key, m.Key) < 0 && a.Key.Split('_')[0] != m.Key.Split('_')[0]))
                    {
                        var both = 0;
                        var any = 0;
                        for (var i = 0; i < a.Value.Length; i++)
                        {
                            both += a.Value[i] && b.Value[i] ? 1 : 0;
                            any += a.Value[i] || b.Value[i] ? 1 : 0;
                        }

                        var iou = both / (float)any;
                        worst = Mathf.Max(worst, iou);
                        report.AppendLine(a.Key + " / " + b.Key + " " + iou.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
                    }
                }

                Directory.CreateDirectory("test-results/f007-shipped");
                File.WriteAllText("test-results/f007-shipped/stage-iou.txt", report.ToString());
                Assert.That(worst, Is.LessThanOrEqualTo(0.70f), "SC-003: two machine types never share more than 70 percent of their silhouette\n" + report);
            }
            finally
            {
                RenderTexture.active = previousActive;
                run.Bootstrap.FactoryCamera.targetTexture = null;
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(image);
            }

            yield return null;
        }

        private static IEnumerable<Vector3> Corners(Bounds b)
        {
            for (var i = 0; i < 8; i++)
            {
                yield return b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            }
        }

        // Every location holds a fully built machine, the case that covers most of the picture.
        private static SlotVisual[] FullFactory(string badge, bool upgrade, bool selected, int selectedSlot = 1) => Enumerable.Range(0, 12).Select(slot =>
            new SlotVisual(slot, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, Keys[slot % 4], badge, "x", false, false, selected && slot == selectedSlot, 0, "Slot " + (slot + 1), upgrade, machineLevel: 50)).ToArray();

        private static Color32[] Frame(Camera camera, RenderTexture target, Texture2D image)
        {
            var previousActive = RenderTexture.active;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            RenderTexture.active = previousActive;
            camera.targetTexture = null;
            return image.GetPixels32();
        }

        private static int Difference(Color32[] a, Color32[] b) => a.Where((c, i) => Mathf.Abs(c.r - b[i].r) + Mathf.Abs(c.g - b[i].g) + Mathf.Abs(c.b - b[i].b) > 6).Count();

        [UnityTest]
        public IEnumerator NoMachineHidesAWarningSignAnUpgradeGlyphOrTheSelectionFrame()
        {
            var bootstrap = run.Bootstrap;
            var grid = bootstrap.SlotGrid;
            var target = new RenderTexture(800, 800, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(800, 800, TextureFormat.RGB24, false);
            var hidden = new List<string>();

            // The pixels a cue changes with the machines drawn, against the pixels it changes without them.
            void Check(string name, SpriteRenderer cue)
            {
                Assert.That(cue.enabled, Is.True, name + " is shown");
                var counts = new int[2];
                for (var machines = 0; machines < 2; machines++)
                {
                    grid.R3BlobAdapter.transform.localScale = machines == 0 ? Vector3.zero : Vector3.one;
                    var with = Frame(bootstrap.FactoryCamera, target, image);
                    cue.enabled = false;
                    counts[machines] = Difference(with, Frame(bootstrap.FactoryCamera, target, image));
                    cue.enabled = true;
                }

                Assert.That(counts[0], Is.GreaterThan(20), name + " is in the picture");
                if (counts[1] < counts[0] * 0.85f)
                {
                    hidden.Add(name + ": " + counts[1] + " of " + counts[0] + " pixels");
                }
            }

            grid.Render(FullFactory(SlotGridModel.BadgeMissingInputKey, false, true));
            yield return null;
            for (var slot = 0; slot < 12; slot++)
            {
                Check("warning sign " + (slot + 1), bootstrap.LookViews.IndicatorView.IndicatorRendererOf(slot));
            }

            for (var slot = 0; slot < 12; slot++)
            {
                var selected = slot;
                grid.Render(FullFactory(SlotGridModel.BadgeMissingInputKey, false, true, selected));
                Check("selection frame " + (slot + 1), grid.RendererOf(slot, SlotGridView.SlotRendererRole.Frame));
            }

            Capture(bootstrap.FactoryCamera, "stages-warnings");
            grid.Render(FullFactory(SlotGridModel.BadgeRunningKey, true, false));
            yield return null;
            for (var slot = 0; slot < 12; slot++)
            {
                var sign = bootstrap.LookViews.IndicatorView.UpgradeRendererOf(slot).bounds.center;
                Assert.That(Vector2.Distance(sign, grid.Layout.PlateCentreOf(new BuildingLocationId(slot)) + MachineIndicatorView.PadSign), Is.LessThan(0.01f), "the sign stands at the same place of every pad, location " + (slot + 1));
                Check("upgrade glyph " + (slot + 1), bootstrap.LookViews.IndicatorView.UpgradeRendererOf(slot));
            }

            Object.DestroyImmediate(target);
            Object.DestroyImmediate(image);
            Assert.That(hidden, Is.Empty, string.Join(", ", hidden));
        }

        [UnityTest]
        public IEnumerator TheBuildCardDimsTheOccupiedMachinesAndClosingItRestoresThem()
        {
            var bootstrap = run.Bootstrap;
            var grid = bootstrap.SlotGrid;
            var target = new RenderTexture(400, 400, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(400, 400, TextureFormat.RGB24, false);
            grid.Render(new[] { Machine(0, 0, 1) });
            yield return null;
            var normal = Frame(bootstrap.FactoryCamera, target, image);
            // Only this machine is taken out of the picture: the depot is drawn by the same adapter and is never dimmed.
            grid.R3BlobAdapter.BoundViewOf(0).SetActive(false);
            var floor = Frame(bootstrap.FactoryCamera, target, image);
            grid.R3BlobAdapter.BoundViewOf(0).SetActive(true);
            var machinePixels = Enumerable.Range(0, normal.Length).Where(i => Difference(new[] { normal[i] }, new[] { floor[i] }) > 0).ToArray();
            Assert.That(machinePixels.Length, Is.GreaterThan(200), "the machine is in the picture");
            grid.ShowAvailable(new[] { 1 });
            Assert.That(grid.R3BlobAdapter.SlotTintOf(0), Is.EqualTo(SlotGridView.MutedTint));
            var dimmed = Frame(bootstrap.FactoryCamera, target, image);
            int Light(Color32[] frame) => machinePixels.Sum(i => frame[i].r + frame[i].g + frame[i].b);
            Assert.That(Light(dimmed), Is.LessThan(Light(normal) * 0.75f), "the machine itself is darker");
            grid.ClearBuildPreview();
            Assert.That(grid.R3BlobAdapter.SlotTintOf(0), Is.EqualTo(Color.white));
            var restored = Frame(bootstrap.FactoryCamera, target, image);
            Assert.That(machinePixels.Count(i => Difference(new[] { restored[i] }, new[] { normal[i] }) > 0), Is.Zero, "closing the card restores the machine pixel for pixel");
            grid.ShowAvailable(new[] { 1 });
            grid.Render(new[] { Machine(0, 0, 10) });
            Assert.That(grid.R3BlobAdapter.SlotTintOf(0), Is.EqualTo(SlotGridView.MutedTint), "a new model in an open build card is dimmed too");
            grid.ClearBuildPreview();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(image);
        }

        [UnityTest]
        public IEnumerator TheStageFramesAreCapturedInTheRealScene()
        {
            var bootstrap = run.Bootstrap;
            var grid = bootstrap.SlotGrid;
            foreach (var (name, level) in new (string, System.Func<int, int>)[]
            {
                ("stages-level-1", _ => 1), ("stages-mixed", slot => Levels[1 + slot / 3 % 3]), ("stages-level-50", _ => 50),
            })
            {
                grid.Render(Enumerable.Range(0, 12).Select(slot => Machine(slot, name == "stages-mixed" ? slot % 3 : slot % 4, level(slot))).ToArray());
                yield return null;
                yield return null;
                Capture(bootstrap.FactoryCamera, name);
            }
        }

        private static void Capture(Camera camera, string name)
        {
            var target = new RenderTexture(1600, 1600, 24, RenderTextureFormat.ARGB32);
            var previousActive = RenderTexture.active;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1600, 1600, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1600, 1600), 0, 0);
            Directory.CreateDirectory("test-results/f007-shipped");
            File.WriteAllBytes("test-results/f007-shipped/" + name + ".png", image.EncodeToPNG());
            camera.targetTexture = null;
            camera.ResetAspect();
            RenderTexture.active = previousActive;
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(target);
        }
    }
}
#endif
