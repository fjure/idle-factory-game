using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace IdleFactory.DevTools.SpikeX3
{
    /// <summary>
    /// F007-X3.1 slice (SPIKE ONLY): the UI Toolkit layer, built in code (no UXML/USS asset, no theme). Every interactive element is at least 44 x 44 pt (X3-03);
    /// text scales 100 % or 200 % and no content is ever hidden with display:none: the dock scrolls and wraps, and secondary values sit behind a "Details"
    /// disclosure that stays reachable (X3-06). The UI holds no game state: it renders what the driver passes and reports intents back.
    /// </summary>
    public sealed class X3SliceUi
    {
        public const float MinTarget = 44f;

        private static readonly Color Panel = new Color(0.09f, 0.08f, 0.11f, 0.92f);
        private static readonly Color Ink = new Color(0.96f, 0.93f, 0.86f, 1f);
        private static readonly Color Muted = new Color(0.78f, 0.75f, 0.70f, 1f);
        private static readonly Color Accent = new Color(0.98f, 0.70f, 0.30f, 1f);
        private static readonly Color ButtonBg = new Color(0.22f, 0.20f, 0.25f, 1f);
        private static readonly Color ButtonOn = new Color(0.55f, 0.36f, 0.14f, 1f);

        private readonly List<(TextElement el, float size)> texts = new List<(TextElement, float)>();
        private readonly List<VisualElement> targets = new List<VisualElement>();

        public VisualElement Root { get; }
        public VisualElement World { get; }
        public VisualElement TopBar { get; }
        public VisualElement DevSheet { get; }
        public VisualElement Dock { get; }
        public ScrollView DockScroll { get; }

        /// <summary>The dock's own content column (natural height; the scroll view's container may stretch to the viewport).</summary>
        public VisualElement DockContent { get; }
        public VisualElement Selection { get; }
        public Label Cash { get; }
        public Label Stock { get; }
        public Label Hall { get; }
        public Button SellButton { get; }
        public Button ExpandButton { get; }
        public Button MenuButton { get; }
        public Label DockTitle { get; }
        public Label DockState { get; }
        public Button DockClose { get; }
        public Label DockLine1 { get; }
        public Label DockLine2 { get; }
        public Label DockFeedback { get; }
        public VisualElement QtyRow { get; }
        public Button[] Qty { get; } = new Button[4];
        public VisualElement BuyButton { get; }
        public Label BuyLabel { get; }
        public Button DetailsToggle { get; }
        public VisualElement Details { get; }
        public Label DetailsText { get; }
        public VisualElement BuildRow { get; }
        public Button[] BuildButtons { get; private set; } = Array.Empty<Button>();
        public Button DockExpand { get; }
        public Button[] PresetButtons { get; } = new Button[2];
        public Button[] MotionButtons { get; } = new Button[3];
        public Button[] TextButtons { get; } = new Button[2];
        public Button PrestigeDown { get; }
        public Button PrestigeUp { get; }
        public Label PrestigeLabel { get; }
        public Button AutoSell { get; }

        public float TextScale { get; private set; } = 1f;
        public IReadOnlyList<VisualElement> Targets => targets;

        public X3SliceUi(VisualElement root)
        {
            Root = root;
            root.style.position = Position.Absolute;
            root.style.left = root.style.top = root.style.right = root.style.bottom = 0;

            World = new VisualElement { name = "world-layer", focusable = true };
            Fill(World);
            root.Add(World);

            Selection = new VisualElement { name = "selection", pickingMode = PickingMode.Ignore };
            Selection.style.position = Position.Absolute;
            Selection.style.borderTopWidth = Selection.style.borderBottomWidth = Selection.style.borderLeftWidth = Selection.style.borderRightWidth = 3;
            Selection.style.borderTopColor = Selection.style.borderBottomColor = Selection.style.borderLeftColor = Selection.style.borderRightColor = Accent;
            Selection.style.borderTopLeftRadius = Selection.style.borderTopRightRadius = Selection.style.borderBottomLeftRadius = Selection.style.borderBottomRightRadius = 10;
            Selection.style.visibility = Visibility.Hidden;
            root.Add(Selection);

            // ---- top bar: economy readout and the two economy actions
            TopBar = Box("top-bar");
            TopBar.style.position = Position.Absolute;
            TopBar.style.left = TopBar.style.right = TopBar.style.top = 0;
            TopBar.style.flexDirection = FlexDirection.Row;
            TopBar.style.flexWrap = Wrap.Wrap;
            TopBar.style.alignItems = Align.Center;
            Cash = Text("cash", 17, Accent);
            Stock = Text("stock", 14, Ink);
            Hall = Text("hall", 14, Ink);
            foreach (var l in new[] { Cash, Stock, Hall })
            {
                l.style.marginRight = 10;
            }

            TopBar.Add(Cash);
            TopBar.Add(Stock);
            TopBar.Add(Hall);
            var spacer = new VisualElement { pickingMode = PickingMode.Ignore };
            spacer.style.flexGrow = 1;
            TopBar.Add(spacer);
            SellButton = Btn("sell", "Verkaufen", 14);
            ExpandButton = Btn("expand", "Halle +", 14);
            MenuButton = Btn("menu", "Slice", 14);
            TopBar.Add(SellButton);
            TopBar.Add(ExpandButton);
            TopBar.Add(MenuButton);
            root.Add(TopBar);

            // ---- slice controls (dev): preset, motion, text scale, prestige history, auto-sell
            DevSheet = Box("dev-sheet");
            DevSheet.style.position = Position.Absolute;
            DevSheet.style.left = DevSheet.style.right = 0;
            DevSheet.style.flexDirection = FlexDirection.Row;
            DevSheet.style.flexWrap = Wrap.Wrap;
            DevSheet.style.visibility = Visibility.Hidden;
            PresetButtons[0] = Btn("preset-small", "Klein", 14);
            PresetButtons[1] = Btn("preset-dense", "Dicht", 14);
            MotionButtons[0] = Btn("motion-full", "Bewegung voll", 14);
            MotionButtons[1] = Btn("motion-reduced", "reduziert", 14);
            MotionButtons[2] = Btn("motion-off", "aus", 14);
            TextButtons[0] = Btn("text-100", "Text 100 %", 14);
            TextButtons[1] = Btn("text-200", "200 %", 14);
            PrestigeDown = Btn("prestige-down", "−", 16);
            PrestigeLabel = Text("prestige", 14, Ink);
            PrestigeLabel.style.marginLeft = PrestigeLabel.style.marginRight = 6;
            PrestigeLabel.style.alignSelf = Align.Center;
            PrestigeUp = Btn("prestige-up", "+", 16);
            AutoSell = Btn("autosell", "Auto-Verkauf", 14);
            foreach (var group in new VisualElement[][]
            {
                PresetButtons, MotionButtons, TextButtons, new VisualElement[] { PrestigeDown, PrestigeLabel, PrestigeUp }, new VisualElement[] { AutoSell },
            })
            {
                var g = new VisualElement();
                g.style.flexDirection = FlexDirection.Row;
                g.style.flexWrap = Wrap.Wrap;
                g.style.marginRight = 8;
                g.style.marginBottom = 4;
                foreach (var e in group)
                {
                    g.Add(e);
                }

                DevSheet.Add(g);
            }

            root.Add(DevSheet);

            // ---- the dock: top or bottom, away from the selection (X3-04)
            Dock = Box("dock");
            Dock.style.position = Position.Absolute;
            Dock.style.left = Dock.style.right = 0;
            Dock.style.display = DisplayStyle.None;   // the whole dock is closed without a selection; its content never uses display:none
            DockScroll = new ScrollView(ScrollViewMode.Vertical) { name = "dock-scroll" };
            DockScroll.style.flexGrow = 1;
            DockScroll.style.flexShrink = 1;
            DockScroll.style.overflow = Overflow.Hidden;
            DockScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            DockScroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            DockScroll.contentViewport.style.overflow = Overflow.Hidden;
            DockScroll.contentViewport.style.flexShrink = 1;
            // no theme: the game's FactoryRun.uss .run-scroll rules, inline (the scroll view absorbs a shortage, never the text)
            DockScroll.style.minHeight = 44;
            var inner = DockScroll.Q(className: "unity-scroll-view__content-and-vertical-scroll-container");
            if (inner != null)
            {
                inner.style.flexDirection = FlexDirection.Row;
                inner.style.flexGrow = 1;
                inner.style.flexShrink = 1;
                inner.style.minHeight = 0;
            }

            DockScroll.contentViewport.style.flexGrow = 1;
            DockScroll.contentViewport.style.minWidth = 0;
            DockScroll.contentViewport.style.minHeight = 0;
            DockScroll.contentContainer.style.flexShrink = 0;
            DockScroll.contentContainer.style.flexDirection = FlexDirection.Column;
            DockScroll.contentContainer.style.minWidth = new Length(100, LengthUnit.Percent);
            Dock.Add(DockScroll);
            var content = new VisualElement { name = "dock-content" };
            DockScroll.Add(content);
            DockContent = content;

            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.flexWrap = Wrap.Wrap;
            header.style.alignItems = Align.Center;
            DockTitle = Text("dock-title", 18, Ink);
            DockTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            DockTitle.style.marginRight = 8;
            DockState = Text("dock-state", 14, Ink);
            DockState.style.paddingLeft = DockState.style.paddingRight = 8;
            DockState.style.paddingTop = DockState.style.paddingBottom = 3;
            DockState.style.unityTextAlign = TextAnchor.MiddleCenter;
            DockState.style.borderTopLeftRadius = DockState.style.borderTopRightRadius = DockState.style.borderBottomLeftRadius = DockState.style.borderBottomRightRadius = 8;
            var grow = new VisualElement { pickingMode = PickingMode.Ignore };
            grow.style.flexGrow = 1;
            DockClose = Btn("dock-close", "Schließen", 14);
            header.Add(DockTitle);
            header.Add(DockState);
            header.Add(grow);
            header.Add(DockClose);
            content.Add(header);

            DockLine1 = Wrapped(Text("dock-line1", 14, Ink));
            DockLine2 = Wrapped(Text("dock-line2", 14, Muted));
            content.Add(DockLine1);
            content.Add(DockLine2);

            QtyRow = new VisualElement { name = "qty-row" };
            QtyRow.style.flexDirection = FlexDirection.Row;
            QtyRow.style.flexWrap = Wrap.Wrap;
            QtyRow.style.marginTop = 6;
            var qtyText = new[] { "×1", "×10", "×25", "Max" };
            for (var i = 0; i < 4; i++)
            {
                Qty[i] = Btn("qty-" + i, qtyText[i], 15);
                Qty[i].style.flexGrow = 1;
                QtyRow.Add(Qty[i]);
            }

            content.Add(QtyRow);

            BuyButton = new VisualElement { name = "buy", focusable = true, tabIndex = 0 };
            Target(BuyButton);
            BuyButton.style.backgroundColor = ButtonOn;
            BuyButton.style.marginTop = 6;
            BuyButton.style.justifyContent = Justify.Center;
            BuyButton.style.alignItems = Align.Center;
            BuyButton.style.minHeight = 52;
            BuyLabel = Wrapped(Text("buy-label", 16, Ink));
            BuyLabel.pickingMode = PickingMode.Ignore;
            BuyLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            BuyButton.Add(BuyLabel);
            content.Add(BuyButton);

            BuildRow = new VisualElement { name = "build-row" };
            BuildRow.style.flexDirection = FlexDirection.Row;
            BuildRow.style.flexWrap = Wrap.Wrap;
            content.Add(BuildRow);

            DockExpand = Btn("dock-expand", "Halle erweitern", 15);
            content.Add(DockExpand);

            DockFeedback = Wrapped(Text("dock-feedback", 14, Accent));
            content.Add(DockFeedback);

            DetailsToggle = Btn("details-toggle", "Details ▾", 14);
            content.Add(DetailsToggle);
            Details = new VisualElement { name = "details" };
            DetailsText = Wrapped(Text("details-text", 14, Muted));
            Details.Add(DetailsText);
            Details.style.visibility = Visibility.Visible;
            content.Add(Details);
            // the content column and its rows keep their natural height (UI Toolkit's default flex-shrink is 1, which squeezed the
            // wrapped header to zero at 200 % text); the scroll view scrolls instead (X3-06)
            content.style.flexShrink = 0;
            foreach (var child in content.Children())
            {
                child.style.flexShrink = 0;
            }

            root.Add(Dock);
        }

        public void SetBuildOptions(string[] labels)
        {
            BuildRow.Clear();
            foreach (var b in BuildButtons)
            {
                targets.Remove(b);
                texts.RemoveAll(t => t.el == b);
            }

            BuildButtons = new Button[labels.Length];
            for (var i = 0; i < labels.Length; i++)
            {
                BuildButtons[i] = Btn("build-" + i, labels[i], 14);
                BuildButtons[i].style.flexGrow = 1;
                BuildButtons[i].style.flexBasis = new Length(45, LengthUnit.Percent);
                BuildRow.Add(BuildButtons[i]);
            }

            ApplyTextScale(TextScale);
        }

        public void SetDetailsOpen(bool open)
        {
            // collapsed details keep their element and text; only the height is folded, and the toggle names what it opens (X3-06: nothing is removed)
            Details.style.height = open ? StyleKeyword.Auto : 0;
            Details.style.overflow = Overflow.Hidden;
            DetailsToggle.text = open ? "Details ▴" : "Details ▾";
        }

        public bool DetailsOpen => Details.style.height.keyword == StyleKeyword.Auto || Details.style.height == StyleKeyword.Null;

        public void ApplyTextScale(float scale)
        {
            TextScale = scale;
            foreach (var (el, size) in texts)
            {
                el.style.fontSize = size * scale;
            }

            foreach (var t in targets)
            {
                t.style.minHeight = Mathf.Max(MinTarget, 30f * scale + 14f);
            }
        }

        public static void Mark(Button b, bool on) => b.style.backgroundColor = on ? ButtonOn : ButtonBg;

        // ------------------------------------------------------------------ factories

        private static void Fill(VisualElement e)
        {
            e.style.position = Position.Absolute;
            e.style.left = e.style.top = e.style.right = e.style.bottom = 0;
        }

        private VisualElement Box(string name)
        {
            var b = new VisualElement { name = name };
            b.style.backgroundColor = Panel;
            b.style.paddingLeft = b.style.paddingRight = 10;
            b.style.paddingTop = b.style.paddingBottom = 6;
            return b;
        }

        private Label Text(string name, float size, Color colour)
        {
            var l = new Label { name = name };
            l.style.color = colour;
            l.style.fontSize = size;
            l.style.whiteSpace = WhiteSpace.Normal;              // X3-06: at 200 % text a label wraps, it is never clipped
            l.style.maxWidth = new Length(100, LengthUnit.Percent);
            l.style.flexShrink = 0;                                // a shrunk label wraps without growing; the row wraps instead
            l.pickingMode = PickingMode.Ignore;
            texts.Add((l, size));
            return l;
        }

        private static Label Wrapped(Label l)
        {
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.flexShrink = 0;
            return l;
        }

        private Button Btn(string name, string text, float size)
        {
            var b = new Button { name = name, text = text };
            b.style.color = Ink;
            b.style.fontSize = size;
            b.style.backgroundColor = ButtonBg;
            b.style.whiteSpace = WhiteSpace.Normal;
            b.style.flexShrink = 0;                                   // like labels: the row wraps, a button never squeezes its text
            b.style.maxWidth = new Length(96, LengthUnit.Percent);
            b.style.paddingLeft = b.style.paddingRight = 10;
            b.style.paddingTop = b.style.paddingBottom = 4;
            b.style.unityTextAlign = TextAnchor.MiddleCenter;   // the panel has no theme, so nothing else centres a button's text
            b.style.marginLeft = b.style.marginRight = 2;
            b.style.marginTop = b.style.marginBottom = 2;
            b.style.borderTopWidth = b.style.borderBottomWidth = b.style.borderLeftWidth = b.style.borderRightWidth = 0;
            b.style.borderTopLeftRadius = b.style.borderTopRightRadius = b.style.borderBottomLeftRadius = b.style.borderBottomRightRadius = 8;
            texts.Add((b, size));
            Target(b);
            return b;
        }

        private void Target(VisualElement e)
        {
            e.style.minWidth = MinTarget;
            e.style.minHeight = MinTarget;
            targets.Add(e);
        }
    }
}
