using UnityEngine;

namespace IdleFactory.Unity.Presentation
{
    /// <summary>
    /// The explicit sprite material of a look that draws through the Universal renderer (F007-C, C1 spike finding F1): under that renderer the built-in sprite material exists only in the editor, so every sprite renderer
    /// of the world needs the unlit sprite material set by hand. <see cref="Explicit"/> is set by <see cref="Look.LookProfileWorldViews"/> from the active profile (null for every other look, which keeps the engine default)
    /// before the views configure; each world view reads it through <see cref="FactoryDeckView.ProbeSlotMaterial"/> or <see cref="Apply"/>. One material, one SetPass for every sprite of the world.
    /// </summary>
    public static class SpriteMaterialPolicy
    {
        /// <summary>The material every sprite renderer of the world gets, or null for the engine default.</summary>
        public static Material Explicit { get; set; }

        /// <summary>The static must not outlive a session or a profile: it is reset at start-up, by every <c>LookProfileWorldViews.Apply</c> overload and by the tests that set it.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAtStart() => Explicit = null;

        /// <summary>Gives <paramref name="renderer"/> the explicit material when one is set. Writes only when it differs (a steady frame writes nothing).</summary>
        public static void Apply(SpriteRenderer renderer)
        {
            var material = Explicit;
            if (material != null && renderer != null && !ReferenceEquals(renderer.sharedMaterial, material))
            {
                renderer.sharedMaterial = material;
            }
        }
    }
}
