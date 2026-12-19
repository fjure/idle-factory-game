using System;
using System.Collections.Generic;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// Snapshot of pool capacity and reuse metrics for F007 scalability validation (DOD-09 / R05).
    /// Distinguishes instantiated objects from currently active and visible counts without relying on a benchmark scene.
    /// </summary>
    public readonly struct VisualPoolStats
    {
        public readonly int Instantiated;
        public readonly int Active;
        public readonly int Available;
        public readonly int HighWaterMark;
        public readonly int ReuseCount;
        public readonly int GrowthEvents;

        public VisualPoolStats(int instantiated, int active, int available, int highWaterMark, int reuseCount, int growthEvents)
        {
            Instantiated = instantiated;
            Active = active;
            Available = available;
            HighWaterMark = highWaterMark;
            ReuseCount = reuseCount;
            GrowthEvents = growthEvents;
        }
    }

    /// <summary>
    /// Production dynamic pool for factory visual objects (machines, blob shadows, VFX, decals).
    /// Removes hard-coded MaxMachines=12 limits while avoiding eager pre-allocation of every theoretical variant.
    /// </summary>
    public sealed class DynamicVisualPool<T> where T : class
    {
        private readonly Func<T> factory;
        private readonly Action<T> onRent;
        private readonly Action<T> onReturn;
        private readonly int maxCapacity;
        private readonly Stack<T> available;
        private readonly HashSet<T> rented;

        private int instantiated;
        private int highWaterMark;
        private int reuseCount;
        private int growthEvents;

        /// <param name="factory">Creates a new visual instance on demand.</param>
        /// <param name="onRent">Optional callback invoked when an instance becomes active.</param>
        /// <param name="onReturn">Optional callback invoked when an instance is deactivated and returned.</param>
        /// <param name="initialCapacity">Optional warm-up count (default 0: pure lazy growth).</param>
        /// <param name="maxCapacity">Optional hard ceiling; 0 means unbounded growth.</param>
        public DynamicVisualPool(
            Func<T> factory,
            Action<T> onRent = null,
            Action<T> onReturn = null,
            int initialCapacity = 0,
            int maxCapacity = 0)
        {
            this.factory = factory ?? throw new ArgumentNullException(nameof(factory));
            if (initialCapacity < 0) throw new ArgumentOutOfRangeException(nameof(initialCapacity));
            if (maxCapacity < 0) throw new ArgumentOutOfRangeException(nameof(maxCapacity));
            if (maxCapacity > 0 && initialCapacity > maxCapacity)
                throw new ArgumentException("initialCapacity cannot exceed maxCapacity.", nameof(initialCapacity));

            this.onRent = onRent;
            this.onReturn = onReturn;
            this.maxCapacity = maxCapacity;

            var initialStorage = initialCapacity > 0 ? initialCapacity : 16;
            available = new Stack<T>(initialStorage);
            rented = new HashSet<T>();

            for (var i = 0; i < initialCapacity; i++)
            {
                var instance = CreateOne();
                this.onReturn?.Invoke(instance);
                available.Push(instance);
            }
        }

        public int Instantiated => instantiated;
        public int ActiveCount => rented.Count;
        public int AvailableCount => available.Count;
        public int HighWaterMark => highWaterMark;
        public int ReuseCount => reuseCount;
        public int GrowthEvents => growthEvents;

        public VisualPoolStats Snapshot() =>
            new VisualPoolStats(instantiated, rented.Count, available.Count, highWaterMark, reuseCount, growthEvents);

        /// <summary>Rents an instance from the pool, growing dynamically only when no idle instance is available.</summary>
        public T Rent()
        {
            T instance;
            if (available.Count > 0)
            {
                instance = available.Pop();
                reuseCount++;
            }
            else
            {
                if (maxCapacity > 0 && instantiated >= maxCapacity)
                {
                    throw new InvalidOperationException($"DynamicVisualPool reached maxCapacity={maxCapacity}.");
                }

                instance = CreateOne();
                growthEvents++;
            }

            rented.Add(instance);
            if (rented.Count > highWaterMark)
            {
                highWaterMark = rented.Count;
            }

            onRent?.Invoke(instance);
            return instance;
        }

        /// <summary>Returns a rented instance back to the pool. Rejects null or double-return.</summary>
        public void Return(T instance)
        {
            if (instance == null) throw new ArgumentNullException(nameof(instance));
            if (!rented.Remove(instance))
            {
                throw new InvalidOperationException("Attempted to return an instance that is not currently rented from this pool.");
            }

            onReturn?.Invoke(instance);
            available.Push(instance);
        }

        /// <summary>Returns all currently active instances back to the pool without destroying them.</summary>
        public void ReturnAll(List<T> activeScratch)
        {
            if (activeScratch == null) throw new ArgumentNullException(nameof(activeScratch));
            activeScratch.Clear();
            foreach (var item in rented)
            {
                activeScratch.Add(item);
            }

            for (var i = 0; i < activeScratch.Count; i++)
            {
                Return(activeScratch[i]);
            }

            activeScratch.Clear();
        }

        private T CreateOne()
        {
            var instance = factory() ?? throw new InvalidOperationException("Pool factory returned null.");
            instantiated++;
            return instance;
        }
    }
}
