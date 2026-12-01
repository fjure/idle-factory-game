using System;
using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// The authored description of a machine that is drawn from layers (F007 T647, contracts/look-profile.md rules 3, 8 and 10): which catalog keys form the layers and
    /// where the strip overlay sits on the static base. It is presentation data only. The sprites, their sizes and their frame rates come from the look profile's own
    /// catalog; this type carries what the catalog cannot: the overlay offset and the shadow tint, both copied from the pipeline manifest
    /// (<c>art-source/f007/prototype/B/miner/manifest.json</c>, <c>offsetInBaseCanvasPx</c>, <c>multiplyTint</c>, <c>shadowStrengthCap</c>) by Unity tooling, never typed.
    /// A single-key machine (direction A: one animated key) has only <see cref="baseKey"/> and draws as before. Every layer shares one pivot: the machine origin,
    /// which is the pivot of the base sprite. Mutable runtime state lives in <see cref="LayeredMachineView"/>, never here.
    /// </summary>
    [Serializable]
    public sealed class LayeredMachineLayout
    {
        [SerializeField] private string machineId = "miner";

        [Tooltip("The static body. For a single-key machine this is the only layer, and it may itself be an animated entry.")]
        [SerializeField] private string baseKey;

        [Tooltip("Optional overlay strip (animated). Empty for none.")]
        [SerializeField] private string overlayKey;

        [Tooltip("Optional emissive mask, drawn additively. Empty for none.")]
        [SerializeField] private string emissiveKey;

        [Tooltip("Optional shadow, drawn multiplied. Empty for none.")]
        [SerializeField] private string shadowKey;

        [Tooltip("Manifest offsetInBaseCanvasPx: the top-left of the overlay canvas in the base canvas, in base pixels (x right, y down).")]
        [SerializeField] private Vector2Int overlayOffsetInBaseCanvasPx;

        [Tooltip("Manifest multiplyTint of the shadow layer (RGB 0 to 255).")]
        [SerializeField] private Color32 shadowMultiplyTint = new Color32(255, 255, 255, 255);

        [Tooltip("Manifest shadowStrengthCap (the largest alpha the shadow mask may reach). Informational: the mask is already capped.")]
        [SerializeField] private float shadowStrengthCap = 1f;

        public LayeredMachineLayout()
        {
        }

        public LayeredMachineLayout(
            string machineId, string baseKey, string overlayKey, string emissiveKey, string shadowKey, Vector2Int overlayOffsetInBaseCanvasPx,
            Color32 shadowMultiplyTint, float shadowStrengthCap)
        {
            this.machineId = machineId;
            this.baseKey = baseKey;
            this.overlayKey = overlayKey;
            this.emissiveKey = emissiveKey;
            this.shadowKey = shadowKey;
            this.overlayOffsetInBaseCanvasPx = overlayOffsetInBaseCanvasPx;
            this.shadowMultiplyTint = shadowMultiplyTint;
            this.shadowStrengthCap = shadowStrengthCap;
        }

        /// <summary>A single-key machine: one key (animated or still) and no further layer.</summary>
        public static LayeredMachineLayout SingleKey(string machineId, string key) =>
            new LayeredMachineLayout(machineId, key, string.Empty, string.Empty, string.Empty, Vector2Int.zero, new Color32(255, 255, 255, 255), 1f);

        public string MachineId => machineId;

        public string BaseKey => baseKey;

        public string OverlayKey => overlayKey;

        public string EmissiveKey => emissiveKey;

        public string ShadowKey => shadowKey;

        public Vector2Int OverlayOffsetInBaseCanvasPx => overlayOffsetInBaseCanvasPx;

        public Color32 ShadowMultiplyTint => shadowMultiplyTint;

        public float ShadowStrengthCap => shadowStrengthCap;

        public bool HasOverlay => !string.IsNullOrEmpty(overlayKey);

        public bool HasEmissive => !string.IsNullOrEmpty(emissiveKey);

        public bool HasShadow => !string.IsNullOrEmpty(shadowKey);

        /// <summary>True when only the base key is set (a single-key machine, direction A).</summary>
        public bool IsSingleKey => !HasOverlay && !HasEmissive && !HasShadow;

        /// <summary>The keys of the layers in draw order (shadow, base, overlay, emissive) that this layout names; the base key is always first of the present ones after the shadow.</summary>
        public string[] AllKeys()
        {
            var count = 1 + (HasOverlay ? 1 : 0) + (HasEmissive ? 1 : 0) + (HasShadow ? 1 : 0);
            var keys = new string[count];
            var index = 0;
            if (HasShadow)
            {
                keys[index++] = shadowKey;
            }

            keys[index++] = baseKey;
            if (HasOverlay)
            {
                keys[index++] = overlayKey;
            }

            if (HasEmissive)
            {
                keys[index++] = emissiveKey;
            }

            return keys;
        }

        /// <summary>
        /// The world position, relative to the machine origin (the base pivot), of the visual centre of the overlay canvas. All inputs are pixels: the base canvas size, the base
        /// pivot in sprite pixels from the bottom left (as <c>Sprite.pivot</c> reports it), the overlay canvas size and the manifest offset (top left of the overlay canvas in the base
        /// canvas, y down). The result is in world units at <paramref name="basePixelsPerUnit"/>.
        /// </summary>
        public static Vector2 OverlayCentreFromOrigin(Vector2 baseCanvasPx, Vector2 basePivotPx, float basePixelsPerUnit, Vector2Int offsetInBaseCanvasPx, Vector2 overlayCanvasPx)
        {
            var centreX = offsetInBaseCanvasPx.x + overlayCanvasPx.x * 0.5f;
            var centreYFromTop = offsetInBaseCanvasPx.y + overlayCanvasPx.y * 0.5f;
            var pivotYFromTop = baseCanvasPx.y - basePivotPx.y;
            return new Vector2((centreX - basePivotPx.x) / basePixelsPerUnit, -(centreYFromTop - pivotYFromTop) / basePixelsPerUnit);
        }

        /// <summary>
        /// The local position of a layer sprite whose canvas rectangle is the base canvas rectangle at another resolution (the half-resolution emissive and shadow layers):
        /// the layer's own pivot, in world units, minus the base pivot in world units. Zero when both pivots are the same normalised point on the same canvas.
        /// </summary>
        public static Vector2 FullCanvasLayerPosition(Vector2 layerPivotPx, float layerPixelsPerUnit, Vector2 basePivotPx, float basePixelsPerUnit) =>
            layerPivotPx / layerPixelsPerUnit - basePivotPx / basePixelsPerUnit;

        /// <summary>
        /// The local position of a sprite that must have its visual centre at <paramref name="centreFromOrigin"/> (the overlay): the centre minus the vector from the sprite's pivot to its
        /// centre. A centre-pivot sprite sits at the centre itself.
        /// </summary>
        public static Vector2 PositionForCentre(Vector2 centreFromOrigin, Vector2 spritePivotPx, Vector2 spriteSizePx, float spritePixelsPerUnit) =>
            centreFromOrigin + (spritePivotPx - spriteSizePx * 0.5f) / spritePixelsPerUnit;
    }
}
