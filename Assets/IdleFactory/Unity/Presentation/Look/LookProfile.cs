using System;
using UnityEngine;

namespace IdleFactory.Unity.Presentation.Look
{
    /// <summary>How a profile's sprites are sampled (data-model LookProfile.filtering).</summary>
    public enum LookFiltering
    {
        Point = 0,
        Bilinear = 1,
    }

    /// <summary>The camera model of a profile. Every profile uses <see cref="IntegerScale"/> except the mesh look at M4, which uses <see cref="Continuous"/> (T659, R15).</summary>
    public enum LookCameraPolicy
    {
        IntegerScale = 0,
        Continuous = 1,
    }

    /// <summary>The world renderer a profile names. <see cref="Universal"/> (C1) is a prototype-only option in M2 and needs the dev-only second URP asset (rule 9).</summary>
    public enum LookWorldRenderer
    {
        Renderer2D = 0,
        Universal = 1,
    }

    /// <summary>One mesh machine of a profile (T627): the content key and the prefab that draws it.</summary>
    [Serializable]
    public sealed class MeshMachineBinding
    {
        public string key;
        public GameObject prefab;

        public MeshMachineBinding()
        {
        }

        public MeshMachineBinding(string key, GameObject prefab)
        {
            this.key = key;
            this.prefab = prefab;
        }
    }

    /// <summary>
    /// A look profile (contracts/look-profile.md, data-model LookProfile): which art set, indicator family, environment and camera policy the world
    /// presentation uses. It is presentation data only. It holds no reference to the simulation and cannot change simulation inputs, outputs, timing,
    /// save data or content; the world views draw the same authoritative state under every profile. The shipped default is <see cref="F006Id"/>; the
    /// prototype profiles are referenced only from a dev-only scene (ARCH-1) and never from a release build.
    /// </summary>
    public sealed class LookProfile : ScriptableObject
    {
        public const string F006Id = "F006";
        public const string PrototypeAId = "F007-A";
        public const string PrototypeBId = "F007-B";
        public const string PrototypeCId = "F007-C";
        public const string ProductionId = "F007";

        /// <summary>The ids a profile may carry (data-model LookProfile.id).</summary>
        public static readonly string[] KnownIds = { F006Id, PrototypeAId, PrototypeBId, PrototypeCId, ProductionId };

        [SerializeField] private string id = F006Id;
        [SerializeField] private bool isPrototype;

