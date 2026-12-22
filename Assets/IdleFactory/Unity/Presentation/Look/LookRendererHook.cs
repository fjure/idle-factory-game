using System;
using UnityEngine;

namespace IdleFactory.Unity.Presentation.Look
{
    /// <summary>
    /// The seam through which a profile that names the Universal renderer gets its dev-only pipeline (T628, carry-over b). The Universal pipeline asset exists only in development builds
    /// (<c>Assets/IdleFactory/DevTools/Rendering/</c>, ARCH-2), and the production assembly cannot reference the dev assembly, so the dev assembly registers an <see cref="Applier"/> at start-up and the
    /// real world path (<see cref="LookProfileWorldViews"/>) asks it. A release build registers none: a profile that needs the renderer then fails closed with a coded error and the world draws no meshes.
    /// </summary>
    public static class LookRendererHook
    {
        public const string UnavailableCode = "lookprofile.renderer.unavailable";

        /// <summary>Applies the renderer a profile names and returns true when the profile may draw; the argument is the error sink. Registered by <c>IdleFactory.DevTools</c>.</summary>
        public static Func<LookProfile, Action<string>, bool> Applier { get; set; }

        /// <summary>True when the profile needs no other renderer, or when its renderer is now active. False (with a coded error logged) when it needs one that cannot be applied.</summary>
        public static bool TryApply(LookProfile profile)
        {
            if (profile == null || profile.WorldRenderer != LookWorldRenderer.Universal)
            {
                return true;
            }

            var applier = Applier;
            if (applier == null && !profile.IsPrototype)
            {
                // PD-R1: the shipped look needs no switch. IdleFactoryURP carries the Universal renderer at index 1 and the authored factory camera selects it.
                return true;
            }

            if (applier == null)
            {
                Debug.LogError(UnavailableCode + ": " + profile.Id + " names the Universal renderer but this build has no dev renderer switch, so the profile draws no meshes.");
                return false;
            }

            return applier(profile, message => Debug.LogError(message));
        }
    }
}
