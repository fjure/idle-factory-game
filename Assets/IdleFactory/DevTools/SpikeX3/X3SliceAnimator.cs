using System;
using System.Collections.Generic;
using IdleFactory.DevTools.SpikeD2.Anim;
using UnityEngine;

namespace IdleFactory.DevTools.SpikeX3
{
    /// <summary>
    /// F007-X3.1 slice (SPIKE ONLY): the D2 animation definition (<c>d2-animation-study.json</c>, A01-A08) evaluated on the slice's machines. Carried over from
    /// <see cref="D2AnimStudyDriver"/> (compile once, one key lookup per channel, state poses, events, Full/Reduced/Off), with the study's two findings fixed:
    /// <list type="bullet">
    /// <item>no per-frame GC: no OnGUI caption hook, no scenario strings, no LINQ; every buffer is allocated at <see cref="Init"/>;</item>
    /// <item>no MaterialPropertyBlock (the SetPass jump): the lamp level, the glow pulse and the era are a pre-built material variant swapped by <c>sharedMaterial</c>
    /// (d2-animation-proposal.md section 3.5, option a), so every renderer stays SRP Batcher compatible.</item>
    /// </list>
    /// Off is the SC-010 still frame and costs nothing per frame: a slot is posed once when its state, stage or era changes. The input is the presented state only;
    /// the animator never reads or writes the simulation.
    /// </summary>
    public sealed class X3SliceAnimator
    {
        public const int EvUpgrade = 0, EvStage = 1, EvPrestige = 2, EvConstruct = 3, EvUnlock = 4;
        public static readonly float[] EmissiveSteps = { 0f, 0.15f, 0.35f, 0.55f, 0.75f, 1f };

        private sealed class Ch
        {
            public int kind;
            public int ease;
            public float[] keys;
            public D2AnimPart part;
            public bool body;
            public Vector3 a, b;
            public bool environment;
            public float from;
            public float last = float.NaN;
            public int lastStep = -1;
        }

        private sealed class SlotRt
        {
            public X3SlotRig rig;
            public int type = -1;          // the shown machine family, -1 none
            public int variant = -1;
            public int stage;
            public AnimFamily family;
            public Ch[][][] channels;      // [type][variant][]
            public float cycle = 1f;
            public float offset;
            public float u;
            public int state;
            public float blend = 1f;
            public float lamp = 1f, lampFrom = 1f, lampTarget = 1f;
            public int bodyStep = -1;
            public int bodyEra = -1;
            public bool dirty = true;
            public Vector3 rootPosition;
            public Vector3 rootScale = Vector3.one;
            public int upAxis = 1;
            public int evKind = -1;
            public float evStart;
            public float evLastRequest = -10f;
            public int evPendingVariant = -1;
            public bool hidden;
        }

        private readonly AnimDocument doc;
        private readonly Material[] bank;         // [set][era][step]
        private readonly int sets;
        private readonly SlotRt[] slots;
        private readonly List<SlotRt> envs = new List<SlotRt>();
        private readonly Sprite[] cueSprites;
        private readonly string[] cueKeys;
        private readonly SpriteRenderer[] puffs;
        private readonly float[] puffAge, puffLife;
        private readonly Vector3[] puffVelocity;
        private readonly int[] stateIndexByVisual = new int[6];
        private readonly int[] cueByState;
        private AnimMotionMode mode;
        private float time;
        private int era;

        public X3Motion Motion { get; private set; }
        public int Era => era;

        /// <summary>While set, stage and era changes switch at once without their events (a preset load is a state, not a progression moment).</summary>
        public bool Instant { get; set; }
        public float Time => time;

        /// <summary>Counts pose writes in the last <see cref="Step"/> (Off must stay at 0 in steady state).</summary>
        public int LastPoseWrites { get; private set; }

        /// <summary>Slots posed / slots with a running event / sharedMaterial assignments in the last <see cref="Step"/> (X5 probe correlation; always maintained, int increments only).</summary>
        public int LastPosedSlots { get; private set; }
        public int LastEventSlots { get; private set; }
        public int LastMaterialSwaps { get; private set; }