        [Tooltip("F006 only: the sprites come from the catalog that the bootstrap scene serializes today. Every other profile carries its own catalog.")]
        [SerializeField] private bool usesShippedSceneCatalog;
        [SerializeField] private PresentationSpriteCatalog spriteCatalog = new PresentationSpriteCatalog();
        [SerializeField] private LookProfileRequirementTable requirementTable = LookProfileRequirementTable.F006();
        [Tooltip("Only profile C: the legacy single-Miner prefab set. A profile that binds its machines by key (meshMachines, T627) keeps this empty (T628 retired the duplicate); the set is then derived from the bindings.")]
        [SerializeField] private GameObject[] meshSet;
        [Tooltip("Only profile C (T627): one prefab per mesh machine key (MeshMachineCatalog). Empty means the legacy Miner-only set, whose first prefab is the Miner.")]
        [SerializeField] private MeshMachineBinding[] meshMachines;
        [SerializeField] private LookWorldRenderer worldRenderer;
        [Tooltip("The dev-only second URP renderer asset of a prototype that names the Universal renderer. Null for the 2D renderer.")]
        [SerializeField] private ScriptableObject worldRendererAsset;
        [Tooltip("Only a profile that draws meshes (F007-C): the sort-order table of its overlay categories (F2). Null keeps the shipped sorting constants.")]
        [SerializeField] private SortOrderTable sortOrders;
        [Tooltip("Only a profile that draws meshes (F007-C): the mesh depth data (S3: zBase, elevation, tallest mesh, margin, yaw). Null for a sprite look.")]
        [SerializeField] private MeshDepthSettings meshDepth;
        [Tooltip("Only a profile that draws meshes (F007-C, T628): the explicit unlit sprite material that every sprite renderer of the world gets under the Universal renderer (C-spike finding F1), and the two floor materials of the lit floor (key and lamp variant, owner decision G2).")]
        [SerializeField] private Material spriteMaterial;
        [SerializeField] private Material floorKeyMaterial;
        [SerializeField] private Material floorLampMaterial;
        [Min(1)] [SerializeField] private int pixelsPerUnit = 24;
        [SerializeField] private LookFiltering filtering;
        [SerializeField] private LookCameraPolicy cameraPolicy;
        [Tooltip("T659 (R1): the continuous zoom range and margin, read only when cameraPolicy is Continuous. An asset serialized before this field existed reads the defaults.")]
        [SerializeField] private LookContinuousZoom continuousZoom = new LookContinuousZoom();
        [Tooltip("The lattice pitch in world units, an optional arrangement key and the hit floor (T610, data-model layoutPitch). F006: the F006 lattice. A prototype may set a denser pitch.")]
        [SerializeField] private LayoutPitchSettings layoutPitch = LayoutPitchSettings.F006();
        [SerializeField] private string environmentFamily = "f006-deck";
        [Tooltip("T619: the look draws its own floor, boundary and background through the site environment (F007-A). Must agree with environmentFamily being a site family (f007-a-site, f007-b-site or f007-c-site); a disagreement fails validation.")]
        [SerializeField] private bool ownsSiteEnvironment;
        [SerializeField] private string indicatorSet = "f006-badges";
        [Tooltip("T656 (R1, FR-029): the plated indicator is held at this size in points on screen at every zoom (24 for F007-C). 0 keeps the authored size that scales with the camera (F006, A, B).")]
        [SerializeField] private float indicatorScreenPoints;
        [Tooltip("T623 (look B): the machines that the world draws from layers (base, overlay strip, emissive, shadow), one binding per catalog key the world asks for. Empty for every other look.")]
        [SerializeField] private LayeredMachineSet layeredMachines = new LayeredMachineSet();
        [SerializeField] private string lightingMood = string.Empty;
        [Tooltip("T618: look A moves the upgrade glyph off the shared spot (the boom of its Miner lies there). The glyph centre in F006 art pixels from the footprint pivot, used when the flag is set.")]
        [SerializeField] private bool overridesUpgradeGlyphCentre;
        [SerializeField] private Vector2Int upgradeGlyphCentrePixels;

        public string Id => id;

        public bool IsPrototype => isPrototype;

        /// <summary>True for F006: the bootstrap supplies the scene's serialized catalog.</summary>
        public bool UsesShippedSceneCatalog => usesShippedSceneCatalog;

        public PresentationSpriteCatalog SpriteCatalog => spriteCatalog;

        public LookProfileRequirementTable RequirementTable => requirementTable;

        /// <summary>
        /// The mesh prefabs of the profile. A profile with per-key bindings derives the set from them (T628: <c>meshMachines</c> is the one source, the Miner first); only the legacy
        /// single-Miner profile stores a set of its own.
        /// </summary>
        public GameObject[] MeshSet
        {
            get
            {
                if (!HasMeshBindings)
                {
                    return meshSet;
                }

                var prefabs = new GameObject[meshMachines.Length];
                for (var i = 0; i < prefabs.Length; i++)
                {
                    prefabs[i] = meshMachines[i]?.prefab;
                }

                return prefabs;
            }
        }

        /// <summary>The per-machine prefab bindings of a profile that draws meshes (T627); null or empty for the legacy single-Miner set.</summary>
        public MeshMachineBinding[] MeshMachines => meshMachines;

        /// <summary>True when the profile binds its mesh machines by key.</summary>
        public bool HasMeshBindings => meshMachines != null && meshMachines.Length > 0;

