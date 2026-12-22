using System;
using System.Collections.Generic;
using IdleFactory.Run.Application;
using IdleFactory.Unity.Presentation.Look;
using UnityEngine;
using UnityEngine.Rendering;

namespace IdleFactory.Unity.Presentation
{
    internal sealed class SlotRenderers
    {
        private readonly Transform root;
        private readonly Transform overlays;
        private readonly SortingGroup bodyGroup;
        private readonly SpriteRenderer plate;
        private readonly SpriteRenderer machine;
        private readonly SpriteRenderer accent;
        private readonly SpriteRenderer frame;
        private readonly SpriteRenderer label;
        private readonly SpriteRenderer badge;
        private readonly SpriteRenderer boosted;
        private readonly SpriteRenderer overdrive;
        private readonly SpriteRenderer upgrade;
        private readonly SpriteRenderer[] all;
        private bool hasBoosted;
        private bool hasOverdrive;
        private bool hasUpgrade;
        private bool hasLabel;
        private LabelPolicy labelPolicy = LabelPolicy.Never;
        private PresentationSpriteEntry machineEntry;
        private PresentationSpriteEntry accentEntry;
        private bool plateCanvas;
        private bool machineCanvas;
        private bool accentCanvas;
        private bool frameCanvas;
        private bool labelCanvas;
        private bool badgeCanvas;
        private bool boostedCanvas;
        private bool overdriveCanvas;
        private bool animated;
        private int machineFrame;
        private int accentFrame;
        private readonly Transform body;
        private LayeredMachineSet layeredSet;
        private LayeredMachineView layered;
        private string layeredKey;
        private bool layeredOn;
        private bool layeredProblemLogged;
        private readonly int slotIndex;
        private MeshMachineWorld meshWorld;
        private MeshMachineView meshView;
        private string meshKey;
        private bool meshOn;
        private bool meshProblemLogged;
        private Vector2 platePosition;
        private float yFrontRow;
        private int sortKey;
        private Quaternion? framePlane;
        private Vector2 frameOffset;

        /// <summary>The tint of an occupied or locked location while the build card is open (C-44): about half brightness.</summary>
        public static readonly Color MutedTint = new Color(0.5f, 0.5f, 0.5f, 1f);

        public SlotRenderers(Transform parent, int index, int overlayLayerId)
        {
            slotIndex = index;
            var slotObject = new GameObject("Slot " + (index + 1));
            slotObject.transform.SetParent(parent, false);
            root = slotObject.transform;

            // The machine's one Sorting Group: plate, machine and accent sort among themselves and, as a unit, by slot row.
            var bodyObject = new GameObject("Body");
            bodyObject.transform.SetParent(root, false);
            body = bodyObject.transform;
            bodyGroup = bodyObject.AddComponent<SortingGroup>();
            plate = Create(body, "Plate", SlotGridView.PlateOrder, 0);
            machine = Create(body, "Machine", SlotGridView.MachineOrder, 0);
            accent = Create(body, "Accent", SlotGridView.AccentOrder, 0);

            // Overlays are outside the group, on the overlay layer, so no machine art of any row can cover them.
            var overlayObject = new GameObject("Overlays");
            overlayObject.transform.SetParent(root, false);
            overlays = overlayObject.transform;
            frame = Create(overlays, "Selection", SlotGridView.FrameOrder, overlayLayerId);
            label = Create(overlays, "Label", SlotGridView.OverlayOrder, overlayLayerId);
            boosted = Create(overlays, "Boosted", SlotGridView.OverlayOrder + 1, overlayLayerId);
            overdrive = Create(overlays, "Overdrive", SlotGridView.OverlayOrder + 2, overlayLayerId);
            badge = Create(overlays, "Badge", SlotGridView.OverlayOrder + 3, overlayLayerId);
            // FR-027 (T563): the upgrade marker shares the boosted marker's sorting order: the two are never drawn together (a boosted machine keeps its Item marker).
            upgrade = Create(overlays, "UpgradeMarker", SlotGridView.OverlayOrder + 1, overlayLayerId);
            all = new[] { plate, machine, accent, frame, label, badge, boosted, overdrive, upgrade };
        }