        /// <summary>X5 animation CPU probe (null in normal runs). Level 1 stamps phases per slot, level 2 also splits the pose writes and the material swaps.</summary>
        public AnimCpuProbe Probe { get; set; }
        private AnimCpuProbe fineProbe;

        public X3SliceAnimator(AnimDocument document, Material[] materialBank, int materialSets, X3SlotRig[] slotRigs, X3EnvRig[] env, Sprite[] cues, string[] keys,
            SpriteRenderer[] puffPool, Quaternion billboard)
        {
            doc = document;
            bank = materialBank;
            sets = materialSets;
            cueSprites = cues;
            cueKeys = keys;
            puffs = puffPool ?? Array.Empty<SpriteRenderer>();
            puffAge = new float[puffs.Length];
            puffLife = new float[puffs.Length];
            puffVelocity = new Vector3[puffs.Length];
            for (var i = 0; i < puffs.Length; i++)
            {
                puffs[i].enabled = false;
                puffs[i].transform.rotation = billboard;
            }

            for (var v = 0; v < 6; v++)
            {
                stateIndexByVisual[v] = Array.FindIndex(doc.states, s => s.id == X3StateMap.AnimStateId[v]);
            }

            cueByState = new int[doc.states.Length];
            for (var s = 0; s < doc.states.Length; s++)
            {
                cueByState[s] = Array.IndexOf(cueKeys, doc.states[s].cue);
            }

            slots = new SlotRt[slotRigs.Length];
            for (var i = 0; i < slotRigs.Length; i++)
            {
                var rig = slotRigs[i];
                var rt = new SlotRt { rig = rig, offset = AnimChannels.PhaseOffset(rig.slot), state = stateIndexByVisual[0] };
                rt.channels = new Ch[rig.machines.Length][][];
                for (var t = 0; t < rig.machines.Length; t++)
                {
                    var m = rig.machines[t];
                    var family = Array.Find(doc.families, f => f.id == m.kind);
                    rt.channels[t] = new Ch[m.variants.Length][];
                    for (var v = 0; v < m.variants.Length; v++)
                    {
                        rt.channels[t][v] = Compile(family, m.variants[v].go.transform, false);
                    }
                }

                if (rig.ring != null)
                {
                    rig.ring.transform.localScale = Vector3.zero;
                }

                if (rig.cue != null)
                {
                    rig.cue.transform.rotation = billboard;
                }

                slots[i] = rt;
            }

            foreach (var e in env ?? Array.Empty<X3EnvRig>())
            {
                var family = Array.Find(doc.environment, f => f.id == e.id);
                envs.Add(new SlotRt { family = family, cycle = family != null ? family.cycleSeconds : 1f, channels = new[] { new[] { Compile(family, e.root, true) } } });
            }

            SetMotion(X3Motion.Full);
        }

        private static Ch[] Compile(AnimFamily family, Transform scope, bool environment)
        {
            if (family?.tracks == null)
            {
                return Array.Empty<Ch>();
            }

            var parts = scope.GetComponentsInChildren<D2AnimPart>(true);
            var list = new List<Ch>();
            foreach (var t in family.tracks)
            {
                var ch = new Ch { kind = AnimChannels.Of(t.channel), ease = AnimChannels.EaseOf(t.ease), keys = t.keys, environment = environment };
                ch.a = t.a.Length == 3 ? new Vector3(t.a[0], t.a[1], t.a[2]) : new Vector3(t.a[0], 0f, 0f);
                ch.b = t.b.Length == 3 ? new Vector3(t.b[0], t.b[1], t.b[2]) : new Vector3(t.b[0], 0f, 0f);
                if (t.target == "body")
                {
                    ch.body = true;
                    list.Add(ch);
                    continue;
                }

                foreach (var p in parts)
                {
                    if (p.id == t.target)
                    {
                        ch.part = p;
                        break;
                    }
                }

                if (ch.part != null)
                {
                    list.Add(ch);
                }
            }

            return list.ToArray();
        }

        public Material MaterialFor(int set, int eraIndex, int step) => bank[(Mathf.Clamp(set, 0, sets - 1) * X3Era.Count + Mathf.Clamp(eraIndex, 0, X3Era.Count - 1)) * EmissiveSteps.Length + step];

