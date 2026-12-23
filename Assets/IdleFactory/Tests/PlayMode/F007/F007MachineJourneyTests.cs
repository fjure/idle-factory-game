#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using IdleFactory.Unity.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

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

        /// <summary>
        /// Every machine and every button stays usable by touch while a machine card is open and the text has its largest size: the machine at each location has an unbroken square of 44 points that no part of the
        /// interface and no other machine covers, and a tap there opens that machine; the buttons of the card are what a tap on them reaches. The view keeps the whole factory in the picture while a card is open,
        /// so on a phone the card can cover a machine or the square can be smaller at first. Then the player drags and zooms, which works with an open card, and the full square is asked for after that. The report
        /// names both sizes.
        /// </summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator WithACardOpenAndTheLargestTextEveryMachineAndEveryButtonAnswersATouch([Values(1080, 720, 1536)] int width)
        {
            yield return ScreenShape.Set(width, width == 1080 ? 2400 : width == 720 ? 1280 : 2048);
            var dpi = width == 1080 ? 420f : width == 720 ? 320f : 264f;
            var bootstrap = run.Bootstrap;
            var shell = bootstrap.RunShell;
            ScreenShape.ApplyDensity(shell, dpi);
            Build(slot => Levels[(slot + slot / 4) % 4]);
            IEnumerator Settle()
            {
                for (var i = 0; i < 60; i++)
                {
                    shell.ApplyTextScale(2f);
                    yield return Frames(1);
                }
            }

            yield return Settle();
            Assert.That(bootstrap.ShellPresenter.OpenSlot(0), Is.True);
            yield return Settle();
            Assert.That(shell.TextScalePercent, Is.EqualTo(200));
            var wrong = new System.Collections.Generic.List<string>();
            var report = new StringBuilder(width + " wide, 200 % text, card open, largest free square in points:");
            var camera = Camera.main;
            var panel = shell.Root.panel;
            var documentRoot = UnityEngine.Object.FindFirstObjectByType<UIDocument>().rootVisualElement;
            Assert.That(documentRoot.panel, Is.SameAs(panel), "the one interface of the game");
            // The game's own rule for a press on the interface (RuntimePanelHitTest), without its search for other documents.
            bool OverUi(Vector2 screen)
            {
                var picked = panel.Pick(RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y)));
                return picked != null && picked != documentRoot;
            }

            var pixelsPerPoint = dpi / 160f;
            var step = Mathf.Max(2, Mathf.RoundToInt(2f * pixelsPerPoint));
            var view = UnityEngine.Object.FindFirstObjectByType<FactoryCameraController>();

            // The largest free square of one location in points, and its middle on the screen.
            float Measure(int slot, out Vector2 centre)
            {
                // What a finger can reach of this machine: the screen points that the interface leaves free and that the game gives to this location.
                var pad = camera.WorldToScreenPoint(bootstrap.SlotGrid.transform.TransformPoint(bootstrap.SlotGrid.Layout.PlateCentreOf(new BuildingLocationId(slot))));
                // The largest square without a gap, found row by row: a point extends the squares that end left of it, below it and diagonally before it.
                var best = 0;
                centre = Vector2.zero;
                var before = new int[Screen.width / step + 2];
                var reach = 60f * pixelsPerPoint;
                for (var y = Mathf.Max(0f, pad.y - reach); y < Mathf.Min(Screen.height, pad.y + 2f * reach); y += step)
                {
                    var row = new int[before.Length];
                    var column = 0;
                    for (var x = Mathf.Max(0f, pad.x - reach); x < Mathf.Min(Screen.width, pad.x + reach); x += step)
                    {
                        column++;
                        var world = (Vector2)camera.ScreenToWorldPoint(new Vector3(x, y, -camera.transform.position.z));
                        if (WorldTapResolver.Resolve(bootstrap.SlotGrid.Layout, bootstrap.ShellPresenter.MarkerView, world, out var hit, Adapter, bootstrap.LookViews.IndicatorView) == WorldTapSource.None || hit.Value != slot
                            || OverUi(new Vector2(x, y)))
                        {
                            continue;
                        }

                        row[column] = 1 + Mathf.Min(row[column - 1], Mathf.Min(before[column], before[column - 1]));
                        if (row[column] > best)
                        {
                            best = row[column];
                            centre = new Vector2(x - (best - 1) * step * 0.5f, y - (best - 1) * step * 0.5f);
                        }
                    }

                    before = row;
                }

                // n sample points in a row span n - 1 steps.
                return Mathf.Max(0, best - 1) * step / pixelsPerPoint;
            }

            Vector2 PadOf(int slot) => camera.WorldToScreenPoint(bootstrap.SlotGrid.transform.TransformPoint(bootstrap.SlotGrid.Layout.PlateCentreOf(new BuildingLocationId(slot))));
            for (var slot = 0; slot < 12; slot++)
            {
                // Back to the whole factory, as the view stands after a card was opened.
                for (var i = 0; i < 8; i++)
                {
                    view.ZoomAtScreenPosition(-1f, new Vector2(Screen.width, Screen.height) * 0.5f);
                }

                if (shell.SelectedSlot == slot)
                {
                    // Another machine's card, so that the tap has to change something.
                    Assert.That(bootstrap.ShellPresenter.OpenSlot((slot + 1) % 12), Is.True);
                    yield return Settle();
                }

                yield return Frames(30);
                Assert.That(shell.IsCardOpen, Is.True, "the card is open before the tap on location " + (slot + 1));
                var size = Measure(slot, out var centre);
                report.Append(FormattableString.Invariant($" {slot + 1}: {size:0}"));
                // The player's own gestures: spread two fingers in the middle of the part the interface leaves free, then drag the machine there; closer again while the machine is still small.
                // Both start on a free point, because the game ignores a gesture that begins on the interface.
                for (var closer = 1; closer <= 3 && size < 44f; closer++)
                {
                    var freeRows = Enumerable.Range(0, 64).Select(i => new Vector2(Screen.width * 0.4f, Screen.height * (i + 0.5f) / 64f)).Where(p => !OverUi(p)).ToArray();
                    var free = new Vector2(Screen.width * 0.4f, freeRows.Average(p => p.y));
                    Assert.That(OverUi(free), Is.False, "the gesture starts on a free point");
                    view.ZoomAtScreenPosition(1f, free);
                    yield return Frames(30);
                    view.PanByScreenDelta(free - PadOf(slot));
                    yield return Frames(30);
                    size = Measure(slot, out centre);
                    report.Append(FormattableString.Invariant($" (closer {closer}: {size:0})"));
                }

                if (size < 44f)
                {
                    wrong.Add(FormattableString.Invariant($"location {slot + 1}: the largest free square is {size:0} points"));
                    continue;
                }

                var tap = (Vector2)camera.ScreenToWorldPoint(new Vector3(centre.x, centre.y, -camera.transform.position.z));
                bootstrap.ShellPresenter.HandleWorldTap(tap);
                yield return Settle();
                if (shell.SelectedSlot != slot)
                {
                    wrong.Add("a tap on location " + (slot + 1) + " opened " + (shell.SelectedSlot + 1));
                }

                foreach (var button in new[] { "machine-card-upgrade", "machine-card-details", "machine-card-close" }.Select(name => documentRoot.Q<Button>(name)))
                {
                    var bounds = button.worldBound;
                    if (panel.Pick(bounds.center) != button || bounds.width < 43.9f || bounds.height < 43.9f)
                    {
                        wrong.Add(FormattableString.Invariant($"card of {slot + 1}: {button.name} {bounds.width:0} x {bounds.height:0} or covered"));
                    }
                }
            }

            // The controls that stay on the screen beside the card.
            var beside = new VisualElement[] { shell.CashButton, shell.StoreButton, shell.SettingsButton, shell.AttentionButton, shell.HubEntryButton, shell.OverdriveButton, shell.OreVein.Root }
                .Where(e => e.worldBound.width > 0f && e.resolvedStyle.visibility == Visibility.Visible).ToArray();
            report.Append(" beside the card: " + string.Join(", ", beside.Select(e => e.name)));
            Assert.That(beside.Length, Is.GreaterThanOrEqualTo(4), report.ToString());
            foreach (var control in beside)
            {
                var bounds = control.worldBound;
                var picked = panel.Pick(bounds.center);
                if (picked == null || (picked != control && !control.Contains(picked)) || bounds.width < 43.9f || bounds.height < 43.9f)
                {
                    wrong.Add(FormattableString.Invariant($"{control.name} {bounds.width:0} x {bounds.height:0}, a tap reaches {picked?.name}"));
                }
            }

            TestContext.WriteLine(report);
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong) + "\n" + report);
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
