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
            SetLayout(bound.Layout);
        }

        private void Unbind()
        {
            if (bound == null)
            {
                return;
            }

            bound.LayoutChanged -= SetLayout;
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
            HideFrom(0);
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
                HideFrom(0);
                return;
            }

            plan = SiteEnvironmentPlan.Build(layout, stage, finishTier, artSet);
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
        }

        // The deck floor as chunk renderers of Span x Span tiles each (the last row and column may be smaller): every chunk is a whole number of tiles, so the chunk edges are tile edges and show no seam.
        private int DrawFloorChunks(SiteElement element, PresentationSpriteEntry entry, int count)
        {
            const int Span = 2;
            var tileWidth = element.Art.Width;
            var tileHeight = element.Art.Height;
            var columns = Mathf.Max(1, Mathf.RoundToInt(element.Rect.width / tileWidth));
            var rows = Mathf.Max(1, Mathf.RoundToInt(element.Rect.height / tileHeight));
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
                    renderer.transform.localPosition = new Vector3(rect.center.x, rect.center.y, 0f);
                    renderer.drawMode = SpriteDrawMode.Tiled;
                    renderer.tileMode = SpriteTileMode.Continuous;
                    renderer.size = rect.size;
                    renderer.enabled = true;
                    renderer.transform.localScale = Vector3.one;
                    litFloor.Add(renderer, rect);
                }
            }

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