        public static int StepOf(float level)
        {
            var best = 0;
            var bestD = float.MaxValue;
            for (var i = 0; i < EmissiveSteps.Length; i++)
            {
                var d = Mathf.Abs(EmissiveSteps[i] - level);
                if (d < bestD)
                {
                    bestD = d;
                    best = i;
                }
            }

            return best;
        }

        // ------------------------------------------------------------------ inputs (the presented state)

        public void SetMotion(X3Motion motion)
        {
            Motion = motion;
            var id = motion == X3Motion.Full ? "full" : motion == X3Motion.Reduced ? "reduced" : "off";
            mode = Array.Find(doc.motionModes, m => m.id == id) ?? doc.motionModes[0];
            foreach (var rt in slots)
            {
                rt.dirty = true;
                rt.blend = 1f;
            }

            foreach (var e in envs)
            {
                e.dirty = true;
            }

            if (!mode.effects)
            {
                for (var i = 0; i < puffs.Length; i++)
                {
                    puffs[i].enabled = false;
                }
            }
        }

        /// <summary>
        /// Shows what Core reports for a slot: the machine family (or none), its stage and the presented state. A built machine always shows its real stage
        /// (X3-02, X3-07); an empty slot never shows a machine. A stage change plays the rebuild event (Full) or switches at once (Reduced, Off).
        /// </summary>
        public void Present(int slotIndex, int type, int stage, int visualState, bool free, bool locked)
        {
            var rt = slots[slotIndex];
            var rig = rt.rig;
            var showFree = free || rt.hidden;
            if (rig.free != null && rig.free.activeSelf != showFree)
            {
                rig.free.SetActive(showFree);
            }

            if (rig.locked != null && rig.locked.activeSelf != locked)
            {
                rig.locked.SetActive(locked);
            }

            if (type != rt.type)
            {
                ShowType(rt, type, stage);
            }
            else if (type >= 0 && stage != rt.stage)
            {
                var variant = X3Stage.VariantIndex(stage, era);
                rt.stage = stage;
                ApplyCrown(rt);
                if (mode.effects && !Instant)
                {
                    Request(rt, EvStage, variant);
                }
                else
                {
                    ShowVariant(rt, variant);
                }
            }

            if (type >= 0)
            {
                SetState(rt, stateIndexByVisual[Mathf.Clamp(visualState, 0, 5)]);
            }
            else if (rig.cue != null && rig.cue.enabled)
            {
                rig.cue.enabled = false;
            }
        }

        private void ShowType(SlotRt rt, int type, int stage)
        {
            var rig = rt.rig;
            if (rt.type >= 0)
            {
                rig.machines[rt.type].root.gameObject.SetActive(false);
            }

            rt.type = type;
            rt.variant = -1;
            rt.stage = stage;
            rt.bodyStep = -1;
            rt.bodyEra = -1;
            if (type < 0)
            {
                rt.family = null;
                return;
            }

            var m = rig.machines[type];
            rt.family = Array.Find(doc.families, f => f.id == m.kind);
            rt.cycle = rt.family != null ? rt.family.cycleSeconds : 1f;
            m.root.gameObject.SetActive(!rt.hidden);
            for (var v = 0; v < m.variants.Length; v++)
            {
                m.variants[v].go.SetActive(false);
            }

            rt.rootPosition = m.root.localPosition;
            rt.rootScale = m.root.localScale;
            ShowVariant(rt, X3Stage.VariantIndex(stage, era));
            ApplyEraParts(rt);
            ApplyCrown(rt);
            rt.upAxis = UpAxis(m.variants[0].go.transform, m.root);
        }

        private static int UpAxis(Transform node, Transform root)
        {
            var up = node.InverseTransformDirection(root.up);
            return Mathf.Abs(up.x) >= Mathf.Abs(up.y) && Mathf.Abs(up.x) >= Mathf.Abs(up.z) ? 0 : Mathf.Abs(up.y) >= Mathf.Abs(up.z) ? 1 : 2;
        }

