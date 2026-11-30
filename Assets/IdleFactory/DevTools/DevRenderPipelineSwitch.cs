using UnityEngine;
using UnityEngine.Rendering;

namespace IdleFactory.DevTools
{
    /// <summary>
    /// The dev-only pipeline switch of Direction C (T625, research R06 amendment ARCH-2, contracts/look-profile.md rule 9). A prototype that names the
    /// Universal renderer (C1) draws through a second URP asset that exists only under <c>Assets/IdleFactory/DevTools/Rendering/</c>. This class assigns
    /// it through <see cref="QualitySettings.renderPipeline"/>, which is a run-time override of the current quality level: it is never saved to
    /// <c>QualitySettings.asset</c> or <c>GraphicsSettings.asset</c>, and the shipped URP asset keeps its single 2D renderer. The assembly exists only when
    /// <c>IDLEFACTORY_DEV</c> is defined, so a release build contains neither this class nor a reference to the second asset.
    /// <para>Call <see cref="Apply"/> from an <c>Awake</c> or earlier, before the first frame is rendered with the camera that depends on it.</para>
    /// </summary>
    public static class DevRenderPipelineSwitch
    {
        private static RenderPipelineAsset previous;
        private static RenderPipelineAsset applied;

        /// <summary>The pipeline that was current before <see cref="Apply"/> (the shipped 2D-renderer URP asset), or null when nothing was applied.</summary>
        public static RenderPipelineAsset Previous => previous;

        /// <summary>The dev pipeline that <see cref="Apply"/> assigned, or null.</summary>
        public static RenderPipelineAsset Applied => applied;

        public static bool IsApplied => applied != null && QualitySettings.renderPipeline == applied;

        /// <summary>Assigns <paramref name="pipeline"/> to the current quality level for this run. A null asset changes nothing and returns false.</summary>
        public static bool Apply(RenderPipelineAsset pipeline)
        {
            if (pipeline == null)
            {
                return false;
            }

            if (applied == null)
            {
                previous = QualitySettings.renderPipeline;
            }

            QualitySettings.renderPipeline = pipeline;
            applied = pipeline;
            return true;
        }

        /// <summary>Puts the pipeline back that was current before <see cref="Apply"/>. Safe to call when nothing was applied.</summary>
        public static void Restore()
        {
            if (applied == null)
            {
                return;
            }

            QualitySettings.renderPipeline = previous;
            applied = null;
            previous = null;
        }
    }
}
