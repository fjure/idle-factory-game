using System;
using UnityEditor;
using UnityEngine;

namespace IdleFactory.Editor
{
    /// <summary>
    /// The colour grade of the baked machine textures, applied on import so the baked files and their provenance hashes stay as Blender wrote them (owner, 2026-12-22): the yellowish cream becomes more neutral and the
    /// green a little lighter and more turquoise. Bright steel becomes a little lighter and cooler while the two dark metals of the approved picture move apart: forged iron (posts, blocks, hoods) warmer, the painted beds and base plates blue-black. Copper, brass and brick keep their baked colours.
    /// </summary>
    public sealed class F007BakedTextureGrade : AssetPostprocessor
    {
        public override uint GetVersion() => 3;

        private void OnPostprocessTexture(Texture2D texture)
        {
            var slash = assetPath.LastIndexOf('/');
            if (!assetPath.StartsWith("Assets/IdleFactory/Art/F007/", StringComparison.Ordinal) || string.CompareOrdinal(assetPath, slash + 1, "x4_", 0, 3) != 0
                || !assetPath.EndsWith("_baked.png", StringComparison.Ordinal))
            {
                return;
            }

            for (var level = 0; level < texture.mipmapCount; level++)
            {
                var pixels = texture.GetPixels(level);
                for (var i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = Grade(pixels[i]);
                }

                texture.SetPixels(pixels, level);
            }
        }

        public static Color Grade(Color colour)
        {
            Color.RGBToHSV(colour, out var h, out var s, out var v);
            var hue = h * 360f;
            // Light, weakly saturated yellow: the cream paint. Brass is far more saturated, the concrete of the pads is darker.
            var cream = Window(hue, 26f, 34f, 56f, 66f) * Window(s, 0.04f, 0.08f, 0.36f, 0.46f) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.60f, 0.72f, v));
            var green = Window(hue, 145f, 158f, 184f, 196f) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.45f, s));
            s *= 1f - 0.42f * cream;
            v *= 1f + 0.12f * green;
            hue = Mathf.Lerp(hue, 174f, 0.5f * green);
            // Colourless metal: light = polished steel, dark = forged iron.
            var metal = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.16f, 0.24f, s));
            var steel = metal * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.40f, 0.55f, v)) * (1f - cream);
            var iron = metal * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.14f, v)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.26f, 0.38f, v)));
            // The bake already separates the darks: warm ones carry more red than blue.
            var warm = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.03f, -0.03f, (colour.b - colour.r) / Mathf.Max(colour.maxColorComponent, 0.001f)));
            v *= 1f + 0.12f * steel + 0.10f * iron * warm;
            var graded = Color.HSVToRGB(hue / 360f, s, Mathf.Clamp01(v));
            graded = Color.Lerp(graded, new Color(0.97f, 1.0f, 1.05f) * v, 0.5f * steel);
            graded = Color.Lerp(graded, new Color(1.08f, 0.98f, 0.89f) * v, 0.6f * iron * warm);
            graded = Color.Lerp(graded, new Color(0.88f, 0.92f, 1.08f) * v, 0.6f * iron * (1f - warm));
            graded.a = colour.a;
            return graded;
        }

        private static float Window(float x, float a, float b, float c, float d) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(d, c, x));
    }
}