        /// <summary>Moves the selection frame, the label, the badges and the markers to a world depth: the 3D machines write depth, so a sorting order alone cannot draw a cue over them.</summary>
        /// <summary>Lays the selection frame on the building pad (a look with 3D pads); null keeps it upright on the plate canvas. The offset is the pad surface relative to the plate centre.</summary>
        public void SetFramePlane(Quaternion? plane, Vector2 offset)
        {
            framePlane = plane;
            frameOffset = offset;
            frame.transform.localRotation = plane ?? Quaternion.identity;
        }

        public void SetOverlayDepth(float z) => overlays.localPosition = new Vector3(0f, 0f, z);

        public IReadOnlyList<SpriteRenderer> All => all;

        public bool AccentActive => accent.enabled;

        /// <summary>The layered machine view of this slot while the look draws the machine from layers (T623), or null.</summary>
        public LayeredMachineView LayeredView => layeredOn ? layered : null;

        /// <summary>The mesh machine view of this slot while the look draws the machine as a mesh (T628), or null.</summary>
        public MeshMachineView MeshView => meshOn ? meshView : null;

        /// <summary>
        /// T628 (look C): the mesh machines of the active look, or null for a look that draws sprites. The plate moves under the meshes (on the links layer, in row order) and the overlays take their
        /// orders from the profile's sort-order table; the next <see cref="Show"/> draws a bound machine key as a mesh.
        /// </summary>
        public void UseMeshes(MeshMachineWorld world)
        {
            if (!ReferenceEquals(meshWorld, null) && !ReferenceEquals(meshWorld, world))
            {
                meshWorld.ClearSlotLamp(slotIndex);
            }

            meshWorld = world;
            meshKey = null;
            meshProblemLogged = false;
            DeactivateMesh();
            if (meshView != null)
            {
                meshView.Clear();
            }

            ApplyOrders();
        }

        /// <summary>The plate centre and the world y of the front row, which the depth of a mesh follows (S3).</summary>
        public void SetMeshPlacement(Vector2 plateCentre, float frontRowY)
        {
            platePosition = plateCentre;
            yFrontRow = frontRowY;
            if (meshOn)
            {
                meshView.Place(platePosition, yFrontRow, sortKey);
            }
        }

        /// <summary>
        /// T623 (look B): the layered machines of the active look, or null for a look that draws every machine as one sprite. The next <see cref="Show"/> draws a bound key with the layers.
        /// </summary>
        public void UseLayered(LayeredMachineSet set)
        {
            layeredSet = set;
            layeredKey = null;
            layeredProblemLogged = false;
            DeactivateLayered();
        }

        public int ActiveCount
        {
            get
            {
                var count = 0;
                foreach (var renderer in all)
                {
                    count += renderer.enabled ? 1 : 0;
                }

                return count + (layeredOn ? layered.ActiveRendererCount : 0) + (meshOn ? 1 : 0);
            }
        }

        public SpriteRenderer Get(SlotGridView.SlotRendererRole role)
        {
            switch (role)
            {
                case SlotGridView.SlotRendererRole.Plate: return plate;
                case SlotGridView.SlotRendererRole.Machine: return machine;
                case SlotGridView.SlotRendererRole.Accent: return accent;
                case SlotGridView.SlotRendererRole.Frame: return frame;
                case SlotGridView.SlotRendererRole.Label: return label;
                case SlotGridView.SlotRendererRole.Badge: return badge;
                case SlotGridView.SlotRendererRole.Boosted: return boosted;
                case SlotGridView.SlotRendererRole.Overdrive: return overdrive;
                case SlotGridView.SlotRendererRole.UpgradeMarker: return upgrade;
                default: return null;
            }
        }

