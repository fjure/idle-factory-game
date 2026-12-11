using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using IdleFactory.Run.Application;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using static IdleFactory.Tests.PlayMode.RunShellLayoutAssertions;

#if UNITY_EDITOR
namespace IdleFactory.Tests.PlayMode
{
    /// <summary>
    /// T534 (FR-016, FR-019, FR-034, SC-002, research R10, OD-9b UI/UX C2, C4, C5): the docked machine card. First view and Upgrade without scrolling at 200 %
    /// with worst-case copy on every screen class (including 640x360), the docked layouts, in-place upgrade with focus kept, the world effect or the static
    /// one-second highlight (FR-034), the stale-action line, the removed-machine close, the models (P2-F10, P2-F12, P2-F13) and the 48 pt targets.
    /// </summary>
    public sealed class MachineCardTests
    {
        private readonly List<CardHarness> harnesses = new List<CardHarness>();
        private readonly List<GameObject> tapObjects = new List<GameObject>();
        private readonly List<RunShellPresenter> presenters = new List<RunShellPresenter>();
        private CardHarness h;

        public static IEnumerable<ShellScreen> Screens() => ShellScreens.All();

        public static IEnumerable<int> Percents() => new[] { 100, 200 };

        [TearDown]
        public void TearDown()
        {
            foreach (var item in harnesses)
            {
                item.Dispose();
            }

            foreach (var presenter in presenters)
            {
                presenter.Dispose();
            }

            foreach (var item in tapObjects)
            {
                if (item != null)
                {
                    UnityEngine.Object.DestroyImmediate(item);
                }
            }

            presenters.Clear();
            tapObjects.Clear();
            harnesses.Clear();
            h = null;
        }

        private static ShellScreen PhoneScreen() =>
            ShellScreens.All().First(screen => screen.Name.StartsWith("phone-portrait 390", StringComparison.Ordinal));

        private IEnumerator Make(
            ShellScreen screen, int percent, long cash, bool reduced = false, bool effects = false, int level = 1, bool unlockEverything = false)
        {
            CardHarness made = null;
            yield return CardHarness.Create(screen, percent, cash, built => made = built, reduced, effects, level, unlockEverything);
            harnesses.Add(made);
            h = made;
        }

        private static long MinerCost => RunShellFixtures.MinerCost;

        private VisualElement FocusedElement => h.Shell.Root.panel.focusController.focusedElement as VisualElement;

        // ---------------------------------------------------------------------------------------------------
        // First view
        // ---------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator TheFirstViewShowsNameStateAndUpgradeWithTheCostInsideTheButton()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash);
            h.Build(0, "machine.miner");
            yield return h.OpenCard(0);

            var card = h.Card;
            Assert.That(h.Shell.IsCardOpen, Is.True);
            Assert.That(h.Shell.CardSlot, Is.EqualTo(0));
            Assert.That(h.Shell.SelectedSlot, Is.EqualTo(0), "selection drives the camera");
            Assert.That(card.NameLabel.text, Is.EqualTo("Miner - level 1"));
            Assert.That(card.StateLabel.text, Is.EqualTo("Running"));
            Assert.That(card.UpgradeButton.text, Does.StartWith("Upgrade: $"), "the cost is inside the button");
            Assert.That(PanelScaffold.IsDisabled(card.UpgradeButton), Is.False);
            Assert.That(card.CauseLabel.style.visibility.value, Is.EqualTo(Visibility.Hidden), "a running machine shows no cause line (T657: it keeps its space, hidden by visibility)");
            Assert.That(card.Root.Q<VisualElement>("machine-remove"), Is.Null, "Remove is not on the card (FR-019)");
            Assert.That(card.Root.Query<Button>().ToList().Any(button => button.text == "Remove"), Is.False);
            Assert.That(card.DetailsButton.text, Does.StartWith("Details"));
            Assert.That(card.CloseButton.tooltip, Is.EqualTo("Close machine card"), "the icon-only close has its accessible name");
        }

        [UnityTest]
        public IEnumerator AnUnaffordableUpgradeShowsTheShortfallInsideTheButtonAndKeepsItsReason()
        {
            yield return Make(PhoneScreen(), 100, MinerCost);
            h.Build(0, "machine.miner");
            yield return h.OpenCard(0);

            var card = h.Card;
            var next = h.MachineAt(0).NextUpgrade;
            Assert.That(next.Affordable, Is.False);
            Assert.That(card.UpgradeButton.text, Does.Contain("Need $"), "the shortfall is inside the button");
            Assert.That(PanelScaffold.IsDisabled(card.UpgradeButton), Is.True, "the one disabled state");
            Assert.That(card.UpgradeButton.tooltip, Does.Contain("Unavailable"), "the reason is the accessible description, not only colour");
            var cash = h.Session.ReadCash();
            
            CardHarness.Press(card.UpgradeButton);
            Assert.That(card.InlineLabel.text, Is.EqualTo(RunRejectionCopy.For(RunReasons.CashInsufficient)), "the press answers with a visible reason line under Upgrade (P2-F19); before it the shortfall is already in the button text");
            Assert.That(card.InlineLabel.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(h.Session.ReadCash(), Is.EqualTo(cash));
            Assert.That(h.MachineAt(0).Level, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ThePausedMachineNamesItsCauseFromTheModelWithTheResourceIcon()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash * 4, unlockEverything: true, level: 2);
            h.Build(0, "machine.smelter");
            yield return h.OpenCard(0);
            h.Session.Advance(2_000L * RunSession.TicksPerMs);
            h.Shell.RefreshCard();
            yield return ShellRig.Settle();

            var card = h.Card;
            Assert.That(card.VisualState, Is.EqualTo(MachineVisualState.MissingInput));
            Assert.That(card.StateLabel.text, Is.EqualTo("Paused"));
            var presentation = card.Model.Get(new BuildingLocationId(0));
            Assert.That(presentation.LimitingResourceId, Is.Not.Null, "the limiting resource comes from the presentation model (P2-F13)");
            Assert.That(card.CauseLabel.text, Does.StartWith(AttentionModel.ShortOnCopy("Iron Ore")), "the copy comes from the attention model, not derived again");
            var iconKey = h.Session.Catalog.Resources[presentation.LimitingResourceId].PresentationKey;
            if (ContractsPanelTestSupport.Icon(iconKey) != null)
            {
                Assert.That(card.CauseLabel.style.backgroundImage.value.sprite, Is.Not.Null, "the cause line carries the resource icon");
            }
            Assert.That(card.CauseLabel.style.display.value, Is.EqualTo(DisplayStyle.Flex));
        }

        [UnityTest]
        public IEnumerator ASwitchedOffMachineSaysSoAndPointsToDetails()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash);
            var id = h.Build(0, "machine.miner");
            Assert.That(h.Commands.SetActive(id, false).IsSuccess, Is.True);
            yield return h.OpenCard(0);