        private void ShowVariant(SlotRt rt, int variant)
        {
            var m = rt.rig.machines[rt.type];
            if (variant == rt.variant || variant < 0 || variant >= m.variants.Length)
            {
                return;
            }

            Ch[] from = rt.variant >= 0 ? rt.channels[rt.type][rt.variant] : null;
            if (rt.variant >= 0)
            {
                m.variants[rt.variant].go.SetActive(false);
            }

            m.variants[variant].go.SetActive(true);
            var to = rt.channels[rt.type][variant];
            if (from != null)
            {
                for (var c = 0; c < to.Length && c < from.Length; c++)
                {
                    to[c].from = from[c].from;
                    to[c].last = from[c].last;
                }
            }

            rt.variant = variant;
            rt.bodyStep = -1;
            rt.dirty = true;
        }

        private void ApplyEraParts(SlotRt rt)
        {
            var m = rt.rig.machines[rt.type];
            for (var p = 0; p < m.plinths.Length; p++)
            {
                if (m.plinths[p].activeSelf != (p == era))
                {
                    m.plinths[p].SetActive(p == era);
                }
            }

            for (var e = 0; e < m.eraAddons.Length; e++)
            {
                var on = e <= era && e > 0;
                if (m.eraAddons[e] != null && m.eraAddons[e].activeSelf != on)
                {
                    m.eraAddons[e].SetActive(on);
                }
            }

            var mat = MaterialFor(0, era, EmissiveSteps.Length - 1);
            for (var r = 0; r < m.addonRenderers.Length; r++)
            {
                m.addonRenderers[r].sharedMaterial = mat;
            }

            rt.bodyStep = -1;
            rt.dirty = true;
        }

        private void ApplyCrown(SlotRt rt)
        {
            var m = rt.rig.machines[rt.type];
            if (m.crown != null && m.crown.activeSelf != X3Stage.HasCrown(rt.stage))
            {
                m.crown.SetActive(X3Stage.HasCrown(rt.stage));
            }
        }

        /// <summary>The prestige era (X3-01: callers pass <see cref="X3Era.Of"/>, so any prestige count works). Full plays the staggered prestige wave.</summary>
        public void SetEra(int eraIndex)
        {
            eraIndex = Mathf.Clamp(eraIndex, 0, X3Era.Count - 1);
            if (eraIndex == era)
            {
                return;
            }

            era = eraIndex;
            var n = 0;
            foreach (var rt in slots)
            {
                if (rt.type < 0)
                {
                    continue;
                }

                var variant = X3Stage.VariantIndex(rt.stage, era);
                if (mode.effects && !Instant)
                {
                    ApplyEraParts(rt);
                    Request(rt, EvPrestige, variant, n++ * EventDef(EvPrestige).staggerSeconds);
                }
                else
                {
                    ShowVariant(rt, variant);
                    ApplyEraParts(rt);
                }
            }
        }

        private void SetState(SlotRt rt, int state)
        {
            if (state < 0 || rt.state == state)
            {
                return;
            }

            if (rt.type >= 0 && rt.variant >= 0)
            {
                var channels = rt.channels[rt.type][rt.variant];
                for (var c = 0; c < channels.Length; c++)
                {
                    channels[c].from = float.IsNaN(channels[c].last) ? 0f : channels[c].last;
                }
            }

            rt.lampFrom = rt.lamp;
            rt.state = state;
            rt.lampTarget = doc.states[state].lamp;
            rt.blend = mode.stateBlend ? 0f : 1f;
            if (!mode.stateBlend)
            {
                rt.lamp = rt.lampTarget;
            }

            rt.dirty = true;
            var cue = rt.rig.cue;
            if (cue != null)
            {
                var k = cueByState[state];
                var sprite = k >= 0 ? cueSprites[k] : null;
                cue.sprite = sprite;
                cue.enabled = sprite != null && !rt.hidden;
            }
        }

        // ------------------------------------------------------------------ events

        private AnimEventDef EventDef(int kind) => doc.events[kind];

        public void Upgrade(int slotIndex) => Request(slots[slotIndex], EvUpgrade, -1);

        public void Construct(int slotIndex) => Request(slots[slotIndex], EvConstruct, -1);

        public void Unlock(int slotIndex) => Request(slots[slotIndex], EvUnlock, -1);