        public void SetOrigin(Vector2 pivot, int row)
        {
            // The slot root sits on the footprint pivot; canvas layers and overlay anchors are relative to it.
            root.localPosition = new Vector3(pivot.x, pivot.y, 0f);
            sortKey = row;
            ApplyOrders();
        }

        // The sorting orders of the slot: the shipped constants plus the row, or, while the look draws meshes, the profile's sort-order table (category-major, row-minor, FR-010).
        private void ApplyOrders()
        {
            var row = sortKey;
            if (meshWorld != null)
            {
                var table = meshWorld.Sorts;
                // The plate lies on the links layer: above the floor, below every blob and mesh of the Default layer.
                bodyGroup.sortingLayerID = SortingLayer.NameToID(DepotLinkView.LinksSortingLayer);
                bodyGroup.sortingOrder = row;
                frame.sortingOrder = table.FrameOrder(row);
                label.sortingOrder = table.MarkerOrder(row);
                boosted.sortingOrder = table.MarkerOrder(row) + 1;
                overdrive.sortingOrder = table.MarkerOrder(row) + 2;
                badge.sortingOrder = table.MarkerOrder(row) + 3;
                upgrade.sortingOrder = table.IndicatorOrder(row);
                return;
            }

            bodyGroup.sortingLayerID = SortingLayer.NameToID("Default");
            bodyGroup.sortingOrder = row;
            frame.sortingOrder = SlotGridView.FrameOrder + row;
            label.sortingOrder = SlotGridView.OverlayOrder + row * 4;
            boosted.sortingOrder = SlotGridView.OverlayOrder + row * 4 + 1;
            upgrade.sortingOrder = SlotGridView.OverlayOrder + row * 4 + 1;
            overdrive.sortingOrder = SlotGridView.OverlayOrder + row * 4 + 2;
            badge.sortingOrder = SlotGridView.OverlayOrder + row * 4 + 3;
        }

