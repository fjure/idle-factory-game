using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// Draws the site environment of a look that owns its floor, boundary and background (F007-A, T619): the pieces of a <see cref="SiteEnvironmentPlan"/> as sprite renderers on the
    /// <c>WorldBase</c> and <c>WorldDeck</c> layers, tiled runs for floors, ground, walls and trusses. It owns no gameplay state: the layout, the development stage and the finish tier are inputs
    /// (the finish tier is the already persisted prestige count passed in as a value, never written). Nothing here animates, so reduced motion needs no special case. Everything lies below the
    /// machines and the cues, so no machine, cue, marker or hit area is covered (FR-026). The renderers are created once per plan and reused; redrawing happens only when the layout, the stage or the
    /// finish tier changed, so calling <see cref="SetStage"/> or <see cref="SetFinishTier"/> every frame allocates nothing.
    /// </summary>
    public sealed class SiteEnvironmentView : MonoBehaviour
    {
        private PresentationSpriteCatalog sprites;
        private FactoryWorldLayout layout;
        private SlotGridView bound;
        private int stage;
        private int finishTier;
        private bool dirty;
        private SiteEnvironmentPlan plan;
        private SiteArtSet artSet = SiteArtSet.A;
        private Material slotMaterial;
        private Transform root;
        private readonly List<SpriteRenderer> renderers = new List<SpriteRenderer>();
        private int drawn;
        private const float SkyOverlap = 0.1f;
        private bool suppressed;
        private bool missingArtLogged;
        private LitFloorChunks litFloor;

        // T658 (look C): the production lines of the occupied locations and the build-here mark of every empty unlocked location. The plan is static; which of them show follows the slot grid, so they
        // are redrawn only when a slot's condition changed. Nothing here animates and nothing takes a tap.
        private SitePipePlan pipePlan;
        private SitePipeView pipeView;
        private F007R3BlobMachineAdapter machines;
        private readonly List<SpriteRenderer> markRenderers = new List<SpriteRenderer>();
        private bool[] markShown = Array.Empty<bool>();
        private SlotCondition[] seen = Array.Empty<SlotCondition>();
        private int seenCount;
        private Func<int, bool> isOccupied;
        private bool overlayDirty;
        private int shownMarks;

        /// <summary>The plan of the production lines, or null while the look draws none or no layout arrived.</summary>
        public SitePipePlan PipePlan => pipePlan;

        /// <summary>The production lines on show, or null before they were first needed.</summary>
        public SitePipeView Pipes => pipeView;

        /// <summary>The 3D machines of the look: they own the material and the view plane of the lines and the pads. Null for a look without them.</summary>
        public void UseMachines(F007R3BlobMachineAdapter adapter)
        {
            machines = adapter;
            overlayDirty = true;
            RefreshOverlay();
        }

        /// <summary>How many locations show the build-here mark now (the empty unlocked ones).</summary>
        public int ShownBuildHereCount => shownMarks;

        public bool IsBuildHereShown(int location) => location >= 0 && location < markShown.Length && markShown[location];

        /// <summary>The build-here renderer of a location, or null before it was first needed.</summary>
        public SpriteRenderer BuildHereRendererOf(int location) => location >= 0 && location < markRenderers.Count ? markRenderers[location] : null;

        /// <summary>
        /// T628 (look C): the lit floor. While set, the deck floor is drawn as chunk renderers of two by two cells that the lamp pool picks the material variant of (<see cref="LitFloorChunks"/>); null draws one tiled run, as
        /// every other look does.
        /// </summary>
        public void UseLitFloor(LitFloorChunks chunks)
        {
            litFloor = chunks;
            dirty = true;
            Refresh();
        }

        /// <summary>The lit floor chunks, or null.</summary>
        public LitFloorChunks LitFloor => litFloor;

        /// <summary>The plan the view currently draws, or null before a layout arrived or while the catalog has no site art.</summary>
        public SiteEnvironmentPlan Plan => plan;

        public int Stage => stage;

        public int FinishTier => finishTier;

        /// <summary>The renderers created so far; the first <see cref="DrawnCount"/> are enabled.</summary>
        public IReadOnlyList<SpriteRenderer> Renderers => renderers;

        public int DrawnCount => drawn;

        /// <summary>True when the catalog carries the floor and ground art of the site, so the view draws.</summary>
        public bool HasArt => sprites != null && sprites.TryGetEntry(artSet.Floor.Key, out _) && sprites.TryGetEntry(artSet.Ground.Key, out _);

        /// <summary>The art set the view draws (the A set until <see cref="Configure(PresentationSpriteCatalog, SiteArtSet)"/> names another).</summary>
        public SiteArtSet ArtSet => artSet;

        /// <summary>The explicit A shortcut of the T619 callers: configures the view with the A art set. A look that owns a site names its set through <see cref="Configure(PresentationSpriteCatalog, SiteArtSet)"/>.</summary>
        public void Configure(PresentationSpriteCatalog catalog) => Configure(catalog, SiteArtSet.A);

        /// <summary>Configures the view with the catalog of the active look and the site art of that look (T623: the A or the B set; a null set fails explicitly, there is no default look).</summary>
        public void Configure(PresentationSpriteCatalog catalog, SiteArtSet set)
        {
            sprites = catalog ?? throw new ArgumentNullException(nameof(catalog));
            artSet = set ?? throw new ArgumentNullException(nameof(set), "a site environment needs the art set of its look");
            suppressed = false;
            missingArtLogged = false;
            EnsureRoot();
            dirty = true;
            Refresh();
        }

        public void Bind(SlotGridView slotGrid)
        {
            Unbind();
            bound = slotGrid ?? throw new ArgumentNullException(nameof(slotGrid));
            bound.LayoutChanged += SetLayout;
            bound.VisualsRendered += OnVisualsRendered;
            Observe(bound.Visuals);
            SetLayout(bound.Layout);
        }

        private void Unbind()
        {
            if (bound == null)
            {
                return;
            }

            bound.LayoutChanged -= SetLayout;
            bound.VisualsRendered -= OnVisualsRendered;
            bound = null;
        }

        public void SetLayout(FactoryWorldLayout newLayout)
        {
            if (newLayout == null)
            {
                throw new ArgumentNullException(nameof(newLayout));
            }

            if (ReferenceEquals(layout, newLayout))
            {
                return;
            }

            layout = newLayout;
            dirty = true;
            Refresh();
        }

        /// <summary>Sets the development stage (0 Open deck, 1 Walled yard, 2 Gantry line). Returns at once when it is unchanged.</summary>
        public void SetStage(int newStage)
        {
            newStage = Mathf.Clamp(newStage, 0, WorldCompositionSettings.StageCount - 1);
            if (newStage == stage)
            {
                return;
            }

            stage = newStage;
            dirty = true;
            Refresh();
        }

        /// <summary>Sets the facility finish tier (0 to 3), a presentation value derived from the persisted prestige count. Returns at once when it is unchanged.</summary>
        public void SetFinishTier(int newTier)
        {
            newTier = Mathf.Clamp(newTier, 0, 3);
            if (newTier == finishTier)
            {
                return;
            }

            finishTier = newTier;
            dirty = true;
            Refresh();
        }

        /// <summary>Hides every piece (the active look does not own the site).</summary>
        public void Clear()
        {
            suppressed = true;
            plan = null;
            pipePlan = null;
            HideFrom(0);
            HideOverlay();
            dirty = false;
        }

        /// <summary>Re-plans and redraws when the layout, stage or finish tier changed since the last call. Allocation-free otherwise.</summary>
        public void Refresh()
        {
            if (!dirty || suppressed || sprites == null || layout == null || root == null)
            {
                return;
            }

            dirty = false;
            if (!HasArt)
            {
                // Look-profile rule 3: a look that owns the site and lacks its floor or ground art is an error, logged once, never another look's art.
                if (!missingArtLogged)
                {
                    missingArtLogged = true;
                    Debug.LogError("world.site.art.missing: the active look owns the site environment but its catalog has no " + artSet.Floor.Key + " or " + artSet.Ground.Key + ".");
                }

                plan = null;
                pipePlan = null;
                HideFrom(0);
                HideOverlay();
                return;
            }

            plan = SiteEnvironmentPlan.Build(layout, stage, finishTier, artSet);
            if (artSet.DrawsProductionLines && (pipePlan == null || !ReferenceEquals(pipePlan.Layout, layout)))
            {
                pipePlan = SitePipePlan.Build(layout);
                overlayDirty = true;
            }
            else if (!artSet.DrawsProductionLines && pipePlan != null)
            {
                pipePlan = null;
                HideOverlay();
            }
            litFloor?.Clear();
            var elements = plan.Elements;
            var count = 0;
            for (var i = 0; i < elements.Count; i++)
            {
                var element = elements[i];
                if (!sprites.TryGetEntry(element.Art.Key, out var entry) || entry.Sprite == null)
                {
                    // A piece the catalog does not carry is simply not drawn; nothing stands in for it.
                    continue;
                }

                if (litFloor != null && element.Kind == SiteElementKind.Floor && element.Tiled)
                {
                    count = DrawFloorChunks(element, entry, count);
                    continue;
                }

                if (litFloor != null && element.Kind == SiteElementKind.Ground && element.Tiled)
                {
                    count = DrawGroundAroundFloor(element, entry, count);
                    continue;
                }

                var renderer = Renderer(count++);
                renderer.sharedMaterial = SpriteMaterialPolicy.Explicit != null ? SpriteMaterialPolicy.Explicit : slotMaterial;
                renderer.sprite = entry.Sprite;
                renderer.flipX = element.FlipX;
                renderer.sortingLayerID = SortingLayer.NameToID(element.SortingLayer);
                renderer.sortingOrder = element.Order;
                var anchor = element.Anchor;
                renderer.transform.localPosition = new Vector3(anchor.x, anchor.y, 0f);
                if (element.Tiled && artSet.StretchesSky && (element.Kind == SiteElementKind.SkyZenith || element.Kind == SiteElementKind.SkyBand))
                {
                    // Each sky quad runs SkyOverlap below its rect: the edge texels of a quad blend with the empty atlas padding (a partial alpha over the clear colour, a dark line), so the lower edge of every sky quad lies
                    // under the quad drawn after it (zenith under band, band under ground and skyline), where it shows nothing (T628 R1b).
                    renderer.drawMode = SpriteDrawMode.Sliced;
                    var extended = new Vector2(element.Rect.width, element.Rect.height + SkyOverlap);
                    renderer.size = extended;
                    renderer.transform.localPosition = new Vector3(element.Rect.xMin + element.Art.PivotX * extended.x, element.Rect.yMin - SkyOverlap + element.Art.PivotY * extended.y, 0f);
                }
                else if (element.Tiled)
                {
                    renderer.drawMode = SpriteDrawMode.Tiled;
                    renderer.tileMode = SpriteTileMode.Continuous;
                    renderer.size = element.Rect.size;
                }
                else
                {
                    renderer.drawMode = SpriteDrawMode.Simple;
                }

                renderer.enabled = true;
                renderer.transform.localScale = Vector3.one;
                if (litFloor != null && element.Kind == SiteElementKind.SitePatch)
                {
                    // The finish-tier patch is part of the deck: it reads the same key, ambient and lamp light as the floor around it (T628 S3), so it sits at deck value and never darker than the lit deck.
                    litFloor.Add(renderer, element.Rect);
                }
            }

            HideFrom(count);
            drawn = count;
            RefreshOverlay();
        }

        private void OnVisualsRendered(IReadOnlyList<SlotVisual> visuals)
        {
            Observe(visuals);
            RefreshOverlay();
        }

        // Remembers the condition of every slot; the overlay is redrawn only when one of them changed.
        private void Observe(IReadOnlyList<SlotVisual> visuals)
        {
            var count = visuals == null ? 0 : visuals.Count;
            if (seen.Length < count)
            {
                Array.Resize(ref seen, count);
                overlayDirty = true;
            }

            if (seenCount != count)
            {
                seenCount = count;
                overlayDirty = true;
            }

            for (var i = 0; i < count; i++)
            {
                var condition = visuals[i].Condition;
                if (seen[i] != condition)
                {
                    seen[i] = condition;
                    overlayDirty = true;
                }
            }
        }

        private void HideOverlay()
        {
            pipeView?.Hide();
            for (var i = 0; i < markRenderers.Count; i++)
            {
                markRenderers[i].enabled = false;
            }

            for (var i = 0; i < markShown.Length; i++)
            {
                markShown[i] = false;
            }

            shownMarks = 0;
        }

        /// <summary>
        /// Shows the production lines of the occupied locations and the build-here mark of every empty one (a locked location shows neither). Does nothing unless a slot's condition or the layout changed. A piece the catalog does not
        /// carry is not drawn. Both are plain sprites without a collider: the world tap resolves from the layout alone, so neither can take a tap.
        /// </summary>
        private void RefreshOverlay()
        {
            if (!overlayDirty || suppressed || pipePlan == null || sprites == null || root == null)
            {
                return;
            }

            overlayDirty = false;
            var count = pipePlan.LocationCount;
            if (markShown.Length != count)
            {
                markShown = new bool[count];
            }

            var hasMark = sprites.TryGetEntry(SiteOverlayArt.BuildHereKey, out var markEntry) && markEntry.Sprite != null;
            var material = SpriteMaterialPolicy.Explicit != null ? SpriteMaterialPolicy.Explicit : slotMaterial;
            var markLayer = SortingLayer.NameToID(DepotLinkView.LinksSortingLayer);
            shownMarks = 0;
            if (machines != null && machines.PipeMaterial != null)
            {
                if (pipeView == null)
                {
                    var lines = new GameObject("Production Lines");
                    lines.transform.SetParent(root, false);
                    pipeView = lines.AddComponent<SitePipeView>();
                }

                pipeView.Configure(machines.PipeMaterial, machines.ElevationDegrees, machines.PadPlane);
                pipeView.Show(pipePlan, isOccupied ??= location => location < seenCount && seen[location] == SlotCondition.Occupied, FloorRect());
            }
            else
            {
                pipeView?.Hide();
            }

            for (var i = 0; i < count; i++)
            {
                var condition = i < seenCount ? seen[i] : SlotCondition.Locked;
                var showMark = hasMark && condition == SlotCondition.Empty;
                markShown[i] = showMark;
                var markRenderer = MarkRenderer(i);
                if (!showMark)
                {
                    markRenderer.enabled = false;
                    continue;
                }

                var id = new BuildingLocationId(i);
                markRenderer.sharedMaterial = material;
                markRenderer.sprite = markEntry.Sprite;
                markRenderer.sortingLayerID = markLayer;
                // Just above the plate of its own slot: the plate is a sorting group on this layer at the slot's depth key, so one more puts the mark over the plate and under the next row's plate.
                markRenderer.sortingOrder = layout.SortKeyOf(id) + 1;
                Vector3 centre = layout.PlateCentreOf(id);
                var onPad = machines != null && machines.DrawsPads;
                markRenderer.transform.localPosition = onPad ? machines.PadSurface(centre) : centre;
                markRenderer.transform.localRotation = onPad ? machines.PadPlane : Quaternion.identity;
                markRenderer.transform.localScale = Vector3.one;
                markRenderer.enabled = true;
                shownMarks++;
            }

            for (var i = count; i < markRenderers.Count; i++)
            {
                markRenderers[i].enabled = false;
            }
        }

        private Rect FloorRect()
        {
            foreach (var element in plan.Elements)
            {
                if (element.Kind == SiteElementKind.Floor)
                {
                    return element.Rect;
                }
            }

            return default;
        }

        private SpriteRenderer MarkRenderer(int index)
        {
            while (markRenderers.Count <= index)
            {
                var child = new GameObject("Build here " + markRenderers.Count);
                child.transform.SetParent(root, false);
                var renderer = child.AddComponent<SpriteRenderer>();
                renderer.sharedMaterial = slotMaterial;
                renderer.enabled = false;
                markRenderers.Add(renderer);
            }

            return markRenderers[index];
        }

        // The deck floor as chunk renderers of Span x Span tiles each (the last row and column may be smaller): every chunk is a whole number of tiles, so the chunk edges are tile edges and show no seam.
        private const float ChunkOverlap = 0.03f;

        private int DrawFloorChunks(SiteElement element, PresentationSpriteEntry entry, int count)
        {
            const int Span = 2;
            var tileWidth = element.Art.Width;
            var tileHeight = element.Art.Height;
            var columns = Mathf.Max(1, Mathf.RoundToInt(element.Rect.width / tileWidth));
            var rows = Mathf.Max(1, Mathf.RoundToInt(element.Rect.height / tileHeight));
            // The deck is not a whole number of tiles, because its margins and the row pitch are free: all chunks are scaled by the same few percent, so the last row and column end on the deck edge.
            var fit = element.Rect.height / (rows * tileHeight);
            var fitX = element.Rect.width / (columns * tileWidth);
            for (var row = 0; row < rows; row += Span)
            {
                for (var column = 0; column < columns; column += Span)
                {
                    var rect = new Rect(element.Rect.xMin + column * tileWidth, element.Rect.yMin + row * tileHeight, Mathf.Min(Span, columns - column) * tileWidth, Mathf.Min(Span, rows - row) * tileHeight);
                    var renderer = Renderer(count++);
                    renderer.sprite = entry.Sprite;
                    renderer.flipX = false;
                    renderer.sortingLayerID = SortingLayer.NameToID(element.SortingLayer);
                    renderer.sortingOrder = element.Order;
                    renderer.transform.localPosition = new Vector3(element.Rect.xMin + (rect.center.x - element.Rect.xMin) * fitX, element.Rect.yMin + (rect.center.y - element.Rect.yMin) * fit, 0f);
                    renderer.drawMode = SpriteDrawMode.Tiled;
                    renderer.tileMode = SpriteTileMode.Continuous;
                    renderer.size = rect.size;
                    renderer.enabled = true;
                    // A chunk edge between two pixels would let the ground show through as a hairline, so each chunk reaches a little under its neighbours.
                    renderer.transform.localScale = new Vector3(fitX * (1f + ChunkOverlap / rect.width), fit * (1f + ChunkOverlap / rect.height), 1f);
                    var size = new Vector2(rect.width * fitX, rect.height * fit);
                    litFloor.Add(renderer, new Rect((Vector2)renderer.transform.localPosition - size * 0.5f, size));
                }
            }

            return count;
        }

        /// <summary>
        /// Leaves the ground out where the opaque floor hides it: under the floor it was a second full-screen layer that nobody sees (T685, measured on the phone). The four strips start on the tile grid of the
        /// whole ground, so their picture is the same as before; where they overlap they show the same pixels.
        /// </summary>
        private int DrawGroundAroundFloor(SiteElement element, PresentationSpriteEntry entry, int count)
        {
            const float UnderFloor = 0.1f;
            var ground = element.Rect;
            var hole = ground;
            foreach (var other in plan.Elements)
            {
                if (other.Kind == SiteElementKind.Floor)
                {
                    hole = Rect.MinMaxRect(other.Rect.xMin + UnderFloor, other.Rect.yMin + UnderFloor, other.Rect.xMax - UnderFloor, other.Rect.yMax - UnderFloor);
                }
            }

            var tileWidth = element.Art.Width;
            var tileHeight = element.Art.Height;
            // The last grid line at or before a coordinate; the small step keeps a line that lies exactly on the coordinate.
            float LineX(float x) => ground.xMin + Mathf.Floor((x - ground.xMin) / tileWidth + 0.001f) * tileWidth;
            float LineY(float y) => ground.yMin + Mathf.Floor((y - ground.yMin) / tileHeight + 0.001f) * tileHeight;
            count = DrawGroundStrip(element, entry, count, Rect.MinMaxRect(ground.xMin, ground.yMin, ground.xMax, hole.yMin));
            count = DrawGroundStrip(element, entry, count, Rect.MinMaxRect(ground.xMin, LineY(hole.yMin), hole.xMin, hole.yMax));
            count = DrawGroundStrip(element, entry, count, Rect.MinMaxRect(LineX(hole.xMax), LineY(hole.yMin), ground.xMax, hole.yMax));
            return DrawGroundStrip(element, entry, count, Rect.MinMaxRect(ground.xMin, LineY(hole.yMax), ground.xMax, ground.yMax));
        }

        private int DrawGroundStrip(SiteElement element, PresentationSpriteEntry entry, int count, Rect rect)
        {
            var renderer = Renderer(count++);
            renderer.sharedMaterial = SpriteMaterialPolicy.Explicit != null ? SpriteMaterialPolicy.Explicit : slotMaterial;
            renderer.sprite = entry.Sprite;
            renderer.flipX = false;
            renderer.sortingLayerID = SortingLayer.NameToID(element.SortingLayer);
            renderer.sortingOrder = element.Order;
            renderer.transform.localPosition = new Vector3(rect.xMin + element.Art.PivotX * rect.width, rect.yMin + element.Art.PivotY * rect.height, 0f);
            renderer.transform.localScale = Vector3.one;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.tileMode = SpriteTileMode.Continuous;
            renderer.size = rect.size;
            renderer.enabled = true;
            return count;
        }

        private void HideFrom(int first)
        {
            for (var i = first; i < renderers.Count; i++)
            {
                renderers[i].enabled = false;
            }

            if (first == 0)
            {
                drawn = 0;
            }
        }

        private SpriteRenderer Renderer(int index)
        {
            while (renderers.Count <= index)
            {
                var child = new GameObject("Site " + renderers.Count);
                child.transform.SetParent(root, false);
                var renderer = child.AddComponent<SpriteRenderer>();
                renderer.sharedMaterial = slotMaterial;
                renderer.enabled = false;
                renderers.Add(renderer);
            }

            return renderers[index];
        }

        private void EnsureRoot()
        {
            if (root != null)
            {
                return;
            }

            slotMaterial = FactoryDeckView.ProbeSlotMaterial();
            root = new GameObject("Site Environment").transform;
            root.SetParent(transform, false);
        }

        private void OnDestroy() => Unbind();
    }
}