        private void Request(SlotRt rt, int kind, int variant, float delay = 0f)
        {
            var def = EventDef(kind);
            if (kind == EvUpgrade && (time - rt.evLastRequest < def.coalesceSeconds || rt.evKind == EvStage || rt.evKind == EvPrestige))
            {
                rt.evLastRequest = time;
                return;
            }

            rt.evLastRequest = time;
            if (!mode.effects)
            {
                if (variant >= 0 && rt.type >= 0)
                {
                    ShowVariant(rt, variant);
                }

                if (kind == EvConstruct)
                {
                    SetHidden(rt, false);
                }

                return;
            }

            if (rt.evKind >= 0)
            {
                EndEvent(rt);
            }

            rt.evKind = kind;
            rt.evStart = time + delay;
            rt.evPendingVariant = variant;
            if (kind == EvConstruct)
            {
                SetHidden(rt, true);
            }
        }

        private void EndEvent(SlotRt rt)
        {
            if (rt.type >= 0)
            {
                var root = rt.rig.machines[rt.type].root;
                root.localScale = rt.rootScale;
                root.localPosition = rt.rootPosition;
                SquashVariant(rt, 1f);
                if (rt.evPendingVariant >= 0)
                {
                    ShowVariant(rt, rt.evPendingVariant);
                }
            }

            if (rt.hidden)
            {
                SetHidden(rt, false);
            }

            if (rt.rig.locked != null)
            {
                rt.rig.locked.transform.localScale = Vector3.one;
            }

            if (rt.rig.ring != null)
            {
                rt.rig.ring.transform.localScale = Vector3.zero;
            }

            rt.evKind = -1;
            rt.evPendingVariant = -1;
            rt.dirty = true;
        }

        private void Event(SlotRt rt)
        {
            if (rt.evKind < 0)
            {
                return;
            }

            var def = EventDef(rt.evKind);
            var t = time - rt.evStart;
            if (t < 0f)
            {
                return;
            }

            var p = Mathf.Clamp01(t / def.seconds);
            var root = rt.type >= 0 ? rt.rig.machines[rt.type].root : rt.rig.anchor;
            switch (rt.evKind)
            {
                case EvUpgrade:
                    root.localScale = rt.rootScale * (1f + (def.scalePeak - 1f) * Mathf.Sin(Mathf.PI * p));
                    Ring(rt, Mathf.Clamp01(t / def.ringSeconds), false);
                    break;
                case EvStage:
                case EvPrestige:
                    if (p < 0.3f)
                    {
                        SquashVariant(rt, 1f - 0.85f * (p / 0.3f));
                    }
                    else
                    {
                        if (rt.evPendingVariant >= 0)
                        {
                            SquashVariant(rt, 1f);
                            ShowVariant(rt, rt.evPendingVariant);
                            rt.evPendingVariant = -1;
                            if (def.dust)
                            {
                                Dust(root.position, 4);
                            }
                        }

                        var q = (p - 0.3f) / 0.7f;
                        var back = 1f + 2.2f * Mathf.Pow(q - 1f, 3f) + 1.2f * Mathf.Pow(q - 1f, 2f);
                        SquashVariant(rt, Mathf.Lerp(0.15f, 1f, back));
                    }

                    Ring(rt, Mathf.Clamp01(t / def.ringSeconds), rt.evKind == EvPrestige);
                    break;
                case EvConstruct:
                    if (rt.hidden && p > 0.05f)
                    {
                        SetHidden(rt, false);
                    }

                    if (rt.type >= 0)
                    {
                        var rise = Mathf.Clamp01((p - 0.1f) / 0.6f);
                        rise = 1f - (1f - rise) * (1f - rise);
                        root.localPosition = rt.rootPosition - Vector3.up * (1.6f * (1f - rise));
                    }

                    if (p >= 0.7f && rt.evPendingVariant != -2)
                    {
                        rt.evPendingVariant = -2;
                        Dust(rt.rig.anchor.position, 6);
                    }

                    break;
                case EvUnlock:
                    if (rt.rig.locked != null)
                    {
                        var roll = Mathf.Clamp01(p / 0.65f);
                        rt.rig.locked.transform.localScale = new Vector3(1f - roll * roll, 1f, 1f);
                    }

                    break;
            }

            if (p >= 1f)
            {
                if (rt.evPendingVariant == -2)
                {
                    rt.evPendingVariant = -1;
                }

                EndEvent(rt);
            }
        }

