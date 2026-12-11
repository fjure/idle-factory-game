using System;
using UnityEngine;

namespace IdleFactory.Unity.Presentation.Look
{
    /// <summary>
    /// The world views a look profile draws, and the one switch path (contracts/look-profile.md rule 5): <see cref="Apply"/> gives every view the
    /// catalog of the newly active profile and rebinds it to the slot grid, which is the rebuild the world already does for a layout change. The caller
    /// then refits the camera and re-renders from the unchanged authoritative state. It holds views only: it has no reference to a run session, a command
    /// or a save, so a switch cannot change anything but how the same state is drawn.
    /// </summary>
    public sealed class LookProfileWorldViews
    {
        private readonly SlotGridView grid;
        private readonly FactoryDeckView deck;
        private readonly WorldCompositionSettings composition;
        private readonly EffectPoolView effects;
        private readonly EffectPool effectPool;
        private readonly DepotLinkView links;
        private readonly DepositView deposit;
        private readonly AttentionMarkerView markers;
        private SiteEnvironmentView site;
        private readonly Func<string, string> resourceKeyOf;
        private MachineIndicatorView indicators;

        public LookProfileWorldViews(
            SlotGridView grid,
            FactoryDeckView deck,
            WorldCompositionSettings composition,
            EffectPoolView effects,
            EffectPool effectPool,
            DepotLinkView links,
            DepositView deposit,
            AttentionMarkerView markers,
            Func<string, string> resourceKeyOf,
            MachineIndicatorView indicators = null)
        {
            this.indicators = indicators;
            this.grid = grid ?? throw new ArgumentNullException(nameof(grid));
            this.deck = deck;
            this.composition = composition;
            this.effects = effects;
            this.effectPool = effectPool;
            this.links = links;
            this.deposit = deposit;
            this.markers = markers;
            this.resourceKeyOf = resourceKeyOf;
        }

        /// <summary>
        /// Gives the views the indicator view of a look that draws the plated glyph family (T617): the bootstrap creates it when the active profile
        /// <see cref="LookProfile.UsesPlatedIndicators"/> and calls this once, so a shipped F006 run never builds one. The next <see cref="Apply(PresentationSpriteCatalog, CueAnchors)"/> configures it.
        /// </summary>
        public void UseIndicatorView(MachineIndicatorView view) => indicators = view;

        /// <summary>Gives the views the site environment view of a look that owns its floor, boundary and background (T619). The next <see cref="Apply(PresentationSpriteCatalog, CueAnchors, bool)"/> configures or clears it.</summary>
        public void UseSiteView(SiteEnvironmentView view) => site = view;

        /// <summary>Gives the slot grid and the depot the layered machines of the look (null for a look that draws one sprite per machine). Called by <c>Apply</c>; the bootstrap also calls it before the first render.</summary>
        public void UseLayeredMachines(LayeredMachineSet layered)
        {
            grid.UseLayeredMachines(layered);
            links?.UseLayeredMachines(layered);
        }

        /// <summary>The site environment view the views configure, or null (the F006 look).</summary>
        public SiteEnvironmentView SiteView => site;

        /// <summary>The indicator view the views configure, or null (the F006 look).</summary>
        public MachineIndicatorView IndicatorView => indicators;

        /// <summary>Configures every view with <paramref name="catalog"/> and binds it to the grid again. The next render shows the new art.</summary>
        public void Apply(PresentationSpriteCatalog catalog) => Apply(catalog, CueAnchors.F006, false);

        /// <summary>Configures every view for <paramref name="profile"/>: its cue anchors and whether it owns the site, both read from the profile (the one derivation for the bootstrap, the switch and the tests).</summary>
        public void Apply(LookProfile profile, PresentationSpriteCatalog catalog)
        {
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            // T628: a mesh look (F007-C) needs its renderer first. A build that cannot apply it REFUSES the profile: the coded error is logged, the mesh world and the site are cleared and every view is hidden (its game object
            // is deactivated, T628 R3), so the world draws nothing for this profile and never the previous look's machines without a site (look-profile rule 3: no fallback between profiles, no machine-less half world).
            // The views keep the previous look's configuration in memory, hidden; the next successful Apply reconfigures and shows them again.
            MeshMachineWorld meshes = null;
            if (profile.DrawsMeshes)
            {
                if (!LookRendererHook.TryApply(profile))
                {
                    SpriteMaterialPolicy.Explicit = null;
                    ApplyMeshWorld(profile, null);
                    site?.Clear();
                    SetWorldVisible(false);
                    return;
                }

                meshes = new MeshMachineWorld(profile, grid.transform);
            }

            SetWorldVisible(true);
            SpriteMaterialPolicy.Explicit = meshes != null ? profile.SpriteMaterial : null;
            // T656: a look with the plated indicators draws its upgrade chevron there, so the F006 upgrade marker is off for it (and on again for F006, A and B).
            grid.LegacyUpgradeMarker = !profile.UsesPlatedIndicators;
            ApplyCore(catalog, profile.CueAnchors, profile.UsesSiteEnvironment, profile.SiteArt, profile.LayeredMachines);
            ApplyMeshWorld(profile, meshes);
        }