        public void Show(SlotVisual visual, PresentationSpriteCatalog catalog, StateCueSet cues, bool highlighted = false, string previewKey = null, bool muted = false, bool legacyUpgradeMarker = true, bool hide2DBody = false)
        {
            var hasRow = cues.TryGetRowForBadgeKey(visual.BadgeKey, out var cueRow);
            var running = hasRow && cueRow.State == MachineVisualState.Running;
            labelPolicy = StateCueSet.LabelPolicyFor(visual.Condition);

            // The catalog states per key whether the frames are a canvas layer (the shape of the requirement row they matched), so the
            // placement no longer depends on a sprite-size guess (T440 carry-forward).
            plateCanvas = IsCanvas(Apply(plate, catalog, visual.BaseKey), plate);
            // T539 (FR-033): the build card's ghost is the selected type's body at frame 0 and 60 % alpha on an empty location. It never animates (no cue row,
            // so `animated` stays false) and never replaces a real machine.
            var ghost = visual.MachineKey == null && visual.Condition == SlotCondition.Empty && previewKey != null;
            machineEntry = Apply(machine, catalog, ghost ? previewKey : visual.MachineKey);
            // C-44 (T560): while the build card is open an occupied or locked location is muted (a dim tint on the plate and the machine), an explicit "not here".
            var body = muted ? MutedTint : Color.white;
            plate.color = body;
            machine.color = ghost && machineEntry != null ? new Color(1f, 1f, 1f, SlotGridView.PreviewAlpha) : body;
            machineCanvas = IsCanvas(machineEntry, machine);
            // A machine that the 3D adapter draws never builds its superseded layered or mesh machine.
            ShowLayered(catalog, ghost || hide2DBody ? null : visual.MachineKey, running, hasRow ? cueRow.State : MachineVisualState.Inactive, body);
            ShowMesh(ghost || hide2DBody ? null : visual.MachineKey, hasRow ? cueRow.State : MachineVisualState.Inactive, visual.Selected);
            accentEntry = running ? Apply(accent, catalog, StateCueSet.AccentKeyFor(visual.MachineKey)) : Apply(accent, catalog, null);
            accentCanvas = IsCanvas(accentEntry, accent);
            animated = running;
            machineFrame = 0;
            accentFrame = 0;

            // T539 (FR-033): an available build location carries the selection frame at reduced alpha; the selected (preview) location keeps the full frame.
            frameCanvas = IsCanvas(Apply(frame, catalog, visual.Selected || highlighted ? StateCueSet.SelectionFrameKey : null), frame);
            frame.color = visual.Selected || !highlighted ? Color.white : new Color(1f, 1f, 1f, SlotGridView.HighlightAlpha);
            var labelEntry = Apply(label, catalog, StateCueSet.LabelKeyFor(visual.Condition, visual.UnlockLevel));
            hasLabel = labelEntry != null;
            labelCanvas = IsCanvas(labelEntry, label);

            // One badge per occupied slot, from the cue row of the resolved state. The running row is intentionally empty
            // (owner decision R8): its key resolves to an entry without a sprite and the view draws nothing for it.
            badgeCanvas = IsCanvas(Apply(badge, catalog, hasRow && !cueRow.IntentionallyEmpty ? cueRow.CueIconKey : null), badge);
            var boostedEntry = Apply(boosted, catalog, visual.Boosted ? StateCueSet.MarkerKeys[0] : null);
            hasBoosted = boostedEntry != null;
            boostedCanvas = IsCanvas(boostedEntry, boosted);
            var overdriveEntry = Apply(overdrive, catalog, visual.Overdrive ? StateCueSet.MarkerKeys[1] : null);
            hasOverdrive = overdriveEntry != null;
            overdriveCanvas = IsCanvas(overdriveEntry, overdrive);

            // FR-027 (T563): lower priority than every other cue. A problem badge already cleared `UpgradeMarker`; an Item boost keeps marker box M1.
            // T656 (R1 remediation): a look that draws the plated indicator family draws the upgrade chevron there (MachineIndicatorView.ShowsUpgradeGlyph, the same flag), so the F006 marker
            // is not drawn as a second upgrade cue beside it.
            var upgradeEntry = Apply(upgrade, catalog, legacyUpgradeMarker && visual.UpgradeMarker && !visual.Boosted ? SlotGridModel.UpgradeMarkerKey : null);
            hasUpgrade = upgradeEntry != null;
            upgrade.transform.localScale = Vector3.one;
            upgrade.transform.localPosition = new Vector3(StateCueGeometry.UpgradeMarkerOffset.x, StateCueGeometry.UpgradeMarkerOffset.y, 0f);

            PlaceLayer(plate, plateCanvas);
            PlaceLayer(machine, machineCanvas);
            PlaceLayer(accent, accentCanvas);
            PlaceLayer(frame, frameCanvas);
            PlaceLayer(label, labelCanvas);
            if (framePlane.HasValue)
            {
                var centre = platePosition + frameOffset - (Vector2)root.localPosition;
                frame.transform.localPosition = new Vector3(centre.x, centre.y, 0f);
                frame.transform.localScale = Vector3.one;
            }

            if (hide2DBody)
            {
                plate.enabled = false;
                machine.enabled = false;
                accent.enabled = false;
                animated = running;
            }
        }

        public void Hide()
        {
            foreach (var renderer in all)
            {
                renderer.enabled = false;
            }

            hasBoosted = hasOverdrive = hasUpgrade = hasLabel = false;
            machineEntry = accentEntry = null;
            animated = false;
            DeactivateLayered();
            DeactivateMesh();
        }