        private void SquashVariant(SlotRt rt, float s)
        {
            if (rt.type < 0 || rt.variant < 0)
            {
                return;
            }

            var v = rt.rig.machines[rt.type].variants[rt.variant].go.transform;
            var scale = Vector3.one;
            scale[rt.upAxis] = s;
            v.localScale = scale;
        }

        private void Ring(SlotRt rt, float p, bool prestige)
        {
            var ring = rt.rig.ring;
            if (ring == null)
            {
                return;
            }

            if (p >= 1f)
            {
                ring.transform.localScale = Vector3.zero;
                return;
            }

            var rise = 1f - (1f - p) * (1f - p);
            ring.transform.localPosition = ring.restPosition + Vector3.up * (2.4f * rise);
            ring.transform.localScale = Vector3.one * (prestige ? 1.15f + 0.25f * p : 1.05f);
            var step = StepOf((prestige ? 1f : 0.9f) * (1f - p));
            ring.renderers[0].sharedMaterial = MaterialFor(0, prestige ? 3 : era, step);
        }

        private void SetHidden(SlotRt rt, bool hidden)
        {
            rt.hidden = hidden;
            if (rt.type >= 0)
            {
                rt.rig.machines[rt.type].root.gameObject.SetActive(!hidden);
            }

            if (rt.rig.free != null)
            {
                rt.rig.free.SetActive(hidden);
            }

            if (rt.rig.cue != null)
            {
                rt.rig.cue.enabled = !hidden && rt.rig.cue.sprite != null;
            }
        }

        // ------------------------------------------------------------------ frame

        /// <summary>Advances by dt seconds and writes the poses. Allocation-free; in Off only dirty slots are posed (once).</summary>
        public void Step(float dt)
        {
            var pr = Probe;
            fineProbe = pr != null && pr.Level >= 2 ? pr : null;
            time += dt;
            LastPoseWrites = 0;
            LastPosedSlots = 0;
            LastEventSlots = 0;
            LastMaterialSwaps = 0;
            var still = !mode.machineMotion && !mode.machineGlowPulse && !mode.stateBlend;
            for (var i = 0; i < slots.Length; i++)
            {
                var rt = slots[i];
                var s0 = pr != null ? System.Diagnostics.Stopwatch.GetTimestamp() : 0L;
                if (rt.evKind >= 0)
                {
                    LastEventSlots++;
                }

                Event(rt);
                var pose = rt.type >= 0 && rt.variant >= 0 && !(still && !rt.dirty && rt.evKind < 0);
                if (pose)
                {
                    Advance(rt, dt);
                }

                var s1 = pr != null ? System.Diagnostics.Stopwatch.GetTimestamp() : 0L;
                if (pose)
                {
                    Pose(rt, rt.channels[rt.type][rt.variant]);
                    rt.dirty = false;
                    LastPosedSlots++;
                }

                if (pr != null)
                {
                    pr.Acc1 += s1 - s0;
                    pr.Acc2 += System.Diagnostics.Stopwatch.GetTimestamp() - s1;
                }
            }

            for (var i = 0; i < envs.Count; i++)
            {
                var rt = envs[i];
                if (!mode.environment && !rt.dirty)
                {
                    continue;
                }

                var e0 = pr != null ? System.Diagnostics.Stopwatch.GetTimestamp() : 0L;
                rt.u = mode.environment ? Mathf.Repeat(time / rt.cycle, 1f) : 0f;
                Pose(rt, rt.channels[0][0]);
                rt.dirty = false;
                if (pr != null)
                {
                    pr.Acc2 += System.Diagnostics.Stopwatch.GetTimestamp() - e0;
                }
            }

            Puffs(dt);
            if (pr != null)
            {
                pr.Acc2 -= pr.Acc3;   // Acc2 collected whole Pose calls; the transform writes (level 2) are reported apart
            }
        }

        private void Advance(SlotRt rt, float dt)
        {
            var s = doc.states[rt.state];
            if (s.cycle == "run" && mode.machineMotion)
            {
                rt.u = Mathf.Repeat(rt.u + dt * mode.cycleSpeed / rt.cycle, 1f);
            }

            if (rt.blend < 1f)
            {
                rt.blend = mode.stateBlend ? Mathf.Min(1f, rt.blend + dt / 0.45f) : 1f;
            }

            var f = rt.blend * rt.blend * (3f - 2f * rt.blend);
            rt.lamp = rt.lampFrom + (rt.lampTarget - rt.lampFrom) * f;
        }

