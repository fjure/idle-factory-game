using System;
using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>The crates beside the depot: none for an empty store, more with every fill step (FR-018 of F006 kept in the new model).</summary>
    public sealed class F007DepotStock : MonoBehaviour
    {
        [Tooltip("The crates that appear with fill step 1, 2 and 3.")]
        [SerializeField] private GameObject[] steps = Array.Empty<GameObject>();

        private int shown = -1;

        public int StepCount => steps.Length;

        /// <summary>The fill step on show (0 to <see cref="StepCount"/>).</summary>
        public int Shown => shown;

        public void SetSteps(GameObject[] groups) => steps = groups ?? Array.Empty<GameObject>();

        public void Show(int fill)
        {
            fill = Mathf.Clamp(fill, 0, steps.Length);
            if (fill == shown)
            {
                return;
            }

            shown = fill;
            for (var i = 0; i < steps.Length; i++)
            {
                steps[i].SetActive(i < fill);
            }
        }
    }
}
