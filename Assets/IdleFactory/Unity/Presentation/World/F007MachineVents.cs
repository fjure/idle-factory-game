using System;
using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>Where a machine model lets off steam and where its hot metal glows, in the space of the prefab. Written by the prefab builder from the meshes, never moved at run time.</summary>
    public sealed class F007MachineVents : MonoBehaviour
    {
        [SerializeField] private Vector3 chimney;
        [SerializeField] private Vector3[] hotSpots = Array.Empty<Vector3>();

        /// <summary>The mouth of the chimney.</summary>
        public Vector3 Chimney => chimney;

        public int HotSpotCount => hotSpots.Length;

        public Vector3 HotSpot(int index) => hotSpots[index];

        public void Set(Vector3 chimneyMouth, Vector3[] hot)
        {
            chimney = chimneyMouth;
            hotSpots = hot ?? Array.Empty<Vector3>();
        }
    }
}