        public void Advance(long milliseconds, bool frozen)
        {
            if (layeredOn)
            {
                // A machine that is not running holds frame 0 on every layer (T618 finding 2, T623 carry-over 1): animated is the running state of the cue row of the read model.
                layered.Advance(milliseconds, frozen, animated);
            }

            if (meshOn)
            {
                // T628 carry-over a: the running flag of the read model (the cue row of this slot) reaches the mesh. A machine that is not running holds its still pose, like every other look.
                meshView.Advance(milliseconds, frozen, animated);
            }

            if (!animated)
            {
                return;
            }

            Step(machine, machineEntry, milliseconds, frozen, ref machineFrame);
            Step(accent, accentEntry, milliseconds, frozen, ref accentFrame);
        }

        public void ApplyOverlay(float badgeScale, float markerScale, bool markersVisible, float pointsPerCell)
        {
            // A canvas layer (the F004 art) is authored at its final size and keeps scale 1; only a tight placeholder scales.
            var badgeFactor = badgeCanvas ? 1f : badgeScale;
            badge.transform.localScale = new Vector3(badgeFactor, badgeFactor, 1f);
            badge.transform.localPosition = BadgePosition(badge.sprite, badgeFactor, badgeCanvas);
            PlaceMarker(boosted, boostedCanvas, markerScale, StateCueGeometry.Marker1Offset);
            PlaceMarker(overdrive, overdriveCanvas, markerScale, StateCueGeometry.Marker2Offset);
            boosted.enabled = hasBoosted && markersVisible;
            overdrive.enabled = hasOverdrive && markersVisible;
            upgrade.enabled = hasUpgrade && markersVisible;
            label.enabled = hasLabel && labelPolicy.IsShown(pointsPerCell, StateCueGeometry.ArtPixelsPerCell);
        }

        public void Destroy()
        {
            if (root != null)
            {
                UnityEngine.Object.Destroy(root.gameObject);
            }
        }

        private void ShowLayered(PresentationSpriteCatalog catalog, string key, bool running, MachineVisualState state, Color tint)
        {
            if (layeredSet == null || key == null || !layeredSet.TryGet(key, out var layout))
            {
                DeactivateLayered();
                return;
            }

            if (layered == null)
            {
                var child = new GameObject("Layered");
                child.transform.SetParent(body, false);
                layered = child.AddComponent<LayeredMachineView>();
            }

            layered.gameObject.SetActive(true);
            if (!layered.IsConfigured || !string.Equals(layeredKey, key, StringComparison.Ordinal))
            {
                layeredKey = key;
                layered.Configure(catalog, layout, layeredSet.AdditiveMaterial, layeredSet.MultiplyMaterial);
                layered.SetSorting(0, SlotGridView.MachineOrder);
            }

            layeredOn = layered.IsConfigured;
            // Fail closed (look-profile rule 3): a layered machine that cannot resolve a layer draws nothing, never the plain body of another look.
            machine.enabled = false;
            if (!layeredOn)
            {
                if (!layeredProblemLogged)
                {
                    layeredProblemLogged = true;
                    Debug.LogError(layered.Problem);
                }

                return;
            }

            layered.SetBodyTint(tint);
            layered.SetEmissiveLevel(state == MachineVisualState.Running ? 1f : 0f);
            if (!running)
            {
                layered.Advance(0L, true, false);
            }
        }

        private void ShowMesh(string key, MachineVisualState state, bool selected)
        {
            if (meshWorld == null || key == null)
            {
                DeactivateMesh();
                return;
            }

            var prefab = meshWorld.PrefabFor(key);
            if (prefab == null)
            {
                // Fail closed (look-profile rule 3): a machine key that the profile binds no mesh for draws nothing, never another machine's mesh or a sprite of another look.
                DeactivateMesh();
                machine.enabled = false;
                return;
            }

            if (meshView == null)
            {
                var host = new GameObject("Mesh");
                host.transform.SetParent(root, false);
                meshView = host.AddComponent<MeshMachineView>();
            }

            if (!meshView.IsConfigured || !string.Equals(meshKey, key, StringComparison.Ordinal))
            {
                meshKey = key;
                if (!meshView.Configure(prefab, meshWorld.Sorts, meshWorld.Depth, null, meshWorld.SpecFor(key)))
                {
                    if (!meshProblemLogged)
                    {
                        meshProblemLogged = true;
                        Debug.LogError(meshView.Problem);
                    }

                    DeactivateMesh();
                    return;
                }

                meshView.SetSpriteMaterial(meshWorld.SpriteMaterial);
            }

            meshView.SetVisible(true);
            meshOn = true;
            machine.enabled = false;
            meshView.Place(platePosition, yFrontRow, sortKey);
            meshWorld.SetSlotLamp(slotIndex, meshView, MachineLampLevel.For(state), selected, sortKey, platePosition);
        }

