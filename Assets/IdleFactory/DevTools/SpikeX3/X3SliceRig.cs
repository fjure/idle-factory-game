using System;
using IdleFactory.DevTools.SpikeD2.Anim;
using UnityEngine;

namespace IdleFactory.DevTools.SpikeX3
{
    /// <summary>One pre-built D2 stage/finish variant of a machine: its child and the body renderers whose material the lamp level and era select.</summary>
    [Serializable]
    public sealed class X3Variant
    {
        public GameObject go;
        public Renderer[] bodies = Array.Empty<Renderer>();
        public Bounds localBounds;   // in the slot anchor's (world-aligned) space, machine + plinth, for hit boxes and framing
    }

    /// <summary>One machine family placed on one slot, every variant pre-built and switched with SetActive (D2 hitch rule: no Instantiate, no new Material at runtime).</summary>
    [Serializable]
    public sealed class X3MachineRig
    {
        public string kind;
        public int set;                                     // material set: 0 base, 1 smelter, 2 assembler (D2 ramp sets)
        public Transform root;
        public X3Variant[] variants = Array.Empty<X3Variant>();
        public GameObject[] plinths = Array.Empty<GameObject>();
        public GameObject[] eraAddons = Array.Empty<GameObject>();   // cumulative era add-ons, one group per era
        public GameObject crown;                                     // the Lv 100 add-on (stage 4)
        public Renderer[] addonRenderers = Array.Empty<Renderer>();  // era add-on and crown renderers (base set)
    }

    /// <summary>One slot of the hall: the four machine families (only the built one is ever active), the free and locked markings, the cue and the event ring.</summary>
    [Serializable]
    public sealed class X3SlotRig
    {
        public int slot;
        public Transform anchor;
        public X3MachineRig[] machines = Array.Empty<X3MachineRig>();   // indexed by Core machine type index (RunSession.MachineTypeId order)
        public GameObject free;
        public GameObject locked;
        public SpriteRenderer cue;
        public D2AnimPart ring;
    }

    [Serializable]
    public sealed class X3EnvRig
    {
        public string id;
        public Transform root;
    }

    /// <summary>One hall level of the procedural fallback environment (used until the pre-rendered X3.1 plates exist).</summary>
    [Serializable]
    public sealed class X3HallLevel
    {
        public GameObject root;
    }
}
