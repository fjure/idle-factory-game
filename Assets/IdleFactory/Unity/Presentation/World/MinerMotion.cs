using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// The moving-part beat of the Miner of look C (brief C section 10: feed down, a short dwell, retract; a slow bite and a fast release), continuous on the shared presentation clock. It is the continuous
    /// form of the Direction B overlay table (<c>carriage_s</c> of <c>art-source/f007/prototype/B/miner/miner_render.py</c>: 14 frames at 8 fps, frame 0 the lowered pose): at every whole frame the carriage
    /// position equals B's. The carriage is described by its place on the feed rail, s from <see cref="SMin"/> (retracted, towards the mast) to <see cref="SMax"/> (lowered at the vein, the pose of frame 0
    /// that reduced motion shows). The drill bit turns 180 degrees per loop (a cross bit repeats every 90 degrees, so the loop closes). Pure maths; no allocation.
    /// </summary>
    public static class MinerMotion
    {
        public const int Frames = 14;
        public const float FramesPerSecond = 8f;

        /// <summary>
        /// The loop length in milliseconds. T626 played 14 frames at 8 fps (1750 ms); R1 (T655) slows it by <see cref="MeshMotion.PaceFactor"/> (1.4) to 2450 ms, the pace the owner asked for ("somewhat slower"). The frame
        /// shape is unchanged: the carriage still equals B's table at every whole frame, only the frame rate is 5.71 per second.
        /// </summary>
        public const long LoopMilliseconds = 2450;

        /// <summary>The carriage place on the rail at the retracted and the lowered pose; the manifest <c>rail</c> block of the mesh asset carries the same numbers.</summary>
        public const float SMin = 0.52f;

        public const float SMax = 1f;

        /// <summary>The loop position in frames, 0 up to but not including <see cref="Frames"/>.</summary>
        public static float FramePosition(long milliseconds)
        {
            var phase = (float)(((milliseconds % LoopMilliseconds) + LoopMilliseconds) % LoopMilliseconds) / LoopMilliseconds;
            return phase * Frames;
        }

        /// <summary>The carriage place on the rail at a frame position: dwell to frame 1, a fast smoothstep retract to frame 6, a slow linear feed to frame 13, dwell to the loop end.</summary>
        public static float CarriageS(float framePosition)
        {
            var f = Mathf.Repeat(framePosition, Frames);
            if (f < 1f)
            {
                return SMax;
            }

            if (f < 6f)
            {
                var t = (f - 1f) / 5f;
                return SMax - (SMax - SMin) * (t * t * (3f - 2f * t));
            }

            if (f < 13f)
            {
                return SMin + (SMax - SMin) * ((f - 6f) / 7f);
            }

            return SMax;
        }

        /// <summary>The bit spin in degrees at a frame position (180 degrees per loop).</summary>
        public static float SpinDegrees(float framePosition) => 180f * Mathf.Repeat(framePosition, Frames) / Frames;

        /// <summary>The pose at a presentation time. Reduced motion is frame 0 at every time (rule 10): the carriage lowered at the vein, the bit still.</summary>
        public static void Pose(long milliseconds, bool reducedMotion, out float carriageS, out float spinDegrees)
        {
            var f = reducedMotion ? 0f : FramePosition(milliseconds);
            carriageS = CarriageS(f);
            spinDegrees = SpinDegrees(f);
        }
    }
}
