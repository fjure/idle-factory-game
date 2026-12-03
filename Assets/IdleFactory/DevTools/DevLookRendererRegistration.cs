using IdleFactory.Unity.Presentation.Look;
using UnityEngine;

namespace IdleFactory.DevTools
{
    /// <summary>
    /// Registers the dev render pipeline switch with the production look path (T628, carry-over b). The real world path (<c>LookProfileWorldViews.Apply</c>) asks <see cref="LookRendererHook"/>
    /// before it builds a mesh world; this assembly exists only with <c>IDLEFACTORY_DEV</c>, so a release build registers nothing and a profile that names the Universal renderer draws no meshes there.
    /// </summary>
    internal static class DevLookRendererRegistration
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            LookRendererHook.Applier = (profile, log) => DevRenderPipelineSwitch.ApplyFor(profile, log) != ProfileRenderer.Missing;
        }
    }
}
