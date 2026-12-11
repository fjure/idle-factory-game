using System;
using UnityEngine;

namespace IdleFactory.Unity.Presentation.Look
{
    /// <summary>The motion of the moving parts of a C machine (T627). <see cref="None"/> is a static machine (the Depot); every other profile has its own beat.</summary>
    public enum MeshMotionProfile
    {
        None = 0,
        Miner = 1,
        Smelter = 2,
        Press = 3,
        Assembler = 4,
    }

    /// <summary>
    /// What a mesh machine of look C is (T627, replaces the Miner-only contract of T626): its content key, its machine id, its motion and the nodes its prefab must carry. The profile binds one prefab to
    /// each key (<see cref="LookProfile.MeshPrefabFor"/>); <see cref="MeshMachineView"/> asks the spec which nodes it needs and which beat drives them.
    /// </summary>
    public sealed class MeshMachineSpec
    {
        public MeshMachineSpec(string key, string machineId, string label, MeshMotionProfile motion, Color? emissiveTint = null)
        {
            EmissiveTint = emissiveTint;
            Key = key;
            MachineId = machineId;
            Label = label;
            Motion = motion;
        }

        public string Key { get; }

        /// <summary>The emissive colour of the lenses of this machine when it differs from the shared toon material (the Smelter glows a deeper orange so that its mouth reads hot, not pale yellow); null keeps the material's.</summary>
        public Color? EmissiveTint { get; }

        public string MachineId { get; }

        public string Label { get; }

        public MeshMotionProfile Motion { get; }

        public bool HasRig => Motion != MeshMotionProfile.None;

        /// <summary>The names a prefab of this machine must carry once each; a missing one fails closed in the view.</summary>
        public string[] RequiredNodes
        {
            get
            {
                switch (Motion)
                {
                    case MeshMotionProfile.None:
                        return new[] { MeshMachineView.BodyName, MeshMachineView.LampName };
                    case MeshMotionProfile.Miner:
                        return new[] { MeshMachineView.BodyName, MeshMachineView.CarriageName, MeshMachineView.SpinnerName, MeshMachineView.RailStartName, MeshMachineView.RailEndName, MeshMachineView.SpinnerPivotName, MeshMachineView.LampName };
                    default:
                        return new[] { MeshMachineView.BodyName, MeshMachineView.CarriageName, MeshMachineView.SpinnerName, MeshMachineView.RailStartName, MeshMachineView.RailEndName, MeshMachineView.SpinnerPivotName, MeshMachineView.SpinnerAxisName, MeshMachineView.LampName };
                }
            }
        }
    }

    /// <summary>The ten mesh machines of look C and their specs: the Miner (stage 0, stage 1, finish tier 1), Smelter, Press, Assembler and the Depot in its four fill states.</summary>
    public static class MeshMachineCatalog
    {
        public const string MinerKey = "F003-MACHINE-MINER";
        public const string MinerS1Key = "F007-C-MACHINE-MINER-S1";
        public const string MinerT1Key = "F007-C-MACHINE-MINER-T1";
        public const string SmelterKey = "F003-MACHINE-SMELTER";
        public const string PressKey = "F003-MACHINE-PRESS";
        public const string AssemblerKey = "F003-MACHINE-ASSEMBLER";
        public const string DepotEmptyKey = "F007-C-DEPOT-EMPTY";
        public const string DepotLowKey = "F007-C-DEPOT-LOW";
        public const string DepotHighKey = "F007-C-DEPOT-HIGH";
        public const string DepotFullKey = "F007-C-DEPOT-FULL";

