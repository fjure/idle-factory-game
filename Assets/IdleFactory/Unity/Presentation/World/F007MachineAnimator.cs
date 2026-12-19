using System;
using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// Zero-allocation production animator for the five F007 R3-blob 3D machine families
    /// (miner, smelter, press, assembler, depot). Under reducedMotion, primary movers run at 0.5x
    /// speed while non-primary movers are pinned to their rest poses; stopped machines pin all movers.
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

        [SerializeField] private MoverBinding[] movers = Array.Empty<MoverBinding>();

        private bool initialized;

        public int MoverCount => movers != null ? movers.Length : 0;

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

        /// <summary>Advances moving sub-parts deterministically with zero allocations.</summary>
        public void Advance(float timeSeconds, bool running, bool reducedMotion)
        {
            if (!initialized)
            {
                CaptureRestPoses();
            }

            if (movers == null || movers.Length == 0)
            {
                return;
            }

            var t = running ? timeSeconds : 0f;
            if (reducedMotion)
            {
                t *= 0.5f;
            }

            for (var i = 0; i < movers.Length; i++)
            {
                ref var m = ref movers[i];
                if (m.target == null)
                {
                    continue;
                }

                if (!running || (reducedMotion && !m.primary))
                {
                    m.target.localRotation = m.restRotation;
                    m.target.localScale = m.restScale;
                    m.target.localPosition = m.restLocalPosition;
                    continue;
                }

                switch (m.kind)
                {
                    case MoverKind.Spin:
                        m.target.localRotation = Quaternion.AngleAxis(m.speed * t + m.phase, m.localAxis) * m.restRotation;
                        break;
                    case MoverKind.Swing:
                        var angle = m.amount * (0.5f - 0.5f * Mathf.Cos((t * m.speed + m.phase) * 2f * Mathf.PI));
                        m.target.localRotation = Quaternion.AngleAxis(angle, m.localAxis) * m.restRotation;
                        break;
                    case MoverKind.PumpZ:
                        var offset = m.amount * (0.5f - 0.5f * Mathf.Cos((t * m.speed + m.phase) * 2f * Mathf.PI));
                        m.target.localPosition = m.restLocalPosition + m.localAxis * offset;
                        break;
                }
            }
        }
    }
}