        /// <summary>
        /// The prefab that draws a mesh machine, or null when this profile has none for the key (rule 3: a missing key is an error, never another machine's prefab). A profile with bindings answers only for
        /// its bound keys; the legacy single-Miner set answers only for the Miner key.
        /// </summary>
        public GameObject MeshPrefabFor(string key)
        {
            if (HasMeshBindings)
            {
                foreach (var binding in meshMachines)
                {
                    if (binding != null && string.Equals(binding.key, key, StringComparison.Ordinal))
                    {
                        return binding.prefab;
                    }
                }

                return null;
            }

            return string.Equals(key, MeshMachineCatalog.MinerKey, StringComparison.Ordinal) && meshSet != null && meshSet.Length > 0 ? meshSet[0] : null;
        }

        /// <summary>The first problem of the mesh machine bindings (a missing, duplicate, unknown or empty one), or null when every key of <see cref="MeshMachineCatalog"/> resolves.</summary>
        public string MeshBindingProblem()
        {
            if (!HasMeshBindings)
            {
                return null;
            }

            var seen = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach (var binding in meshMachines)
            {
                if (binding == null || string.IsNullOrEmpty(binding.key) || MeshMachineCatalog.For(binding.key) == null)
                {
                    return "meshMachines: a binding names no known mesh machine key";
                }

                if (!seen.Add(binding.key))
                {
                    return "meshMachines: the key " + binding.key + " is bound twice";
                }
            }

            foreach (var key in MeshMachineCatalog.AllKeys())
            {
                if (MeshPrefabFor(key) == null)
                {
                    return "meshMachines: the key " + key + " has no mesh prefab";
                }
            }

            return null;
        }

        public LookWorldRenderer WorldRenderer => worldRenderer;

        public ScriptableObject WorldRendererAsset => worldRendererAsset;

        /// <summary>The per-profile sort-order table (marker, effect, frame, indicator over every mesh), or null for the shipped constants and for every profile without a mesh set (Unity may default-instantiate the serialized field of a sprite look on a round trip, so the field is only read for a profile that draws meshes).</summary>
        public SortOrderTable SortOrders => DrawsMeshes ? sortOrders : null;

        /// <summary>The explicit unlit sprite material of a mesh look (T628), or null.</summary>
        public Material SpriteMaterial => DrawsMeshes ? spriteMaterial : null;

        /// <summary>The key variant of the lit floor material of a mesh look, or null.</summary>
        public Material FloorKeyMaterial => DrawsMeshes ? floorKeyMaterial : null;

        /// <summary>The lamp variant of the lit floor material of a mesh look, or null.</summary>
        public Material FloorLampMaterial => DrawsMeshes ? floorLampMaterial : null;

        /// <summary>Tooling hook (T628): the materials of a mesh look.</summary>
        public void ConfigureMeshMaterials(Material sprite, Material floorKey, Material floorLamp)
        {
            spriteMaterial = sprite;
            floorKeyMaterial = floorKey;
            floorLampMaterial = floorLamp;
        }

        /// <summary>The mesh depth data (S3), or null for a sprite look.</summary>
        public MeshDepthSettings MeshDepth => DrawsMeshes ? meshDepth : null;

        /// <summary>True when the profile draws meshes: it has a mesh prefab set.</summary>
        public bool DrawsMeshes => HasMeshBindings || (meshSet != null && meshSet.Length > 0);

        /// <summary>
        /// N1 (C1 spike, T626): a profile that names the Universal renderer needs its dev-only pipeline asset. Returns the coded problem when the asset is missing (null or not a render
        /// pipeline asset), else null; a profile on the 2D renderer never has one. This is not part of <see cref="FirstProblem"/>: the profile itself is sound and no other profile's art
        /// is involved (rule 3 forbids a fallback between profiles, not the logged refusal to switch the renderer). Whoever applies the renderer asks this first, logs the problem, stays on
        /// the shipped 2D renderer and draws nothing for the profile.
        /// </summary>
        public string RendererProblem()
        {
            if (worldRenderer != LookWorldRenderer.Universal)
            {
                return null;
            }

            return worldRendererAsset is UnityEngine.Rendering.RenderPipelineAsset
                ? null
                : RendererMissingCode + ": " + id + ": the profile names the Universal renderer but its dev pipeline asset is missing";
        }

