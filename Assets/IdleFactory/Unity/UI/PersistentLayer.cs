using System;
using IdleFactory.Unity.Presentation;
using UnityEngine.UIElements;

namespace IdleFactory.Unity.UI
{
    /// <summary>
    /// The persistent layer of the run shell, extracted from <see cref="RunShellDocument"/> (T537, A-11, contracts/ui-surfaces-f006.md section 1): the
    /// elements that stay on the factory screen with no panel open, where each one lives for a screen class, the production attention indicator and
    /// the rule that decides when the zoom buttons show (FR-008a). It is plain C# over the cloned tree: it holds no gameplay rule and no state beyond
    /// what it shows.
    /// <list type="bullet">
    /// <item>Phone portrait: the top strip (Cash, Store, production attention, gear) and a bottom action row (hub entry, Overdrive).</item>
    /// <item>Tablet and desktop: the strip above the world with the hub entry before the gear; Overdrive in the side panel header.</item>
    /// </list>
    /// None of these places is inside the world column on a phone, so the persistent layer never covers the framed world; on tablet and desktop the
    /// camera rectangle starts below the strip.
    /// The game is portrait only (F007 FR-011b, T700): there is no landscape column layout and no landscape status band.
    /// </summary>
    internal sealed class PersistentLayer
    {
        private readonly VisualElement strip;
        private readonly VisualElement actionBar;
        private readonly Button hubEntry;
        private readonly Button overdrive;
        private readonly Button gear;
        private readonly Button attention;
        private readonly VisualElement zoomColumn;
        private readonly VisualElement oreVeinRoot;
        private readonly VisualElement attentionIcon;
        private readonly Label attentionCount;
        private readonly Label attentionMore;
        private int attentionSlot = -1;

        public PersistentLayer(VisualElement root)
        {
            strip = root.Q<VisualElement>("top-strip");
            actionBar = root.Q<VisualElement>("action-bar");
            hubEntry = root.Q<Button>("hub-entry");
            overdrive = root.Q<Button>("overdrive");
            gear = root.Q<Button>("settings");
            attention = root.Q<Button>("attention");
            zoomColumn = root.Q<VisualElement>("zoom-column");
            oreVeinRoot = root.Q<VisualElement>("factory-ore-vein");
            attentionIcon = root.Q<VisualElement>("attention-icon");
            attentionCount = root.Q<Label>("attention-count");
            attentionMore = root.Q<Label>("attention-more");
        }

        /// <summary>True when every element the layer needs was found in the UXML.</summary>
        public bool IsComplete => strip != null && actionBar != null && hubEntry != null && overdrive != null && gear != null && attention != null &&
            attentionIcon != null && attentionCount != null && attentionMore != null;

        public VisualElement ActionBar => actionBar;
        public Button AttentionButton => attention;

        /// <summary>The location the production attention indicator selects on a tap (the first affected one), or -1 while it is hidden.</summary>
        public int AttentionSlot => attentionSlot;

        public bool IsAttentionShown => attention != null && attention.style.display == DisplayStyle.Flex;

        public string AttentionCountText => attentionCount != null ? attentionCount.text : string.Empty;

        public string AttentionMoreText => attentionMore != null ? attentionMore.text : string.Empty;

        /// <summary>
        /// Moves the persistent controls to their home for the screen class. Idempotent: an element already where it belongs is not touched, so focus
        /// and scroll state survive a layout pass that changes nothing. Order matters: the gear moves first, because the hub entry on the side-panel
        /// classes is inserted before it.
        /// </summary>
        public void Place(FactoryHudLayout layout, VisualElement body, VisualElement worldColumn, VisualElement panelHeaderSlot)
        {
            var side = FactoryHudDocument.HasSidePanel(layout);
            var stripParent = side ? worldColumn : body;
            if (strip.parent != stripParent)
            {
                stripParent.Insert(0, strip);
            }

            if (gear.parent != strip)
            {
                strip.Add(gear);
            }

            if (side)
            {
                if (hubEntry.parent != strip)
                {
                    strip.Insert(strip.IndexOf(gear), hubEntry);
                }
            }
            else if (hubEntry.parent != actionBar)
            {
                actionBar.Insert(0, hubEntry);
            }

            // The zoom column is the bottom-left control of the world column.
            if (zoomColumn.parent != worldColumn)
            {
                worldColumn.Insert(oreVeinRoot != null && oreVeinRoot.parent == worldColumn ? worldColumn.IndexOf(oreVeinRoot) : worldColumn.childCount, zoomColumn);
            }

            var overdriveParent = side ? panelHeaderSlot : actionBar;
            if (overdrive.parent != overdriveParent)
            {
                // Reparenting drops focus; Overdrive keeps it when it had it (a keyboard user opening a sheet must not lose their place).
                var focused = overdrive.focusController?.focusedElement == overdrive;
                if (overdriveParent == actionBar)
                {
                    actionBar.Insert(actionBar.IndexOf(hubEntry) + 1, overdrive);
                }
                else
                {
                    overdriveParent.Add(overdrive);
                }

                if (focused)
                {
                    // T539 (T555 review A3): the refocus runs a frame later. It is guarded so it never steals focus: it does nothing when the control left the panel
                    // meanwhile, or when focus already moved elsewhere (the player pressed Tab or opened something in that frame).
                    overdrive.schedule.Execute(() =>
                    {
                        var controller = overdrive.focusController;
                        if (overdrive.panel != null && (controller == null || controller.focusedElement == null))
                        {
                            overdrive.Focus();
                        }
                    });
                }
            }
        }

        /// <summary>
        /// The zoom buttons are visible on pointer profiles, and on touch profiles only with the "Show zoom buttons" preference (FR-008a). Pinch is the
        /// default on touch; the buttons are the non-gesture path for accessibility.
        /// </summary>
        public static bool ZoomButtonsAllowed(ShellDeviceProfile profile, bool showZoomButtonsPreference) => !profile.IsTouch || showZoomButtonsPreference;

        /// <summary>
        /// Shows the production attention indicator, or hides it for an invisible strip (no shortage, no store full). The indicator is one control: the
        /// resource icon, the count of affected machines and "+N" for further shortage resources; its accessible name carries the cause in words.
        /// </summary>
        public void SetProductionAttention(AttentionStrip model, string causeText, Action<VisualElement> applyIcon)
        {
            if (!model.IsVisible)
            {
                attentionSlot = -1;
                attention.style.display = DisplayStyle.None;
                attentionCount.text = string.Empty;
                attentionMore.text = string.Empty;
                attention.tooltip = string.Empty;
                return;
            }

            attentionSlot = model.FirstAffected.Value;
            attention.style.display = DisplayStyle.Flex;
            attentionCount.text = model.AffectedCount.ToString(System.Globalization.CultureInfo.InvariantCulture);
            attentionMore.text = model.MoreCount > 0 ? "+" + model.MoreCount.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty;
            attentionMore.style.display = model.MoreCount > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            applyIcon?.Invoke(attentionIcon);
            var machines = model.AffectedCount == 1 ? " machine" : " machines";
            attention.tooltip = causeText + ", " + model.AffectedCount.ToString(System.Globalization.CultureInfo.InvariantCulture) + machines +
                (model.MoreCount > 0 ? ", " + model.MoreCount.ToString(System.Globalization.CultureInfo.InvariantCulture) + " more causes" : string.Empty) +
                ". Select the first one.";
        }
    }
}
