using System;
using System.Collections.Generic;
using System.Globalization;
using IdleFactory.Unity.Content;
using UnityEngine;

namespace IdleFactory.DevTools.SpikeD2.Anim
{
    // F007 D2 animation study (STUDY ONLY, A06 prototype): the data-driven animation definition read from d2-animation-study.json.
    // JsonUtility DTOs (arrays and float arrays only, no dictionaries), a validator that reports ContentDiagnostic entries like the gameplay content
    // validators, and the small maths the runtime shares with the editor captures. Nothing here touches simulation state: the driver receives a
    // presented state per bay and only poses transforms and emissive levels.

    [Serializable]
    public sealed class AnimDocument
    {
        public int schemaVersion;
        public string id;
        public AnimMotionMode[] motionModes;
        public AnimStateBinding[] states;
        public AnimFamily[] families;
        public AnimFamily[] environment;
        public AnimEventDef[] events;
        public AnimLimits limits;
    }

    /// <summary>One motion mode (A07): which channel classes move. Off is the SC-010 still frame.</summary>
    [Serializable]
    public sealed class AnimMotionMode
    {
        public string id;                 // full | reduced | off
        public bool machineMotion;        // transform channels of class "machine"
        public bool machineGlowPulse;     // emissive channels of class "machine" (otherwise held at the pose value)
        public bool environment;          // every channel of class "environment"
        public bool effects;              // upgrade / stage / prestige / construction / unlock motion
        public bool stateBlend;           // ease between state poses (otherwise an instant switch)
        public float cycleSpeed = 1f;     // multiplier on every machine cycle (reduced may slow the factory down)
    }

    /// <summary>One presented machine state and what it shows (A03). The state comes from the simulation; the binding only selects a pose.</summary>
    [Serializable]
    public sealed class AnimStateBinding
    {
        public string id;                 // running | idle | blocked | missingInput | storageFull | disabled
        public string gameState;          // the existing MachineVisualState it presents (documentation, checked by the validator)
        public string cycle;              // run | hold
        public string pose;               // hold: the family pose id
        public float lamp;                // body emissive (work lamps, glow) 0..1
        public string cue;                // indicator sprite key or "" (the existing badge precedence picks it)
    }

    [Serializable]
    public sealed class AnimFamily
    {
        public string id;
        public float cycleSeconds;
        public string channelClass = "machine";
        public float[] plate;             // environment only: the anchor on the plate, pixels (x, y) of the 1080 x 2400 portrait plate
        public AnimPhase[] phases;
        public AnimPose[] poses;
        public AnimProp[] props;
        public AnimTrack[] tracks;
    }

    [Serializable]
    public sealed class AnimPhase
    {
        public string id;
        public float from;
        public float to;
    }

    [Serializable]
    public sealed class AnimPose
    {
        public string id;
        public float at;                  // cycle position 0..1
    }

    /// <summary>A study part that the D2 mesh does not have yet (workpiece, ore bucket, molten stream, pallet). Production models these as mover nodes.</summary>
    [Serializable]
    public sealed class AnimProp
    {
        public string id;
        public string shape = "box";      // box | ring | disc | puff
        public float[] size;              // Blender metres (x, y, z); puff: diameter
        public string swatch;             // D2 palette key (spike atlas cell)
        public float[] anchors;           // (stage, x, y, z) quadruples in Blender machine coordinates; environment: one (0, x, y, z) offset
        public string parent;             // "" or a mover id (Swing0, Swing1, Carriage, Spinner): the prop rides that part
        public float emissive;            // rest emissive intensity
    }

    [Serializable]
    public sealed class AnimTrack
    {
        public string target;             // a prop id, a mover id (Carriage, Spinner, Swing0, Swing1) or "body"
        public string channel;            // position | scale | emissive | visible | travel | plunge | spin | swing
        public float[] a;                 // value at weight 0 (vector: 3 floats, scalar: 1)
        public float[] b;                 // value at weight 1
        public float[] keys;              // (cycle position, weight) pairs, ascending, 0..1
        public string ease = "smooth";    // linear | smooth | in | out | step
    }

