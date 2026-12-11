using System.Collections;
using System.Collections.Generic;
using System.Linq;
using IdleFactory.Run.Application;
using IdleFactory.Unity.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

#if UNITY_EDITOR
namespace IdleFactory.Tests.PlayMode
{
    /// <summary>
    /// T657 (F007 FR-036, decision condition 2): the machine card does not jump. The "Store is full" line keeps its space when it is hidden, so the card
    /// height and the Upgrade, Details and Close positions are the same with the store empty and with the store full, at 100 % and 200 % text. The classes are
    /// phoneP-card (360 x 640 points, which is 720 x 1280 px at 2x) and 640 x 360. The card is the shared shell's, so the look profile does not change it. The hidden
    /// line is hidden with visibility (not display none), cannot be picked or focused, and carries no tooltip.
    /// </summary>
    public sealed class MachineCardStorageLineTests
    {
        private const long Millisecond = RunSession.TicksPerMs;
        private const float Tolerance = 0.5f;
        private readonly List<CardHarness> harnesses = new List<CardHarness>();

        public static IEnumerable<ShellScreen> Screens() =>
            ShellScreens.All().Where(screen => screen.Name == "phone-portrait 360x640" || screen.Name == "phone-landscape 640x360");

        public static IEnumerable<int> Percents() => new[] { 100, 200 };

        [TearDown]
        public void TearDown()
        {
            foreach (var item in harnesses)
            {
                item.Dispose();
            }

            harnesses.Clear();
        }

        [UnityTest]
        public IEnumerator TheCardAndItsButtonsDoNotMoveWhenTheStoreFillsAndTheLineAppears(
            [ValueSource(nameof(Screens))] ShellScreen screen, [ValueSource(nameof(Percents))] int percent)
        {
            CardHarness h = null;
            yield return CardHarness.Create(screen, percent, RunShellFixtures.ComfortableCash * 100_000L, built => h = built, unlockEverything: true);
            harnesses.Add(h);
            var where = $"{screen} @{percent}%";
            h.Build(0, "machine.miner");
            yield return h.OpenCard(0);
            var card = h.Card;

            // The store is empty: no cause line is shown, but the line keeps its space and is out of reach.
            Assert.That(card.CauseLabel.style.visibility.value, Is.EqualTo(Visibility.Hidden), where + ": the line is hidden by visibility");
            Assert.That(card.CauseLabel.style.display.value, Is.EqualTo(DisplayStyle.Flex), where + ": and not removed from the layout (display none)");
            Assert.That(card.CauseLabel.pickingMode, Is.EqualTo(PickingMode.Ignore), where + ": a hidden line takes no pointer events");
            Assert.That(card.CauseLabel.focusable, Is.False, where + ": and no focus");
            Assert.That(card.CauseLabel.tooltip, Is.Empty, where + ": and no description for a reader");
            Assert.That(card.CauseLabel.resolvedStyle.height, Is.GreaterThan(0f), where + ": the reserved line has height");
            yield return Scrolled(card);
            var before = Measure(card);

            Assert.That(h.Commands.SetAutoSell("iron.ore", false).IsSuccess, Is.True);
            for (var i = 0; i < 400 && !StorageFull(h); i++)
            {
                Assert.That(h.Session.Advance(25_000L * Millisecond).IsSuccess, Is.True);
            }

            Assert.That(StorageFull(h), Is.True, where + ": the Miner fills the store");
            h.Shell.RefreshCard();
            yield return ShellRig.Settle();
            Assert.That(card.CauseLabel.style.visibility.value, Is.EqualTo(Visibility.Visible), where + ": the store-full line shows");
            Assert.That(card.CauseLabel.text, Is.EqualTo(MachineCardCopy.StoreFull), where);
            Assert.That(card.CauseLabel.pickingMode, Is.EqualTo(PickingMode.Position), where);
            yield return Scrolled(card);
            var after = Measure(card);

            Assert.That(after.CardHeight, Is.EqualTo(before.CardHeight).Within(Tolerance), where + ": the card height did not change");
            Assert.That(after.CardTop, Is.EqualTo(before.CardTop).Within(Tolerance), where + ": the card did not move up or down");
            Assert.That(after.CauseHeight, Is.EqualTo(before.CauseHeight).Within(Tolerance), where + ": the line has the same height hidden and shown");
            for (var i = 0; i < before.Buttons.Length; i++)
            {
                Assert.That(after.Buttons[i].yMin, Is.EqualTo(before.Buttons[i].yMin).Within(Tolerance), where + ": button " + i + " did not move (y)");
                Assert.That(after.Buttons[i].xMin, Is.EqualTo(before.Buttons[i].xMin).Within(Tolerance), where + ": button " + i + " did not move (x)");
                Assert.That(after.Buttons[i].height, Is.EqualTo(before.Buttons[i].height).Within(Tolerance), where + ": button " + i + " kept its height");
            }
        }

        private static IEnumerator Scrolled(MachineCard card)
        {
            card.More.scrollOffset = Vector2.zero;
            yield return ShellRig.Settle();
        }

        private static bool StorageFull(CardHarness h)
        {
            var machine = h.MachineAt(0);
            var diagnosis = RunSnapshots.Rates(h.Session).Machines.First(item => item.InstanceId == machine.InstanceId);
            return diagnosis.Blockers.Any(blocker => blocker.Kind == MachineBlocker.StorageFull);
        }

        private static Geometry Measure(MachineCard card) => new Geometry
        {
            CardHeight = card.Root.worldBound.height,
            CardTop = card.Root.worldBound.yMin,
            CauseHeight = card.CauseLabel.worldBound.height,
            Buttons = new[] { card.UpgradeButton.worldBound, card.DetailsButton.worldBound, card.CloseButton.worldBound },
        };

        private struct Geometry
        {
            public float CardHeight;
            public float CardTop;
            public float CauseHeight;
            public Rect[] Buttons;
        }
    }
}
#endif
