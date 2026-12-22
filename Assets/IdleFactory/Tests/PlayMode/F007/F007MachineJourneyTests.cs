#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using IdleFactory.Unity.Presentation;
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

        private F007R3BlobMachineAdapter Adapter => run.Bootstrap.SlotGrid.R3BlobAdapter;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            root = RunSceneRun.NewRoot();
            yield return Launch(new RunSceneClock());
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return run.Stop();
            RunSceneRun.DeleteRoot(root);
            SpriteMaterialPolicy.Explicit = null;
        }

        private static byte[] RichContent()
        {
            var text = Encoding.UTF8.GetString(RunSceneRun.IronBytes());
            text = new Regex("\"initialUnlocks\"\\s*:\\s*\\[[^\\]]*\\]").Replace(text,
                "\"initialUnlocks\": [\"iron.ore\", \"iron.bar\", \"iron.plate\", \"iron.gear\", \"machine.miner\", \"machine.smelter\", \"machine.press\", \"machine.assembler\"]", 1);
            text = new Regex("\"startingCash\"\\s*:\\s*\\d+").Replace(text, "\"startingCash\": 4000000000000", 1);
            return Encoding.UTF8.GetBytes(text);
        }

        private IEnumerator Launch(RunSceneClock clock)
        {
            run = new RunSceneRun(root, clock);
            yield return run.Start(RichContent);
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
                Assert.That(built.IsSuccess, Is.True, "location " + (slot + 1));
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
    }
}
#endif
