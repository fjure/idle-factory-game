using System.Collections.Generic;
using IdleFactory.Unity.Presentation.Look;
using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// The lit floor of look C in the real world (owner decision G2, T628): the deck floor is drawn as chunk renderers of a few cells each; a chunk that a real lamp of the <see cref="LampPool"/> reaches reads the
    /// lamp variant of the floor material, every other chunk the cheap key-and-ambient variant (<see cref="LitFloorChunkPlan"/>). <see cref="SiteEnvironmentView"/> registers its floor chunks; <see cref="MeshMachineWorld"/>
    /// calls <see cref="Update"/> after the pool moved. A steady frame writes a material only when a chunk changes variant, and allocates nothing.
    /// </summary>
    public sealed class LitFloorChunks
    {
        private readonly List<SpriteRenderer> chunks = new List<SpriteRenderer>();
        private readonly List<Rect> rects = new List<Rect>();
        private readonly List<Vector2> lampPositions = new List<Vector2>(LampAllocator.Capacity);
        private readonly List<float> lampLevels = new List<float>(LampAllocator.Capacity);

        public LitFloorChunks(Material key, Material lamps)
        {
            Key = key;
            Lamps = lamps;
        }

        public Material Key { get; }

        public Material Lamps { get; }

        public int Count => chunks.Count;

        public IReadOnlyList<SpriteRenderer> Chunks => chunks;

        /// <summary>The number of chunks that read the lamp variant now.</summary>
        public int LampChunkCount { get; private set; }

        public void Clear()
        {
            chunks.Clear();
            rects.Clear();
            LampChunkCount = 0;
        }

        /// <summary>Registers a floor chunk with the world rectangle it covers; it starts on the key variant.</summary>
        public void Add(SpriteRenderer renderer, Rect worldRect)
        {
            chunks.Add(renderer);
            rects.Add(worldRect);
            renderer.sharedMaterial = Key;
        }

        /// <summary>Picks the variant of every chunk from the lamps of the pool that are on now.</summary>
        public void Update(LampPool pool)
        {
            if (chunks.Count == 0 || pool == null)
            {
                return;
            }

            lampPositions.Clear();
            lampLevels.Clear();
            for (var i = 0; i < pool.Capacity; i++)
            {
                var light = pool.LightAt(i);
                lampPositions.Add(light != null ? (Vector2)light.transform.position : Vector2.zero);
                lampLevels.Add(light != null && light.enabled ? 1f : 0f);
            }

            var lit = 0;
            for (var i = 0; i < chunks.Count; i++)
            {
                var reached = LitFloorChunkPlan.LampMask(rects[i], lampPositions, lampLevels, MeshMachineView.LampHover, pool.Range) != 0;
                lit += reached ? 1 : 0;
                var wanted = reached ? Lamps : Key;
                if (chunks[i] != null && !ReferenceEquals(chunks[i].sharedMaterial, wanted))
                {
                    chunks[i].sharedMaterial = wanted;
                }
            }

            LampChunkCount = lit;
        }
    }
}