        private float PoseU(SlotRt rt, Ch ch)
        {
            if (ch.environment)
            {
                return rt.u;
            }

            var s = doc.states[rt.state];
            var moves = AnimChannels.IsTransform(ch.kind) ? mode.machineMotion : mode.machineGlowPulse;
            if (s.cycle == "run")
            {
                return moves ? Mathf.Repeat(rt.u + rt.offset, 1f) : PoseAt(rt.family, "work");
            }

            return PoseAt(rt.family, s.pose);
        }

        private static float PoseAt(AnimFamily family, string id)
        {
            if (family?.poses == null)
            {
                return 0f;
            }

            for (var i = 0; i < family.poses.Length; i++)
            {
                if (family.poses[i].id == id)
                {
                    return family.poses[i].at;
                }
            }

            return 0f;
        }

        private void Pose(SlotRt rt, Ch[] channels)
        {
            for (var c = 0; c < channels.Length; c++)
            {
                if (channels[c].part != null)
                {
                    channels[c].part.scaledThisFrame = false;
                }
            }

            var f = rt.blend * rt.blend * (3f - 2f * rt.blend);
            var bodyLevel = -1f;
            for (var c = 0; c < channels.Length; c++)
            {
                var ch = channels[c];
                var target = AnimChannels.Weight(ch.keys, PoseU(rt, ch), ch.ease);
                var w = ch.environment || rt.blend >= 1f ? target : ch.from + (target - ch.from) * f;
                ch.last = w;
                if (ch.body)
                {
                    bodyLevel = Mathf.LerpUnclamped(ch.a.x, ch.b.x, w);
                    continue;
                }

                if (fineProbe != null)
                {
                    var w0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    Apply(ch, w);
                    fineProbe.Acc3 += System.Diagnostics.Stopwatch.GetTimestamp() - w0;
                }
                else
                {
                    Apply(ch, w);
                }
            }

            if (rt.type >= 0)
            {
                if (fineProbe != null)
                {
                    var b0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    Body(rt, (bodyLevel < 0f ? 1f : bodyLevel) * rt.lamp);
                    fineProbe.Acc4 += System.Diagnostics.Stopwatch.GetTimestamp() - b0;
                }
                else
                {
                    Body(rt, (bodyLevel < 0f ? 1f : bodyLevel) * rt.lamp);
                }
            }
        }

        private void Apply(Ch ch, float w)
        {
            var p = ch.part;
            LastPoseWrites++;
            switch (ch.kind)
            {
                case AnimChannels.Position:
                    p.transform.localPosition = p.restPosition + p.BlenderDelta(Vector3.LerpUnclamped(ch.a, ch.b, w));
                    break;
                case AnimChannels.Scale:
                    p.scaleThisFrame = Vector3.Scale(p.restScale, D2AnimPart.BlenderScale(Vector3.LerpUnclamped(ch.a, ch.b, w)));
                    p.scaledThisFrame = true;
                    p.transform.localScale = p.scaleThisFrame;
                    break;
                case AnimChannels.Visible:
                    p.transform.localScale = w > 0.5f ? (p.scaledThisFrame ? p.scaleThisFrame : p.restScale) : Vector3.zero;
                    break;
                case AnimChannels.Travel:
                    p.transform.localPosition = p.restPosition + p.offset + p.vector * Mathf.LerpUnclamped(ch.a.x, ch.b.x, w);
                    break;
                case AnimChannels.Plunge:
                    p.transform.localPosition = p.restPosition + p.offset * Mathf.LerpUnclamped(ch.a.x, ch.b.x, w);
                    break;
                case AnimChannels.Spin:
                case AnimChannels.Swing:
                    p.transform.localRotation = Quaternion.AngleAxis(Mathf.LerpUnclamped(ch.a.x, ch.b.x, w), p.vector) * p.restRotation;
                    break;
                case AnimChannels.Emissive:
                    PropEmissive(ch, Mathf.LerpUnclamped(ch.a.x, ch.b.x, w));
                    break;
            }
        }

