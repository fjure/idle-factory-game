using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleFactory.Unity.Presentation.Look
{
    /// <summary>One lamp that could be a real point light: a machine's work lamp or the depot's.</summary>
    public readonly struct LampCandidate
    {
        public LampCandidate(int id, bool isDepot, bool isSelected, float level, float distanceToCentre, int sortKey)
        {
            Id = id;
            IsDepot = isDepot;
            IsSelected = isSelected;
            Level = level;
            DistanceToCentre = distanceToCentre;
            SortKey = sortKey;
        }

        /// <summary>A stable id (the location id of the machine, a fixed id for the depot); the final tie-break.</summary>
        public int Id { get; }

        public bool IsDepot { get; }

        public bool IsSelected { get; }

        /// <summary>The lamp level of the machine's state (<see cref="MachineLampLevel"/>); a lamp at 0 has its lights off and is never a real light.</summary>
        public float Level { get; }

        /// <summary>The distance of the machine from the camera centre in world units.</summary>
        public float DistanceToCentre { get; }

        /// <summary>The layout sort key (front row over back row), the tie-break between equally distant machines.</summary>
        public int SortKey { get; }

        public bool LightsOn => Level > 0f;
    }

    /// <summary>
    /// The deterministic allocation of the at most four real warm lamps (World Bible 14, brief C section 5, owner decision Q7): the depot lamp always, then the selected machine's lamp when its state has lights on, then the
    /// running machines nearest the camera centre by distance and, on a tie, by the layout sort key and the id. Every other lamp is emissive only. The cap equals Forward's four additional lights per
    /// renderer, so <b>no floor chunk can see more than four lamps</b> and the per-object importance sort of the renderer never overrides this priority (the lit-floor design of C-first-machine.md).
    /// </summary>
    public static class LampAllocator
    {
        public const int Capacity = 4;

        /// <summary>Writes the ids of the chosen lamps, in priority order, to <paramref name="chosen"/> (cleared first) and returns their count. Allocation-free once the list has capacity.</summary>
        public static int Allocate(IReadOnlyList<LampCandidate> candidates, List<int> chosen, int capacity = Capacity)
        {
            if (candidates == null)
            {
                throw new ArgumentNullException(nameof(candidates));
            }

            if (chosen == null)
            {
                throw new ArgumentNullException(nameof(chosen));
            }

            chosen.Clear();
            Pick(candidates, chosen, capacity, 0);
            Pick(candidates, chosen, capacity, 1);
            // Running machines nearest the centre: repeated minimum selection (the lists are tens of entries, and this keeps the call allocation-free).
            while (chosen.Count < capacity)
            {
                var best = -1;
                for (var i = 0; i < candidates.Count; i++)
                {
                    var c = candidates[i];
                    if (!c.LightsOn || c.IsDepot || c.IsSelected || chosen.Contains(c.Id))
                    {
                        continue;
                    }

                    if (best < 0 || Before(c, candidates[best]))
                    {
                        best = i;
                    }
                }

                if (best < 0)
                {
                    break;
                }

                chosen.Add(candidates[best].Id);
            }

            return chosen.Count;
        }

        // Step 0: the depot lamp (always, even at level 0 is not a light: a depot without lights on has nothing to light). Step 1: the selected machine's lamp if its state has lights on.
        private static void Pick(IReadOnlyList<LampCandidate> candidates, List<int> chosen, int capacity, int step)
        {
            for (var i = 0; i < candidates.Count && chosen.Count < capacity; i++)
            {
                var c = candidates[i];
                var wanted = step == 0 ? c.IsDepot : c.IsSelected && !c.IsDepot;
                if (wanted && c.LightsOn && !chosen.Contains(c.Id))
                {
                    chosen.Add(c.Id);
                }
            }
        }

        private static bool Before(in LampCandidate a, in LampCandidate b)
        {
            if (!Mathf.Approximately(a.DistanceToCentre, b.DistanceToCentre))
            {
                return a.DistanceToCentre < b.DistanceToCentre;
            }

            return a.SortKey != b.SortKey ? a.SortKey < b.SortKey : a.Id < b.Id;
        }
    }

    /// <summary>The lamp level of a machine state (FR-027: lights off when stopped, dimmed when paused). One place, so the view, the allocator and the tests agree.</summary>
    public static class MachineLampLevel
    {
        public const float Full = 1f;
        public const float Dimmed = 0.4f;

        /// <summary>Running: full. Paused: dimmed. Waiting, missing input, storage full and inactive are stopped: lights off, so no real light and no emissive.</summary>
        public static float For(MachineVisualState state)
        {
            switch (state)
            {
                case MachineVisualState.Running: return Full;
                case MachineVisualState.Paused: return Dimmed;
                default: return 0f;
            }
        }
    }

    /// <summary>The crossfade of a lamp that gains or loses its real light: at most 0.25 s from off to on or on to off, instant with reduced motion (brief C section 5).</summary>
    public static class LampFade
    {
        /// <summary>The longest full change of a lamp, in seconds.</summary>
        public const float MaxSeconds = 0.25f;

        /// <summary>The level after <paramref name="deltaSeconds"/> moving from <paramref name="current"/> towards <paramref name="target"/>; reduced motion jumps to the target.</summary>
        public static float Step(float current, float target, float deltaSeconds, bool reducedMotion)
        {
            if (reducedMotion || deltaSeconds >= MaxSeconds)
            {
                return target;
            }

            var step = Mathf.Max(0f, deltaSeconds) / MaxSeconds;
            return current < target ? Mathf.Min(target, current + step) : Mathf.Max(target, current - step);
        }
    }

    /// <summary>
    /// The chunk plan of the lit floor (owner decision G2, brief C section 6). The floor is drawn in chunks (several tiles per renderer). Every chunk is lit by the key light and the ambient (the
    /// cheap variant of the floor shader); a chunk that a real lamp can reach also reads the lamp loop (the lamp variant). Because the global lamp pool holds at most four lamps, which is
    /// Forward's per-renderer limit, every lamp variant chunk sees exactly the pool: no chunk drops a lamp, and two neighbouring chunks never differ except by lamps that do not reach one of them (a lamp
    /// beyond its range adds exactly zero), so the variant switch at a chunk edge cannot show a seam.
    /// </summary>
    public static class LitFloorChunkPlan
    {
        /// <summary>
        /// True when a point light at <paramref name="lampX"/>, <paramref name="lampY"/> (the floor-plane position of the lamp) and height <paramref name="lampHeight"/> above the floor with
        /// <paramref name="range"/> reaches any point of the chunk rectangle (the sphere of the light cuts the floor plane in a circle of radius sqrt(range^2 - height^2)).
        /// </summary>
        public static bool LampReaches(Rect chunk, float lampX, float lampY, float lampHeight, float range)
        {
            var radiusSquared = range * range - lampHeight * lampHeight;
            if (radiusSquared <= 0f)
            {
                return false;
            }

            var nearestX = Mathf.Clamp(lampX, chunk.xMin, chunk.xMax);
            var nearestY = Mathf.Clamp(lampY, chunk.yMin, chunk.yMax);
            var dx = lampX - nearestX;
            var dy = lampY - nearestY;
            return dx * dx + dy * dy < radiusSquared;
        }

        /// <summary>
        /// A bit mask of the lamps (bit i = lamp i of the lists) that reach the chunk; 0 means the chunk uses the cheap key-and-ambient variant. At most <see cref="LampAllocator.Capacity"/> lamps
        /// are read, so the mask never exceeds four bits.
        /// </summary>
        public static int LampMask(Rect chunk, IReadOnlyList<Vector2> lampPositions, IReadOnlyList<float> lampLevels, float lampHeight, float range)
        {
            var mask = 0;
            var count = Mathf.Min(LampAllocator.Capacity, lampPositions.Count);
            for (var i = 0; i < count; i++)
            {
                if (lampLevels[i] > 0f && LampReaches(chunk, lampPositions[i].x, lampPositions[i].y, lampHeight, range))
                {
                    mask |= 1 << i;
                }
            }

            return mask;
        }

        /// <summary>The number of set bits of a lamp mask.</summary>
        public static int LampCount(int mask)
        {
            var count = 0;
            for (; mask != 0; mask &= mask - 1)
            {
                count++;
            }

            return count;
        }
    }
}
