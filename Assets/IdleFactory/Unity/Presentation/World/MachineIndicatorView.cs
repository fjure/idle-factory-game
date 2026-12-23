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
    /// It is authored at one size (a 26 px plate). Under a look with a fixed screen size (R1, T656: <see cref="UseFixedScreenSize"/>) the view sizes the plate every
    /// frame so that it shows at 24 pt (the chevron too) at any camera scale and pixels-per-point; under every other look it scales only with the camera. Sprites come from the active look's catalog under the
    /// <see cref="IndicatorGlyphs"/> keys; a catalog without them (the F006 look) draws nothing, so binding the view cannot change the F006 look. The view
    /// expects the same parent transform as the slot grid (the layout coordinates are world coordinates). Renderers are built once per layout size and
    /// every refresh reuses them: no steady-state allocation.
    /// </para>
    /// </summary>
    public sealed class MachineIndicatorView : MonoBehaviour
    {
        /// <summary>The indicator draws with the state badge of the F006 look: above the machine art of every row and the markers of its own row.</summary>
        public const int BadgeOrderOffset = 3;

        /// <summary>
        /// Where the lower edge of the sign of a 3D machine stands, relative to the centre of its pad: on the right rim, beside the working parts (ram, bench, drill). The sign grows upward from
        /// here when the camera is far away, so it never reaches down over the machine of the next row. The upgrade chevron takes the left rim while a state sign shows. A machine that works on its right rim
        /// (<see cref="F007R3BlobMachineAdapter.WorksOnTheRightRim"/>) has all its signs on the left, the chevron above the state sign; those of a Press stand higher (<see cref="HighStep"/>).
        /// </summary>
        public static readonly Vector2 PadSign = new Vector2(0.95f, -0.60f);

        /// <summary>The place of a sign that is large against the machines (a tablet, a small phone): a little inward and up, clear of the tap shapes of the machine beside it and of the one in front.</summary>
        public static readonly Vector2 LargePadSign = new Vector2(0.88f, -0.52f);

        /// <summary>A sign on the left rim stands this much nearer to its machine, so it keeps its distance from the right sign of the machine beside it.</summary>
        public const float LeftInset = 0.2f;

        /// <summary>And this much higher, clear of the chimney of a Smelter in the row in front.</summary>
        public const float LeftLift = 0.28f;

        /// <summary>The chevron above a state sign stands apart from it (y) and further out (x), so the feed tray of the Smelter stays in sight. On the smallest phone the step is still about 4 points high.</summary>
        public static readonly Vector2 StackStep = new Vector2(-0.42f, 0.18f);

        /// <summary>
        /// The parts of a Press lie on both front corners of its pad (<see cref="F007R3BlobMachineAdapter.FillsTheFrontOfItsPad"/>): its signs stand this much further out and up than <see cref="LeftSignPlace"/>, before the
        /// left column of the frame and above the signs of the machine beside it.
        /// </summary>
        public static readonly Vector2 HighStep = new Vector2(-0.15f, 1.1f);

        // Half the width of a sign, in world units, at which it stands at PadSign and at LargePadSign; between them it moves evenly.
        private const float SmallSignHalf = 0.37f;
        private const float LargeSignHalf = 0.47f;

        /// <summary>The place of the lower edge of a sign of this half width, right of the centre of its pad.</summary>
        public static Vector2 SignPlace(float half) => Vector2.Lerp(PadSign, LargePadSign, Mathf.InverseLerp(SmallSignHalf, LargeSignHalf, half));

        /// <summary>The place of the lower edge of a sign of this half width on the left rim.</summary>
        public static Vector2 LeftSignPlace(float half)
        {
            var right = SignPlace(half);
            return new Vector2(LeftInset - right.x, right.y + LeftLift);
        }

        /// <summary>The place of the lower edge of the first sign of a machine of this type, relative to the centre of its pad.</summary>
        public static Vector2 PlaceOf(string machineKey, float half) =>
            F007R3BlobMachineAdapter.FillsTheFrontOfItsPad(machineKey) ? LeftSignPlace(half) + HighStep
            : F007R3BlobMachineAdapter.WorksOnTheRightRim(machineKey) ? LeftSignPlace(half)
            : SignPlace(half);

        /// <summary>True when both signs of this type stand on the left rim, one above the other.</summary>
        public static bool StacksSigns(string machineKey) => F007R3BlobMachineAdapter.FillsTheFrontOfItsPad(machineKey) || F007R3BlobMachineAdapter.WorksOnTheRightRim(machineKey);

        /// <summary>A problem sign of a 3D machine stays this long after its problem ended, so a machine that waits for a moment in every cycle does not make its sign blink.</summary>
        public const float HoldSeconds = 1f;

        private sealed class SlotIndicator
        {
            public SpriteRenderer Indicator;
            public SpriteRenderer Upgrade;
            public string IndicatorKey;
            public bool UpgradeShown;
            public Material DefaultMaterial;
            public Vector2 IndicatorCentre;
            public Vector2 UpgradeCentre;
            public float IndicatorSide = 1f;
            public float UpgradeSide = 1f;
            public bool UpgradeStacked;
            public bool High;
            public string HeldMachine;
            public float ProblemUntil;
            public bool Problem;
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
        private Camera screenCamera;
        private Func<float> pixelsPerPoint;
        private float screenPoints;
        private float lastPointsPerUnit = -1f;
        private float indicatorScale = 1f;
        private float upgradeScale = 1f;
        private float holdEnds = float.PositiveInfinity;

        /// <summary>The anchors the view places the glyphs with.</summary>
        public CueAnchors Anchors => anchors;

        /// <summary>True while the view holds the plate at a fixed screen size (<see cref="UseFixedScreenSize"/>).</summary>
        public bool HasFixedScreenSize => screenCamera != null && screenPoints > 0f;

        /// <summary>The scale the state plates are drawn at now (world size over the authored size): 1 unless a fixed screen size is on.</summary>
        public float IndicatorWorldScale => indicatorScale;

        /// <summary>The scale the upgrade chevron is drawn at now.</summary>
        public float UpgradeWorldScale => upgradeScale;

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
        /// Holds the state plate at <paramref name="points"/> on screen (24 pt under R1, FR-029; the chevron at <see cref="IndicatorGlyphs.UpgradeSizeRatio"/> of it), whatever the camera
        /// scale, so it does not grow with the machine art or with zoom. The size follows the camera's current points per world unit
        /// (<see cref="RunCameraFraming.PixelsPerCell"/>), read every frame, so an integer step, a pinch preview and a continuous zoom all keep it. Pass a null camera or
        /// non-positive points to return to the authored size that scales with the camera (every look but R1).
        /// </summary>
        public void UseFixedScreenSize(Camera camera, Func<float> pixelsPerPointSource, float points)
        {
            screenCamera = points > 0f ? camera : null;
            pixelsPerPoint = pixelsPerPointSource;
            screenPoints = screenCamera != null ? points : 0f;
            lastPointsPerUnit = -1f;
            RefreshScale();
        }

        private void LateUpdate()
        {
            if (HasFixedScreenSize)
            {
                RefreshScale();
            }

            if (Time.unscaledTime >= holdEnds && bound != null)
            {
                Refresh(bound.Visuals);
            }
        }

        /// <summary>
        /// The location whose shown sign (state plate or chevron) lies under a world point. A sign stands on the rim of its pad, partly beside the machine, and it is the part a player aims at, so it opens its
        /// own location. The front row wins, as it does in the picture.
        /// </summary>
        public bool TryHitSign(Vector2 world, out int slotIndex)
        {
            for (var i = slots.Length - 1; i >= 0; i--)
            {
                if (Covers(slots[i].Indicator, world) || Covers(slots[i].Upgrade, world))
                {
                    slotIndex = i;
                    return true;
                }
            }

            slotIndex = -1;
            return false;
        }

        private static bool Covers(SpriteRenderer renderer, Vector2 world)
        {
            if (!renderer.enabled)
            {
                return false;
            }

            var bounds = renderer.bounds;
            return Mathf.Abs(world.x - bounds.center.x) <= bounds.extents.x && Mathf.Abs(world.y - bounds.center.y) <= bounds.extents.y;
        }

        /// <summary>
        /// Recomputes the plate scales from the camera and re-places every shown glyph; a no-op when the camera did not change since the last call. Allocation-free.
        /// Public so a test or a capture can apply a camera change without waiting for the next frame.
        /// </summary>
        public void RefreshScale()
        {
            var pointsPerUnit = 0f;
            var newIndicator = 1f;
            var newUpgrade = 1f;
            if (HasFixedScreenSize)
            {
                pointsPerUnit = RunCameraFraming.PixelsPerCell(screenCamera, pixelsPerPoint != null ? pixelsPerPoint() : 1f);
                if (pointsPerUnit > 0f)
                {
                    newIndicator = IndicatorGlyphs.WorldScaleFor(screenPoints, pointsPerUnit);
                    newUpgrade = IndicatorGlyphs.WorldScaleFor(screenPoints * IndicatorGlyphs.UpgradeSizeRatio, pointsPerUnit);
                }
            }

            if (Mathf.Approximately(pointsPerUnit, lastPointsPerUnit) && Mathf.Approximately(newIndicator, indicatorScale) && Mathf.Approximately(newUpgrade, upgradeScale))
            {
                return;
            }

            lastPointsPerUnit = pointsPerUnit;
            indicatorScale = newIndicator;
            upgradeScale = newUpgrade;
            foreach (var slot in slots)
            {
                if (slot.Indicator.enabled)
                {
                    Place(slot.Indicator, Raised(slot.IndicatorCentre, slot.IndicatorSide, indicatorScale, false, slot.High), indicatorScale);
                }

                if (slot.Upgrade.enabled)
                {
                    Place(slot.Upgrade, Raised(slot.UpgradeCentre, slot.UpgradeSide, upgradeScale, slot.UpgradeStacked, slot.High), upgradeScale);
                }
            }
        }

        // The signs of the 3D machines stand on their lower edge on one side of the pad centre (1 right, -1 left), or on top of the sign that stands there; those of every other look are placed by their centre.
        private Vector2 Raised(Vector2 place, float side, float scale, bool stacked, bool high)
        {
            if (bound == null || bound.R3BlobAdapter == null)
            {
                return place;
            }

            var half = scale * IndicatorGlyphs.PlateSizePixels / (float)SlotGridLayout.Density * 0.5f;
            var sign = side < 0f ? LeftSignPlace(half) : SignPlace(half);
            // The state sign below is as large as the chevron (IndicatorGlyphs.UpgradeSizeRatio).
            return place + sign + (high ? HighStep : Vector2.zero) + new Vector2(0f, half) + (stacked ? StackStep + new Vector2(0f, half * 2f) : Vector2.zero);
        }

        // The sign to show now: the state of the machine, or the problem sign it showed until a moment ago.
        private string Held(SlotIndicator slot, in SlotVisual visual, string key, string shown)
        {
            var now = Time.unscaledTime;
            if (key != null)
            {
                slot.Problem = true;
                slot.HeldMachine = visual.MachineKey;
                return key;
            }

            if (slot.Problem)
            {
                slot.Problem = false;
                slot.ProblemUntil = now;
            }

            var ends = slot.ProblemUntil + HoldSeconds;
            if (shown == null || bound.R3BlobAdapter == null || visual.Condition != SlotCondition.Occupied || visual.MachineKey != slot.HeldMachine || now >= ends)
            {
                return null;
            }

            holdEnds = Mathf.Min(holdEnds, ends);
            return shown;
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
            holdEnds = float.PositiveInfinity;
            for (var i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                var shown = slot.IndicatorKey;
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
                var state = GlyphKeyFor(visual, cues);
                var key = Held(slot, visual, state, shown);
                // A machine in trouble offers no upgrade (FR-027). While its problem sign is only held, it still counts as in trouble: a chevron that came and went with every short wait would blink beside a steady sign.
                var heldProblem = state == null && key != null && key != IndicatorGlyphs.PausedKey && key != IndicatorGlyphs.InactiveKey;
                if (bound.R3BlobAdapter != null)
                {
                    var pad = layout.PlateCentreOf(new BuildingLocationId(i));
                    slot.IndicatorCentre = pad;
                    slot.UpgradeCentre = pad;
                    slot.High = F007R3BlobMachineAdapter.FillsTheFrontOfItsPad(visual.MachineKey);
                    var left = StacksSigns(visual.MachineKey);
                    slot.IndicatorSide = left ? -1f : 1f;
                    slot.UpgradeSide = left || key != null ? -1f : 1f;
                    slot.UpgradeStacked = left && key != null;
                }
                else
                {
                    slot.IndicatorCentre = pivot + anchors.IndicatorOffset;
                    slot.UpgradeCentre = pivot + anchors.UpgradeGlyphOffset;
                }

                if (Draw(slot.Indicator, key, Raised(slot.IndicatorCentre, slot.IndicatorSide, indicatorScale, false, slot.High), indicatorScale))
                {
                    slot.IndicatorKey = key;
                }

                slot.UpgradeShown = Draw(slot.Upgrade, ShowsUpgradeGlyph(visual) && !heldProblem ? IndicatorGlyphs.UpgradeKey : null, Raised(slot.UpgradeCentre, slot.UpgradeSide, upgradeScale, slot.UpgradeStacked, slot.High), upgradeScale);
            }
        }

        // Places the sprite's visual centre on `centre` (a tight sprite of any pivot) at `scale` times its authored size and enables the renderer; false (renderer off) without a key or a sprite.
        private bool Draw(SpriteRenderer renderer, string key, Vector2 centre, float scale)
        {
            if (key == null || !sprites.TryGetEntry(key, out var entry) || entry.Sprite == null)
            {
                renderer.sprite = null;
                renderer.enabled = false;
                return false;
            }

            renderer.sprite = entry.Sprite;
            Place(renderer, centre, scale);
            renderer.enabled = true;
            return true;
        }

        private static void Place(SpriteRenderer renderer, Vector2 centre, float scale)
        {
            var local = renderer.sprite.bounds.center;
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
            renderer.transform.localPosition = new Vector3(centre.x - local.x * scale, centre.y - local.y * scale, 0f);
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
