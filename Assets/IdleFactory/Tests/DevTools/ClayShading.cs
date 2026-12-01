using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace IdleFactory.Tests.DevTools
{
    /// <summary>
    /// T648: form-shading statistics of a clay frame inside a machine mask. A single-value silhouette (the flat clay of T626) has one luminance level and zero
    /// spread; the lit clay separates the faces that turn to the key from the faces that only get the ambient.
    /// </summary>
    internal readonly struct ClayShading
    {
        /// <summary>The least number of distinct 8-bit luma levels inside the eroded mask.</summary>
        public const int MinimumLevels = 8;

        /// <summary>The least 10th-to-90th percentile luma spread inside the eroded mask, in 8-bit steps.</summary>
        public const int MinimumSpread = 20;

        public readonly int Interior;
        public readonly int Levels;
        public readonly int Spread;

        private ClayShading(int interior, int levels, int spread)
        {
            Interior = interior;
            Levels = levels;
            Spread = spread;
        }

        /// <summary>Statistics over the mask pixels whose four neighbours are also in the mask, so edge anti-aliasing against the background does not count as shading.</summary>
        public static ClayShading Of(IReadOnlyList<Color32> pixels, IReadOnlyList<bool> mask, int width, int height)
        {
            var lumas = new List<int>();
            for (var y = 1; y < height - 1; y++)
            {
                for (var x = 1; x < width - 1; x++)
                {
                    var i = y * width + x;
                    if (mask[i] && mask[i - 1] && mask[i + 1] && mask[i - width] && mask[i + width])
                    {
                        var c = pixels[i];
                        lumas.Add(Mathf.RoundToInt(0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b));
                    }
                }
            }

            if (lumas.Count == 0)
            {
                return new ClayShading(0, 0, 0);
            }

            lumas.Sort();
            var p10 = lumas[(lumas.Count - 1) / 10];
            var p90 = lumas[(lumas.Count - 1) * 9 / 10];
            return new ClayShading(lumas.Count, lumas.Distinct().Count(), p90 - p10);
        }

        public override string ToString() => "interior " + Interior + " px, " + Levels + " luma levels, p10-p90 spread " + Spread;
    }
}
