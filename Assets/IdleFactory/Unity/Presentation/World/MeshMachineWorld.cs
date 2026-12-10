using System;
using System.Collections.Generic;
using IdleFactory.Unity.Presentation.Look;
using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// The mesh machines of the real world (T628, carry-over b): the one object that the slot grid, the depot view, the marker and effect views and the site view share while the active look draws meshes (F007-C).
    /// It carries what they need and nothing else: the prefab of a machine key (<see cref="LookProfile.MeshPrefabFor"/>, which fails closed for an unbound key), the sort-order table and depth data of the
    /// profile, the explicit sprite material and the lamp feed (the four-light <see cref="LampPool"/> and the <see cref="LitFloorChunks"/> of the floor). Every machine registers its lamp here; <see cref="Step"/> turns the
    /// registered machines into the lamp candidates of the pool, so the pool reads the real world and never a fixture. It owns no gameplay state: the lamp level of a machine is a function of the visual state of the read model
    /// (<see cref="MachineLampLevel"/>), set by the view that draws the machine.
    /// </summary>
    public sealed class MeshMachineWorld
    {
        public const string UnmappedCode = "world.mesh.unmapped";

        /// <summary>The lamp id of the depot (the location ids are 0 to 11).</summary>
        public const int DepotLampId = 100000;

        private readonly LookProfile profile;
        private readonly Transform lampParent;
        private LampPool lamps;
        private readonly List<LampCandidate> candidates = new List<LampCandidate>(32);
        private readonly List<Vector3> positions = new List<Vector3>(32);
        private readonly List<MeshMachineView> slotViews = new List<MeshMachineView>();
        private readonly List<float> slotTargets = new List<float>();
        private readonly List<float> slotLevels = new List<float>();
        private readonly List<bool> slotSelected = new List<bool>();
        private readonly List<int> slotSortKeys = new List<int>();
        private readonly List<Vector2> slotPlates = new List<Vector2>();
        private MeshMachineView depotView;
        private long lastMilliseconds = long.MinValue;
        private readonly HashSet<string> reportedKeys = new HashSet<string>(StringComparer.Ordinal);

        public MeshMachineWorld(LookProfile profile, Transform lampParent)
        {
            this.profile = profile ?? throw new ArgumentNullException(nameof(profile));
            this.lampParent = lampParent;
            if (!profile.DrawsMeshes)
            {
                throw new ArgumentException("The profile " + profile.Id + " draws no meshes.", nameof(profile));
            }
        }

        public LookProfile Profile => profile;

        /// <summary>Establishes the key light and the flat ambient this look draws with (T650); <see cref="Dispose"/> removes them and restores the previous ambient.</summary>
        public void EstablishLighting() => MeshLookLighting.Acquire(this);

        public SortOrderTable Sorts => profile.SortOrders;

        public MeshDepthSettings Depth => profile.MeshDepth;

        /// <summary>The explicit unlit sprite material of the profile (the blobs and every other sprite of the world).</summary>
        public Material SpriteMaterial => profile.SpriteMaterial;

        /// <summary>The floor chunks the site view registers; null while the site is not drawn lit.</summary>
        public LitFloorChunks Floor { get; set; }

        /// <summary>The lamp pool, created on first use under the world root.</summary>
        public LampPool Lamps
        {
            get
            {
                if (lamps == null)
                {
                    var host = new GameObject("Lamp Pool");
                    if (lampParent != null)
                    {
                        host.transform.SetParent(lampParent, false);
                    }

                    lamps = host.AddComponent<LampPool>();
                    lamps.Build();
                }

                return lamps;
            }
        }

        /// <summary>True when a lamp pool exists (a view asked for one).</summary>
        public bool HasLamps => lamps != null;

        /// <summary>The mesh prefab that draws a machine key, or null when the profile binds none (the caller draws nothing and logs <see cref="UnmappedCode"/> once: rule 3, never another machine's mesh).</summary>
        public GameObject PrefabFor(string machineKey)
        {
            if (machineKey == null)
            {
                return null;
            }

            var prefab = profile.MeshPrefabFor(machineKey);
            if (prefab == null && reportedKeys.Add(machineKey))
            {
                Debug.LogError(UnmappedCode + ": the look " + profile.Id + " binds no mesh machine for the key " + machineKey + ", so nothing is drawn for it.");
            }

            return prefab;
        }

        public bool HasPrefab(string machineKey) => machineKey != null && profile.MeshPrefabFor(machineKey) != null;

        /// <summary>The mesh machine spec of a key, or null for a key that is not a mesh machine of this look.</summary>
        public MeshMachineSpec SpecFor(string machineKey) => machineKey == null ? null : MeshMachineCatalog.For(machineKey);

        /// <summary>Registers (or updates) the lamp of the machine at a slot: the lamp level of its state, whether it is the selected machine, its layout sort key and plate centre.</summary>
        public void SetSlotLamp(int slot, MeshMachineView view, float target, bool selected, int sortKey, Vector2 plate)
        {
            while (slotViews.Count <= slot)
            {
                slotViews.Add(null);
                slotTargets.Add(0f);
                slotLevels.Add(0f);
                slotSelected.Add(false);
                slotSortKeys.Add(0);
                slotPlates.Add(Vector2.zero);
            }

            slotViews[slot] = view;
            slotTargets[slot] = target;
            slotSelected[slot] = selected;
            slotSortKeys[slot] = sortKey;
            slotPlates[slot] = plate;
        }

        /// <summary>Removes the lamp of a slot (an empty or locked location, or a machine that is no longer drawn).</summary>
        public void ClearSlotLamp(int slot)
        {
            if (slot >= 0 && slot < slotViews.Count)
            {
                slotViews[slot] = null;
                slotTargets[slot] = 0f;
            }
        }

        /// <summary>The depot draws its lamp always (the one fixed light source of the site); null removes it.</summary>
        public void SetDepotLamp(MeshMachineView view) => depotView = view;

        /// <summary>The lamp level a registered slot shows now (0 to 1), for tests and diagnostics.</summary>
        public float SlotLampLevel(int slot) => slot >= 0 && slot < slotLevels.Count ? slotLevels[slot] : 0f;

        /// <summary>
        /// One frame: fades every registered lamp towards the level of its state (instantly with reduced motion), hands the lamp candidates of the real world to the pool, and refreshes the lit floor chunks.
        /// <paramref name="milliseconds"/> is the shared presentation clock; <paramref name="centre"/> is the world point the allocator measures the distance from (the middle of the layout).
        /// </summary>
        public void Step(long milliseconds, bool reducedMotion, Vector2 centre)
        {
            var delta = lastMilliseconds == long.MinValue ? 1f : Mathf.Clamp((milliseconds - lastMilliseconds) / 1000f, 0f, 0.25f);
            lastMilliseconds = milliseconds;
            candidates.Clear();
            positions.Clear();
            for (var i = 0; i < slotViews.Count; i++)
            {
                var view = slotViews[i];
                if (view == null || !view.IsConfigured)
                {
                    slotLevels[i] = 0f;
                    continue;
                }

                var level = LampFade.Step(slotLevels[i], slotTargets[i], delta, reducedMotion);
                slotLevels[i] = level;
                view.SetLampLevel(level);
                if (level > 0f)
                {
                    candidates.Add(new LampCandidate(i, false, slotSelected[i], level, Vector2.Distance(slotPlates[i], centre), slotSortKeys[i]));
                    positions.Add(view.LampLightPosition);
                }
            }

            if (depotView != null && depotView.IsConfigured)
            {
                depotView.SetLampLevel(MachineLampLevel.Full);
                candidates.Add(new LampCandidate(DepotLampId, true, false, MachineLampLevel.Full, Vector2.Distance(depotView.LampWorldPosition, centre), 0));
                positions.Add(depotView.LampLightPosition);
            }

            if (candidates.Count == 0 && lamps == null)
            {
                return;
            }

            Lamps.Apply(candidates, positions, delta <= 0f ? 1f : delta, reducedMotion);
            Floor?.Update(lamps);
        }

        /// <summary>Turns every lamp off (the look is left or the world is rebuilt).</summary>
        /// <summary>Destroys the lamp pool host this world created (one pool per world; a replaced world must not leave its pool behind).</summary>
        public void Dispose()
        {
            MeshLookLighting.Release(this);
            Clear();
            if (lamps != null)
            {
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(lamps.gameObject);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(lamps.gameObject);
                }

                lamps = null;
            }
        }

        public void Clear()
        {
            slotViews.Clear();
            slotTargets.Clear();
            slotLevels.Clear();
            slotSelected.Clear();
            slotSortKeys.Clear();
            slotPlates.Clear();
            depotView = null;
            lastMilliseconds = long.MinValue;
            if (lamps != null)
            {
                lamps.Clear();
            }
        }
    }
}