        private void DeactivateMesh()
        {
            meshOn = false;
            if (meshView != null && meshView.IsConfigured)
            {
                meshView.SetVisible(false);
            }

            meshWorld?.ClearSlotLamp(slotIndex);
        }

        private void DeactivateLayered()
        {
            layeredOn = false;
            if (layered != null)
            {
                layered.gameObject.SetActive(false);
            }
        }

        // A canvas layer sits on the footprint pivot (the slot root); the F003 placeholders keep their bottom-left pivot at the former
        // slot corner, 1 cell left of and 15 art px below the pivot.
        private static readonly Vector2 PlaceholderCorner = new Vector2(-1f, -SlotGridLayout.PivotAbovePlateBottomPixels / (float)SlotGridLayout.Density);

        private static bool IsCanvas(PresentationSpriteEntry entry, SpriteRenderer renderer) =>
            entry != null && entry.IsCanvasLayer(renderer.sprite);

        private static void PlaceLayer(SpriteRenderer renderer, bool canvas)
        {
            var pivot = canvas ? Vector2.zero : PlaceholderCorner;
            renderer.transform.localPosition = new Vector3(pivot.x, pivot.y, 0f);
        }

        private static Vector3 BadgePosition(Sprite sprite, float factor, bool canvas)
        {
            var pivot = Vector2.zero;
            if (sprite == null || canvas)
            {
                return new Vector3(pivot.x, pivot.y, 0f);
            }

            // A tight (centre pivot) placeholder: its bottom-centre rests on the Art Bible anchor (59, 33).
            var height = sprite.rect.height / sprite.pixelsPerUnit * factor;
            var anchor = pivot + StateCueGeometry.BadgeAnchorOffset;
            return new Vector3(anchor.x, anchor.y + height * 0.5f, 0f);
        }

        private static void PlaceMarker(SpriteRenderer renderer, bool canvas, float markerScale, Vector2 offset)
        {
            var factor = canvas ? 1f : markerScale;
            renderer.transform.localScale = new Vector3(factor, factor, 1f);
            var center = canvas ? Vector2.zero : offset;
            renderer.transform.localPosition = new Vector3(center.x, center.y, 0f);
        }

        private static void Step(SpriteRenderer renderer, PresentationSpriteEntry entry, long milliseconds, bool frozen, ref int shown)
        {
            if (entry == null || !renderer.enabled)
            {
                return;
            }

            var frameIndex = frozen ? 0 : SlotGridView.FrameAt(milliseconds, entry.FramesPerSecond ?? 0f, entry.FrameCount);
            if (frameIndex == shown)
            {
                return;
            }

            shown = frameIndex;
            renderer.sprite = entry.GetFrame(frameIndex);
        }

        private SpriteRenderer Create(Transform parent, string name, int order, int layerId)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sortingLayerID = layerId;
            renderer.sortingOrder = order;
            renderer.enabled = false;
            return renderer;
        }

        private static PresentationSpriteEntry Apply(SpriteRenderer renderer, PresentationSpriteCatalog catalog, string key)
        {
            if (key != null && catalog.TryGetEntry(key, out var entry))
            {
                renderer.sprite = entry.Sprite;
                renderer.enabled = true;
                return entry;
            }

            renderer.sprite = null;
            renderer.enabled = false;
            return null;
        }
    }
}