        private void PropEmissive(Ch ch, float level)
        {
            var p = ch.part;
            if (p.isSprite)
            {
                if (Mathf.Abs(level - p.lastEmissive) < 0.01f)
                {
                    return;
                }

                p.lastEmissive = level;
                for (var i = 0; i < p.renderers.Length; i++)
                {
                    var sr = (SpriteRenderer)p.renderers[i];
                    var col = sr.color;
                    col.a = Mathf.Clamp01(level);
                    sr.color = col;
                }

                return;
            }

            var step = StepOf(level);
            if (step == ch.lastStep)
            {
                return;
            }

            ch.lastStep = step;
            LastMaterialSwaps++;
            var m0 = fineProbe != null ? System.Diagnostics.Stopwatch.GetTimestamp() : 0L;
            var mat = MaterialFor(0, era, step);
            for (var i = 0; i < p.renderers.Length; i++)
            {
                p.renderers[i].sharedMaterial = mat;
            }

            if (fineProbe != null)
            {
                fineProbe.Acc4 += System.Diagnostics.Stopwatch.GetTimestamp() - m0;
            }
        }

        private void Body(SlotRt rt, float level)
        {
            var step = StepOf(level);
            if (step == rt.bodyStep && rt.bodyEra == era)
            {
                return;
            }

            rt.bodyStep = step;
            rt.bodyEra = era;
            LastMaterialSwaps++;
            var m = rt.rig.machines[rt.type];
            var mat = MaterialFor(m.set, era, step);
            var bodies = m.variants[rt.variant].bodies;
            for (var i = 0; i < bodies.Length; i++)
            {
                bodies[i].sharedMaterial = mat;
            }

            var plinthMat = MaterialFor(m.set, era, EmissiveSteps.Length - 1);
            for (var p = 0; p < m.plinths.Length; p++)
            {
                var r = m.plinths[p].GetComponent<Renderer>();
                if (r != null && r.sharedMaterial != plinthMat)
                {
                    r.sharedMaterial = plinthMat;
                }
            }
        }

        // ------------------------------------------------------------------ dust

        private void Dust(Vector3 at, int count)
        {
            if (!mode.effects)
            {
                return;
            }

            for (var n = 0; n < count; n++)
            {
                for (var i = 0; i < puffs.Length; i++)
                {
                    if (puffs[i].enabled)
                    {
                        continue;
                    }

                    var a = (n + 0.5f) / count * Mathf.PI * 2f;
                    puffs[i].enabled = true;
                    puffs[i].transform.position = at + new Vector3(Mathf.Cos(a) * 1.1f, 0.3f, Mathf.Sin(a) * 1.1f);
                    puffVelocity[i] = new Vector3(Mathf.Cos(a) * 0.7f, 0.6f, Mathf.Sin(a) * 0.7f);
                    puffAge[i] = 0f;
                    puffLife[i] = 0.9f;
                    break;
                }
            }
        }

        private void Puffs(float dt)
        {
            for (var i = 0; i < puffs.Length; i++)
            {
                var sr = puffs[i];
                if (!sr.enabled)
                {
                    continue;
                }

                puffAge[i] += dt;
                var p = puffAge[i] / puffLife[i];
                if (p >= 1f)
                {
                    sr.enabled = false;
                    continue;
                }

                sr.transform.position += puffVelocity[i] * dt;
                sr.transform.localScale = Vector3.one * (0.7f + 1.0f * p);
                var col = sr.color;
                col.a = 0.75f * (1f - p);
                sr.color = col;
            }
        }

        // ------------------------------------------------------------------ read-back for tests and the view

        public int ShownType(int slotIndex) => slots[slotIndex].type;

        public int ShownVariant(int slotIndex) => slots[slotIndex].variant;

        public int ShownState(int slotIndex) => slots[slotIndex].state;

        public string StateId(int stateIndex) => doc.states[stateIndex].id;

        public bool IsHidden(int slotIndex) => slots[slotIndex].hidden;

        public bool EventRunning(int slotIndex) => slots[slotIndex].evKind >= 0;

        public float CycleU(int slotIndex) => slots[slotIndex].u;
    }
}
