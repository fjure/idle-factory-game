using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// The outline of one machine model as the player sees it: a small bit grid in the view plane, relative to the plate centre, baked with the prefab (<c>F007R3BlobPrefabBuilder</c>). A tap on a chimney or a wheel is
    /// inside, a tap beside it is not. The rest pose is baked; the moving parts stay inside the border of <see cref="PaddingWorld"/> or on their own machine.
    /// </summary>
    public sealed class F007TapSilhouette : MonoBehaviour
    {
        public const float CellWorld = 0.08f;

        /// <summary>The border around the drawn shape. It forgives the finger on a thin part and is too small to reach a neighbour's body.</summary>
        public const float PaddingWorld = 0.08f;

        [SerializeField] private Vector2 origin;
        [SerializeField] private int width;
        [SerializeField] private int height;
        [SerializeField] private byte[] bits = System.Array.Empty<byte>();

        public bool IsBaked => width > 0 && height > 0 && bits.Length * 8 >= width * height;

        /// <summary>The rectangle of the grid relative to the plate centre.</summary>
        public Rect Bounds => new Rect(origin, new Vector2(width, height) * CellWorld);

        public void SetGrid(Vector2 gridOrigin, int gridWidth, int gridHeight, bool[] filled)
        {
            origin = gridOrigin;
            width = gridWidth;
            height = gridHeight;
            bits = new byte[(filled.Length + 7) / 8];
            for (var i = 0; i < filled.Length; i++)
            {
                if (filled[i])
                {
                    bits[i >> 3] |= (byte)(1 << (i & 7));
                }
            }
        }

        /// <param name="offset">The point relative to the plate centre, in world units.</param>
        public bool Contains(Vector2 offset)
        {
            var x = Mathf.FloorToInt((offset.x - origin.x) / CellWorld);
            var y = Mathf.FloorToInt((offset.y - origin.y) / CellWorld);
            if (x < 0 || y < 0 || x >= width || y >= height)
            {
                return false;
            }

            var i = y * width + x;
            return (bits[i >> 3] & (1 << (i & 7))) != 0;
        }
    }
}