    [Serializable]
    public sealed class AnimEventDef
    {
        public string id;                 // upgrade | stage | prestige | construct | unlock
        public float seconds;
        public float scalePeak = 1f;
        public float staggerSeconds;
        public float coalesceSeconds;
        public float ringSeconds;
        public bool dust;
    }

    [Serializable]
    public sealed class AnimLimits
    {
        public float maxUpgradeSeconds = 0.5f;
        public float maxStageSeconds = 1.2f;
        public float maxPrestigeSeconds = 2.0f;
        public float maxFlashHz = 3f;
        public float minCycleSeconds = 1.5f;
    }

    public static class AnimChannels
    {
        public const int Position = 0, Scale = 1, Emissive = 2, Visible = 3, Travel = 4, Plunge = 5, Spin = 6, Swing = 7;

        public static readonly string[] Names = { "position", "scale", "emissive", "visible", "travel", "plunge", "spin", "swing" };

        public static int Of(string name) => Array.IndexOf(Names, name);

        public static bool IsTransform(int channel) => channel != Emissive;

        public static bool IsMover(string target) => target == "Carriage" || target == "Spinner" || target == "Swing0" || target == "Swing1";

        public const int Linear = 0, Smooth = 1, In = 2, Out = 3, Step = 4;

        public static int EaseOf(string ease) => ease == "linear" ? Linear : ease == "in" ? In : ease == "out" ? Out : ease == "step" ? Step : Smooth;

        /// <summary>The weight of a key list at cycle position u (0..1): piecewise between keys with the track's ease. Allocation-free.</summary>
        public static float Weight(float[] keys, float u, int ease)
        {
            var n = keys.Length / 2;
            if (n == 0)
            {
                return 0f;
            }

            if (u <= keys[0])
            {
                return keys[1];
            }

            for (var i = 1; i < n; i++)
            {
                var t1 = keys[2 * i];
                if (u <= t1)
                {
                    var t0 = keys[2 * i - 2];
                    var w0 = keys[2 * i - 1];
                    var w1 = keys[2 * i + 1];
                    var f = t1 > t0 ? (u - t0) / (t1 - t0) : 1f;
                    switch (ease)
                    {
                        case Linear: break;
                        case In: f = f * f; break;
                        case Out: f = 1f - (1f - f) * (1f - f); break;
                        case Step: f = f < 1f ? 0f : 1f; break;
                        default: f = f * f * (3f - 2f * f); break;
                    }

                    return w0 + (w1 - w0) * f;
                }
            }

            return keys[2 * n - 1];
        }

        /// <summary>Blender machine coordinates to the imported mesh's local space (FBX: x mirrored, z up, y mirrored), the mapping the spike's AxisMap found.</summary>
        public static Vector3 FromBlender(float x, float y, float z) => new Vector3(-x, z, -y);

        /// <summary>A deterministic phase offset per location (T695: hash of the slot id): a fixed spread of 0.37 cycle per slot, folded into 0..1.</summary>
        public static float PhaseOffset(int slot) => (slot * 0.37f + 0.11f * (slot / 3)) % 1f;
    }

    /// <summary>Validates an animation document with the gameplay content conventions: every finding is a ContentDiagnostic with a code, a JSON path and the entry id.</summary>
    public static class AnimValidator
    {
        public const string SourcePath = "d2-animation-study.json";

        public static readonly string[] StateIds = { "running", "idle", "blocked", "missingInput", "storageFull", "disabled" };
        public static readonly string[] GameStates = { "Running", "Paused", "Waiting", "MissingInput", "StorageFull", "Inactive" };
        public static readonly string[] ModeIds = { "full", "reduced", "off" };
        public static readonly string[] EventIds = { "upgrade", "stage", "prestige", "construct", "unlock" };

