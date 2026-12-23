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
            yield return ScreenShape.Restore();
            yield return run.Stop();
            RunSceneRun.DeleteRoot(root);
            SpriteMaterialPolicy.Explicit = null;
        }

        private static SlotVisual Machine(int slot, int family, int level, string badge = SlotGridModel.BadgeRunningKey, bool upgrade = false) =>
            new SlotVisual(slot, SlotCondition.Occupied, SlotGridModel.SlotOccupiedKey, Keys[family], badge, "Text", false, false, false, 0, "Slot " + (slot + 1), upgradeMarker: upgrade, machineLevel: level);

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
            yield return new WaitForSecondsRealtime(MachineIndicatorView.HoldSeconds + 0.1f); // the problem signs stay for their moment first
            for (var slot = 0; slot < 12; slot++)
            {
                var area = bootstrap.LookViews.IndicatorView.UpgradeRendererOf(slot).bounds;
                var sign = area.center;
                var place = MachineIndicatorView.PlaceOf(grid.Visuals[slot].MachineKey, area.extents.x);

                Assert.That(Vector2.Distance(sign, grid.Layout.PlateCentreOf(new BuildingLocationId(slot)) + place + new Vector2(0f, area.extents.y)), Is.LessThan(0.03f), "the sign stands at the same place of every pad of its type, location " + (slot + 1));
                Check("upgrade glyph " + (slot + 1), bootstrap.LookViews.IndicatorView.UpgradeRendererOf(slot));
            }

            Object.DestroyImmediate(target);
            Object.DestroyImmediate(image);
            Assert.That(hidden, Is.Empty, string.Join(", ", hidden));
        }

        [UnityTest]
        public IEnumerator ASignOpensItsOwnMachineAndCoversNoOther([Values(0, 1, 2, 3)] int typeShift, [Values(1080, 1536)] int width)
        {
            yield return ScreenShape.Set(width, width == 1080 ? 2400 : 2048);
            // The signs have a size in points, so the test needs the pixel density of the device: a phone and a tablet, as in the acceptance pictures.
            ScreenShape.ApplyDensity(run.Bootstrap.RunShell, width == 1080 ? 420f : 264f);
            for (var i = 0; i < 20; i++)
            {
                yield return null;
            }

            Assert.That(run.Bootstrap.RunShell.DeviceProfile.Dpi, Is.EqualTo(width == 1080 ? 420f : 264f), "the signs have the size of the device under test");

            var bootstrap = run.Bootstrap;
            var grid = bootstrap.SlotGrid;
            var signs = bootstrap.LookViews.IndicatorView;
            Assert.That(bootstrap.ShellPresenter.SignView, Is.SameAs(signs), "the game's own tap handler knows the signs");
            var wrong = new List<string>();
            var checkedSigns = 0;
            var shellRoot = bootstrap.RunShell.Root;
            var worldView = UnityEngine.UIElements.UQueryExtensions.Q(shellRoot, "world-column").worldBound;
            foreach (var level in new[] { 1, 10, 25, 50 })
            {
                foreach (var problem in new[] { true, false })
                {
                    var visuals = new SlotVisual[12];
                    for (var slot = 0; slot < 12; slot++)
                    {
                        visuals[slot] = Machine(slot, (slot + slot / 4 + typeShift) % 4, level, problem ? SlotGridModel.BadgeMissingInputKey : SlotGridModel.BadgeRunningKey, true);
                    }

                    grid.Render(visuals);
                    if (!problem)
                    {
                        // The upgrade sign takes the place of the problem sign when its hold is over.
                        yield return new WaitForSecondsRealtime(MachineIndicatorView.HoldSeconds + 0.05f);
                        grid.Render(visuals);
                    }

                    signs.RefreshScale();
                    CheckDistances(grid, signs, "level " + level, 10f, wrong);
                    for (var slot = 0; slot < 12; slot++)
                    {
                        foreach (var sign in new[] { signs.IndicatorRendererOf(slot), signs.UpgradeRendererOf(slot) })
                        {
                            if (!sign.enabled)
                            {
                                continue;
                            }

                            checkedSigns++;
                            var area = sign.bounds;
                            foreach (var corner in new[] { area.min, area.max })
                            {
                                var place = UnityEngine.UIElements.RuntimePanelUtils.CameraTransformWorldToPanel(shellRoot.panel, corner, bootstrap.FactoryCamera);
                                if (!worldView.Contains(place))
                                {
                                    wrong.Add("the sign of " + (slot + 1) + " leaves the world view " + worldView + " at " + place + ", level " + level);
                                }
                            }

                            for (var x = -0.9f; x <= 0.91f; x += 0.3f)
                            {
                                for (var y = -0.9f; y <= 0.91f; y += 0.3f)
                                {
                                    var point = (Vector2)area.center + new Vector2(x * area.extents.x, y * area.extents.y);
                                    if (WorldTapResolver.Resolve(grid.Layout, null, point, out var hit, grid.R3BlobAdapter, signs) != WorldTapSource.Machine || hit.Value != slot)
                                    {
                                        wrong.Add("the sign of " + (slot + 1) + " does not open it, level " + level);
                                    }

                                    var under = grid.R3BlobAdapter.SlotAt(point);
                                    if (under >= 0 && under != slot)
                                    {
                                        wrong.Add("the sign of " + (slot + 1) + " covers " + (under + 1) + " at level " + level + ", " + (point - (Vector2)area.center));
                                    }
                                }
                            }
                        }
                    }
                }
            }

            Assert.That(checkedSigns, Is.EqualTo(4 * 12 * 3), "problem and upgrade sign, then the upgrade sign alone, on every location at every stage");
            Assert.That(wrong, Is.Empty, wrong.Count + ": " + string.Join("\n", wrong.Distinct().Take(12)));
        }

        // Where the bottle (left) and the sheets (right) of a Press from level 10 on are drawn, relative to the centre of its pad: measured in portrait-press-10.png.
        private static readonly Rect[] PartsOfAPress = { Rect.MinMaxRect(-0.53f, -0.38f, -0.23f, 0.26f), Rect.MinMaxRect(0.64f, -0.06f, 1.08f, 0.17f) };

        // Signs of different machines keep apart, the two signs of one machine do not touch, and no sign lies on the fire door or the ladle of a Smelter or on the bottle or the sheets of a Press.
        internal static void CheckDistances(SlotGridView grid, MachineIndicatorView signs, string state, float leastPoints, List<string> wrong)
        {
            const float LeastPointsOfOneMachine = 3f;
            var shown = Enumerable.Range(0, 12).SelectMany(slot => new[] { signs.IndicatorRendererOf(slot), signs.UpgradeRendererOf(slot) }.Where(r => r.enabled).Select(r => (Slot: slot, Area: r.bounds))).ToArray();
            foreach (var a in shown)
            {
                foreach (var b in shown.Where(b => b.Slot > a.Slot || (b.Slot == a.Slot && b.Area.center.y > a.Area.center.y)))
                {
                    var gap = Mathf.Max(Mathf.Abs(a.Area.center.x - b.Area.center.x) - a.Area.extents.x - b.Area.extents.x, Mathf.Abs(a.Area.center.y - b.Area.center.y) - a.Area.extents.y - b.Area.extents.y);
                    var points = gap / a.Area.size.x * IndicatorGlyphs.TargetPoints;
                    if (points < (a.Slot == b.Slot ? LeastPointsOfOneMachine : leastPoints))
                    {
                        wrong.Add("the signs of " + (a.Slot + 1) + " and " + (b.Slot + 1) + " stand " + points.ToString("F1") + " points apart, " + state);
                    }
                }

                if (F007R3BlobMachineAdapter.FillsTheFrontOfItsPad(grid.Visuals[a.Slot].MachineKey))
                {
                    var pad = grid.Layout.PlateCentreOf(new BuildingLocationId(a.Slot));
                    if (PartsOfAPress.Any(p => new Rect(p.position + pad, p.size).Overlaps(Rect.MinMaxRect(a.Area.min.x, a.Area.min.y, a.Area.max.x, a.Area.max.y))))
                    {
                        wrong.Add("a sign of " + (a.Slot + 1) + " lies on the bottle or the sheets of its Press, " + state);
                    }
                }

                if (!F007R3BlobMachineAdapter.WorksOnTheRightRim(grid.Visuals[a.Slot].MachineKey))
                {
                    continue;
                }

                var parts = grid.R3BlobAdapter.BoundViewOf(a.Slot).GetComponentsInChildren<MeshRenderer>().Where(r => r.name.EndsWith("_Door") || r.name.EndsWith("_Crucible")).ToArray();
                Assert.That(parts.Length, Is.EqualTo(2), "a Smelter has a fire door and a ladle");
                foreach (var part in parts)
                {
                    if (Mathf.Abs(part.bounds.center.x - a.Area.center.x) < part.bounds.extents.x + a.Area.extents.x && Mathf.Abs(part.bounds.center.y - a.Area.center.y) < part.bounds.extents.y + a.Area.extents.y)
                    {
                        wrong.Add("a sign of " + (a.Slot + 1) + " lies on " + part.name + ", " + state);
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator ALockedLocationShowsItsLevelOnThePadUntilItOpens()
        {
            yield return ScreenShape.Set(1080, 2400);
            for (var i = 0; i < 20; i++)
            {
                yield return null;
            }

            var bootstrap = run.Bootstrap;
            var grid = bootstrap.SlotGrid;
            var catalog = bootstrap.ActiveSpriteCatalog;
            var target = new RenderTexture(1080, 2400, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(1080, 2400, TextureFormat.RGB24, false);
            var visuals = grid.Visuals.ToArray();
            var locked = visuals.Where(v => v.Condition == SlotCondition.Locked).ToArray();
            Assert.That(locked.Length, Is.GreaterThan(4), "a new factory has locked locations");
            foreach (var visual in locked)
            {
                var label = grid.RendererOf(visual.Index, SlotGridView.SlotRendererRole.Label);
                Assert.That(catalog.TryGetEntry(PresentationSpriteCatalog.LockLabelKeyPrefix + visual.UnlockLevel, out var entry), Is.True);
                Assert.That(label.enabled && label.sprite == entry.Sprite, Is.True, "location " + (visual.Index + 1) + " names factory level " + visual.UnlockLevel);
                var pad = grid.Layout.PlateCentreOf(new BuildingLocationId(visual.Index));
                Assert.That(Vector2.Distance(label.bounds.center, pad), Is.LessThan(0.6f), "on its own pad");

                // The pad is a 3D model: the label must be drawn in front of it, with nearly as many pixels as without any pad.
                var counts = new int[2];
                for (var pads = 0; pads < 2; pads++)
                {
                    grid.R3BlobAdapter.transform.localScale = pads == 0 ? Vector3.zero : Vector3.one;
                    var with = Frame(bootstrap.FactoryCamera, target, image);
                    label.enabled = false;
                    counts[pads] = Difference(with, Frame(bootstrap.FactoryCamera, target, image));
                    label.enabled = true;
                }

                Assert.That(counts[0], Is.GreaterThan(100), "the label is in the picture");
                Assert.That(counts[1], Is.GreaterThan(counts[0] * 0.7f), "the pad does not hide the label of location " + (visual.Index + 1));
            }

            var opened = locked[0].Index;
            grid.Render(visuals.Select(v => v.Index == opened ? new SlotVisual(opened, SlotCondition.Empty, SlotGridModel.SlotEmptyKey, null, null, "Empty", false, false, false, 0, "Slot " + (opened + 1)) : v).ToArray());
            Assert.That(grid.RendererOf(opened, SlotGridView.SlotRendererRole.Label).sprite, Is.Not.EqualTo(LockSprite(catalog, locked[0].UnlockLevel)), "an open location no longer shows the lock");
            Assert.That(grid.RendererOf(locked[1].Index, SlotGridView.SlotRendererRole.Label).sprite, Is.EqualTo(LockSprite(catalog, locked[1].UnlockLevel)), "the others keep theirs");
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(image);
        }

        private static Sprite LockSprite(PresentationSpriteCatalog catalog, int level) =>
            catalog.TryGetEntry(PresentationSpriteCatalog.LockLabelKeyPrefix + level, out var entry) ? entry.Sprite : null;

        [UnityTest]
        public IEnumerator AProblemSignStaysForAMomentSoItNeverBlinks()
        {
            var grid = run.Bootstrap.SlotGrid;
            var signs = run.Bootstrap.LookViews.IndicatorView;
            grid.Render(new[] { Machine(0, 1, 10, SlotGridModel.BadgeMissingInputKey) });
            Assert.That(signs.IndicatorRendererOf(0).enabled, Is.True, "the problem shows at once");
            grid.Render(new[] { Machine(0, 1, 10) });
            Assert.That(signs.IndicatorRendererOf(0).enabled, Is.True, "a short recovery does not take the sign away");
            var start = Time.unscaledTime;
            while (signs.IndicatorRendererOf(0).enabled && Time.unscaledTime < start + 3f)
            {
                yield return null;
            }

            Assert.That(Time.unscaledTime - start, Is.InRange(MachineIndicatorView.HoldSeconds * 0.8f, MachineIndicatorView.HoldSeconds + 0.5f), "then the sign goes by itself");
            // A machine that waits for a moment in every cycle: the sign stands through all of them.
            for (var cycle = 0; cycle < 4; cycle++)
            {
                grid.Render(new[] { Machine(0, 1, 10, SlotGridModel.BadgeMissingInputKey) });
                yield return new WaitForSecondsRealtime(0.1f);
                grid.Render(new[] { Machine(0, 1, 10, upgrade: true) });
                for (var until = Time.unscaledTime + 0.6f; Time.unscaledTime < until;)
                {
                    Assert.That(signs.IndicatorRendererOf(0).enabled, Is.True, "no blinking in cycle " + (cycle + 1));
                    Assert.That(signs.UpgradeRendererOf(0).enabled, Is.False, "and no upgrade sign that comes and goes beside it, cycle " + (cycle + 1));
                    yield return null;
                }
            }

            yield return new WaitForSecondsRealtime(MachineIndicatorView.HoldSeconds);
            Assert.That(signs.IndicatorRendererOf(0).enabled, Is.False);
            Assert.That(signs.UpgradeRendererOf(0).enabled, Is.True, "a machine that works again offers its upgrade");
            grid.Render(new[] { Machine(0, 1, 10, SlotGridModel.BadgePausedKey, true) });
            grid.Render(new[] { Machine(0, 1, 10, upgrade: true) });
            Assert.That(signs.UpgradeRendererOf(0).enabled, Is.True, "a pause is no problem: its sign and the upgrade stand side by side");

            grid.Render(new[] { Machine(0, 1, 10, SlotGridModel.BadgeMissingInputKey) });
            grid.Render(new[] { Machine(0, 2, 10) });
            Assert.That(signs.IndicatorRendererOf(0).enabled, Is.False, "another machine does not inherit the sign");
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
