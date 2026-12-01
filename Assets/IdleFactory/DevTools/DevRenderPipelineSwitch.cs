using System;
using IdleFactory.Unity.Presentation.Look;
using UnityEngine;
using UnityEngine.Rendering;

namespace IdleFactory.DevTools
{
    /// <summary>The result of <see cref="DevRenderPipelineSwitch.ApplyFor"/>.</summary>
    public enum ProfileRenderer
    {
        /// <summary>The profile draws on the shipped 2D renderer; nothing changed.</summary>
        NotNeeded = 0,

        /// <summary>The profile's dev pipeline is now active.</summary>
        Applied = 1,

        /// <summary>The profile names the Universal renderer but its dev pipeline asset is missing (N1); the 2D renderer stays active and an error was logged.</summary>
        Missing = 2,
    }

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

        /// <summary>
        /// Applies the renderer that a look profile names (T626). A profile on the 2D renderer needs nothing and returns <see cref="ProfileRenderer.NotNeeded"/>. A profile that names the Universal
        /// renderer needs its dev pipeline asset: when it is missing (null or not a render pipeline asset) this is N1 of the C1 spike: <paramref name="log"/> gets the coded error, nothing changes (the
        /// shipped 2D renderer stays active) and <see cref="ProfileRenderer.Missing"/> is returned, so the caller draws nothing for the profile and never another profile's art (look-profile rule 3
        /// forbids a fallback between profiles' art; the renderer simply stays on the platform default, it is not substituted by another profile).
        /// </summary>
        public static ProfileRenderer ApplyFor(LookProfile profile, Action<string> log)
        {
            if (profile == null)
            {
                log?.Invoke(LookProfile.RendererMissingCode + ": no profile");
                return ProfileRenderer.Missing;
            }

            if (profile.WorldRenderer != LookWorldRenderer.Universal)
            {
                return ProfileRenderer.NotNeeded;
            }

            var problem = profile.RendererProblem();
            if (problem != null)
            {
                log?.Invoke(problem);
                return ProfileRenderer.Missing;
            }

            return Apply((RenderPipelineAsset)profile.WorldRendererAsset) ? ProfileRenderer.Applied : ProfileRenderer.Missing;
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