        public static List<ContentDiagnostic> Validate(AnimDocument doc, ICollection<string> swatches)
        {
            var d = new List<ContentDiagnostic>();
            void Add(string code, string path, string entry, string message) => d.Add(new ContentDiagnostic(code, path, entry, null, null, message));

            if (doc == null)
            {
                Add("ANIM_PARSE", "$", null, "the document did not parse");
                return d;
            }

            if (doc.schemaVersion != 1)
            {
                Add("ANIM_SCHEMA", "$.schemaVersion", doc.id, "schemaVersion must be 1");
            }

            var limits = doc.limits ?? new AnimLimits();
            foreach (var m in ModeIds)
            {
                if (doc.motionModes == null || Array.FindIndex(doc.motionModes, x => x.id == m) < 0)
                {
                    Add("ANIM_MODE_MISSING", "$.motionModes", m, "motion mode '" + m + "' is required (A07: Full, Reduced, Off)");
                }
            }

            var off = doc.motionModes == null ? null : Array.Find(doc.motionModes, x => x.id == "off");
            if (off != null && (off.machineMotion || off.machineGlowPulse || off.environment || off.effects || off.stateBlend))
            {
                Add("ANIM_OFF_MOVES", "$.motionModes[off]", "off", "Off must be a still frame (SC-010): no channel class may move");
            }

            var reduced = doc.motionModes == null ? null : Array.Find(doc.motionModes, x => x.id == "reduced");
            if (reduced != null && (reduced.environment || reduced.effects))
            {
                Add("ANIM_REDUCED_DECOR", "$.motionModes[reduced]", "reduced", "Reduced keeps only production motion: environment and effects must be off");
            }

            for (var i = 0; i < StateIds.Length; i++)
            {
                var s = doc.states == null ? null : Array.Find(doc.states, x => x.id == StateIds[i]);
                if (s == null)
                {
                    Add("ANIM_STATE_MISSING", "$.states", StateIds[i], "state binding '" + StateIds[i] + "' is required (A03)");
                    continue;
                }

                if (s.gameState != GameStates[i])
                {
                    Add("ANIM_STATE_SOURCE", "$.states[" + s.id + "].gameState", s.id, "must present the existing game state " + GameStates[i] + " (no new state, one precedence)");
                }

                if (s.cycle != "run" && s.cycle != "hold")
                {
                    Add("ANIM_STATE_CYCLE", "$.states[" + s.id + "].cycle", s.id, "cycle must be run or hold");
                }

                if ((s.cycle == "run") != (s.id == "running"))
                {
                    Add("ANIM_STATE_RUN", "$.states[" + s.id + "].cycle", s.id, "only the running state may run the production cycle (no production the simulation did not perform)");
                }

                if (s.lamp < 0f || s.lamp > 1f)
                {
                    Add("ANIM_RANGE", "$.states[" + s.id + "].lamp", s.id, "lamp must be 0..1");
                }
            }

            foreach (var group in new[] { ("families", doc.families), ("environment", doc.environment) })
            {
                if (group.Item2 == null)
                {
                    continue;
                }

                foreach (var f in group.Item2)
                {
                    ValidateFamily(f, "$." + group.Item1 + "[" + f.id + "]", group.Item1 == "families", doc, swatches, limits, Add);
                }
            }

            foreach (var e in EventIds)
            {
                var ev = doc.events == null ? null : Array.Find(doc.events, x => x.id == e);
                if (ev == null)
                {
                    Add("ANIM_EVENT_MISSING", "$.events", e, "event '" + e + "' is required (A04)");
                    continue;
                }

                var max = e == "upgrade" ? limits.maxUpgradeSeconds : e == "prestige" ? limits.maxPrestigeSeconds : limits.maxStageSeconds * 1.5f;
                if (e == "stage")
                {
                    max = limits.maxStageSeconds;
                }

                if (ev.seconds <= 0f || ev.seconds > max)
                {
                    Add("ANIM_EVENT_LENGTH", "$.events[" + e + "].seconds", e, "must be in (0, " + max.ToString(CultureInfo.InvariantCulture) + "] s: progression feedback never blocks play");
                }
            }

            var up = doc.events == null ? null : Array.Find(doc.events, x => x.id == "upgrade");
            if (up != null && up.coalesceSeconds <= 0f)
            {
                Add("ANIM_COALESCE", "$.events[upgrade].coalesceSeconds", "upgrade", "regular upgrades must coalesce (bulk purchases)");
            }

            return d;
        }

