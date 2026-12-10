using System;
using IdleFactory.Unity.Content;

namespace IdleFactory.Unity.Presentation.Look
{
    /// <summary>
    /// T651: the presentation-key resolution of one look profile, the composed resolver of the N2 content-key check. It judges what the profile actually renders: a profile that draws meshes
    /// (<see cref="LookProfile.DrawsMeshes"/>, look C) resolves a machine key (one of <see cref="MeshMachineCatalog"/>) through its mesh bindings, because it draws no machine sprite; every
    /// other key resolves through the profile's sprite catalog. A sprite profile resolves every key through its catalog, unchanged. It fails closed: a key a profile does not resolve
    /// is unresolved, never answered from another profile or from another machine's mesh (look-profile rule 3).
    /// </summary>
    public sealed class LookPresentationKeyResolver : IPresentationKeyResolver
    {
        private readonly LookProfile profile;
        private readonly PresentationSpriteCatalog sprites;

        public LookPresentationKeyResolver(LookProfile profile, PresentationSpriteCatalog sprites)
        {
            this.profile = profile ?? throw new ArgumentNullException(nameof(profile));
            this.sprites = sprites ?? throw new ArgumentNullException(nameof(sprites));
        }

        public bool IsResolved(string presentationKey)
        {
            if (profile.DrawsMeshes && MeshMachineCatalog.For(presentationKey) != null)
            {
                return profile.MeshPrefabFor(presentationKey) != null;
            }

            return sprites.TryGet(presentationKey, out _);
        }
    }
}