        private static readonly MeshMachineSpec[] Specs =
        {
            new MeshMachineSpec(MinerKey, "miner", "Miner", MeshMotionProfile.Miner),
            new MeshMachineSpec(MinerS1Key, "miner-s1", "Miner stage 1", MeshMotionProfile.Miner),
            new MeshMachineSpec(MinerT1Key, "miner-t1", "Miner tier 1", MeshMotionProfile.Miner),
            new MeshMachineSpec(SmelterKey, "smelter", "Smelter", MeshMotionProfile.Smelter, new Color(1f, 0.36f, 0.04f, 1f)),
            new MeshMachineSpec(PressKey, "press", "Press", MeshMotionProfile.Press),
            new MeshMachineSpec(AssemblerKey, "assembler", "Assembler", MeshMotionProfile.Assembler),
            new MeshMachineSpec(DepotEmptyKey, "depot-empty", "Depot EMPTY", MeshMotionProfile.None),
            new MeshMachineSpec(DepotLowKey, "depot-low", "Depot LOW", MeshMotionProfile.None),
            new MeshMachineSpec(DepotHighKey, "depot-high", "Depot HIGH", MeshMotionProfile.None),
            new MeshMachineSpec(DepotFullKey, "depot-full", "Depot FULL", MeshMotionProfile.None),
        };

        public static int Count => Specs.Length;

        public static MeshMachineSpec At(int index) => Specs[index];

        /// <summary>The keys a profile that binds meshes must cover (rule 3: a missing key is an error, never another machine's mesh).</summary>
        public static string[] AllKeys()
        {
            var keys = new string[Specs.Length];
            for (var i = 0; i < keys.Length; i++)
            {
                keys[i] = Specs[i].Key;
            }

            return keys;
        }

        /// <summary>The spec of a key, or null for a key that is not a mesh machine.</summary>
        public static MeshMachineSpec For(string key)
        {
            for (var i = 0; i < Specs.Length; i++)
            {
                if (string.Equals(Specs[i].Key, key, StringComparison.Ordinal))
                {
                    return Specs[i];
                }
            }

            return null;
        }

        public static MeshMachineSpec Miner => Specs[0];

        /// <summary>The next machine of the cycle (wraps), for the showcase.</summary>
        public static MeshMachineSpec Next(string key)
        {
            for (var i = 0; i < Specs.Length; i++)
            {
                if (string.Equals(Specs[i].Key, key, StringComparison.Ordinal))
                {
                    return Specs[(i + 1) % Specs.Length];
                }
            }

            return Specs[0];
        }
    }

    /// <summary>
    /// The beats of the moving parts of the C machines (brief C section 10), continuous on the shared presentation clock (the same clock as every other look). Each profile has its own loop length, its carriage place
    /// on its rail (<c>s</c>, 0 at <c>RailStart</c> and 1 at <c>RailEnd</c>) and its spin; the rest pose (<c>sRest</c>, spin 0) is the exported pose, frame 0, which reduced motion and every machine that is not running
    /// hold (checkpoint-2 finding 2). The numbers equal the <c>motion</c> block of the machine manifests (a test compares them). Pure maths; no allocation.
    /// </summary>
    public static class MeshMotion
    {
        public const int Frames = 14;

        /// <summary>
        /// R1 (T655): the Art Director's pace note. The owner asked for the machine animation to be "somewhat slower"; every loop is 1.4 times as long as the T626 and T627 loops (Miner 1750 to 2450 ms, Smelter 2000 to 2800,
        /// Press 1500 to 2100, Assembler 2400 to 3360). The beats inside a loop keep their frame shape, so a slower loop is a slower, not a different, motion. The loop stays a pure function of the shared presentation clock
        /// (FR-031); reduced motion and a stopped machine still hold frame 0 (FR-030).
        /// </summary>
        public const float PaceFactor = 1.4f;

        public static long LoopMilliseconds(MeshMotionProfile profile)
        {
            switch (profile)
            {
                case MeshMotionProfile.Miner: return MinerMotion.LoopMilliseconds;
                case MeshMotionProfile.Smelter: return 2800;
                case MeshMotionProfile.Press: return 2100;
                case MeshMotionProfile.Assembler: return 3360;
                default: return 1000;
            }
        }

        /// <summary>The carriage place of the rest pose (frame 0).</summary>
        public static float RestS(MeshMotionProfile profile)
        {
            switch (profile)
            {
                case MeshMotionProfile.Miner: return MinerMotion.SMax;
                case MeshMotionProfile.Smelter: return 0.4f;
                default: return 0f;
            }
        }

        public static float SMin(MeshMotionProfile profile) => profile == MeshMotionProfile.Miner ? MinerMotion.SMin : 0f;

        public static float SMax(MeshMotionProfile profile) => 1f;