        public const string RendererMissingCode = "lookprofile.renderer.missing";

        /// <summary>Art pixels per world unit: 24 for F006 (one world unit is 24 F006 art pixels, ARCH-8).</summary>
        public int PixelsPerUnit => pixelsPerUnit;

        public LookFiltering Filtering => filtering;

        public LookCameraPolicy CameraPolicy => cameraPolicy;

        /// <summary>The continuous zoom data (T659); meaningful when <see cref="CameraPolicy"/> is <see cref="LookCameraPolicy.Continuous"/>.</summary>
        public LookContinuousZoom ContinuousZoom => continuousZoom ?? (continuousZoom = new LookContinuousZoom());

        /// <summary>The lattice pitch of this profile (an unset or missing field reads as the F006 lattice). The layout that the world builds for this profile reads it.</summary>
        public LayoutPitch LayoutPitch => layoutPitch != null ? layoutPitch.ToPitch() : global::IdleFactory.Unity.Presentation.LayoutPitch.F006;

        public string EnvironmentFamily => environmentFamily;

        /// <summary>The <see cref="EnvironmentFamily"/> value of a look that draws its own floor, boundary, infrastructure and background through the site environment (T619, F007-A at a dense pitch).</summary>
        public const string SiteEnvironmentFamily = "f007-a-site";

        /// <summary>The <see cref="EnvironmentFamily"/> value of look B when it owns the site (T623: Blender renders at 128 PPU through the same planner and view).</summary>
        public const string SiteEnvironmentFamilyB = "f007-b-site";

        /// <summary>The <see cref="EnvironmentFamily"/> value of look C when it owns the site (T628: Blender renders at 96 PPU through the same planner and view).</summary>
        public const string SiteEnvironmentFamilyC = "f007-c-site";

        /// <summary>True when <paramref name="family"/> names a look that draws its own site environment.</summary>
        public static bool IsSiteFamily(string family) => family == SiteEnvironmentFamily || family == SiteEnvironmentFamilyB || family == SiteEnvironmentFamilyC;

        /// <summary>The site art of the look (A or B), or null when the look does not own the site.</summary>
        public SiteArtSet SiteArt => ownsSiteEnvironment ? SiteArtSet.ForFamily(environmentFamily) : null;

        /// <summary>True when the look owns the site: the world draws <see cref="SiteEnvironmentView"/> and the depot only, never the F006 deck, props, edges or links.</summary>
        public bool UsesSiteEnvironment => ownsSiteEnvironment;

        /// <summary>True when the profile draws machines from layers (look B).</summary>
        public bool HasLayeredMachines => layeredMachines != null && layeredMachines.Count > 0;

        /// <summary>The layered machines of the look, or null for a look that draws every machine as one sprite.</summary>
        public LayeredMachineSet LayeredMachines => HasLayeredMachines ? layeredMachines : null;

        /// <summary>Tooling hook (T623): binds the layered machines and their blend materials.</summary>
        public void ConfigureLayeredMachines(LayeredMachineBinding[] bindings, Material additive, Material multiply) =>
            layeredMachines = new LayeredMachineSet(bindings, additive, multiply);

        public string IndicatorSet => indicatorSet;

        /// <summary>The fixed on-screen size of the plated indicator in points (T656, R1), or 0 when the glyph keeps its authored size and scales with the camera.</summary>
        public float IndicatorScreenPoints => indicatorScreenPoints;

