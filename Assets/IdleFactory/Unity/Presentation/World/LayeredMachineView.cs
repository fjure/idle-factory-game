using System;
using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// Draws one machine from its layers (F007 T647; contracts/look-profile.md rules 3, 8 and 10; FR-016a, FR-020, FR-021). It is the runtime layer compositor that direction B needs
    /// (the world machine view draws one key) and it draws a single-key machine (direction A, one animated key) the same way:
    /// <list type="bullet">
    /// <item><description>the static <b>base</b> (or, for a single-key machine, the animated body) at the machine origin, which is the base sprite's pivot;</description></item>
    /// <item><description>the <b>overlay</b> strip, an animated entry at the manifest frame rate, placed by the manifest <c>offsetInBaseCanvasPx</c> (<see cref="LayeredMachineLayout"/>);</description></item>
    /// <item><description>the half-resolution <b>emissive</b> mask, drawn additively, and the <b>shadow</b>, drawn multiplied; both cover the base canvas rectangle, so the same normalised pivot puts them on the origin.</description></item>
    /// </list>
    /// The sprites come from the look profile's catalog by key, so a missing or malformed key fails closed (<see cref="Problem"/>, nothing drawn) and never falls back to another profile. The view
    /// decides nothing about the simulation: it shows frames of a presentation clock that the caller passes in (<see cref="Advance"/>) and a reduced-motion flag, which pins every layer to
    /// frame 0 (rule 10, no decorative motion). The steady path allocates nothing: renderers are created once, <see cref="Advance"/> swaps a sprite only when the frame changed. It does not
    /// touch the existing world views; T622 and T623 hand it the same catalog, a layout and the machine's world position when they draw machines in the world.
    /// </summary>
    public sealed class LayeredMachineView : MonoBehaviour
    {
        public const string KeyUnresolvedCode = "presentation.key.unresolved";

        /// <summary>The sorting order of the layers relative to <see cref="SetSorting"/>'s base order: shadow first, then body, overlay and the additive light on top.</summary>
        public const int ShadowOrderOffset = 0;

        public const int BaseOrderOffset = 1;
        public const int OverlayOrderOffset = 2;
        public const int EmissiveOrderOffset = 3;

        private SpriteRenderer shadowRenderer;
        private SpriteRenderer baseRenderer;
        private SpriteRenderer overlayRenderer;
        private SpriteRenderer emissiveRenderer;
        private PresentationSpriteEntry baseEntry;
        private PresentationSpriteEntry overlayEntry;
        private int baseFrame = -1;
        private int overlayFrame = -1;
        private int sortingLayerId;
        private int sortingOrder;
        private float emissiveLevel = 1f;

        /// <summary>The coded problem of the last <see cref="Configure"/>, or empty when it drew.</summary>
        public string Problem { get; private set; } = "The layered machine view has not been configured.";

        public bool IsConfigured { get; private set; }

        public LayeredMachineLayout Layout { get; private set; }

        public SpriteRenderer BaseRenderer => baseRenderer;

        public SpriteRenderer OverlayRenderer => overlayRenderer;

        public SpriteRenderer EmissiveRenderer => emissiveRenderer;

        public SpriteRenderer ShadowRenderer => shadowRenderer;

        /// <summary>The level of the additive emissive layer, 0 (lamps dark) to 1 (lamps lit), as <see cref="SetEmissiveLevel"/> last set it.</summary>
        public float EmissiveLevel => emissiveLevel;

        /// <summary>
        /// T623: the lamp level of the emissive layer, set by the world from the machine state: 1 (lit) while the machine runs and 0 (dark) in every other state. The view accepts any level in between; the world does not use one today. It scales the additive contribution, so
        /// 0 draws no light. Allocation-free; a level that did not change does nothing.
        /// </summary>
        public void SetEmissiveLevel(float level)
        {
            level = Mathf.Clamp01(level);
            if (Mathf.Approximately(level, emissiveLevel))
            {
                return;
            }

            emissiveLevel = level;
            ApplyEmissiveLevel();
        }

        /// <summary>The number of layer renderers that draw now (base, overlay, emissive, shadow).</summary>
        public int ActiveRendererCount => Count(shadowRenderer) + Count(baseRenderer) + Count(overlayRenderer) + Count(emissiveRenderer);

        private static int Count(SpriteRenderer renderer) => renderer != null && renderer.enabled ? 1 : 0;

        /// <summary>The tint of the body layers (base and overlay): white normally, the muted tint while the build card is open (C-44). The blend layers keep their own colours.</summary>
        public void SetBodyTint(Color tint)
        {
            if (baseRenderer != null)
            {
                baseRenderer.color = tint;
            }

            if (overlayRenderer != null)
            {
                overlayRenderer.color = tint;
            }
        }

        private void ApplyEmissiveLevel()
        {
            if (emissiveRenderer != null)
            {
                emissiveRenderer.color = new Color(1f, 1f, 1f, emissiveLevel);
                emissiveRenderer.enabled = emissiveLevel > 0f && emissiveRenderer.sprite != null;
            }
        }

        /// <summary>The frame the base layer shows now (always 0 for a still base), or -1 before the first <see cref="Advance"/>.</summary>
        public int BaseFrame => baseFrame;

        /// <summary>The frame the overlay shows now, or -1 without an overlay or before the first <see cref="Advance"/>.</summary>
        public int OverlayFrame => overlayFrame;

        public int BaseFrameCount => baseEntry == null ? 0 : baseEntry.FrameCount;

        public int OverlayFrameCount => overlayEntry == null ? 0 : overlayEntry.FrameCount;

        /// <summary>The world bounds of every drawn layer (renderer bounds). Empty (size 0) when nothing is drawn.</summary>
        public Bounds WorldBounds
        {
            get
            {
                var bounds = new Bounds(transform.position, Vector3.zero);
                var first = true;
                Include(shadowRenderer, ref bounds, ref first);
                Include(baseRenderer, ref bounds, ref first);
                Include(overlayRenderer, ref bounds, ref first);
                Include(emissiveRenderer, ref bounds, ref first);
                return bounds;
            }
        }

        /// <summary>
        /// Builds the layers from <paramref name="catalog"/> and <paramref name="layout"/>. Returns false with <see cref="Problem"/> set (a <c>presentation.key.unresolved: KEY</c> code) and draws
        /// nothing when the catalog is invalid or a key of the layout is not in it. The materials are the explicit additive and multiply materials of the emissive and shadow layers (the
        /// default sprite material does not blend either way); the base and the overlay keep the default sprite material, like every world view. Allocates here, once, never per frame.
        /// </summary>
        public bool Configure(PresentationSpriteCatalog catalog, LayeredMachineLayout layout, Material additiveMaterial, Material multiplyMaterial)
        {
            IsConfigured = false;
            baseFrame = overlayFrame = -1;
            baseEntry = overlayEntry = null;
            HideAll();
            Layout = layout;
            if (catalog == null || layout == null)
            {
                Problem = "The layered machine view needs a catalog and a layout.";
                return false;
            }

            if (!catalog.IsValid)
            {
                Problem = catalog.Error;
                return false;
            }

            if (string.IsNullOrEmpty(layout.BaseKey) || !catalog.TryGetEntry(layout.BaseKey, out var baseLayer))
            {
                Problem = KeyUnresolvedCode + ": " + layout.BaseKey;
                return false;
            }

            PresentationSpriteEntry overlayLayer = null;
            PresentationSpriteEntry emissiveLayer = null;
            PresentationSpriteEntry shadowLayer = null;
            if ((layout.HasOverlay && !catalog.TryGetEntry(layout.OverlayKey, out overlayLayer)) ||
                (layout.HasEmissive && !catalog.TryGetEntry(layout.EmissiveKey, out emissiveLayer)) ||
                (layout.HasShadow && !catalog.TryGetEntry(layout.ShadowKey, out shadowLayer)))
            {
                Problem = KeyUnresolvedCode + ": " + FirstMissingKey(catalog, layout);
                return false;
            }

            if (layout.HasEmissive && additiveMaterial == null || layout.HasShadow && multiplyMaterial == null)
            {
                Problem = "The layered machine view needs its blend materials for the emissive and shadow layers.";
                return false;
            }

            var baseSprite = baseLayer.GetFrame(0);
            var basePivot = baseSprite.pivot;
            var baseSize = baseSprite.rect.size;
            var basePpu = baseSprite.pixelsPerUnit;

            baseEntry = baseLayer;
            baseRenderer = EnsureRenderer(baseRenderer, "Base", null);
            baseRenderer.transform.localPosition = Vector3.zero;
            baseRenderer.enabled = true;

            if (layout.HasOverlay)
            {
                overlayEntry = overlayLayer;
                var frame = overlayLayer.GetFrame(0);
                var centre = LayeredMachineLayout.OverlayCentreFromOrigin(baseSize, basePivot, basePpu, layout.OverlayOffsetInBaseCanvasPx, frame.rect.size);
                var local = LayeredMachineLayout.PositionForCentre(centre, frame.pivot, frame.rect.size, frame.pixelsPerUnit);
                overlayRenderer = EnsureRenderer(overlayRenderer, "Overlay", null);
                overlayRenderer.transform.localPosition = new Vector3(local.x, local.y, 0f);
                overlayRenderer.enabled = true;
            }

            if (layout.HasEmissive)
            {
                var sprite = emissiveLayer.GetFrame(0);
                var local = LayeredMachineLayout.FullCanvasLayerPosition(sprite.pivot, sprite.pixelsPerUnit, basePivot, basePpu);
                emissiveRenderer = EnsureRenderer(emissiveRenderer, "Emissive", additiveMaterial);
                emissiveRenderer.sprite = sprite;
                emissiveRenderer.transform.localPosition = new Vector3(local.x, local.y, 0f);
                ApplyEmissiveLevel();
            }

            if (layout.HasShadow)
            {
                var sprite = shadowLayer.GetFrame(0);
                var local = LayeredMachineLayout.FullCanvasLayerPosition(sprite.pivot, sprite.pixelsPerUnit, basePivot, basePpu);
                shadowRenderer = EnsureRenderer(shadowRenderer, "Shadow", multiplyMaterial);
                shadowRenderer.sprite = sprite;
                shadowRenderer.color = layout.ShadowMultiplyTint;
                shadowRenderer.transform.localPosition = new Vector3(local.x, local.y, 0f);
                shadowRenderer.enabled = true;
            }

            ApplySorting();
            Problem = string.Empty;
            IsConfigured = true;
            Advance(0L, true);
            return true;
        }

        /// <summary>Sets the sorting layer and the base sorting order of the layers (shadow at the order, body +1, overlay +2, emissive +3).</summary>
        public void SetSorting(int layerId, int order)
        {
            sortingLayerId = layerId;
            sortingOrder = order;
            ApplySorting();
        }

        /// <summary>
        /// The frame index of an animated entry at a presentation time: <c>floor(t * fps) mod frameCount</c> for integer milliseconds (the clock rule of <c>SlotGridView.AdvanceFrames</c>), and 0
        /// under reduced motion, for a still entry and for a non-positive rate. Pure.
        /// </summary>
        public static int FrameAt(long presentationMilliseconds, float framesPerSecond, int frameCount, bool reducedMotion) =>
            reducedMotion ? 0 : SlotGridView.FrameAt(presentationMilliseconds, framesPerSecond, frameCount);

        /// <summary>
        /// Shows the frames of <paramref name="presentationMilliseconds"/> (unscaled presentation time). With <paramref name="reducedMotion"/> every layer shows frame 0. Allocation-free:
        /// a sprite is assigned only when its frame index changed.
        /// </summary>
        public void Advance(long presentationMilliseconds, bool reducedMotion) => Advance(presentationMilliseconds, reducedMotion, true);

        /// <summary>
        /// As <see cref="Advance(long, bool)"/>, with the running state of the machine (T618, checkpoint 2 finding 2): only a running machine animates. A machine that is not running
        /// (Waiting, Missing input, Storage full, Paused, Inactive) holds frame 0 on every layer, like reduced motion, so a stopped machine shows a still body.
        /// </summary>
        public void Advance(long presentationMilliseconds, bool reducedMotion, bool running)
        {
            reducedMotion |= !running;
            if (!IsConfigured)
            {
                return;
            }

            Step(baseRenderer, baseEntry, presentationMilliseconds, reducedMotion, ref baseFrame);
            if (overlayEntry != null)
            {
                Step(overlayRenderer, overlayEntry, presentationMilliseconds, reducedMotion, ref overlayFrame);
            }
        }

        private static void Step(SpriteRenderer renderer, PresentationSpriteEntry entry, long milliseconds, bool reducedMotion, ref int shown)
        {
            var frame = FrameAt(milliseconds, entry.FramesPerSecond ?? 0f, entry.FrameCount, reducedMotion);
            if (frame == shown)
            {
                return;
            }

            renderer.sprite = entry.GetFrame(frame);
            shown = frame;
        }

        private void ApplySorting()
        {
            Order(shadowRenderer, ShadowOrderOffset);
            Order(baseRenderer, BaseOrderOffset);
            Order(overlayRenderer, OverlayOrderOffset);
            Order(emissiveRenderer, EmissiveOrderOffset);
        }

        private void Order(SpriteRenderer renderer, int offset)
        {
            if (renderer != null)
            {
                renderer.sortingLayerID = sortingLayerId;
                renderer.sortingOrder = sortingOrder + offset;
            }
        }

        private SpriteRenderer EnsureRenderer(SpriteRenderer existing, string layerName, Material material)
        {
            if (existing == null)
            {
                var child = new GameObject(layerName);
                child.transform.SetParent(transform, false);
                existing = child.AddComponent<SpriteRenderer>();
            }

            if (material != null)
            {
                existing.sharedMaterial = material;
            }

            return existing;
        }

        private void HideAll()
        {
            Hide(shadowRenderer);
            Hide(baseRenderer);
            Hide(overlayRenderer);
            Hide(emissiveRenderer);
        }

        private static void Hide(SpriteRenderer renderer)
        {
            if (renderer != null)
            {
                renderer.enabled = false;
                renderer.sprite = null;
            }
        }

        private static void Include(SpriteRenderer renderer, ref Bounds bounds, ref bool first)
        {
            if (renderer == null || !renderer.enabled || renderer.sprite == null)
            {
                return;
            }

            if (first)
            {
                bounds = renderer.bounds;
                first = false;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        private static string FirstMissingKey(PresentationSpriteCatalog catalog, LayeredMachineLayout layout)
        {
            foreach (var key in layout.AllKeys())
            {
                if (!catalog.TryGetEntry(key, out _))
                {
                    return key;
                }
            }

            return layout.BaseKey;
        }
    }
}
