using UnityEngine;

namespace IdleFactory.DevTools.SpikeD2.Anim
{
    /// <summary>
    /// F007 D2 animation study (STUDY ONLY): marks a part the animation definition can address, with its rest pose and the authored motion basis.
    /// Movers (Carriage, Spinner, Swing0, Swing1) come from the spike's motion data; props are the study's stand-in parts. Written by the study builder;
    /// read once at start, never per frame.
    /// </summary>
    public sealed class D2AnimPart : MonoBehaviour
    {
        public string id;
        public int stage;
        public Vector3 restPosition;
        public Quaternion restRotation = Quaternion.identity;
        public Vector3 restScale = Vector3.one;

        /// <summary>Mover: the travel vector (carriage) or the rotation axis (spinner, swing), in the parent's local space.</summary>
        public Vector3 vector;

        /// <summary>Mover: the start offset (carriage) or the plunge travel (spinner), in the parent's local space.</summary>
        public Vector3 offset;

        /// <summary>Prop: the parent-local deltas of one Blender metre along machine x, y and z (so tracks stay in the D2 authoring frame).</summary>
        public Vector3 basisX = Vector3.right, basisY = Vector3.forward, basisZ = Vector3.up;

        /// <summary>Prop renderers (mesh or sprite); empty for movers.</summary>
        public Renderer[] renderers = new Renderer[0];

        public bool isSprite;
        public float restEmissive;

        // runtime scratch (not serialized meaningfully)
        [System.NonSerialized] public Vector3 scaleThisFrame;
        [System.NonSerialized] public bool scaledThisFrame;
        [System.NonSerialized] public float lastEmissive = -1f;

        public Vector3 BlenderDelta(Vector3 d) => basisX * d.x + basisY * d.y + basisZ * d.z;

        /// <summary>A Blender (x, y, z) scale factor in this prop's local axes (props are built with the machine's local axes: x, z up, y).</summary>
        public static Vector3 BlenderScale(Vector3 s) => new Vector3(s.x, s.z, s.y);
    }
}