        /// <summary>The <see cref="IndicatorSet"/> value of a look that draws the F007 plated indicator family (<see cref="IndicatorGlyphs"/>) through <c>MachineIndicatorView</c>.</summary>
        public const string PlatedIndicatorSet = "f007-plated";

        /// <summary>True when the look draws the plated indicator family instead of the F006 badge.</summary>
        public bool UsesPlatedIndicators => indicatorSet == PlatedIndicatorSet;

        /// <summary>
        /// The cue anchors and keep-outs of this look (T611, AD-7): the F006 constants at the F006 pitch, otherwise derived from this profile's own
        /// <see cref="LayoutPitch"/> so that the indicator, the markers and the badge stay inside their own cell. Instance data, never a static.
        /// </summary>
        public CueAnchors CueAnchors => overridesUpgradeGlyphCentre
            ? CueAnchors.For(LayoutPitch).WithUpgradeGlyphCentrePixels(upgradeGlyphCentrePixels.x, upgradeGlyphCentrePixels.y)
            : CueAnchors.For(LayoutPitch);

        public string LightingMood => lightingMood;

        public static bool IsKnownId(string candidate) => Array.IndexOf(KnownIds, candidate) >= 0;

        /// <summary>
        /// The F006 profile exactly as <c>Assets/IdleFactory/Art/F007/Profiles/F006.asset</c> stores it: the scene's catalog, the static registry as its
        /// requirement table, 24 pixels per unit, point filtering, the integer camera and the 2D renderer. It reproduces today's look, so nothing about
        /// it is new. The bootstrap no longer creates it (T615): it reads the serialized asset and fails closed when none is assigned; tests use this factory.
        /// </summary>
        public static LookProfile CreateF006()
        {
            var profile = CreateInstance<LookProfile>();
            profile.name = F006Id;
            profile.usesShippedSceneCatalog = true;
            return profile;
        }

        /// <summary>A profile with its own catalog and table (a prototype, or a test profile). Fields not passed keep the F006 values.</summary>
        public static LookProfile Create(
            string profileId, bool prototype, PresentationSpriteCatalog catalog, LookProfileRequirementTable table, int pixelsPerUnit = 24)
        {
            var profile = CreateInstance<LookProfile>();
            profile.name = profileId;
            profile.id = profileId;
            profile.isPrototype = prototype;
            profile.usesShippedSceneCatalog = false;
            profile.spriteCatalog = catalog ?? new PresentationSpriteCatalog();
            profile.requirementTable = table ?? LookProfileRequirementTable.F006();
            profile.pixelsPerUnit = pixelsPerUnit;
            return profile;
        }

        /// <summary>Tooling hook (T618): the upgrade glyph centre of this look, in F006 art pixels from the footprint pivot (y up).</summary>
        public void ConfigureUpgradeGlyphCentre(int x, int y)
        {
            overridesUpgradeGlyphCentre = true;
            upgradeGlyphCentrePixels = new Vector2Int(x, y);
        }

        /// <summary>Test and tooling hook: gives the profile a lattice pitch (and with it a denser or arranged layout). Null restores the F006 lattice.</summary>
        public void ConfigureLayoutPitch(LayoutPitchSettings pitch) => layoutPitch = pitch ?? LayoutPitchSettings.F006();

        /// <summary>Tooling hook (T626): the mesh prefab set, the dev pipeline asset, the sort-order table and the mesh depth data of a profile that draws meshes.</summary>
        public void ConfigureMeshes(GameObject[] prefabs, ScriptableObject rendererAsset, SortOrderTable sorts, MeshDepthSettings depth)
        {
            meshSet = prefabs;
            worldRendererAsset = rendererAsset;
            sortOrders = sorts;
            meshDepth = depth;
        }

        /// <summary>Tooling hook (T627): binds one prefab per mesh machine key. T628: the bindings are the only store of the mesh set; the legacy set is cleared.</summary>
        public void ConfigureMeshMachines(MeshMachineBinding[] bindings)
        {
            meshMachines = bindings;
            if (bindings != null && bindings.Length > 0)
            {
                meshSet = null; // T628: the bindings are the one source of the mesh set
            }
        }

