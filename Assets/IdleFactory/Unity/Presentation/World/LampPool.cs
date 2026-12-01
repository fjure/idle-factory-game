using System;
using System.Collections.Generic;
using IdleFactory.Unity.Presentation.Look;
using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// The four real warm point lights of look C (World Bible 14: at most four; brief C section 5, owner decision Q7). The pool owns exactly <see cref="LampAllocator.Capacity"/> lights, created once. Every
    /// frame (or when a machine's state or the camera centre changes) the caller hands it the lamp candidates; <see cref="LampAllocator"/> picks the depot, the selected machine and then the running
    /// machines nearest the camera centre, and each slot follows its pick. A slot that has to change its lamp fades out, moves and fades in, so a lamp gains or loses its real light over at most
    /// <see cref="LampFade.MaxSeconds"/> in total (instantly with reduced motion). Intensity is constant while a lamp is on: no pulsing, no flicker. The cap equals Forward's four additional lights per
    /// renderer, so no mesh and no floor chunk ever sees more than the pool. The steady path allocates nothing.
    /// </summary>
    public sealed class LampPool : MonoBehaviour
    {
        public const float WarmHueDegrees = 42f;

        private sealed class Slot
        {
            public Light Light;
            public int LampId = -1;
            public int WantedId = -1;
            public Vector3 WantedPosition;
            public float WantedLevel;
            public float Level;
        }

        private readonly Slot[] slots = new Slot[LampAllocator.Capacity];
        private readonly List<int> chosen = new List<int>(LampAllocator.Capacity);
        private float intensity = 1.2f;
        private float range = 3.2f;
        private bool built;

        public int Capacity => slots.Length;

        /// <summary>The number of lights that are on now (level above 0).</summary>
        public int ActiveCount
        {
            get
            {
                var count = 0;
                foreach (var slot in slots)
                {
                    count += slot != null && slot.Level > 0f ? 1 : 0;
                }

                return count;
            }
        }

        public float Range => range;

        public Light LightAt(int slot) => slot >= 0 && slot < slots.Length && slots[slot] != null ? slots[slot].Light : null;

        /// <summary>The lamp id that a slot shows now (-1 for none).</summary>
        public int LampIdAt(int slot) => slot >= 0 && slot < slots.Length && slots[slot] != null && slots[slot].Level > 0f ? slots[slot].LampId : -1;

        /// <summary>The slot that shows lamp <paramref name="lampId"/> now, or -1.</summary>
        public int SlotOf(int lampId)
        {
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null && slots[i].Level > 0f && slots[i].LampId == lampId)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Creates the four lights (point, warm hue 42, no shadows, off). Safe to call again; it keeps the lights.</summary>
        public void Build(float lampIntensity = 1.2f, float lampRange = 3.2f)
        {
            intensity = lampIntensity;
            range = lampRange;
            if (built)
            {
                foreach (var slot in slots)
                {
                    slot.Light.intensity = intensity * slot.Level;
                    slot.Light.range = range;
                }

                return;
            }

            for (var i = 0; i < slots.Length; i++)
            {
                var child = new GameObject("Lamp " + i);
                child.transform.SetParent(transform, false);
                var light = child.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = Color.HSVToRGB(WarmHueDegrees / 360f, 0.55f, 1f);
                light.intensity = 0f;
                light.range = range;
                light.shadows = LightShadows.None;
                light.enabled = false;
                slots[i] = new Slot { Light = light };
            }

            built = true;
        }

        /// <summary>
        /// Allocates the lamps (Q7) and moves every slot towards its pick by <paramref name="deltaSeconds"/>. <paramref name="positions"/> holds the world position of each candidate, by the same index.
        /// </summary>
        public void Apply(IReadOnlyList<LampCandidate> candidates, IReadOnlyList<Vector3> positions, float deltaSeconds, bool reducedMotion)
        {
            if (!built)
            {
                Build();
            }

            LampAllocator.Allocate(candidates, chosen);

            // Keep a slot for each lamp that is still chosen; the others are free to take a new lamp once they have faded out.
            foreach (var slot in slots)
            {
                slot.WantedId = -1;
                slot.WantedLevel = 0f;
            }

            // Pass 1: a lamp that is still chosen keeps the slot it shows, so a lamp never swaps slots by chance.
            for (var k = 0; k < chosen.Count; k++)
            {
                var slot = SlotShowing(chosen[k]);
                if (slot != null)
                {
                    Want(slot, candidates, positions, chosen[k]);
                }
            }

            // Pass 2: a newly chosen lamp takes a slot that nothing wants (off first, else one that shows a lamp that is no longer chosen, which fades out first).
            for (var k = 0; k < chosen.Count; k++)
            {
                if (SlotShowing(chosen[k]) != null)
                {
                    continue;
                }

                var slot = FreeSlot();
                if (slot != null)
                {
                    Want(slot, candidates, positions, chosen[k]);
                }
            }

            foreach (var slot in slots)
            {
                Follow(slot, deltaSeconds, reducedMotion);
            }
        }

        private static void Want(Slot slot, IReadOnlyList<LampCandidate> candidates, IReadOnlyList<Vector3> positions, int id)
        {
            var index = IndexOf(candidates, id);
            slot.WantedId = id;
            slot.WantedPosition = positions[index];
            slot.WantedLevel = candidates[index].Level;
        }

        private static int IndexOf(IReadOnlyList<LampCandidate> candidates, int id)
        {
            for (var i = 0; i < candidates.Count; i++)
            {
                if (candidates[i].Id == id)
                {
                    return i;
                }
            }

            return -1;
        }

        // The slot that shows or is about to show the lamp (it keeps it while the lamp stays chosen, so a lamp never swaps slots by chance).
        private Slot SlotShowing(int id)
        {
            foreach (var slot in slots)
            {
                if (slot.LampId == id)
                {
                    return slot;
                }
            }

            return null;
        }

        private Slot FreeSlot()
        {
            // A slot that is wanted by nothing yet and either off or showing a lamp that is no longer chosen.
            foreach (var slot in slots)
            {
                if (slot.WantedId < 0 && slot.Level <= 0f)
                {
                    return slot;
                }
            }

            foreach (var slot in slots)
            {
                if (slot.WantedId < 0)
                {
                    return slot;
                }
            }

            return null;
        }

        private void Follow(Slot slot, float deltaSeconds, bool reducedMotion)
        {
            if (slot.WantedId >= 0 && slot.WantedId == slot.LampId)
            {
                Place(slot);
                slot.Level = LampFade.Step(slot.Level, slot.WantedLevel, deltaSeconds * 2f, reducedMotion);
            }
            else if (slot.WantedId >= 0)
            {
                // Another lamp wants this slot: fade out (half the crossfade), then move and fade in.
                slot.Level = LampFade.Step(slot.Level, 0f, deltaSeconds * 2f, reducedMotion);
                if (slot.Level <= 0f)
                {
                    slot.LampId = slot.WantedId;
                    Place(slot);
                    slot.Level = LampFade.Step(0f, slot.WantedLevel, deltaSeconds * 2f, reducedMotion);
                }
            }
            else
            {
                slot.Level = LampFade.Step(slot.Level, 0f, deltaSeconds * 2f, reducedMotion);
                if (slot.Level <= 0f)
                {
                    slot.LampId = -1;
                }
            }

            var wantedIntensity = intensity * slot.Level;
            if (slot.Light.intensity != wantedIntensity)
            {
                slot.Light.intensity = wantedIntensity;
            }

            var on = slot.Level > 0f;
            if (slot.Light.enabled != on)
            {
                slot.Light.enabled = on;
            }
        }

        // Writes the light position only when it changed: a steady pool does no per-frame transform write.
        private static void Place(Slot slot)
        {
            var transform = slot.Light.transform;
            if (transform.position != slot.WantedPosition)
            {
                transform.position = slot.WantedPosition;
            }
        }

        /// <summary>Turns every lamp off at once (leaving look C).</summary>
        public void Clear()
        {
            foreach (var slot in slots)
            {
                if (slot == null)
                {
                    continue;
                }

                slot.LampId = -1;
                slot.WantedId = -1;
                slot.Level = 0f;
                slot.Light.intensity = 0f;
                slot.Light.enabled = false;
            }
        }
    }
}
