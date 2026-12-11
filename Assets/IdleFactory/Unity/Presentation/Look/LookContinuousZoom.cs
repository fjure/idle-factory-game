using System;
using UnityEngine;

namespace IdleFactory.Unity.Presentation.Look
{
    /// <summary>
    /// T659 (R1, R15, brief s5): the continuous-zoom data of a look whose <see cref="LookCameraPolicy"/> is <see cref="LookCameraPolicy.Continuous"/>. The zoom range is
    /// [the zoom at which the whole loop fits, <see cref="MaxZoom"/>]; the maximum is capped for overdraw (brief s3.5: look C reaches 26 layers at its top stop and a mean of
    /// 6.6 against the 7.0 limit, so the default 2 stays well below the stop-6 capture). Values are authored here and read by <c>LookProfileResolver.ZoomFor</c>.
    /// </summary>
    [Serializable]
    public sealed class LookContinuousZoom
    {
        [Tooltip("The capped maximum zoom in the unit of the integer scale: device pixels per world unit over the look's pixels per unit. 2 is twice the old prototype default (n = 1).")]
        [SerializeField] private float maxZoom = ContinuousZoomSettings.DefaultMaxZoom;

        [Tooltip("The factor of one wheel notch or button press.")]
        [SerializeField] private float stepFactor = ContinuousZoomSettings.DefaultStepFactor;

        [Tooltip("The fit margin in world units around the whole loop (the smaller of this and the layout margin applies). 0.1 keeps the whole loop at a 44 pt hit height on a 360 pt wide phone.")]
        [SerializeField] private float fitMarginWorld = ContinuousZoomSettings.DefaultFitMarginWorld;

        public float MaxZoom => maxZoom;

        public float StepFactor => stepFactor;

        public float FitMarginWorld => fitMarginWorld;

        public ContinuousZoomSettings ToSettings() => new ContinuousZoomSettings(maxZoom, stepFactor, fitMarginWorld);

        /// <summary>The first problem, or null.</summary>
        public string FirstProblem()
        {
            if (!(maxZoom > 0f) || float.IsInfinity(maxZoom))
            {
                return "continuousZoom.maxZoom must be a positive number";
            }

            if (!(stepFactor > 1.001f) || float.IsInfinity(stepFactor))
            {
                return "continuousZoom.stepFactor must be greater than 1";
            }

            if (!(fitMarginWorld >= 0f) || float.IsInfinity(fitMarginWorld))
            {
                return "continuousZoom.fitMarginWorld must not be negative";
            }

            return null;
        }
    }
}