        /// <summary>The mesh world the views draw now, or null.</summary>
        public MeshMachineWorld MeshWorld => grid.MeshWorld;

        private void SetWorldVisible(bool visible)
        {
            foreach (var view in new Component[] { grid, deck, effects, links, deposit, markers, indicators, site })
            {
                if (view != null && view.gameObject.activeSelf != visible)
                {
                    view.gameObject.SetActive(visible);
                }
            }
        }

        private void ApplyMeshWorld(LookProfile profile, MeshMachineWorld meshes)
        {
            grid.UseMeshMachines(meshes);
            links?.UseMeshMachines(meshes);
            // T650: the look owns its light. The replaced world was disposed by the grid above (which restored the ambient), so the new world saves the ambient of the look that was shown before.
            meshes?.EstablishLighting();
            var sorts = meshes != null && profile != null ? profile.SortOrders : null;
            effects?.SetSortOrders(sorts);
            markers?.SetSortOrders(sorts);
            indicators?.SetSortOrders(sorts);
            if (site != null)
            {
                var floor = meshes != null && profile != null && profile.FloorKeyMaterial != null ? new LitFloorChunks(profile.FloorKeyMaterial, profile.FloorLampMaterial) : null;
                site.UseLitFloor(floor);
                if (meshes != null)
                {
                    meshes.Floor = floor;
                }
            }
        }

        /// <summary>
        /// As <see cref="Apply(PresentationSpriteCatalog)"/>, and gives the optional <see cref="MachineIndicatorView"/> the cue anchors of the active look
        /// (<c>LookProfile.CueAnchors</c>, T611). Without an indicator view the anchors are unused and the F006 draw path is untouched.
        /// </summary>
        public void Apply(PresentationSpriteCatalog catalog, CueAnchors cueAnchors, bool ownsSite) => Apply(catalog, cueAnchors, ownsSite, ownsSite ? SiteArtSet.A : null, null);

        /// <summary>
        /// As <see cref="Apply(PresentationSpriteCatalog, CueAnchors, bool)"/>, with the site art of the look (T623: the A or the B set; a look that owns its site must name its set, otherwise this throws) and its layered machines (null draws every
        /// machine as one sprite). Both come from the profile; the bootstrap, the switch and the tests read them with the one derivation <see cref="Apply(LookProfile, PresentationSpriteCatalog)"/>.
        /// </summary>
        public void Apply(PresentationSpriteCatalog catalog, CueAnchors cueAnchors, bool ownsSite, SiteArtSet siteArt, LayeredMachineSet layered)
        {
            // A direct call is a look without meshes: the explicit sprite material of an earlier look must not leak into it.
            SpriteMaterialPolicy.Explicit = null;
            SetWorldVisible(true);
            grid.LegacyUpgradeMarker = true;
            ApplyCore(catalog, cueAnchors, ownsSite, siteArt, layered);
            ApplyMeshWorld(null, null);
        }

        private void ApplyCore(PresentationSpriteCatalog catalog, CueAnchors cueAnchors, bool ownsSite, SiteArtSet siteArt, LayeredMachineSet layered)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            if (ownsSite && siteArt == null)
            {
                throw new ArgumentException("A look that owns its site environment must name its site art set.", nameof(siteArt));
            }

            UseLayeredMachines(layered);
            grid.Configure(catalog);
            if (deck != null)
            {
                // T619: a look that owns its site (F007-A) draws the floor and boundary through the site view; the F006 deck keeps only the milestone feedback.
                deck.UseSiteEnvironment(ownsSite);
                deck.Configure(catalog, composition);
                deck.Bind(grid);
            }

            if (effects != null && effectPool != null)
            {
                effects.Configure(catalog, effectPool);
                effects.Bind(grid);
            }

            if (links != null)
            {
                links.UseDepotOnly(ownsSite);
                links.Configure(catalog);
                links.Bind(grid);
            }

            if (site != null)
            {
                if (ownsSite)
                {
                    site.Configure(catalog, siteArt);
                    site.Bind(grid);
                }
                else
                {
                    site.Clear();
                }
            }

            if (deposit != null)
            {
                deposit.Configure(catalog);
                deposit.Bind(grid);
            }

            if (markers != null && resourceKeyOf != null)
            {
                markers.Configure(catalog, resourceKeyOf);
                markers.Bind(grid);
            }

            if (indicators != null)
            {
                indicators.Configure(catalog, cueAnchors);
                indicators.Bind(grid);
            }
        }
    }
}
