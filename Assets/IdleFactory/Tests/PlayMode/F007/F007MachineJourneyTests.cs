#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// The 3D machines on the player's own path in the real scene: built and raised with run commands, opened by a tap on the part that stands in front of another location, and shown at the same stage after the game
    /// was closed and started again from its save.
    /// </summary>
    [Category("F007Shipped")]
    public sealed class F007MachineJourneyTests
    {
        private static readonly string[] Types = { "machine.miner", "machine.smelter", "machine.press", "machine.assembler" };
        private static readonly int[] Levels = { 1, 10, 25, 50 };

        private RunSceneRun run;
        private string root;
        private IDisposable lifecycle;

        private F007R3BlobMachineAdapter Adapter => run.Bootstrap.SlotGrid.R3BlobAdapter;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // Another window in front of the editor must not suspend the game under test; the suspension test asks for the phone's behaviour itself.
            lifecycle = IdleFactory.Unity.Bootstrap.LifecyclePlatform.Override(false);
            root = RunSceneRun.NewRoot();
            yield return Launch(new RunSceneClock());
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return ScreenShape.Restore();
            yield return run.Stop();
            RunSceneRun.DeleteRoot(root);
            SpriteMaterialPolicy.Explicit = null;
            lifecycle?.Dispose();
            lifecycle = null;
        }

        // The same content with a sale of the factory that is allowed early.
        private static byte[] EarlyPrestigeContent()
        {
            var text = Encoding.UTF8.GetString(RichContent());
            var early = new Regex("(\"threshold\"\\s*:\\s*\\{\\s*\"base\"\\s*:\\s*)\\d+").Replace(text, "${1}100000", 1);
            Assert.That(early, Is.Not.EqualTo(text));
            return Encoding.UTF8.GetBytes(early);
        }

        private static byte[] RichContent()
        {
            var text = Encoding.UTF8.GetString(RunSceneRun.IronBytes());
            text = new Regex("\"initialUnlocks\"\\s*:\\s*\\[[^\\]]*\\]").Replace(text,
                "\"initialUnlocks\": [\"iron.ore\", \"iron.bar\", \"iron.plate\", \"iron.gear\", \"machine.miner\", \"machine.smelter\", \"machine.press\", \"machine.assembler\"]", 1);
            text = new Regex("\"startingCash\"\\s*:\\s*\\d+").Replace(text, "\"startingCash\": 4000000000000", 1);
            return Encoding.UTF8.GetBytes(text);
        }

        private IEnumerator Launch(RunSceneClock clock, Func<byte[]> content = null)
        {
            run = new RunSceneRun(root, clock);
            yield return run.Start(content ?? RichContent);
            yield return Frames(6);
            Assert.That(run.Bootstrap.IsInitialized, Is.True, run.Bootstrap.InitializationError);
        }

        private IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                run.Clock.CumulativeActiveSeconds += 1d / 60d;
                run.Clock.UtcNow = run.Clock.UtcNow.AddSeconds(1d / 60d);
                yield return null;
            }
        }

        private void Build(Func<int, int> levelOf)
        {
            var commands = run.Bootstrap.RunCommands;
            while (commands.UpgradeFactory().IsSuccess || commands.UpgradeStorage().IsSuccess)
            {
            }

            for (var slot = 0; slot < 12; slot++)
            {
                var built = commands.Build(slot, Types[(slot + slot / 4) % 4]);
                Assert.That(built.IsSuccess, Is.True, "location " + (slot + 1) + " " + built.ReasonCode + ", cash " + run.Bootstrap.RunSession.State.Cash);
                for (var level = 1; level < levelOf(slot); level++)
                {
                    Assert.That(commands.Upgrade(built.Value.InstanceId).IsSuccess, Is.True, "location " + (slot + 1) + " level " + level);
                }
            }
        }

        private string[] Shown() => Enumerable.Range(0, 12).Select(slot => Adapter.BoundViewOf(slot) == null ? "none" : Adapter.BoundViewOf(slot).name).ToArray();

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator ATapOnTheTallPartOfAFrontMachineOpensThatMachineAndNotTheOneBehindIt()
        {
            Build(_ => 50);
            yield return Frames(30);
            var bootstrap = run.Bootstrap;
            var layout = bootstrap.SlotGrid.Layout;
            var checkedMachines = 0;
            for (var slot = 3; slot < 12; slot++)
            {
                var place = layout.PlateCentreOf(new BuildingLocationId(slot));
                var behind = layout.PlateCentreOf(new BuildingLocationId(slot - 3));
                // The highest point of the machine that lies inside the cell of the location behind it.
                Vector2? tall = null;
                for (var y = behind.y; y > behind.y - layout.CellHeight * 0.5f && tall == null; y -= 0.05f)
                {
                    for (var x = place.x - 1.2f; x < place.x + 1.2f; x += 0.05f)
                    {
                        if (Adapter.SlotAt(new Vector2(x, y)) == slot)
                        {
                            tall = new Vector2(x, y);
                            break;
                        }
                    }
                }

                if (tall == null)
                {
                    continue;
                }

                checkedMachines++;
                Assert.That(bootstrap.ShellPresenter.HandleWorldTap(tall.Value), Is.True, "location " + (slot + 1));
                Assert.That(bootstrap.RunShell.SelectedSlot, Is.EqualTo(slot), "the tap at " + tall.Value + " opens the machine that is seen there");
            }

            Assert.That(checkedMachines, Is.GreaterThanOrEqualTo(6), "most machines at level 50 stand in front of the row behind them");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator TheStagesAreTheSameAfterTheGameIsStartedAgainFromItsSave()
        {
            Build(slot => Levels[slot % 4]);
            yield return Frames(30);
            var before = Shown();
            for (var slot = 0; slot < 12; slot++)
            {
                Assert.That(System.Text.RegularExpressions.Regex.Match(before[slot], "_s([1-3])").Groups[1].Value, Is.EqualTo(slot % 4 > 0 ? (slot % 4).ToString() : string.Empty), "location " + (slot + 1) + " at level " + Levels[slot % 4] + " shows " + before[slot]);
            }

            Assert.That(run.Bootstrap.RunPersistence.SaveNow().IsSuccess, Is.True, "the game is saved");
            var clock = run.Clock;
            yield return run.Stop();
            yield return Launch(clock);
            yield return Frames(30);
            Assert.That(Shown(), Is.EqualTo(before), "the same machines at the same stage");
            Assert.That(Adapter.ActiveCount, Is.EqualTo(12), "and no second one anywhere");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator AfterAPrestigeNoMachineAndNoSignOfTheOldFactoryStays()
        {
            yield return run.Stop();
            RunSceneRun.DeleteRoot(root);
            root = RunSceneRun.NewRoot();
            yield return Launch(new RunSceneClock(), EarlyPrestigeContent);
            Build(slot => Levels[slot % 4]);
            yield return Frames(120);
            var signs = run.Bootstrap.LookViews.IndicatorView;
            bool AnySign(int slot) => signs.IndicatorRendererOf(slot).enabled || signs.UpgradeRendererOf(slot).enabled;
            Assert.That(Adapter.ActiveCount, Is.EqualTo(12));
            Assert.That(Enumerable.Range(0, 12).Count(AnySign), Is.GreaterThan(0), "the old factory has signs to lose");

            Quaternion[] Depot() => Adapter.DepotView.GetComponentsInChildren<Transform>(true).Select(t => t.localRotation).ToArray();
            var depot = Depot();
            yield return Frames(20);
            Assert.That(Depot().Zip(depot, Quaternion.Angle).Max(), Is.GreaterThan(0.05f), "the depot works for the old factory");

            var commands = run.Bootstrap.RunCommands;
            var confirmed = commands.ConfirmPrestige();
            Assert.That(confirmed.IsSuccess, Is.True, confirmed.ReasonCode);
            var promoted = commands.PromotePrestige();
            Assert.That(promoted.IsSuccess, Is.True, promoted.ReasonCode);
            yield return Frames(120);
            Assert.That(run.Bootstrap.RunSession.State.RunNumber, Is.EqualTo(2));
            Assert.That(Adapter.ActiveCount, Is.Zero, "no machine of the old factory stands there");
            Assert.That(Enumerable.Range(0, 12).Where(AnySign), Is.Empty, "and none of its signs");
            depot = Depot();
            yield return Frames(20);
            Assert.That(Depot().Zip(depot, Quaternion.Angle).Max(), Is.LessThan(0.001f), "the depot stands still while no machine runs");

            commands = run.Bootstrap.RunCommands;
            var built = commands.Build(0, "machine.smelter");
            Assert.That(built.IsSuccess, Is.True, built.ReasonCode);
            yield return Frames(120);
            Assert.That(Shown()[0], Does.Not.Match("_s[1-3]"), "the first machine of the new factory starts at its first stage");
            Assert.That(signs.IndicatorRendererOf(0).enabled, Is.True, "a Smelter without ore says so");
            Assert.That(Enumerable.Range(1, 11).Where(AnySign), Is.Empty, "and only it has a sign");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator WithTheCardOfAMachineOpenTheSignsKeepTheirDistance([Values(1080, 720, 1536)] int width)
        {
            yield return ScreenShape.Set(width, width == 1080 ? 2400 : width == 720 ? 1280 : 2048);
            ScreenShape.ApplyDensity(run.Bootstrap.RunShell, width == 1080 ? 420f : width == 720 ? 320f : 264f);
            Build(slot => Levels[(slot + slot / 4) % 4]);
            var bootstrap = run.Bootstrap;
            var signs = bootstrap.LookViews.IndicatorView;
            // A machine that is switched off keeps its state sign and its upgrade sign together for certain. The Smelters and the Presses stack them, the Assemblers show them side by side.
            foreach (var machine in run.Bootstrap.RunSession.State.Machines.Where(m => m.MachineId != Types[0]).Select(m => m.InstanceId).ToArray())
            {
                Assert.That(run.Bootstrap.RunCommands.SetActive(machine, false).IsSuccess, Is.True);
            }

            bool HasBoth(int s) => signs.IndicatorRendererOf(s).enabled && signs.UpgradeRendererOf(s).enabled;
            int WithBoth(bool stacked) => Enumerable.Range(0, 12).Count(s => HasBoth(s) && MachineIndicatorView.StacksSigns(bootstrap.SlotGrid.Visuals[s].MachineKey) == stacked);
            bool Crowded() => WithBoth(true) == 6 && WithBoth(false) == 3;
            // The case with the most signs: stacked on all three Smelters and all three Presses and side by side on all three Assemblers.
            IEnumerator UntilCrowded(string state)
            {
                for (var i = 0; i < 60 && !Crowded(); i++)
                {
                    yield return Frames(20);
                }

                Assert.That(Crowded(), Is.True, "both signs show together, stacked and side by side, " + state);
            }

            yield return UntilCrowded("no card");
            var wrong = new System.Collections.Generic.List<string>();
            // The signs are 24 points large on every device. On the smallest phone (360 points wide) the whole site is so small that less room is left between them.
            var least = width == 720 ? 6f : 10f;
            F007MachineStageTests.CheckDistances(bootstrap.SlotGrid, signs, "no card", least, wrong);
            foreach (var slot in new[] { 0, 4, 10 })
            {
                Assert.That(bootstrap.ShellPresenter.OpenSlot(slot), Is.True, "location " + (slot + 1));
                yield return Frames(60);
                yield return UntilCrowded("card of " + (slot + 1));
                Assert.That(bootstrap.RunShell.IsCardOpen, Is.True, "the card of the machine at location " + (slot + 1) + " is open");
                Assert.That(bootstrap.SlotGrid.Visuals[slot].Selected, Is.True, "and the machine is selected");
                F007MachineStageTests.CheckDistances(bootstrap.SlotGrid, signs, "card of " + (slot + 1), least, wrong);
            }

            Assert.That(wrong, Is.Empty, string.Join("\n", wrong.Distinct().Take(12)));
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator TwoWarningsOnOneMainLineStandClearlyApart()
        {
            yield return ScreenShape.Set(1080, 2400);
            ScreenShape.ApplyDensity(run.Bootstrap.RunShell, 420f);
            Build(slot => Levels[(slot + slot / 4) % 4]);
            var markers = run.Bootstrap.MarkerView;
            for (var i = 0; i < 90 && markers.VisibleMarkerCount < 2; i++)
            {
                yield return Frames(20);
            }

            Assert.That(markers.VisibleMarkerCount, Is.GreaterThanOrEqualTo(2), "two materials run short in the full factory");
            var a = markers.PlateOf(0).bounds;
            var b = markers.PlateOf(1).bounds;
            Assert.That(a.center.x, Is.EqualTo(b.center.x).Within(0.01f), "both hang on the same main line, one above the other");
            var gap = Mathf.Abs(a.center.y - b.center.y) - a.size.y;
            var signs = run.Bootstrap.LookViews.IndicatorView;
            var sign = Enumerable.Range(0, 12).SelectMany(s => new[] { signs.IndicatorRendererOf(s), signs.UpgradeRendererOf(s) }).First(r => r.enabled).bounds.size.x;
            Assert.That(gap / sign * IndicatorGlyphs.TargetPoints, Is.GreaterThanOrEqualTo(6f), "points between the two plates");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator ALockedLocationLosesItsLabelWhenTheFactoryReachesItsLevel()
        {
            var grid = run.Bootstrap.SlotGrid;
            var catalog = run.Bootstrap.ActiveSpriteCatalog;
            Sprite Label(int slot) => grid.RendererOf(slot, SlotGridView.SlotRendererRole.Label) is var label && label.enabled ? label.sprite : null;
            var locked = grid.Visuals.Where(v => v.Condition == SlotCondition.Locked).Select(v => (v.Index, v.UnlockLevel)).ToArray();
            Assert.That(locked.Length, Is.GreaterThan(4));
            var level = run.Bootstrap.RunSession.State.FactoryLevel;
            while (run.Bootstrap.RunCommands.UpgradeFactory().IsSuccess)
            {
                level++;
                yield return Frames(4);
                foreach (var (slot, needs) in locked)
                {
                    Assert.That(catalog.TryGetEntry(PresentationSpriteCatalog.LockLabelKeyPrefix + needs, out var entry), Is.True);
                    Assert.That(Label(slot) == entry.Sprite, Is.EqualTo(needs > level), "location " + (slot + 1) + " needs level " + needs + ", the factory has " + level);
                }
            }

            Assert.That(locked.All(l => l.UnlockLevel <= level), Is.True, "every location is open at the end");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator ASuspendedGameComesBackWithTheSameMachinesWithoutAJump()
        {
            using (IdleFactory.Unity.Bootstrap.LifecyclePlatform.Override(true))
            {
                var bootstrap = run.Bootstrap;
                bootstrap.RuntimeHost.SendMessage("OnApplicationFocus", true);
                bootstrap.RunLifecycle.NotifyFocusChanged(true);
                Build(slot => Levels[slot % 4]);
                yield return Frames(120);
                var before = Shown();
                var instances = Enumerable.Range(0, 12).Select(Adapter.BoundViewOf).ToArray();
                var worker = Enumerable.Range(0, 12).First(slot => bootstrap.SlotGrid.Visuals[slot].MachineKey == "F003-MACHINE-MINER" && bootstrap.SlotGrid.Visuals[slot].BadgeKey == SlotGridModel.BadgeRunningKey);
                Quaternion[] PoseOf(int slot) => Adapter.BoundViewOf(slot).GetComponentsInChildren<Transform>(true).Select(t => t.localRotation).ToArray();
                float Turned(Quaternion[] a, Quaternion[] b) => a.Zip(b, Quaternion.Angle).Max();
                var running = PoseOf(worker);
                yield return Frames(10);
                Assert.That(Turned(PoseOf(worker), running), Is.GreaterThan(0.05f), "it works before");

                // What the phone sends when the player leaves the app: focus lost, then paused; every component of the scene hears it.
                void Send(string message, bool value)
                {
                    foreach (var part in bootstrap.gameObject.scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<MonoBehaviour>()).Where(c => c != null).Select(c => c.gameObject).Distinct())
                    {
                        part.SendMessage(message, value, SendMessageOptions.DontRequireReceiver);
                    }
                }

                Send("OnApplicationFocus", false);
                Send("OnApplicationPause", true);
                var left = PoseOf(worker);
                var active = run.Clock.CumulativeActiveSeconds;
                yield return new WaitForSecondsRealtime(1.5f);
                Assert.That(Turned(PoseOf(worker), left), Is.LessThan(0.001f), "nothing moves while the game is away");
                run.Clock.UtcNow = run.Clock.UtcNow.AddMinutes(30);
                run.Clock.CumulativeActiveSeconds = active;
                Send("OnApplicationPause", false);
                Send("OnApplicationFocus", true);
                yield return null;
                Assert.That(Turned(PoseOf(worker), left), Is.LessThan(12f), "it goes on from where it stood instead of jumping by the time away");
                yield return Frames(120);
                Assert.That(Shown(), Is.EqualTo(before), "the same machines at the same stage");
                Assert.That(Enumerable.Range(0, 12).Select(Adapter.BoundViewOf), Is.EqualTo(instances), "and the very same models");
                Assert.That(Adapter.ActiveCount, Is.EqualTo(12));
                Assert.That(bootstrap.RunSession.IsLifecycleBlocked, Is.False, "the game runs again");
            }
        }
    }
}
#endif
