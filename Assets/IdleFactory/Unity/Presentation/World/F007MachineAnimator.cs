using System;
using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// Moves the parts of one 3D machine and dims its lamps (FR-030, SC-010). Every machine has its own clock with a fixed offset, so machines of one type never move in step. A machine that stops slows down, holds its
    /// position and its glow goes out; when it runs again it continues from there. Reduced motion pins every part to its rest pose at once and keeps the glow as a plain on/off sign. Allocation-free per frame.
    /// </summary>
    public sealed class F007MachineAnimator : MonoBehaviour
    {
        public enum MoverKind : byte
        {
            Spin = 0,
            Swing = 1,
            PumpZ = 2
        }

        [Serializable]
        public struct MoverBinding
        {
            public Transform target;
            public MoverKind kind;
            public Vector3 localAxis;
            public float speed;
            public float amount;
            public float phase;
            public bool primary;
            [HideInInspector] public Quaternion restRotation;
            [HideInInspector] public Vector3 restScale;
            [HideInInspector] public Vector3 restLocalPosition;
        }

        /// <summary>How long a machine takes to reach full speed or to stand still.</summary>
        public const float EaseSeconds = 0.6f;

        // A longer gap between two frames (a paused app, a test that jumps) moves the machine on by this much at most while it eases.
        private const float LongestEaseStep = 0.1f;

        [SerializeField] private MoverBinding[] movers = Array.Empty<MoverBinding>();

        private bool initialized;
        private bool started;
        private double lastTime;
        private double clock;
        private float activity;

        public int MoverCount => movers != null ? movers.Length : 0;

        /// <summary>0 for a machine that stands still with its lamps out, 1 for one at full speed; between them while it starts or stops.</summary>
        public float Activity => activity;

        public void SetMovers(MoverBinding[] bindings)
        {
            movers = bindings ?? Array.Empty<MoverBinding>();
            initialized = false;
            CaptureRestPoses();
        }

        private void Awake()
        {
            CaptureRestPoses();
        }

        /// <summary>Starts this machine's clock at <paramref name="offsetSeconds"/> (a machine that a slot takes from the pool). The next <see cref="Advance"/> takes the running state without easing.</summary>
        public void Restart(float offsetSeconds)
        {
            clock = offsetSeconds;
            started = false;
        }

        /// <summary>Takes over the clock of the model this one replaces (a machine that reached its next build-out stage), so the upgrade shows no jump.</summary>
        public void ContinueFrom(F007MachineAnimator previous)
        {
            clock = previous.clock;
            activity = previous.activity;
            lastTime = previous.lastTime;
            started = previous.started;
        }

        public void CaptureRestPoses()
        {
            if (initialized || movers == null)
            {
                return;
            }

            for (var i = 0; i < movers.Length; i++)
            {
                var t = movers[i].target;
                if (t == null)
                {
                    continue;
                }

                movers[i].restRotation = t.localRotation;
                movers[i].restScale = t.localScale;
                movers[i].restLocalPosition = t.localPosition;
            }

            initialized = true;
        }

        /// <summary>Moves the machine to the shared presentation time <paramref name="timeSeconds"/>.</summary>
        public void Advance(double timeSeconds, bool running, bool reducedMotion)
        {
            CaptureRestPoses();
            var delta = started ? (float)Math.Max(0d, timeSeconds - lastTime) : 0f;
            lastTime = timeSeconds;
            var target = running ? 1f : 0f;
            if (!started || reducedMotion)
            {
                activity = target;
                started = true;
            }
            else if (activity != target)
            {
                delta = Mathf.Min(delta, LongestEaseStep);
                activity = Mathf.MoveTowards(activity, target, delta / EaseSeconds);
            }

            if (reducedMotion)
            {
                Rest();
                return;
            }

            clock += delta * activity;
            Pose(clock);
        }

        private void Rest()
        {
            for (var i = 0; i < movers.Length; i++)
            {
                ref var m = ref movers[i];
                if (m.target != null)
                {
                    m.target.localRotation = m.restRotation;
                    m.target.localScale = m.restScale;
                    m.target.localPosition = m.restLocalPosition;
                }
            }
        }

        private void Pose(double t)
        {
            for (var i = 0; i < movers.Length; i++)
            {
                ref var m = ref movers[i];
                if (m.target == null)
                {
                    continue;
                }

                switch (m.kind)
                {
                    case MoverKind.Spin:
                        m.target.localRotation = Quaternion.AngleAxis((float)((m.speed * t + m.phase) % 360d), m.localAxis) * m.restRotation;
                        break;
                    case MoverKind.Swing:
                        m.target.localRotation = Quaternion.AngleAxis(m.amount * Wave(m, t), m.localAxis) * m.restRotation;
                        break;
                    case MoverKind.PumpZ:
                        m.target.localPosition = m.restLocalPosition + m.localAxis * (m.amount * Wave(m, t));
                        break;
                }
            }
        }

        private static float Wave(in MoverBinding m, double t) => 0.5f - 0.5f * Mathf.Cos((float)((t * m.speed + m.phase) % 1d) * 2f * Mathf.PI);
    }
}