            Assert.That(h.Card.StateLabel.text, Is.EqualTo("Switched off"));
            Assert.That(h.Card.CauseLabel.text, Is.EqualTo(MachineCardCopy.SwitchedOffCause));
        }

        // ---------------------------------------------------------------------------------------------------
        // In place, focus, responses
        // ---------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator UpgradeHappensInPlaceAndFocusStaysOnUpgrade()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash * 4);
            h.Build(0, "machine.miner");
            yield return h.OpenCard(0);
            var card = h.Card;
            card.UpgradeButton.Focus();
            Assert.That(FocusedElement, Is.SameAs(card.UpgradeButton));
            var cash = h.Session.ReadCash();

            CardHarness.Press(card.UpgradeButton);
            yield return ShellRig.Settle();

            Assert.That(h.MachineAt(0).Level, Is.EqualTo(2), "the upgrade went through RunCommands");
            Assert.That(h.Session.ReadCash(), Is.LessThan(cash));
            Assert.That(h.Shell.IsCardOpen, Is.True, "the card stays open");
            Assert.That(card.NameLabel.text, Does.Contain("level 2"), "the card updated in place");
            Assert.That(FocusedElement, Is.SameAs(card.UpgradeButton), "focus stays on Upgrade");
            Assert.That(h.Shell.FocusRingTarget, Is.SameAs(card.UpgradeButton), "the shell focus ring surrounds Upgrade");
            Assert.That(card.InlineLabel.style.display.value, Is.EqualTo(DisplayStyle.None));
        }

        [UnityTest]
        public IEnumerator ASuccessfulUpgradeSpawnsTheGlintThroughTheEffectSinkWhenMotionIsOn()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash * 4, effects: true);
            h.Build(0, "machine.miner");
            yield return h.OpenCard(0);

            CardHarness.Press(h.Card.UpgradeButton);

            Assert.That(h.Effects.Spawned, Is.EqualTo(new[] { (MachineResponseKind.UpgradeGlint, 0) }), "the UpgradeGlint goes to the EffectPool seam");
            Assert.That(h.Feedback.LastWasWorldEffect, Is.True);
            Assert.That(h.Card.IsHighlighted, Is.False, "motion on and a sink wired: no static highlight");
        }

        [UnityTest]
        public IEnumerator UnderReducedMotionNoEffectSpawnsAndAnUpgradeShowsAStaticOneSecondHighlight()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash * 4, reduced: true, effects: true);
            h.Build(0, "machine.miner");
            yield return h.OpenCard(0);
            h.Card.HighlightSeconds = 0.25f;

            CardHarness.Press(h.Card.UpgradeButton);

            Assert.That(h.Effects.Spawned, Is.Empty, "no effect spawns under reduced motion (FR-034)");
            Assert.That(h.Feedback.LastWasWorldEffect, Is.False);
            Assert.That(h.Card.IsHighlighted, Is.True, "the response is a static highlight");
            Assert.That(h.Card.UpgradeButton.worldBound.height, Is.GreaterThan(0f));
            var before = h.Card.Root.worldBound;
            yield return ShellRig.Settle();
            Assert.That(h.Card.Root.worldBound, Is.EqualTo(before), "nothing moves: the highlight changes colour only");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(h.Card.IsHighlighted, Is.False, "the highlight ends after its second");
        }

        [UnityTest]
        public IEnumerator ASinkWiredAfterTheCardWasComposedStillReceivesTheEffect()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash * 8);
            h.Build(0, "machine.miner");
            yield return h.OpenCard(0);

            // T529 wires the pool after the panels exist: the sink is late-bound on the shared policy, not captured at composition.
            var sink = new RecordingEffects();
            h.Feedback.Effects = sink;
            CardHarness.Press(h.Card.UpgradeButton);
            Assert.That(sink.Spawned, Is.EqualTo(new[] { (MachineResponseKind.UpgradeGlint, 0) }), "motion on: the late sink got the glint");
            Assert.That(h.Card.IsHighlighted, Is.False);

            h.Reduced = true;
            CardHarness.Press(h.Card.UpgradeButton);
            Assert.That(sink.Spawned.Count, Is.EqualTo(1), "reduced motion: no spawn even with the sink wired");
            Assert.That(h.Card.IsHighlighted, Is.True, "the static highlight instead");
        }

        [UnityTest]
        public IEnumerator WithoutAWorldSinkTheResponseIsTheStaticHighlightAlso()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash * 4);
            h.Build(0, "machine.miner");
            yield return h.OpenCard(0);

            CardHarness.Press(h.Card.UpgradeButton);

            Assert.That(h.Feedback.Responses, Is.EqualTo(1));
            Assert.That(h.Feedback.LastKind, Is.EqualTo(MachineResponseKind.UpgradeGlint));
            Assert.That(h.Card.IsHighlighted, Is.True, "until T529 wires the pool the player still gets a response");
        }

        [UnityTest]
        public IEnumerator ASwitchOnInDetailsAnswersWithARestrainedEffectOrTheStaticHighlight()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash, effects: true);
            var id = h.Build(0, "machine.miner");
            Assert.That(h.Commands.SetActive(id, false).IsSuccess, Is.True);
            yield return h.OpenCard(0);
            CardHarness.Press(h.Card.DetailsButton);
            yield return ShellRig.Settle();

            CardHarness.Press(h.Details.ActiveButton);
            Assert.That(h.Effects.Spawned, Is.EqualTo(new[] { (MachineResponseKind.SwitchOn, 0) }));
            Assert.That(h.Details.IsHighlighted, Is.False);

            h.Reduced = true;
            h.Details.HighlightSeconds = 0.25f;
            CardHarness.Press(h.Details.ActiveButton); // switch off: no response
            Assert.That(h.Effects.Spawned.Count, Is.EqualTo(1));
            CardHarness.Press(h.Details.ActiveButton); // switch on again under reduced motion
            Assert.That(h.Effects.Spawned.Count, Is.EqualTo(1), "no effect under reduced motion");
            Assert.That(h.Details.IsHighlighted, Is.True, "a static one-second highlight instead");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(h.Details.IsHighlighted, Is.False);
        }

        // ---------------------------------------------------------------------------------------------------
        // Stale and removed
        // ---------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator AStaleActionShowsAnInlineLineAndNeverExecutes()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash * 4);
            var id = h.Build(0, "machine.miner");
            yield return h.OpenCard(0);
            var cash = h.Session.ReadCash();
            var removed = h.Commands.Remove(id, true);
            Assert.That(removed.IsSuccess, Is.True, "the machine is removed behind the card's back");
            var cashAfterRemoval = h.Session.ReadCash();
            Assert.That(cashAfterRemoval, Is.GreaterThan(cash - 1), "the refund is not an upgrade charge");

            CardHarness.Press(h.Card.UpgradeButton);

            Assert.That(h.Card.InlineLabel.text, Is.Not.Empty, "the stale action shows its rejection copy inline");
            Assert.That(h.Session.ReadCash(), Is.EqualTo(cashAfterRemoval), "the stale action charged nothing");
            Assert.That(RunSnapshots.Factory(h.Session).Machines, Is.Empty, "nothing was upgraded, rebuilt or resurrected");
        }

        [UnityTest]
        public IEnumerator ARemovedMachineClosesTheCardWithANotice()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash);
            var id = h.Build(0, "machine.miner");
            yield return h.OpenCard(0);
            h.Card.UpgradeButton.Focus();
            Assert.That(h.Commands.Remove(id, true).IsSuccess, Is.True);

            h.Shell.RefreshCard();
            yield return ShellRig.Settle();

            Assert.That(h.Shell.IsCardOpen, Is.False, "the card closes");
            Assert.That(h.Shell.SelectedSlot, Is.EqualTo(-1));
            Assert.That(h.Shell.NoticeText, Is.EqualTo(MachineCardCopy.Gone), "and says why");
            Assert.That(FocusedElement, Is.SameAs(h.Shell.LocationStop), "focus returns to the location, not to a hidden control");
        }

        [UnityTest]
        public IEnumerator AReplacedMachineAtTheSameLocationClosesTheCardToo()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash * 4);
            var id = h.Build(0, "machine.miner");
            yield return h.OpenCard(0);
            Assert.That(h.Commands.Remove(id, true).IsSuccess, Is.True);
            h.Build(0, "machine.miner");

            h.Shell.RefreshCard();

            Assert.That(h.Shell.IsCardOpen, Is.False, "another instance stands at the location: the card does not silently switch to it");
            Assert.That(h.Shell.NoticeText, Is.EqualTo(MachineCardCopy.Gone));
        }

        [UnityTest]
        public IEnumerator TheSlotRouteClosesTheCardWhenTheLocationBecomesEmpty()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash);
            var id = h.Build(0, "machine.miner");
            yield return h.OpenCard(0);
            Assert.That(h.Commands.Remove(id, true).IsSuccess, Is.True);

            h.Shell.UpdateSlotRoute(0, SlotCondition.Empty);

            Assert.That(h.Shell.IsCardOpen, Is.False);
            Assert.That(h.Shell.NoticeText, Is.EqualTo(MachineCardCopy.Gone));
        }

        // ---------------------------------------------------------------------------------------------------
        // Models (P2-F10, P2-F12)
        // ---------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator TheModelRefreshesEveryFrameSoADeltaIsNeverRepeated()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash);
            h.Build(0, "machine.miner");
            yield return h.OpenCard(0);
            h.Session.Advance(RunShellFixtures.CycleMs("machine.miner") * 2L * RunSession.TicksPerMs);
            h.Shell.RefreshCard();
            var first = h.Card.Model.Get(new BuildingLocationId(0)).CompletionsDelta;
            Assert.That(first, Is.GreaterThan(0), "completions since the last refresh are reported once");

            for (var frame = 0; frame < 4; frame++)
            {
                h.Shell.RefreshCard();
                Assert.That(h.Card.Model.Get(new BuildingLocationId(0)).CompletionsDelta, Is.EqualTo(0), "frame " + frame + ": the same delta is not read again");
            }
        }

        [UnityTest]
        public IEnumerator ASessionReplaceOrAnOfflineReturnResetsTheBaselineAndReportsNoDelta()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash);
            h.Build(0, "machine.miner");
            yield return h.OpenCard(0);
            h.Session.Advance(RunShellFixtures.CycleMs("machine.miner") * 3L * RunSession.TicksPerMs);

            h.Card.ResetModels(true);
            h.Shell.RefreshCard();

            Assert.That(h.Card.Model.Get(new BuildingLocationId(0)).CompletionsDelta, Is.EqualTo(0), "the refresh after an offline return reports no delta");
            h.Session.Advance(RunShellFixtures.CycleMs("machine.miner") * 2L * RunSession.TicksPerMs);
            h.Shell.RefreshCard();
            Assert.That(h.Card.Model.Get(new BuildingLocationId(0)).CompletionsDelta, Is.GreaterThan(0), "later completions count again");
        }

        // ---------------------------------------------------------------------------------------------------
        // Docked layouts
        // ---------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator TheCardIsDockedPerClassAndNeverCoversTheWorld([ValueSource(nameof(Screens))] ShellScreen screen, [ValueSource(nameof(Percents))] int percent)
        {
            yield return Make(screen, percent, RunShellFixtures.ComfortableCash);
            h.Build(0, "machine.miner");
            yield return h.OpenCard(0);

            var shell = h.Shell;
            var card = h.Card.Root.worldBound;
            var world = shell.WorldColumn.worldBound;
            var safe = h.Rig.SafeRect();
            var context = $"{screen} @{percent}%";
            Assert.That(IsDisplayed(h.Card.Root), Is.True, context);
            AssertWithin(safe, card, context + ": the card stays inside the safe area");
            Assert.That(Intersects(card, world), Is.False, context + ": the card never covers the world column");
            // T537: on a phone in landscape the persistent columns step aside, so the side column takes the full height (its width is the 40 % check below).
            Assert.That(card.height, Is.LessThan(safe.height * (screen.Expected == FactoryHudLayout.CompactLandscape ? 1.01f : 0.95f)).And.GreaterThan(0f), context + ": the card is docked, not a full-screen fill");

            if (screen.Expected == FactoryHudLayout.CompactPortrait)
            {
                Assert.That(h.Card.Root.parent.name, Is.EqualTo("run-main"), context);
                Assert.That(card.width, Is.EqualTo(safe.width).Within(1f), context + ": a bottom band across the width");
                Assert.That(card.yMin, Is.GreaterThanOrEqualTo(world.yMax - 0.5f), context + ": below the world");
                Assert.That(card.yMax, Is.LessThanOrEqualTo(shell.ActionBar.worldBound.yMin + 0.5f), context + ": above the action bar");
                var allowed = RunShellDocument.CardBandFraction(percent);
                Assert.That(card.height, Is.LessThanOrEqualTo(safe.height * allowed + 0.5f), context + ": the band cap (30 % up to 140 % text, 45 % hard cap above)");
            }
            else if (screen.Expected == FactoryHudLayout.CompactLandscape)
            {
                Assert.That(h.Card.Root.parent.name, Is.EqualTo("run-main"), context);
                Assert.That(card.width / safe.width, Is.EqualTo(0.4f).Within(0.02f), context + ": a side column of about 40 % of the width");
                Assert.That(card.xMin, Is.GreaterThanOrEqualTo(world.xMax - 0.5f), context + ": beside the world");
            }
            else
            {
                Assert.That(h.Card.Root.parent, Is.SameAs(shell.PanelHost), context + ": the side panel");
                Assert.That(card.xMin, Is.GreaterThanOrEqualTo(world.xMax - 0.5f), context + ": beside the world");
            }

            AssertShellLayout(h.Rig, "card open");
        }

        [UnityTest]
        public IEnumerator ThePortraitBandStaysWithinThirtyPercentAtNormalText([ValueSource(nameof(Screens))] ShellScreen screen)
        {
            if (screen.Expected != FactoryHudLayout.CompactPortrait)
            {
                Assert.Pass("The 30 % band applies to phone portrait.");
            }

            foreach (var percent in new[] { 100, 120, 140 })
            {
                yield return Make(screen, percent, RunShellFixtures.ComfortableCash);
                h.Build(0, "machine.miner");
                yield return h.OpenCard(0);
                var safe = h.Rig.SafeRect();
                Assert.That(h.Card.Root.worldBound.height, Is.LessThanOrEqualTo(safe.height * 0.30f + 0.5f), $"{screen} @{percent}%: at most 30 % of the safe height");
                AssertWithin(h.Card.Root.worldBound, h.Card.UpgradeButton.worldBound, $"{screen} @{percent}%: Upgrade is in the first view");
                h.Dispose();
                harnesses.Remove(h);
            }
        }

        [UnityTest]
        public IEnumerator UpgradeStaysInTheFirstViewAtTwoHundredPercentWithWorstCaseCopy([ValueSource(nameof(Screens))] ShellScreen screen)
        {
            yield return Make(screen, 200, RunShellFixtures.ComfortableCash * 8, unlockEverything: true, level: 3);
            h.Build(0, "machine.assembler");
            yield return h.OpenCard(0);
            var card = h.Card;

            // Worst-case copy on every line: the longest name and level, the longest state, an unaffordable Upgrade with the largest
            // numbers (cost and shortfall), the longest cause and a stale-action line.
            card.NameLabel.text = "Assembler - level 999";
            card.StateLabel.text = MachineCardCopy.SwitchedOff;
            card.UpgradeButton.text = "Upgrade: $999.9Qa\nNeed $999.9Qa";
            PanelScaffold.SetDisabled(card.UpgradeButton, true, "Not enough Cash. Need $999.9Qa more.");
            card.CauseLabel.text = MachineCardCopy.WaitingCause;
            card.CauseLabel.style.display = DisplayStyle.Flex;
            card.InlineLabel.text = RunRejectionCopy.For(RunReasons.CashInsufficient) + " Need $999.9Qa more.";
            card.InlineLabel.style.display = DisplayStyle.Flex;
            yield return ShellRig.Settle();

            var context = $"{screen} @200%";
            var cardRect = card.Root.worldBound;
            AssertWithin(h.Rig.SafeRect(), cardRect, context + ": the card inside the safe area");
            AssertWithin(cardRect, card.NameLabel.worldBound, context + ": the name is in the first view");
            AssertWithin(cardRect, card.StateLabel.worldBound, context + ": the state is in the first view");
            AssertWithin(cardRect, card.UpgradeButton.worldBound, context + ": Upgrade is in the first view, no scrolling needed");
            Assert.That(card.UpgradeButton.worldBound.height, Is.GreaterThanOrEqualTo(48f - Tolerance), context + ": Upgrade is a 48 pt target");
            Assert.That(card.More.scrollOffset.y, Is.EqualTo(0f), context + ": nothing was scrolled to reach Upgrade");
            Assert.That(h.Shell.Root.panel.Pick(card.UpgradeButton.worldBound.center), Is.SameAs(card.UpgradeButton), context + ": Upgrade is the element a tap reaches (not clipped)");
            Assert.That(Intersects(card.NameLabel.worldBound, card.UpgradeButton.worldBound), Is.False, context);
            Assert.That(Intersects(card.StateLabel.worldBound, card.UpgradeButton.worldBound), Is.False, context);
            if (screen.Expected == FactoryHudLayout.CompactPortrait)
            {
                Assert.That(cardRect.height, Is.LessThanOrEqualTo(h.Rig.SafeRect().height * 0.45f + 0.5f), context + ": the 45 % hard cap");
            }
        }

        [UnityTest]
        public IEnumerator EveryCardControlIsAtLeastFortyEightPointsAtTheLargestText([ValueSource(nameof(Screens))] ShellScreen screen, [ValueSource(nameof(Percents))] int percent)
        {
            yield return Make(screen, percent, RunShellFixtures.ComfortableCash);
            h.Build(0, "machine.miner");
            yield return h.OpenCard(0);
            // The scroll area below Upgrade may need a scroll to reach the Details control at the largest text; scroll it into view first.
            h.Card.More.ScrollTo(h.Card.DetailsButton);
            yield return ShellRig.Settle();

            foreach (var button in new[] { h.Card.UpgradeButton, h.Card.DetailsButton, h.Card.CloseButton })
            {
                Assert.That(button.worldBound.width, Is.GreaterThanOrEqualTo(48f - Tolerance), $"{screen} @{percent}%: {button.name} width");
                Assert.That(button.worldBound.height, Is.GreaterThanOrEqualTo(48f - Tolerance), $"{screen} @{percent}%: {button.name} height");
            }
        }

        // T535 (A-1 re-run R-1, A-2 U-A5, A-4 U-A6): Details is the first control of the scrolling part, spans its width and never moves with the cause
        // line (it is the first control of the scrolling part); the shortfall shows once, in the Upgrade button.
        [UnityTest]
        public IEnumerator DetailsKeepsOnePlaceIsNeverASliverAndTheShortfallShowsOnce(
            [ValueSource(nameof(Screens))] ShellScreen screen, [ValueSource(nameof(Percents))] int percent)
        {
            // An unaffordable upgrade (shortfall inside the button) on a running machine: no cause line.
            yield return Make(screen, percent, MinerCost);
            var id = h.Build(0, "machine.miner");
            yield return h.OpenCard(0);
            var where = $"{screen} @{percent}%";
            var card = h.Card;
            Assert.That(card.CauseLabel.style.visibility.value, Is.EqualTo(Visibility.Hidden), where);
            Assert.That(card.UpgradeButton.text, Does.Contain("Need $"), where + ": the shortfall is inside the button");
            Assert.That(card.InlineLabel.style.display.value, Is.EqualTo(DisplayStyle.None), where + ": and not repeated in a second line (A-4)");
            card.More.scrollOffset = Vector2.zero;
            yield return ShellRig.Settle();
            var offset = card.DetailsButton.worldBound.yMin - card.More.contentViewport.worldBound.yMin;
            var first = card.DetailsButton.worldBound;
            Assert.That(first.width, Is.GreaterThanOrEqualTo(48f - Tolerance), where + ": not a sliver");
            Assert.That(first.height, Is.GreaterThanOrEqualTo(48f - Tolerance), where);
            var viewport = card.More.contentViewport.worldBound;
            Assert.That(first.xMin, Is.GreaterThanOrEqualTo(viewport.xMin - Tolerance), where + ": Details left edge");
            Assert.That(first.xMax, Is.LessThanOrEqualTo(viewport.xMax + Tolerance), where + ": Details right edge");

            // Switched off: the cause line appears below Details. Details stayed where it was, relative to Upgrade, and is still whole.
            Assert.That(h.Commands.SetActive(id, false).IsSuccess, Is.True);
            h.Shell.RefreshCard();
            yield return ShellRig.Settle();
            Assert.That(card.CauseLabel.style.display.value, Is.EqualTo(DisplayStyle.Flex), where);
            Assert.That(card.CauseLabel.worldBound.yMin, Is.GreaterThanOrEqualTo(card.DetailsButton.worldBound.yMax - Tolerance), where + ": the cause is below Details");
            card.More.scrollOffset = Vector2.zero;
            yield return ShellRig.Settle();
            var second = card.DetailsButton.worldBound;
            Assert.That(second.yMin - card.More.contentViewport.worldBound.yMin, Is.EqualTo(offset).Within(0.5f), where + ": Details is still the first control of the scrolling part");
            Assert.That(second.xMin, Is.EqualTo(first.xMin).Within(0.5f), where);
            Assert.That(second.width, Is.GreaterThanOrEqualTo(48f - Tolerance), where + ": still not a sliver (a scrollbar may take a few points)");
            Assert.That(second.xMax, Is.LessThanOrEqualTo(card.More.contentViewport.worldBound.xMax + Tolerance), where + ": not clipped at the right edge (A-1)");
        }

        [UnityTest]
        public IEnumerator DetailsIsReachableWithoutLeavingTheCardAtEveryClass([ValueSource(nameof(Screens))] ShellScreen screen)
        {
            yield return Make(screen, 200, RunShellFixtures.ComfortableCash);
            h.Build(0, "machine.miner");
            yield return h.OpenCard(0);
            h.Card.DetailsButton.Focus();
            yield return ShellRig.Settle();

            // Focus scrolls the control into view (the scroll area below Upgrade), so the keyboard reaches Details at any text scale.
            var viewport = h.Card.More.contentViewport.worldBound;
            Assert.That(viewport.Contains(h.Card.DetailsButton.worldBound.center), Is.True, $"{screen}: the focused Details control is scrolled into the visible area");
            CardHarness.Press(h.Card.DetailsButton);
            yield return ShellRig.Settle();
            Assert.That(h.Shell.ActivePanelId, Is.EqualTo(ShellPanelIds.Machine));
        }

        // ---------------------------------------------------------------------------------------------------
        // Exclusivity, back, notices
        // ---------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator TheCardIsExclusiveWithTabPanelsSettingsAndTheBuildSheet()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash);
            h.Build(0, "machine.miner");
            yield return h.OpenCard(0);

            h.Shell.SelectTab(ShellTab.Market);
            yield return ShellRig.Settle();
            Assert.That(h.Shell.IsCardOpen, Is.False, "a tab panel closes the card");
            Assert.That(h.Shell.SelectedSlot, Is.EqualTo(-1));
            Assert.That(h.Shell.ActivePanelId, Is.EqualTo(ShellPanelIds.Market));

            yield return h.OpenCard(0);
            Assert.That(h.Shell.ActivePanelId, Is.Null, "the card closes the sheet: one surface at a time");
            Assert.That(h.Shell.IsSheetOpen, Is.False);

            h.Shell.OpenSettings();
            Assert.That(h.Shell.IsCardOpen, Is.False, "Settings closes the card");
            h.Shell.CloseSheet();

            yield return h.OpenCard(0);
            Assert.That(h.Shell.OpenSlot(5, SlotCondition.Empty), Is.True);
            Assert.That(h.Shell.IsCardOpen, Is.False, "the build sheet closes the card (card and build card are exclusive)");
            Assert.That(h.Shell.ActivePanelId, Is.EqualTo(ShellPanelIds.Build));
        }

        [UnityTest]
        public IEnumerator BackAndEscapeCloseTheCardAndNoticesLeaveUpgradeAndBackUsable([ValueSource(nameof(Screens))] ShellScreen screen)
        {
            yield return Make(screen, 200, RunShellFixtures.ComfortableCash);
            h.Build(0, "machine.miner");
            yield return h.OpenCard(0);
            h.Shell.ShowNotice("Cancelled by rotation. Nothing was spent, placed or confirmed, and the selected location is unchanged.", ShellNoticeKind.Warning);
            h.Card.InlineLabel.text = RunRejectionCopy.For(RunReasons.CashInsufficient);
            h.Card.InlineLabel.style.display = DisplayStyle.Flex;
            yield return ShellRig.Settle();

            // P2-F19: three overlays together (detail line, notice bar, world hint) leave Upgrade and the close control pickable.
            h.Shell.DetailBar.style.display = DisplayStyle.Flex;
            ((Label)h.Shell.DetailBar).text = "Cash: 1,234,567,890,123 and more digits to fill the line";
            h.Shell.WorldHint.style.display = DisplayStyle.Flex;
            yield return ShellRig.Settle();
            Assert.That(h.Shell.Root.panel.Pick(h.Card.UpgradeButton.worldBound.center), Is.SameAs(h.Card.UpgradeButton), $"{screen}: Upgrade is pickable under three overlays");
            Assert.That(h.Shell.Root.panel.Pick(h.Card.CloseButton.worldBound.center), Is.SameAs(h.Card.CloseButton), $"{screen}: Back (the card close) is pickable");
            foreach (var overlay in new[] { h.Shell.DetailBar, h.Shell.NoticeBar, h.Shell.WorldHint })
            {
                // Three stacked overlays can outgrow a small world column at 200 % text and draw over the card edge, but they take no pointer.
                Assert.That(overlay.pickingMode, Is.EqualTo(PickingMode.Ignore), $"{screen}: {overlay.name} takes no pointer, so it never steals a tap from the card");
            }

            // The notice overlays the world column, so it never covers Upgrade or the controls Back reaches.
            Assert.That(h.Shell.Root.panel.Pick(h.Card.UpgradeButton.worldBound.center), Is.SameAs(h.Card.UpgradeButton), $"{screen}: a notice never steals a tap from Upgrade");
            Assert.That(h.Shell.HandleBack(), Is.True);
            Assert.That(h.Shell.IsCardOpen, Is.False, $"{screen}: Back closes the card");
            Assert.That(h.Shell.SelectedSlot, Is.EqualTo(-1));
        }

        [UnityTest]
        public IEnumerator DetailsClosesBackToTheCardAndASecondBackClosesTheCard()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash);
            h.Build(0, "machine.miner");
            yield return h.OpenCard(0);

            CardHarness.Press(h.Card.DetailsButton);
            yield return ShellRig.Settle();
            Assert.That(h.Shell.IsCardOpen, Is.False, "the card hides while Details shows");
            Assert.That(h.Shell.IsDetailsFromCard, Is.True);
            Assert.That(h.Shell.SelectedSlot, Is.EqualTo(0), "the selection stays");

            Assert.That(h.Shell.HandleBack(), Is.True);
            yield return ShellRig.Settle();
            Assert.That(h.Shell.IsCardOpen, Is.True, "Back from Details returns to the card");
            Assert.That(h.Shell.IsSheetOpen, Is.False);
            Assert.That(FocusedElement, Is.SameAs(h.Card.DetailsButton), "focus returns to the control that opened Details");

            h.Shell.HandleBack();
            Assert.That(h.Shell.IsCardOpen, Is.False);
            Assert.That(h.Shell.SelectedSlot, Is.EqualTo(-1));
        }

        public static IEnumerable<ShellScreen> PortraitAndLandscapePhones() =>
            ShellScreens.All().Where(screen =>
                screen.Name.StartsWith("phone-portrait 390", StringComparison.Ordinal) || screen.Name.StartsWith("phone-landscape 844", StringComparison.Ordinal));

        // T553 (U-A2, US3 scenario 5, FR-021): a tap on empty world with the Details view open closes Details AND the card, restores the selection
        // (the camera follows it) and returns focus to the location. It runs through the real presenter, not the shell alone.
        [UnityTest]
        public IEnumerator AnEmptyWorldTapWithDetailsOpenClosesDetailsAndTheCardAndFocusesTheLocation(
            [ValueSource(nameof(PortraitAndLandscapePhones))] ShellScreen screen)
        {
            yield return Make(screen, 100, RunShellFixtures.ComfortableCash);
            h.Build(0, "machine.miner");

            var host = new GameObject("t553-grid");
            tapObjects.Add(host);
            var catalog = new PresentationSpriteCatalog();
            catalog.Configure(new PresentationSpriteEntry[0]);
            var grid = host.AddComponent<SlotGridView>();
            grid.SetLayout(LatticeLayoutBuilder.ShippedForColumns(SlotGridLayout.ColumnsFor(screen.Width, screen.Height)));
            grid.Configure(catalog);
            var catalogOfRun = h.Session.Catalog;
            var presenter = new RunShellPresenter(
                h.Session, h.Commands, h.Shell, grid,
                id => catalogOfRun.Machines.TryGetValue(id, out var machine) ? machine.PresentationKey : string.Empty);
            presenters.Add(presenter);
            h.Shell.SetGameplayAvailable(true);
            presenter.Invalidate();
            presenter.Refresh();

            Assert.That(presenter.HandleWorldTap(grid.WorldRectOf(0).center), Is.True, "a machine tap opens its card");
            yield return ShellRig.Settle();
            Assert.That(h.Shell.IsCardOpen, Is.True, screen.Name);
            CardHarness.Press(h.Card.DetailsButton);
            yield return ShellRig.Settle();
            Assert.That(h.Shell.IsDetailsFromCard, Is.True, screen.Name + ": Details is the open view");
            Assert.That(h.Shell.IsCardOpen, Is.False, screen.Name + ": the card hides while Details shows");

            Assert.That(presenter.HandleWorldTap(new Vector2(-1000f, -1000f)), Is.False, "empty world hits no machine");
            yield return ShellRig.Settle();

            Assert.That(h.Shell.IsDetailsFromCard, Is.False, screen.Name + ": Details closed");
            Assert.That(h.Shell.IsSheetOpen, Is.False, screen.Name + ": no sheet stays open");
            Assert.That(h.Shell.IsCardOpen, Is.False, screen.Name + ": the card closed");
            Assert.That(h.Shell.SelectedSlot, Is.EqualTo(-1), screen.Name + ": the selection cleared, so the camera restores the prior view");
            Assert.That(FocusedElement, Is.SameAs(h.Shell.LocationStop), screen.Name + ": focus is back on the location");
        }

        // P2-F12 and A-11 (T528): the card model is not refreshed while the card is hidden, so a show must forget its baselines; otherwise the first refresh
        // after a show would report the completions of the whole hidden time (up to the display cap) as a fresh delta.
        [UnityTest]
        public IEnumerator ShowingTheCardForgetsTheBaselineSoNoCompletionFromBeforeTheShowIsReported()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash);
            h.Build(0, "machine.miner");
            yield return h.OpenCard(0);
            h.Session.Advance(RunShellFixtures.CycleMs("machine.miner") * 2L * RunSession.TicksPerMs);
            h.Shell.RefreshCard();
            Assert.That(h.Card.Model.Get(new BuildingLocationId(0)).CompletionsDelta, Is.GreaterThan(0), "control: a shown card reports the completions it sees");

            h.Shell.CloseMachineCard(false);
            yield return ShellRig.Settle();
            Assert.That(h.Shell.IsCardOpen, Is.False);
            h.Session.Advance(RunShellFixtures.CycleMs("machine.miner") * 12L * RunSession.TicksPerMs);

            yield return h.OpenCard(0);
            h.Shell.RefreshCard();
            Assert.That(h.Card.Model.Get(new BuildingLocationId(0)).CompletionsDelta, Is.EqualTo(0), "the show took a new baseline: no completion from before the show");
            h.Session.Advance(RunShellFixtures.CycleMs("machine.miner") * 2L * RunSession.TicksPerMs);
            h.Shell.RefreshCard();
            Assert.That(h.Card.Model.Get(new BuildingLocationId(0)).CompletionsDelta, Is.GreaterThan(0), "completions after the show count again");
        }

        // A-5 and B-4 (T528): the cause line stays the model's "Short on <resource>"; the specific reason is the model's LimitingCause, carried in the line's description.
        [UnityTest]
        public IEnumerator ThePausedMachineCarriesTheSpecificCauseFromTheModelInTheCauseLineDescription()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash * 4, unlockEverything: true, level: 2);
            h.Build(0, "machine.smelter");
            yield return h.OpenCard(0);
            h.Session.Advance(2_000L * RunSession.TicksPerMs);
            h.Shell.RefreshCard();
            yield return ShellRig.Settle();

            var card = h.Card;
            var presentation = card.Model.Get(new BuildingLocationId(0));
            Assert.That(card.VisualState, Is.EqualTo(MachineVisualState.MissingInput));
            Assert.That(presentation.LimitingCause, Is.Not.EqualTo(MissingInputCause.None), "a missing-input machine names why its input is short");
            var rates = RunSnapshots.Rates(h.Session);
            var limiting = rates.Resources.Single(r => r.ResourceId == presentation.LimitingResourceId);
            var expected = limiting.AutoSold ? MissingInputCause.AutoSold : MissingInputCause.NoSource;
            Assert.That(presentation.LimitingCause, Is.EqualTo(expected), "no miner is built, so nothing makes the input unless auto-sell reads it first");
            Assert.That(card.CauseLabel.text, Is.EqualTo(AttentionModel.ShortOnCopy("Iron Ore") + "\n" + MachineCardCopy.CauseDetail(expected)),
                "B-4 (T560): the first line stays category-level, the cause is the visible second line (touch users cannot read a tooltip)");
            Assert.That(card.CauseLabel.tooltip, Is.EqualTo(AttentionModel.ShortOnCopy("Iron Ore") + ". " + MachineCardCopy.CauseDetail(expected)));
        }

        // C-41 (T560, T531): with the machine card open on a running factory, quantity changes rebuild no snapshot: 600 frames allocate nothing.
        [UnityTest]
        public IEnumerator ARunningFactoryWithTheMachineCardOpenAllocatesNothingOver600Frames()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash * 4, unlockEverything: true, level: 2);
            h.Build(0, "machine.miner");
            h.Build(1, "machine.miner");
            yield return h.OpenCard(0);
            for (var warm = 0; warm < 30; warm++)
            {
                h.Session.Advance(100L * RunSession.TicksPerMs);
                h.Shell.RefreshCard();
            }

            var revisionBefore = h.Session.QuantityRevision;
            var allocations = 0;
            for (var frame = 0; frame < 600; frame++)
            {
                h.Session.Advance(100L * RunSession.TicksPerMs);
                allocations += GcAllocationCounter.Count(() => h.Shell.RefreshCard());
            }

            Assert.That(h.Session.QuantityRevision, Is.GreaterThan(revisionBefore), "the quantities changed during the window");
            Assert.That(allocations, Is.Zero, "the open machine card rebuilds nothing while only quantities change");
        }

        // C-28 (B-5, T560): portrait at 200 % with Details open, a text-scale change must not reframe on the old card band: the card band is pending first, and once it
        // settles the framed world rectangle ends above the card, so nothing is drawn over the card edge.
        [UnityTest]
        public IEnumerator ATextScaleChangeWithDetailsOpenWaitsForTheCardBandAndLeavesTheCardEdgeClear()
        {
            var screen = PhoneScreen();
            yield return Make(screen, 200, RunShellFixtures.ComfortableCash);
            h.Build(0, "machine.miner");
            yield return h.OpenCard(0);
            CardHarness.Press(h.Card.DetailsButton);
            yield return ShellRig.Settle();

            h.Shell.ApplyTextScale(1.5f);
            Assert.That(h.Shell.IsCardBandPending, Is.True, "the band is pending after the change (Details sheet open)");
            Assert.That(h.Shell.TryGetUnobstructedScreenRect(screen.Height, out _), Is.False, "no reframe on the old band");

            for (var frame = 0; frame < 8; frame++)
            {
                yield return null;
            }

            yield return ShellRig.Settle();
            Assert.That(h.Shell.TryGetUnobstructedScreenRect(screen.Height, out var rect), Is.True, "the band settled");
            var points = h.Shell.Root.panel.scaledPixelsPerPoint;
            var worldBottomPoints = (screen.Height - rect.yMin) / points;
            var cardTop = h.Shell.IsSheetOpen ? h.Shell.PanelScroll.worldBound.yMin : h.Shell.CardRoot.worldBound.yMin;
            Assert.That(worldBottomPoints, Is.LessThanOrEqualTo(cardTop + Tolerance), "the framed world ends above the card edge");
        }

        // Architect 2d (T560): the machine card twin of the build card's cash-crossing test. With only quantities changing (no structure revision), the Upgrade button
        // follows Cash across the upgrade price and the card follows a state change of its machine.
        [UnityTest]
        public IEnumerator TheCardStillRefreshesWhenCashCrossesTheUpgradePriceAndWhenTheMachineChangesState()
        {
            yield return Make(PhoneScreen(), 100, MinerCost);
            h.Build(0, "machine.miner");
            yield return h.OpenCard(0);
            var card = h.Card;
            var price = h.MachineAt(0).NextUpgrade.Cost;
            var structure = h.Session.StructureRevision;
            var short1 = price - 1 - h.Session.ReadCash();
            Assert.That(short1, Is.GreaterThanOrEqualTo(0L));
            h.Session.BeginCommand();
            Assert.That(h.Session.State.TryAddCash(short1), Is.EqualTo(IdleFactory.Run.Domain.RunStateResult.Ok));
            Assert.That(h.Session.EndCommand(0, false).IsSuccess, Is.True);
            h.Shell.RefreshCard();
            Assert.That(PanelScaffold.IsDisabled(card.UpgradeButton), Is.True, "one short of the price");
            h.Session.BeginCommand();
            Assert.That(h.Session.State.TryAddCash(1), Is.EqualTo(IdleFactory.Run.Domain.RunStateResult.Ok));
            Assert.That(h.Session.EndCommand(0, false).IsSuccess, Is.True);
            h.Shell.RefreshCard();
            Assert.That(PanelScaffold.IsDisabled(card.UpgradeButton), Is.False, "affordable once Cash crosses the price");
            Assert.That(h.Session.StructureRevision, Is.EqualTo(structure), "no structure change was involved");
        }

        [UnityTest]
        public IEnumerator TheCardFollowsAStateChangeWithNoStructureChange()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash * 4, unlockEverything: true, level: 2);
            h.Build(0, "machine.smelter");
            yield return h.OpenCard(0);
            var structure = h.Session.StructureRevision;
            var before = h.Card.VisualState;
            h.Session.Advance(2_000L * RunSession.TicksPerMs);
            h.Shell.RefreshCard();
            Assert.That(h.Session.StructureRevision, Is.EqualTo(structure), "only quantities moved");
            Assert.That(h.Card.VisualState, Is.EqualTo(MachineVisualState.MissingInput), "the starved smelter now shows its cause (was " + before + ")");
            Assert.That(h.Card.CauseLabel.style.display.value, Is.EqualTo(DisplayStyle.Flex));
        }

        // C-29 (T560): ProductionPerMinuteMicro is the steady-state rate of the ACTIVE makers assuming their own inputs (RunSnapshots, "a blocked machine still
        // counts"), not an effective delivered rate. A press whose smelter exists but is itself starved therefore reads "Makers cannot keep up", never "No machine
        // makes it": the maker is there and not delivering. NoSource is reserved for an input nothing active makes.
        [UnityTest]
        public IEnumerator ABlockedMakerStillCountsAsASourceSoTheCauseIsMakersCannotKeepUp()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash * 4, unlockEverything: true, level: 3);
            h.Build(0, "machine.smelter");
            h.Build(1, "machine.press");
            yield return h.OpenCard(1);
            h.Session.Advance(2_000L * RunSession.TicksPerMs);
            h.Shell.RefreshCard();
            yield return ShellRig.Settle();

            var card = h.Card;
            var presentation = card.Model.Get(new BuildingLocationId(1));
            Assert.That(card.VisualState, Is.EqualTo(MachineVisualState.MissingInput));
            var limiting = RunSnapshots.Rates(h.Session).Resources.Single(r => r.ResourceId == presentation.LimitingResourceId);
            var expected = limiting.AutoSold ? MissingInputCause.AutoSold : MissingInputCause.SourceTooSlow;
            Assert.That(limiting.ProductionPerMinuteMicro, Is.GreaterThan(0), "the starved smelter is an active maker, so its nominal rate counts");
            Assert.That(presentation.LimitingCause, Is.EqualTo(expected), "the starved smelter still counts as the press's source (never NoSource)");
            Assert.That(card.CauseLabel.text, Does.EndWith("\n" + MachineCardCopy.CauseDetail(expected)));
            Assert.That(MachineCardCopy.CauseDetail(MissingInputCause.SourceTooSlow), Is.EqualTo("Makers cannot keep up"));
            Assert.That(MachineCardCopy.CauseDetail(MissingInputCause.StoreFull), Is.EqualTo("Store full, so makers cannot deliver"));
        }

        // P2-F13 (T528): the tap priority between an attention marker and a machine shape, through the real presenter. The marker icon never overlaps a machine
        // (geometry); the 48 pt touch circle can, and there the machine wins. A tap on the padding outside every machine selects the marker's first affected location.
        [UnityTest]
        public IEnumerator AMarkerTouchCircleCatchesAnEmptyTapButNeverStealsAMachineTap()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash * 4, unlockEverything: true, level: 2);
            h.Build(0, "machine.smelter");
            h.Session.Advance(2_000L * RunSession.TicksPerMs);

            var host = new GameObject("p2f13-world");
            tapObjects.Add(host);
            var texture = new Texture2D(22, 22, TextureFormat.RGBA32, false);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 22, 22), new Vector2(0.5f, 0.5f), 24f);
            var catalog = new PresentationSpriteCatalog();
            catalog.Configure(new[] { new PresentationSpriteEntry("test-marker-icon", sprite) });
            var grid = host.AddComponent<SlotGridView>();
            grid.SetLayout(LatticeLayoutBuilder.ShippedForColumns(3));
            grid.Configure(catalog);
            var markers = host.AddComponent<AttentionMarkerView>();
            markers.Configure(catalog, id => "test-marker-icon");
            // A small zoom: 48 points are a large part of the world, so the touch circle reaches over neighbouring machines.
            markers.SetProjectedPixelsPerCell(6f);
            var catalogOfRun = h.Session.Catalog;
            var presenter = new RunShellPresenter(
                h.Session, h.Commands, h.Shell, grid,
                id => catalogOfRun.Machines.TryGetValue(id, out var machine) ? machine.PresentationKey : string.Empty);
            presenters.Add(presenter);
            presenter.MarkerView = markers;
            h.Shell.SetGameplayAvailable(true);
            presenter.Invalidate();
            presenter.Refresh();
            presenter.Refresh();
            markers.Render(presenter.AttentionModel);

            Assert.That(presenter.AttentionModel.MarkerCount, Is.GreaterThan(0), "the smelter lacks ore: a shortage marker exists");
            Assert.That(markers.VisibleMarkerCount, Is.GreaterThan(0));
            var marker = presenter.AttentionModel.GetMarker(0);
            var layout = grid.Layout;

            // (1) the icon of the marker: selects its first affected location.
            Assert.That(WorldTapResolver.Resolve(layout, markers, marker.Position, out var viaIcon), Is.EqualTo(WorldTapSource.MarkerIcon));
            Assert.That(viaIcon, Is.EqualTo(marker.FirstAffected));
            Assert.That(presenter.HandleWorldTap(marker.Position), Is.True, "a tap on a marker selects its first affected location");
            yield return ShellRig.Settle();
            Assert.That(h.Shell.SelectedSlot, Is.EqualTo(marker.FirstAffected.Value));

            // (2) a machine shape inside the touch circle but outside the icon: the machine wins.
            BuildingLocationId? contested = null;
            var contestedPoint = Vector2.zero;
            for (var i = 0; i < layout.LocationCount && contested == null; i++)
            {
                var id = new BuildingLocationId(i);
                if (id == marker.FirstAffected)
                {
                    continue;
                }

                var point = layout.PlateCentreOf(id);
                if (Vector2.Distance(point, marker.Position) <= markers.HitRadiusWorld && !markers.TryHitIcon(point, out _))
                {
                    contested = id;
                    contestedPoint = point;
                }
            }

            Assert.That(contested, Is.Not.Null, "the test geometry has a machine inside the touch circle");
            Assert.That(markers.TryHit(contestedPoint, out var halo), Is.True, "the touch circle also covers that machine centre");
            Assert.That(halo, Is.EqualTo(marker.FirstAffected));
            Assert.That(WorldTapResolver.Resolve(layout, markers, contestedPoint, out var machineWins), Is.EqualTo(WorldTapSource.Machine));
            Assert.That(machineWins, Is.EqualTo(contested.Value), "the invisible padding of a marker never steals a tap from a visible machine");
            h.Shell.CloseMachineCard(false);
            yield return ShellRig.Settle();
            Assert.That(presenter.HandleWorldTap(contestedPoint), Is.True);
            yield return ShellRig.Settle();
            Assert.That(h.Shell.SelectedSlot, Is.EqualTo(contested.Value.Value), "the presenter opens the machine, not the marker's target");

            // (3) padding outside every machine: the marker's circle catches the tap.
            var outward = marker.Position + new Vector2(layout.DepotOnRight ? 1f : -1f, 0f) * (30f / SlotGridLayout.Density);
            Assert.That(layout.TryHit(outward, out _), Is.False, "the point is in the margin, outside every machine");
            Assert.That(markers.TryHitIcon(outward, out _), Is.False, "and outside the icon");
            Assert.That(WorldTapResolver.Resolve(layout, markers, outward, out var viaHalo), Is.EqualTo(WorldTapSource.MarkerHalo));
            Assert.That(viaHalo, Is.EqualTo(marker.FirstAffected));
            Assert.That(presenter.HandleWorldTap(outward), Is.True);
            yield return ShellRig.Settle();
            Assert.That(h.Shell.SelectedSlot, Is.EqualTo(marker.FirstAffected.Value));

            // (4) far from everything: empty world, which closes the card as before.
            Assert.That(presenter.HandleWorldTap(new Vector2(-1000f, -1000f)), Is.False);
        }

        [UnityTest]
        public IEnumerator ACardWithoutAnyRegisteredCardFallsBackToTheDetailsSheet()
        {
            yield return Make(PhoneScreen(), 100, RunShellFixtures.ComfortableCash);
            h.Build(0, "machine.miner");
            // A failed card composition leaves the former behaviour: a machine tap opens the machine panel.
            var other = ShellRig.Create(PhoneScreen());
            try
            {
                yield return other.Layout();
                var details = new MachinePanelPresenter(
                    h.Session, h.Commands, UnityEditor.AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/IdleFactory/Unity/UI/Panels/MachinePanel.uxml"),
                    UnityEditor.AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/IdleFactory/Unity/UI/Panels/MachinePanel.uss"), ContractsPanelTestSupport.Icon);
                other.Shell.Panels.Register(details);
                Assert.That(other.Shell.HasMachineCard, Is.False);
                Assert.That(other.Shell.OpenSlot(0, SlotCondition.Occupied), Is.True);
                Assert.That(other.Shell.ActivePanelId, Is.EqualTo(ShellPanelIds.Machine));
                Assert.That(other.Shell.IsCardOpen, Is.False);
            }
            finally
            {
                other.Dispose();
            }
        }
    }
}
#endif
