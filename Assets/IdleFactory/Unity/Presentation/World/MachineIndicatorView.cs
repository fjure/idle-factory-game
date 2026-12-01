using System;
using System.Collections.Generic;
using IdleFactory.Unity.Presentation.Look;
using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// The in-world state indicator of the F007 look (T611, FR-027b, research R10): one plated glyph per non-running occupied machine, and the upgrade
    /// glyph of the same plate family, drawn at the per-look anchors of <see cref="CueAnchors"/>. The view decides nothing. The state comes only from
    /// <see cref="SlotVisual.BadgeKey"/>, which <c>SlotGridModel.BadgeFor</c> resolved with the one badge precedence, mapped through
    /// <see cref="StateCueSet"/> (FR-027: no second precedence rule). A running machine (the intentionally empty row), an empty or a locked slot shows no indicator.
    /// <para>
    /// The glyph is the normative state carrier (UX-2): a static sprite, so reduced motion needs no fallback, and it is not hidden by the marker scale rule.
    /// It is authored at its final size (a 26 px plate) and scales only with the camera. Sprites come from the active look's catalog under the
    /// <see cref="IndicatorGlyphs"/> keys; a catalog without them (the F006 look) draws nothing, so binding the view cannot change the F006 look. The view
    /// expects the same parent transform as the slot grid (the layout coordinates are world coordinates). Renderers are built once per layout size and
    /// every refresh reuses them: no steady-state allocation.
    /// </para>
    /// </summary>
    public sealed class MachineIndicatorView : MonoBehaviour
    {
        /// <summary>The indicator draws with the state badge of the F006 look: above the machine art of every row and the markers of its own row.</summary>
        public const int BadgeOrderOffset = 3;

        private sealed class SlotIndicator
        {
            public SpriteRenderer Indicator;
            public SpriteRenderer Upgrade;
            public string IndicatorKey;
            public bool UpgradeShown;
            public Material DefaultMaterial;
        }

        private PresentationSpriteCatalog sprites;
        private CueAnchors anchors = CueAnchors.F006;
        private StateCueSet cues = StateCueSet.Default;
        private SlotGridView bound;
        private SlotIndicator[] slots = Array.Empty<SlotIndicator>();
        private Action<FactoryWorldLayout> layoutHandler;
        private Action<IReadOnlyList<SlotVisual>> visualsHandler;
        private Material spriteMaterial;
        private SortOrderTable sortOrders;

        /// <summary>The anchors the view places the glyphs with.</summary>
        public CueAnchors Anchors => anchors;

        /// <summary>The number of state indicators shown now (excludes the upgrade glyphs).</summary>
        public int VisibleIndicatorCount
        {
            get
            {
                var count = 0;
                foreach (var slot in slots)
                {
                    count += slot.Indicator != null && slot.Indicator.enabled ? 1 : 0;
                }

                return count;
            }
        }

        /// <summary>Gives the view the catalog and the cue anchors of the active look. A null <paramref name="stateCues"/> is the default Art Bible table.</summary>
        public void Configure(PresentationSpriteCatalog catalog, CueAnchors cueAnchors, StateCueSet stateCues = null)
        {
            sprites = catalog ?? throw new ArgumentNullException(nameof(catalog));
            anchors = cueAnchors;
            cues = stateCues ?? StateCueSet.Default;
            if (bound != null)
            {
                Rebuild(bound.Layout);
                Refresh(bound.Visuals);
            }
        }

        /// <summary>
        /// F1 (C1 spike, T626): under the Universal renderer the default sprite material exists only in the editor, so a look that draws through it gives every sprite renderer an explicit material.
        /// A null material restores what each renderer had when it was created (the 2D renderer's default), which is what every other look uses.
        /// </summary>
        public void SetSpriteMaterial(Material material)
        {
            spriteMaterial = material;
            foreach (var slot in slots)
            {
                ApplyMaterial(slot.Indicator, slot.DefaultMaterial);
                ApplyMaterial(slot.Upgrade, slot.DefaultMaterial);
            }
        }

        /// <summary>The material the indicator renderer of a slot draws with now.</summary>
        public Material MaterialOf(int slotIndex) => slotIndex >= 0 && slotIndex < slots.Length ? slots[slotIndex].Indicator.sharedMaterial : null;

        /// <summary>
        /// The sort-order table of a look that draws meshes (F2, T626): the indicator and the upgrade glyph take the table's indicator order, above every mesh, marker, effect and frame of every row.
        /// Null keeps the shipped order.
        /// </summary>
        public void SetSortOrders(SortOrderTable table)
        {
            sortOrders = table;
            if (bound != null)
            {
                Rebuild(bound.Layout);
            }
        }

        private void ApplyMaterial(SpriteRenderer renderer, Material fallback)
        {
            if (renderer == null)
            {
                return;
            }

            if (spriteMaterial != null)
            {
                renderer.sharedMaterial = spriteMaterial;
            }
            else if (fallback != null)
            {
                renderer.sharedMaterial = fallback;
            }
        }

        /// <summary>
        /// Follows a slot grid: a layout change rebuilds the renderers for its locations, and every render of the grid refreshes the indicators from the same
        /// visuals. Binding again replaces the previous grid.
        /// </summary>
        public void Bind(SlotGridView slotGrid)
        {
            Unbind();
            bound = slotGrid ?? throw new ArgumentNullException(nameof(slotGrid));
            layoutHandler ??= OnLayoutChanged;
            visualsHandler ??= Refresh;
            bound.LayoutChanged += layoutHandler;
            bound.VisualsRendered += visualsHandler;
            Rebuild(bound.Layout);
            Refresh(bound.Visuals);
        }

        private void Unbind()
        {
            if (bound == null)
            {
                return;
            }

            bound.LayoutChanged -= layoutHandler;
            bound.VisualsRendered -= visualsHandler;
            bound = null;
        }

        private void OnLayoutChanged(FactoryWorldLayout layout)
        {
            Rebuild(layout);
            if (bound != null)
            {
                Refresh(bound.Visuals);
            }
        }

        /// <summary>The state indicator renderer of a slot (enabled only while an indicator is shown), or null.</summary>
        public SpriteRenderer IndicatorRendererOf(int slotIndex) => slotIndex >= 0 && slotIndex < slots.Length ? slots[slotIndex].Indicator : null;

        /// <summary>The upgrade glyph renderer of a slot (enabled only while the glyph is shown), or null.</summary>
        public SpriteRenderer UpgradeRendererOf(int slotIndex) => slotIndex >= 0 && slotIndex < slots.Length ? slots[slotIndex].Upgrade : null;

        /// <summary>The glyph key the slot shows as its state indicator, or null (running, empty, locked, or a catalog without the glyph).</summary>
        public string IndicatorKeyOf(int slotIndex) => slotIndex >= 0 && slotIndex < slots.Length ? slots[slotIndex].IndicatorKey : null;

        /// <summary>
        /// The glyph key that the badge precedence result of a slot maps to, or null for a running machine and for every slot that is not occupied. Pure: it is the
        /// only decision of the view, and it reads <see cref="SlotVisual.BadgeKey"/> through <see cref="StateCueSet"/>.
        /// </summary>
        public static string GlyphKeyFor(in SlotVisual visual, StateCueSet cueSet)
        {
            if (visual.Condition != SlotCondition.Occupied || visual.BadgeKey == null)
            {
                return null;
            }

            return (cueSet ?? StateCueSet.Default).TryGetRowForBadgeKey(visual.BadgeKey, out var row) && !row.IntentionallyEmpty
                ? IndicatorGlyphs.KeyOf(row.State)
                : null;
        }

        /// <summary>The upgrade glyph is drawn under the F006 rule of the upgrade marker: the presentation flag is set and the Item boost keeps marker box M1 (FR-027).</summary>
        public static bool ShowsUpgradeGlyph(in SlotVisual visual) =>
            visual.Condition == SlotCondition.Occupied && visual.UpgradeMarker && !visual.Boosted;

        /// <summary>Draws the indicators of <paramref name="visuals"/> at their slots. Allocation-free once the renderers exist.</summary>
        public void Refresh(IReadOnlyList<SlotVisual> visuals)
        {
            if (visuals == null)
            {
                throw new ArgumentNullException(nameof(visuals));
            }

            if (sprites == null || bound == null)
            {
                return;
            }

            var layout = bound.Layout;
            for (var i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                slot.IndicatorKey = null;
                slot.UpgradeShown = false;
                if (i >= visuals.Count || i >= layout.LocationCount)
                {
                    slot.Indicator.enabled = false;
                    slot.Upgrade.enabled = false;
                    continue;
                }

                var visual = visuals[i];
                var pivot = layout.AnchorOf(new BuildingLocationId(i));
                var key = GlyphKeyFor(visual, cues);
                if (Draw(slot.Indicator, key, pivot + anchors.IndicatorOffset))
                {
                    slot.IndicatorKey = key;
                }

                slot.UpgradeShown = Draw(slot.Upgrade, ShowsUpgradeGlyph(visual) ? IndicatorGlyphs.UpgradeKey : null, pivot + anchors.UpgradeGlyphOffset);
            }
        }

        // Places the sprite's visual centre on `centre` (a tight sprite of any pivot) and enables the renderer; false (renderer off) without a key or a sprite.
        private bool Draw(SpriteRenderer renderer, string key, Vector2 centre)
        {
            if (key == null || !sprites.TryGetEntry(key, out var entry) || entry.Sprite == null)
            {
                renderer.sprite = null;
                renderer.enabled = false;
                return false;
            }

            var sprite = entry.Sprite;
            var local = sprite.bounds.center;
            renderer.sprite = sprite;
            renderer.transform.localPosition = new Vector3(centre.x - local.x, centre.y - local.y, 0f);
            renderer.enabled = true;
            return true;
        }

        private void Rebuild(FactoryWorldLayout layout)
        {
            if (slots.Length != layout.LocationCount)
            {
                foreach (var slot in slots)
                {
                    DestroyRenderer(slot.Indicator);
                    DestroyRenderer(slot.Upgrade);
                }

                var layerId = SortingLayer.NameToID(SlotGridView.OverlaySortingLayer);
                slots = new SlotIndicator[layout.LocationCount];
                for (var i = 0; i < slots.Length; i++)
                {
                    slots[i] = new SlotIndicator
                    {
                        Indicator = CreateRenderer("Indicator " + (i + 1), layerId),
                        Upgrade = CreateRenderer("UpgradeGlyph " + (i + 1), layerId),
                    };
                    slots[i].DefaultMaterial = slots[i].Indicator.sharedMaterial;
                    ApplyMaterial(slots[i].Indicator, slots[i].DefaultMaterial);
                    ApplyMaterial(slots[i].Upgrade, slots[i].DefaultMaterial);
                }
            }

            // The rows decide the order: a front row draws after the row behind it, and every indicator after every selection frame.
            for (var i = 0; i < slots.Length; i++)
            {
                var sortKey = layout.SortKeyOf(new BuildingLocationId(i));
                var order = sortOrders != null ? sortOrders.IndicatorOrder(sortKey) : SlotGridView.OverlayOrder + sortKey * 4 + BadgeOrderOffset;
                slots[i].Indicator.sortingOrder = order;
                slots[i].Upgrade.sortingOrder = order;
            }
        }

        private SpriteRenderer CreateRenderer(string name, int layerId)
        {
            var child = new GameObject(name);
            child.transform.SetParent(transform, false);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sortingLayerID = layerId;
            renderer.enabled = false;
            return renderer;
        }

        private static void DestroyRenderer(SpriteRenderer renderer)
        {
            if (renderer != null)
            {
                Destroy(renderer.gameObject);
            }
        }

        private void OnDestroy() => Unbind();
    }
}
