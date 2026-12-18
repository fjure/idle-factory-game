using System.Collections;
using System.IO;
using IdleFactory.DevTools.SpikeX3;
using IdleFactory.Run.Application;
using IdleFactory.Unity.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace IdleFactory.Tests.DevTools.X3
{
    /// <summary>F007-X3.1 slice: the engine-free rules (hit targets, dock placement, purchase model, era cap, stage/variant, slot look) and the Core wrapper.</summary>
    [Category("X3Slice")]
    public sealed class X3SliceRuleTests
    {
        // ------------------------------------------------------------------ X3-03 hit targets

        [Test]
        public void HitTarget_SmallMachineIsEnlargedToAtLeast44Points()
        {
            var hit = X3HitTargets.Enlarge(new Rect(100f, 200f, 20f, 12f));
            Assert.That(hit.width, Is.GreaterThanOrEqualTo(44f));
            Assert.That(hit.height, Is.GreaterThanOrEqualTo(44f));
            Assert.That(hit.center.x, Is.EqualTo(110f).Within(1e-3f), "enlarged about the visual centre");
            Assert.That(hit.center.y, Is.EqualTo(206f).Within(1e-3f));
        }

        [Test]
        public void HitTarget_LargeMachineKeepsItsSize()
        {
            var visual = new Rect(0f, 0f, 120f, 90f);
            Assert.That(X3HitTargets.Enlarge(visual), Is.EqualTo(visual));
        }

        [Test]
        public void HitTarget_OverlapGoesToTheNearestCentre()
        {
            var targets = new[]
            {
                new X3HitTarget { Slot = 4, Visual = new Rect(100f, 100f, 20f, 20f) },
                new X3HitTarget { Slot = 7, Visual = new Rect(130f, 100f, 20f, 20f) },
            };
            X3HitTargets.Resolve(targets, 2);
            Assert.That(targets[0].Hit.Overlaps(targets[1].Hit), Is.True, "the enlarged boxes overlap");
            Assert.That(X3HitTargets.Pick(targets, 2, new Vector2(122f, 110f)), Is.EqualTo(4));
            Assert.That(X3HitTargets.Pick(targets, 2, new Vector2(128f, 110f)), Is.EqualTo(7));
            Assert.That(X3HitTargets.Pick(targets, 2, new Vector2(400f, 400f)), Is.EqualTo(-1));
        }

        // ------------------------------------------------------------------ X3-04 dock placement

        [Test]
        public void Dock_OpensAwayFromTheSelection()
        {
            Assert.That(X3DockPlacement.SideFor(new Rect(100f, 150f, 80f, 80f), 844f, 60f, 20f), Is.EqualTo(X3DockSide.Bottom), "selection high: dock at the bottom");
            Assert.That(X3DockPlacement.SideFor(new Rect(100f, 600f, 80f, 80f), 844f, 60f, 20f), Is.EqualTo(X3DockSide.Top), "selection low: dock at the top");
        }

        [Test]
        public void Dock_ScrollsTheSelectionClearOfTheDock()
        {
            const float h = 844f, dock = 300f, top = 0f, bottom = 0f, bar = 56f;
            var low = new Rect(100f, 600f, 80f, 80f);
            Assert.That(X3DockPlacement.ScrollToClear(low, X3DockSide.Top, h, dock, top, bottom, bar), Is.EqualTo(0f), "a low selection with the dock on top is already clear");
            var covered = new Rect(100f, 520f, 80f, 120f);
            var dy = X3DockPlacement.ScrollToClear(covered, X3DockSide.Bottom, h, dock, top, bottom, bar);
            var moved = new Rect(covered.x, covered.y + dy, covered.width, covered.height);
            var dockRect = X3DockPlacement.DockRect(X3DockSide.Bottom, 390f, h, dock, top, bottom);
            Assert.That(dy, Is.LessThan(0f), "moves the world up");
            Assert.That(moved.Overlaps(dockRect), Is.False, "after the scroll the dock does not cover the selection");
            Assert.That(moved.yMin, Is.GreaterThanOrEqualTo(bar), "nor does the top bar");

            // 200 % text: a tall top bar and a top dock stack, so the free area starts below both
            const float tallBar = 207f, small = 694f, topDock = 347f;
            var front = new Rect(0f, 516f, 98f, 111f);
            var dyTop = X3DockPlacement.ScrollToClear(front, X3DockSide.Top, small, topDock, top, bottom, tallBar);
            var shifted = new Rect(front.x, front.y + dyTop, front.width, front.height);
            Assert.That(shifted.Overlaps(X3DockPlacement.DockRect(X3DockSide.Top, 390f, small, topDock, top, bottom, tallBar)), Is.False, "a top dock below a tall top bar does not cover the selection");
            Assert.That(shifted.yMax, Is.LessThanOrEqualTo(small), "and the selection stays on screen");
        }

        // ------------------------------------------------------------------ X3-05 purchase model

        [Test]
        public void Hold_TapBuysOneStep()
        {
            var hold = new X3BuyHold();
            hold.Press(0f);
            Assert.That(hold.Update(0.2f), Is.EqualTo(0));
            Assert.That(hold.Release(0.3f), Is.EqualTo(1));
        }

        [Test]
        public void Hold_RepeatsAfterTheDelayAndReleaseAddsNothing()
        {
            var hold = new X3BuyHold();
            hold.Press(0f);
            Assert.That(hold.Update(X3BuyHold.HoldDelay), Is.EqualTo(1), "first step at the hold delay");
            Assert.That(hold.Update(X3BuyHold.HoldDelay + X3BuyHold.RepeatInterval * 2.5f), Is.EqualTo(2), "then one per repeat interval");
            Assert.That(hold.IsHolding, Is.True);
            Assert.That(hold.Release(X3BuyHold.HoldDelay + X3BuyHold.RepeatInterval * 2.6f), Is.EqualTo(0), "release ends the hold without an extra step");
        }

        [Test]
        public void Hold_CancelBuysNothing()
        {
            var hold = new X3BuyHold();
            hold.Press(0f);
            hold.Cancel();
            Assert.That(hold.Update(5f), Is.EqualTo(0));
            Assert.That(hold.Release(5f), Is.EqualTo(0), "leaving the button or Escape: no purchase");
            Assert.That(X3BuyHold.Key(), Is.EqualTo(1), "Enter / Space buy exactly one step");
        }

        [Test]
        public void Hold_StepSizes()
        {
            Assert.That(X3BuyHold.Levels(X3BuyStep.One), Is.EqualTo(1));
            Assert.That(X3BuyHold.Levels(X3BuyStep.Ten), Is.EqualTo(10));
            Assert.That(X3BuyHold.Levels(X3BuyStep.TwentyFive), Is.EqualTo(25));
            Assert.That(X3BuyHold.Levels(X3BuyStep.Max), Is.EqualTo(int.MaxValue));
        }

        // ------------------------------------------------------------------ X3-01, X3-02, X3-07 progression axes

        [Test]
        public void Era_PresetsShowTwoEras()
        {
            Assert.That(X3Era.Of(X3SliceDriver.DefaultPrestige(X3FactoryPreset.Small)), Is.EqualTo(0), "small: Mechanisch (brick floor)");
            Assert.That(X3Era.Of(X3SliceDriver.DefaultPrestige(X3FactoryPreset.Dense)), Is.EqualTo(2), "dense: Automatisiert (concrete floor)");
        }

        [TestCase(0, 0)]
        [TestCase(1, 1)]
        [TestCase(2, 2)]
        [TestCase(3, 3)]
        [TestCase(4, 3)]
        [TestCase(1000000, 3)]
        public void Era_IsCappedAtTheLastLook(long prestige, int era)
        {
            Assert.That(X3Era.Of(prestige), Is.EqualTo(era));
            Assert.That(X3Era.IsLastLook(prestige), Is.EqualTo(era == 3));
        }

        [Test]
        public void Era_UnlimitedPrestigeNeverOverflows() => Assert.That(X3Era.Of(long.MaxValue), Is.EqualTo(X3Era.Count - 1));

        [TestCase(1, 0)]
        [TestCase(9, 0)]
        [TestCase(10, 1)]
        [TestCase(24, 1)]
        [TestCase(25, 2)]
        [TestCase(50, 3)]
        [TestCase(99, 3)]
        [TestCase(100, 4)]
        public void Stage_ChangesAtTheMilestones(int level, int stage) => Assert.That(X3Stage.OfLevel(level), Is.EqualTo(stage));

        [Test]
        public void Stage_VariantFollowsStageAndEra()
        {
            Assert.That(X3Stage.VariantIndex(0, 3), Is.EqualTo(0), "early stages keep their own model in every era");
            Assert.That(X3Stage.VariantIndex(2, 1), Is.EqualTo(2));
            Assert.That(X3Stage.VariantIndex(3, 0), Is.EqualTo(4), "S3_T0");
            Assert.That(X3Stage.VariantIndex(3, 1), Is.EqualTo(3), "S3_T1");
            Assert.That(X3Stage.VariantIndex(4, 2), Is.EqualTo(5), "S3_T2");
            Assert.That(X3Stage.VariantIndex(4, 3), Is.EqualTo(6), "S3_T3");
            Assert.That(X3Stage.HasCrown(4), Is.True);
            Assert.That(X3Stage.HasCrown(3), Is.False);
            Assert.That(X3Stage.NextStageLevel(30), Is.EqualTo(50));
            Assert.That(X3Stage.NextStageLevel(100), Is.EqualTo(0));
        }

        [Test]
        public void SlotLook_OnlyOccupiedSlotsShowAMachine()
        {
            Assert.That(X3SlotRule.LookOf(SlotStatus.Occupied, 0, 1), Is.EqualTo(X3SlotLook.Machine));
            Assert.That(X3SlotRule.LookOf(SlotStatus.Empty, 0, 1), Is.EqualTo(X3SlotLook.Free));
            Assert.That(X3SlotRule.LookOf(SlotStatus.Locked, 2, 1), Is.EqualTo(X3SlotLook.Locked), "the next hall level is previewed");
            Assert.That(X3SlotRule.LookOf(SlotStatus.Locked, 3, 1), Is.EqualTo(X3SlotLook.Hidden), "levels beyond are not drawn");
        }

        // ------------------------------------------------------------------ X3-08 state mapping from Core

        [Test]
        public void StateMap_UsesTheGamePrecedence()
        {
            foreach (MachineBlocker blocker in System.Enum.GetValues(typeof(MachineBlocker)))
            {
                foreach (MachinePhase phase in System.Enum.GetValues(typeof(MachinePhase)))
                {
                    foreach (var active in new[] { true, false })
                    {
                        Assert.That(X3StateMap.Of(active, blocker, phase), Is.EqualTo(SlotGridModel.StateFor(active, blocker, phase)));
                    }
                }
            }

            Assert.That(X3StateMap.AnimStateId.Length, Is.EqualTo(System.Enum.GetValues(typeof(MachineVisualState)).Length), "one animation state per presented state");
        }
    }

    /// <summary>The Core wrapper: presets, purchase, build and live states come from IdleFactory.Core.</summary>
    [Category("X3Slice")]
    public sealed class X3SliceGameTests
    {
        private static X3SliceGame NewGame(X3FactoryPreset preset, long prestige = 0)
        {
            var content = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/IdleFactory/Content/Iron/iron-factory-content.json");
            var game = new X3SliceGame(content.bytes);
            game.Start(preset, prestige);
            return game;
        }

        [Test]
        public void SmallPreset_Level1ThreeMachinesOneFreeSlot()
        {
            var game = NewGame(X3FactoryPreset.Small);
            Assert.That(game.FactoryLevel, Is.EqualTo(1));
            var occupied = 0;
            var free = 0;
            for (var s = 0; s < game.MaxSlots; s++)
            {
                occupied += game.Slots[s].Status == SlotStatus.Occupied ? 1 : 0;
                free += game.Slots[s].Status == SlotStatus.Empty ? 1 : 0;
            }

            Assert.That(occupied, Is.EqualTo(3));
            Assert.That(free, Is.EqualTo(1));
            Assert.That(game.Slots[3].Status, Is.EqualTo(SlotStatus.Empty));
        }

        [Test]
        public void DensePreset_Level5TwelveSlotsMixedStages()
        {
            var game = NewGame(X3FactoryPreset.Dense);
            Assert.That(game.FactoryLevel, Is.EqualTo(5));
            Assert.That(game.Session.State.SlotCount, Is.EqualTo(12));
            var stages = new bool[X3Stage.Count];
            var types = new bool[game.TypeCount];
            for (var s = 0; s < 12; s++)
            {
                if (game.Slots[s].Status == SlotStatus.Occupied)
                {
                    stages[X3Stage.OfLevel(game.Slots[s].Level)] = true;
                    types[game.Slots[s].TypeIndex] = true;
                }
            }

            Assert.That(stages, Is.All.True, "every build stage appears");
            Assert.That(types, Is.All.True, "every machine family appears");
            Assert.That(game.Slots[11].Status, Is.EqualTo(SlotStatus.Empty), "one free slot to build on");
        }

        [Test]
        public void Purchase_IsTheCoreUpgradeAtTheCorePrice()
        {
            var game = NewGame(X3FactoryPreset.Dense);
            var slot = 4;
            var before = game.Slots[slot].Level;
            var cash = game.Cash;
            var price = game.PreviewCost(slot, 1, out var count);
            Assert.That(count, Is.EqualTo(1));
            var bought = game.BuyLevels(slot, 1, out var paid, out var reason);
            Assert.That(bought, Is.EqualTo(1), reason);
            Assert.That(paid, Is.EqualTo(price), "the preview is Core's price");
            Assert.That(game.Cash, Is.EqualTo(cash - paid));
            Assert.That(game.Slots[slot].Level, Is.EqualTo(before + 1));
        }

        [Test]
        public void Purchase_MaxBuysWhatTheCashCovers()
        {
            var game = NewGame(X3FactoryPreset.Dense);
            var preview = game.PreviewCost(10, X3BuyHold.Levels(X3BuyStep.Max), out var count);
            Assert.That(count, Is.GreaterThan(0));
            Assert.That(preview, Is.LessThanOrEqualTo(game.Cash));
            var bought = game.BuyLevels(10, X3BuyHold.Levels(X3BuyStep.Max), out var paid, out _);
            Assert.That(bought, Is.EqualTo(count));
            Assert.That(paid, Is.EqualTo(preview));
        }

        [Test]
        public void Build_OnTheFreeSlotCreatesTheMachine()
        {
            var game = NewGame(X3FactoryPreset.Small);
            var miner = game.TypeIndexOf(X3SliceGame.Miner);
            Assert.That(game.Build(3, miner, out var reason), Is.True, reason);
            Assert.That(game.Slots[3].Status, Is.EqualTo(SlotStatus.Occupied));
            Assert.That(game.Slots[3].TypeIndex, Is.EqualTo(miner));
            Assert.That(game.Build(3, miner, out reason), Is.False, "an occupied slot rejects a second build");
        }

        [Test]
        public void States_MissingInputStopsAndRecovers()
        {
            var game = NewGame(X3FactoryPreset.Small);
            game.AutoSellAll(false);
            game.SellAll();
            var smelter = FindSlot(game, X3SliceGame.Smelter);
            Assert.That(smelter, Is.GreaterThanOrEqualTo(0));
            for (var s = 0; s < 4; s++)
            {
                if (game.Slots[s].Status == SlotStatus.Occupied && s != smelter)
                {
                    game.SetActive(s, false);
                }
            }

            game.Tick(30f);
            Assert.That(X3StateMap.Of(game.Slots[smelter].View), Is.EqualTo(MachineVisualState.MissingInput), "no ore: the smelter stops");
            for (var s = 0; s < 4; s++)
            {
                if (game.Slots[s].Status == SlotStatus.Occupied && s != smelter)
                {
                    game.SetActive(s, true);
                }
            }

            var recovered = false;
            for (var i = 0; i < 60 && !recovered; i++)
            {
                game.Tick(1f);
                recovered = X3StateMap.Of(game.Slots[smelter].View) == MachineVisualState.Running;
            }

            Assert.That(recovered, Is.True, "with ore again it runs by itself");
        }

        [Test]
        public void States_StorageFullShowsAndRecovers()
        {
            var game = NewGame(X3FactoryPreset.Small);
            game.AutoSellAll(false);
            var miner = FindSlot(game, X3SliceGame.Miner);
            var full = false;
            for (var i = 0; i < 2000 && !full; i++)
            {
                game.Tick(30f);
                full = X3StateMap.Of(game.Slots[miner].View) == MachineVisualState.StorageFull;
            }

            Assert.That(full, Is.True, "the store fills and the miner shows storage full");
            Assert.That(game.StockTotal, Is.GreaterThanOrEqualTo(game.StockCapacity - 50));
            game.SellAll();
            var recovered = false;
            for (var i = 0; i < 60 && !recovered; i++)
            {
                game.Tick(1f);
                recovered = X3StateMap.Of(game.Slots[miner].View) == MachineVisualState.Running;
            }

            Assert.That(recovered, Is.True, "after selling it runs by itself");
        }

        [Test]
        public void Presets_AreDeterministic()
        {
            var a = NewGame(X3FactoryPreset.Small, 0);
            var b = NewGame(X3FactoryPreset.Small, 0);
            Assert.That(b.Cash, Is.EqualTo(a.Cash), "deterministic");
            Assert.That(b.SetupCost, Is.EqualTo(a.SetupCost));
        }

        private static int FindSlot(X3SliceGame game, string machineId)
        {
            var type = game.TypeIndexOf(machineId);
            for (var s = 0; s < game.MaxSlots; s++)
            {
                if (game.Slots[s].Status == SlotStatus.Occupied && game.Slots[s].TypeIndex == type)
                {
                    return s;
                }
            }

            return -1;
        }
    }

    /// <summary>The scene: build state drives visuals, the dock, hit targets, a purchase and a build (Play Mode smoke).</summary>
    [Category("X3Slice")]
    public sealed class X3SlicePlayTests
    {
        public const string ScenePath = "Assets/IdleFactory/DevTools/SpikeX3/F007X3Slice.unity";

        private static IEnumerator Load()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            yield return null;
        }

        /// <summary>
        /// Portrait screen classes (pixels): the batch editor's game view is not portrait, so world and UI render into portrait textures of these sizes
        /// (small 16:9 phone, 16:9, 19.5:9, 20:9 large).
        /// </summary>
        public static readonly Vector2Int[] PortraitClasses = { new Vector2Int(750, 1334), new Vector2Int(1080, 1920), new Vector2Int(1080, 2340), new Vector2Int(1440, 3200) };

        public static IEnumerator Portrait(X3SliceDriver d, Vector2Int size)
        {
            var cam = d.CameraRig.Camera;
            cam.targetTexture = new RenderTexture(size.x, size.y, 24);
            var doc = Object.FindFirstObjectByType<UIDocument>();
            var panel = Object.Instantiate(doc.panelSettings);   // never write the asset
            panel.targetTexture = new RenderTexture(size.x, size.y, 24);
            doc.panelSettings = panel;
            yield return null;
            yield return null;
            d.CameraRig.Calibrate();
            d.FrameDefault();
            yield return null;
        }

        private static void AssertVisualsFollowCore(X3SliceDriver d)
        {
            var g = d.Game;
            for (var s = 0; s < g.MaxSlots; s++)
            {
                var st = g.Slots[s];
                var look = X3SlotRule.LookOf(st.Status, st.UnlocksAtLevel, g.FactoryLevel);
                var rig = d.SlotRigs[s];
                if (look == X3SlotLook.Machine)
                {
                    Assert.That(d.Animator.ShownType(s), Is.EqualTo(st.TypeIndex), "slot " + s + " shows its machine");
                    Assert.That(d.Animator.ShownVariant(s), Is.EqualTo(X3Stage.VariantIndex(X3Stage.OfLevel(st.Level), d.Animator.Era)), "slot " + s + " shows its real stage");
                    Assert.That(rig.machines[st.TypeIndex].root.gameObject.activeSelf, Is.True);
                }
                else
                {
                    Assert.That(d.Animator.ShownType(s), Is.EqualTo(-1), "slot " + s + " (" + look + ") shows no machine");
                    foreach (var m in rig.machines)
                    {
                        Assert.That(m.root.gameObject.activeSelf, Is.False, "slot " + s + " has no active machine model");
                    }

                    Assert.That(rig.free.activeSelf, Is.EqualTo(look == X3SlotLook.Free));
                    Assert.That(rig.locked.activeSelf, Is.EqualTo(look == X3SlotLook.Locked));
                }
            }
        }

        [UnityTest]
        public IEnumerator Smoke_LoadBuyOnceBuildOnce()
        {
            yield return Load();
            var d = Object.FindFirstObjectByType<X3SliceDriver>();
            Assert.That(d, Is.Not.Null, "the scene carries the driver");
            yield return Portrait(d, PortraitClasses[2]);
            d.LoadPreset(X3FactoryPreset.Small, 0, true);
            yield return null;
            AssertVisualsFollowCore(d);

            // buy once
            var slot = 0;
            d.Select(slot);
            d.SetStep(X3BuyStep.One);
            var before = d.Game.Slots[slot].Level;
            Assert.That(d.BuyStep(), Is.EqualTo(1), d.Feedback);
            Assert.That(d.Game.Slots[slot].Level, Is.EqualTo(before + 1));

            // build once on the free slot
            var free = 3;
            d.Select(free);
            yield return null;
            Assert.That(d.Ui.BuildRow.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex), "a free slot offers the build row");
            var miner = d.Game.TypeIndexOf(X3SliceGame.Miner);
            Assert.That(d.BuildOn(free, miner), Is.True, d.Feedback);
            for (var t = 0f; t < 4f && (d.Animator.EventRunning(free) || t < 0.1f); t += Time.unscaledDeltaTime)
            {
                yield return null;   // the construction event (Full) shows the machine at its end
            }

            AssertVisualsFollowCore(d);
            Assert.That(d.Animator.ShownType(free), Is.EqualTo(miner), "the built machine appears");
        }

        [UnityTest]
        public IEnumerator Dense_VisualsFollowStagesAndEra()
        {
            yield return Load();
            var d = Object.FindFirstObjectByType<X3SliceDriver>();
            yield return Portrait(d, PortraitClasses[2]);
            d.LoadPreset(X3FactoryPreset.Dense, 0, true);
            yield return null;
            AssertVisualsFollowCore(d);
            d.SetMotion(X3Motion.Off);
            d.SetPrestige(7);
            yield return null;
            Assert.That(d.Animator.Era, Is.EqualTo(3), "prestige 7 shows the last era");
            AssertVisualsFollowCore(d);
            var levelUp = d.Game.Slots[2].Level;   // a Lv 12 miner: buying to 25 changes its stage
            d.Select(2);
            d.SetStep(X3BuyStep.TwentyFive);
            d.BuyStep();
            yield return null;
            Assert.That(d.Game.Slots[2].Level, Is.GreaterThan(levelUp));
            AssertVisualsFollowCore(d);
        }

        [UnityTest]
        public IEnumerator Dock_HitTargetsAndTextScale_OnEveryPortraitClass()
        {
            yield return Load();
            var d = Object.FindFirstObjectByType<X3SliceDriver>();
            d.UseManualTime(true);   // a frozen clock: live state text (a smelter flips between running and missing input every cycle) is not re-written between layout and the checks
            foreach (var size in PortraitClasses)
            {
                yield return Portrait(d, size);
                d.LoadPreset(X3FactoryPreset.Dense, 0, true);
                yield return null;
                var n = d.BuildHitTargets();
                Assert.That(n, Is.GreaterThanOrEqualTo(12), size + ": every hall slot has a hit target");
                for (var i = 0; i < n; i++)
                {
                    Assert.That(d.HitTargets[i].Hit.width, Is.GreaterThanOrEqualTo(44f), size + " slot " + d.HitTargets[i].Slot);
                    Assert.That(d.HitTargets[i].Hit.height, Is.GreaterThanOrEqualTo(44f), size + " slot " + d.HitTargets[i].Slot);
                }

                // a tap on a machine centre selects the nearest machine
                var target = d.HitTargets[0];
                Assert.That(d.TapWorld(target.Centre), Is.EqualTo(X3HitTargets.Pick(d.HitTargets, n, target.Centre)));
                foreach (var slot in new[] { 0, 4, 10 })
                {
                    foreach (var scale in new[] { 1f, 2f })
                    {
                        d.SetTextScale(scale);
                        d.Select(slot);
                        for (var f = 0; f < 5; f++)
                        {
                            yield return null;
                        }

                        var where = size.x + "x" + size.y + " slot " + slot + " text " + scale + "x";
                        foreach (var t in d.Ui.Targets)
                        {
                            if (t.resolvedStyle.display == DisplayStyle.None || t.worldBound.width <= 0f || !IsShown(t))
                            {
                                continue;
                            }

                            Assert.That(t.worldBound.height, Is.GreaterThanOrEqualTo(43.5f), t.name + " is at least 44 pt high, " + where);
                            Assert.That(t.worldBound.width, Is.GreaterThanOrEqualTo(43.5f), t.name + " is at least 44 pt wide, " + where);
                        }

                        var dock = d.Ui.Dock.worldBound;
                        var root = d.Ui.Root.worldBound;
                        var view = d.Ui.DockScroll.contentViewport.worldBound;
                        if (scale <= 1f)
                        {
                            Assert.That(d.DockFitsWithoutScroll, Is.True, "at 100 % text the whole dock fits without scrolling, " + where);
                        }

                        // every dock control is fully visible: at 100 % in place, at 200 % after scrolling inside the dock to it
                        foreach (var t in d.Ui.Targets)
                        {
                            if (!IsInside(t, d.Ui.Dock) || t.resolvedStyle.display == DisplayStyle.None || !IsShown(t))
                            {
                                continue;
                            }

                            if (scale > 1f)
                            {
                                d.Ui.DockScroll.ScrollTo(t);
                                yield return null;
                                yield return null;
                            }

                            var b = t.worldBound;
                            Assert.That(b.yMin >= view.yMin - 0.5f && b.yMax <= view.yMax + 0.5f && b.yMax <= root.yMax + 0.5f, Is.True,
                                t.name + " is fully visible in the dock, " + where + " button=" + b + " view=" + view);
                        }

                        d.Ui.DockScroll.scrollOffset = Vector2.zero;
                        yield return null;
                        Assert.That(dock.yMin, Is.GreaterThanOrEqualTo(root.yMin - 0.5f), "the dock stays on screen, " + where);
                        Assert.That(dock.yMax, Is.LessThanOrEqualTo(root.yMax + 0.5f), "the dock stays on screen, " + where);
                        var sel = d.SlotPanelRect(slot);
                        var shrunk = new Rect(sel.x + 2f, sel.y + 2f, sel.width - 4f, sel.height - 4f);
                        Assert.That(shrunk.Overlaps(dock), Is.False, "the dock (" + d.DockSide + ") does not cover the selected machine, " + where + " sel=" + sel + " dock=" + dock);
                        foreach (var label in d.Ui.Root.Query<TextElement>().ToList())
                        {
                            if (string.IsNullOrEmpty(label.text) || !IsShown(label) || IsInside(label, d.Ui.Details) || IsInside(label, d.Ui.DevSheet))
                            {
                                continue;   // the folded Details disclosure hides its text on purpose; the dev sheet is closed
                            }

                            // X3-06: nothing is clipped; the text needs no more room than the element has (it wrapped instead)
                            var box = label.contentRect;
                            // (+1 pt: pixel snapping at non-integer panel scales can leave the box a fraction narrower than the measured line)
                            var need = label.MeasureTextSize(label.text, box.width + 1f, VisualElement.MeasureMode.Exactly, 0f, VisualElement.MeasureMode.Undefined);
                            Assert.That(need.y, Is.LessThanOrEqualTo(box.height + 2f), label.name + " '" + label.text + "' is not clipped, " + where);
                            Assert.That(label.worldBound.xMax, Is.LessThanOrEqualTo(root.xMax + 0.5f), label.name + " stays on screen, " + where);
                        }
                    }
                }

                d.CloseDock();
            }
        }

        private static bool IsInside(VisualElement e, VisualElement container)
        {
            for (var p = e.parent; p != null; p = p.parent)
            {
                if (p == container)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsShown(VisualElement e)
        {
            for (var p = e; p != null; p = p.parent)
            {
                if (p.resolvedStyle.display == DisplayStyle.None || p.resolvedStyle.visibility == Visibility.Hidden)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