        private static void ValidateFamily(AnimFamily f, string path, bool machine, AnimDocument doc, ICollection<string> swatches, AnimLimits limits, Action<string, string, string, string> add)
        {
            if (f.cycleSeconds < limits.minCycleSeconds)
            {
                add("ANIM_CYCLE", path + ".cycleSeconds", f.id, "cycle must be at least " + limits.minCycleSeconds.ToString(CultureInfo.InvariantCulture) + " s (pace)");
            }

            if (machine)
            {
                var phases = f.phases ?? Array.Empty<AnimPhase>();
                var at = 0f;
                foreach (var p in phases)
                {
                    if (Mathf.Abs(p.from - at) > 1e-4f || p.to <= p.from)
                    {
                        add("ANIM_PHASES", path + ".phases[" + p.id + "]", f.id, "phases must cover 0..1 without gaps or overlaps");
                    }

                    at = p.to;
                }

                if (Mathf.Abs(at - 1f) > 1e-4f)
                {
                    add("ANIM_PHASES", path + ".phases", f.id, "phases must end at 1");
                }

                foreach (var s in doc.states ?? Array.Empty<AnimStateBinding>())
                {
                    if (s.cycle == "hold" && (f.poses == null || Array.FindIndex(f.poses, p => p.id == s.pose) < 0))
                    {
                        add("ANIM_POSE_MISSING", path + ".poses", f.id, "state '" + s.id + "' holds pose '" + s.pose + "', which the family does not define");
                    }
                }
            }

            var propIds = new HashSet<string>();
            foreach (var p in f.props ?? Array.Empty<AnimProp>())
            {
                if (!propIds.Add(p.id))
                {
                    add("ANIM_DUPLICATE", path + ".props[" + p.id + "]", f.id, "duplicate prop id");
                }

                if (p.shape != "puff" && swatches != null && !swatches.Contains(p.swatch))
                {
                    add("ANIM_SWATCH", path + ".props[" + p.id + "].swatch", f.id, "unknown swatch '" + p.swatch + "' (the atlas has no cell for it)");
                }

                if (p.anchors == null || p.anchors.Length == 0 || p.anchors.Length % 4 != 0)
                {
                    add("ANIM_ANCHOR", path + ".props[" + p.id + "].anchors", f.id, "anchors are (stage, x, y, z) quadruples");
                }
            }

            foreach (var t in f.tracks ?? Array.Empty<AnimTrack>())
            {
                var tp = path + ".tracks[" + t.target + "." + t.channel + "]";
                var ch = AnimChannels.Of(t.channel);
                if (ch < 0)
                {
                    add("ANIM_CHANNEL", tp, f.id, "unknown channel '" + t.channel + "'");
                    continue;
                }

                var mover = AnimChannels.IsMover(t.target);
                if (!mover && t.target != "body" && !propIds.Contains(t.target))
                {
                    add("ANIM_TARGET", tp, f.id, "unknown target '" + t.target + "'");
                }

                var vector = ch == AnimChannels.Position || ch == AnimChannels.Scale;
                var need = vector ? 3 : 1;
                if (t.a == null || t.b == null || t.a.Length != need || t.b.Length != need)
                {
                    add("ANIM_VALUES", tp, f.id, "a and b need " + need + " value(s)");
                }

                if (t.keys == null || t.keys.Length < 2 || t.keys.Length % 2 != 0)
                {
                    add("ANIM_KEYS", tp, f.id, "keys are (position, weight) pairs");
                    continue;
                }

                var last = -1f;
                var peaks = 0;
                for (var i = 0; i < t.keys.Length; i += 2)
                {
                    if (t.keys[i] < 0f || t.keys[i] > 1f || t.keys[i] < last)
                    {
                        add("ANIM_KEYS", tp, f.id, "key positions must be ascending within 0..1");
                        break;
                    }

                    last = t.keys[i];
                    if (i >= 2 && i + 2 < t.keys.Length && t.keys[i + 1] > t.keys[i - 1] && t.keys[i + 1] > t.keys[i + 3])
                    {
                        peaks++;
                    }
                }

                if (ch == AnimChannels.Emissive && f.cycleSeconds > 0f && Mathf.Max(1, peaks) / f.cycleSeconds > limits.maxFlashHz)
                {
                    add("ANIM_FLASH", tp, f.id, "emissive peaks exceed the flash limit of " + limits.maxFlashHz.ToString(CultureInfo.InvariantCulture) + " per second");
                }
            }
        }
    }
}
