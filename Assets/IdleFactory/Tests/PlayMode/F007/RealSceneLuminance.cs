using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// The luminance measurement of the T650 real-scene light test, shared with the T651 switch test: it renders only the given machine renderers over a key colour from <paramref name="camera"/> and reports the mean
    /// and the p5-p95 spread of the luminance of the machine pixels (every pixel that is not the key colour). Every other renderer is disabled for the render and restored afterwards.
    /// </summary>
    public static class RealSceneLuminance
    {
        public const int Size = 256;
        private static readonly Color Key = new Color(1f, 0f, 1f, 1f);

        public readonly struct Result
        {
            public Result(int count, float mean, float spread)
            {
                Count = count;
                Mean = mean;
                Spread = spread;
            }

            public int Count { get; }

            public float Mean { get; }

            public float Spread { get; }
        }

        public static Result Measure(Camera camera, IList<Renderer> machineRenderers)
        {
            var bounds = machineRenderers[0].bounds;
            foreach (var renderer in machineRenderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }

            camera.orthographic = true;
            camera.transform.position = new Vector3(bounds.center.x, bounds.center.y, camera.transform.position.z);
            camera.orthographicSize = Mathf.Max(bounds.extents.y * 1.3f, bounds.extents.x * 1.3f / Mathf.Max(0.1f, camera.aspect));
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Key;
            var keep = new HashSet<Renderer>(machineRenderers);
            var disabled = new List<Renderer>();
            foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (renderer.enabled && !keep.Contains(renderer))
                {
                    renderer.enabled = false;
                    disabled.Add(renderer);
                }
            }

            var target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            var texture = new Texture2D(Size, Size, TextureFormat.RGB24, false, false);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            Color[] pixels;
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, Size, Size), 0, 0, false);
                pixels = texture.GetPixels();
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                foreach (var renderer in disabled)
                {
                    if (renderer != null)
                    {
                        renderer.enabled = true;
                    }
                }

                Object.Destroy(target);
                Object.Destroy(texture);
            }

            var luminance = new List<float>();
            foreach (var pixel in pixels)
            {
                if (Mathf.Abs(pixel.r - Key.r) + Mathf.Abs(pixel.g - Key.g) + Mathf.Abs(pixel.b - Key.b) > 0.06f)
                {
                    luminance.Add(0.2126f * pixel.r + 0.7152f * pixel.g + 0.0722f * pixel.b);
                }
            }

            if (luminance.Count == 0)
            {
                return new Result(0, 0f, 0f);
            }

            luminance.Sort();
            return new Result(luminance.Count, luminance.Average(), luminance[(int)(luminance.Count * 0.95f)] - luminance[(int)(luminance.Count * 0.05f)]);
        }
    }
}