        /// <summary>The symmetry of the turning part in degrees (a vent cap of three bars repeats every 60, a four-spoke wheel or a four-fixture turntable every 90).</summary>
        public static float SpinPeriodDegrees(MeshMotionProfile profile)
        {
            switch (profile)
            {
                case MeshMotionProfile.Smelter: return 60f;
                case MeshMotionProfile.Miner: return 90f;
                case MeshMotionProfile.Press: return 90f;
                case MeshMotionProfile.Assembler: return 90f;
                default: return 0f;
            }
        }

        /// <summary>True when the turning part rides on the carriage (the Miner's bit); the others turn in place.</summary>
        public static bool SpinRidesCarriage(MeshMotionProfile profile) => profile == MeshMotionProfile.Miner;

        public static float FramePosition(MeshMotionProfile profile, long milliseconds)
        {
            var loop = LoopMilliseconds(profile);
            return (float)(((milliseconds % loop) + loop) % loop) / loop * Frames;
        }

        private static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>The carriage place at a frame position of a profile.</summary>
        public static float CarriageS(MeshMotionProfile profile, float framePosition)
        {
            var f = Mathf.Repeat(framePosition, Frames);
            switch (profile)
            {
                case MeshMotionProfile.Miner:
                    return MinerMotion.CarriageS(f);
                case MeshMotionProfile.Smelter:
                    // rest 0.4, open to 1.0 (frames 1 to 3), hold, close to 0.0 (7 to 10), hold closed, back to the rest 0.4 (11.5 to 14)
                    if (f < 1f) return 0.4f;
                    if (f < 3f) return Mathf.Lerp(0.4f, 1f, Smooth((f - 1f) / 2f));
                    if (f < 7f) return 1f;
                    if (f < 10f) return Mathf.Lerp(1f, 0f, Smooth((f - 7f) / 3f));
                    if (f < 11.5f) return 0f;
                    return Mathf.Lerp(0f, 0.4f, Smooth((f - 11.5f) / 2.5f));
                case MeshMotionProfile.Press:
                    // up (rest) to frame 3, a fast stamp down to 5 (ease in), dwell to 6, a slow retract to 12, up
                    if (f < 3f) return 0f;
                    if (f < 5f) { var t = (f - 3f) / 2f; return t * t; }
                    if (f < 6f) return 1f;
                    if (f < 12f) return 1f - Smooth((f - 6f) / 6f);
                    return 0f;
                case MeshMotionProfile.Assembler:
                    // pick end (rest) to frame 2, travel to the place end by 6, dwell to 8, return by 12, rest
                    if (f < 2f) return 0f;
                    if (f < 6f) return Smooth((f - 2f) / 4f);
                    if (f < 8f) return 1f;
                    if (f < 12f) return 1f - Smooth((f - 8f) / 4f);
                    return 0f;
                default:
                    return 0f;
            }
        }

        /// <summary>The spin of the turning part in degrees at a frame position (one fixed number of degrees per loop).</summary>
        public static float SpinDegrees(MeshMotionProfile profile, float framePosition)
        {
            var f = Mathf.Repeat(framePosition, Frames);
            switch (profile)
            {
                case MeshMotionProfile.Miner: return MinerMotion.SpinDegrees(f);
                case MeshMotionProfile.Smelter: return 180f * f / Frames;
                case MeshMotionProfile.Press: return 360f * f / Frames;
                case MeshMotionProfile.Assembler: return 180f * f / Frames;
                default: return 0f;
            }
        }

        /// <summary>
        /// The pose at a presentation time. Reduced motion and a machine that is not running are frame 0 at every time: the carriage at its rest place, the turning part still. A static machine has no motion.
        /// </summary>
        public static void Pose(MeshMotionProfile profile, long milliseconds, bool reducedMotion, bool running, out float carriageS, out float spinDegrees)
        {
            var f = reducedMotion || !running || profile == MeshMotionProfile.None ? 0f : FramePosition(profile, milliseconds);
            carriageS = profile == MeshMotionProfile.None ? 0f : CarriageS(profile, f);
            spinDegrees = SpinDegrees(profile, f);
        }
    }
}