        /// <summary>Test and tooling hook for the fields that the factory methods do not take.</summary>
        public void ConfigureRendering(LookWorldRenderer renderer, LookCameraPolicy camera, LookFiltering filter)
        {
            worldRenderer = renderer;
            cameraPolicy = camera;
            filtering = filter;
        }

        /// <summary>
        /// Checks the fields that need no catalog. Returns the first problem, or null when the profile is sound. The pitch is checked against
        /// <paramref name="readableCellPoints"/>, the authored readable floor (the resolver passes the one it learned from <c>ZoomFor</c>).
        /// </summary>
        public string FirstProblem(float readableCellPoints = global::IdleFactory.Unity.Presentation.LayoutPitch.DefaultReadableCellPoints)
        {
            if (!IsKnownId(id))
            {
                return "unknown profile id";
            }

            if (pixelsPerUnit < 1)
            {
                return "pixelsPerUnit must be at least 1";
            }

            if (!(indicatorScreenPoints >= 0f) || float.IsInfinity(indicatorScreenPoints))
            {
                return "indicatorScreenPoints must be 0 (authored size) or a positive number of points";
            }

            if (usesShippedSceneCatalog && (isPrototype || id != F006Id))
            {
                return "only the shipped F006 profile may use the scene catalog";
            }

            if (!usesShippedSceneCatalog && spriteCatalog == null)
            {
                return "no sprite catalog";
            }

            if (ownsSiteEnvironment != IsSiteFamily(environmentFamily))
            {
                return "ownsSiteEnvironment and environmentFamily disagree: the flag must be set exactly when the family is '" + SiteEnvironmentFamily + "', '" + SiteEnvironmentFamilyB + "' or '" + SiteEnvironmentFamilyC + "'";
            }

            var layeredProblem = layeredMachines?.FirstProblem();
            if (layeredProblem != null)
            {
                return layeredProblem;
            }

            if (requirementTable == null)
            {
                return "no requirement table";
            }

            var tableProblem = requirementTable.FirstProblem();
            if (tableProblem != null)
            {
                return tableProblem;
            }

            var pitchProblems = LayoutPitch.Problems(readableCellPoints);
            if (pitchProblems.Count > 0)
            {
                return "layoutPitch: " + pitchProblems[0];
            }

            if (cameraPolicy == LookCameraPolicy.Continuous)
            {
                // T659 (M4, R15): only the mesh look may zoom continuously; every sprite look keeps the integer camera.
                if (!DrawsMeshes)
                {
                    return "the Continuous camera policy is allowed only for a profile that draws meshes";
                }

                var zoomProblem = ContinuousZoom.FirstProblem();
                if (zoomProblem != null)
                {
                    return zoomProblem;
                }
            }

            // F007 production lock (ADR-001/002/003): the shipped F007-C profile uses the Universal renderer.
            if (worldRenderer == LookWorldRenderer.Universal && !isPrototype && id != PrototypeCId)
            {
                return "only a prototype profile may name the Universal renderer";
            }

            if (DrawsMeshes && id != PrototypeCId)
            {
                return "only profile F007-C has a mesh set";
            }

            if (DrawsMeshes)
            {
                if (sortOrders == null)
                {
                    return "a profile with a mesh set needs a sort-order table";
                }

                var sortProblem = sortOrders.FirstProblem();
                if (sortProblem != null)
                {
                    return sortProblem;
                }

                if (meshDepth == null)
                {
                    return "a profile with a mesh set needs mesh depth data";
                }

                var depthProblem = meshDepth.FirstProblem();
                if (depthProblem != null)
                {
                    return depthProblem;
                }

                var bindingProblem = MeshBindingProblem();
                if (bindingProblem != null)
                {
                    return bindingProblem;
                }
            }

            return null;
        }
    }
}
