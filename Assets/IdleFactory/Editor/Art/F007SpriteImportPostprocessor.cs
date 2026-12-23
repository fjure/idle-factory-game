using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace IdleFactory.Editor.Art
{
    /// <summary>A prototype look folder of the F007 art (contracts/art-pipeline-v2.md).</summary>
    public enum F007Look
    {
        /// <summary>Direction A: pixel route, point filter, palette.</summary>
        A,

        /// <summary>Direction B: <c>render-hd</c> soft-alpha sprites.</summary>
        B,

        /// <summary>Direction C: <c>render-hd</c> environment sprites (the machines are meshes).</summary>
        C,
    }

    /// <summary>The import settings of one look.</summary>
    public readonly struct F007LookImport
    {
        public F007LookImport(int ppu, FilterMode filter, int mipLevels, bool tightMesh, TextureImporterFormat androidFormat, TextureImporterFormat windowsFormat,
            bool halfResolutionLayers = false)
        {
            HalfResolutionLayers = halfResolutionLayers;
            Ppu = ppu;
            Filter = filter;
            MipLevels = mipLevels;
            TightMesh = tightMesh;
            AndroidFormat = androidFormat;
            WindowsFormat = windowsFormat;
        }

        /// <summary>Art pixels per world unit, so that one cell stays one world unit.</summary>
        public int Ppu { get; }

        public FilterMode Filter { get; }

        /// <summary>Mip levels the look uses; 0 means mipmaps are off (TA-7: limited mips).</summary>
        public int MipLevels { get; }

        /// <summary>Soft-alpha looks use tight meshes to cut overdraw (TA-7); the pixel look uses full rects.</summary>
        public bool TightMesh { get; }

        public TextureImporterFormat AndroidFormat { get; }

        public TextureImporterFormat WindowsFormat { get; }

        /// <summary>
        /// True when the shadow and emissive layers are stored at half the resolution of the body, on the same canvas rectangle and pivot (direction B, brief B
        /// sections 5, 6 and 13.2, levers L1, L2 and L4): they import at half the PPU, so a half-resolution pixel covers two by two body pixels, and the emissive
        /// layer uses ASTC 4x4 (1 byte per pixel) on Android because ASTC 6x6 bands a soft glow (TA-5).
        /// </summary>
        public bool HalfResolutionLayers { get; }

        /// <summary>Sprite Atlas padding: at least 2, and at least 2^MipLevels so a mip never bleeds a neighbour (TA-7).</summary>
        public int AtlasPadding => Math.Max(2, 1 << MipLevels);
    }

    /// <summary>
    /// T613 (FR-019, FR-034; research R14 amendments TA-4 to TA-8): per-look import rules for F007 art, and the path rules that keep them away from every
    /// F004 and F006 asset. Pure and testable; the postprocessor and the atlas settings only apply what is decided here.
    /// </summary>
    /// <remarks>
    /// Assumptions recorded in tools/art-pipeline/README-v2.md: PPU per look follows R05 (A 48, B 128); C draws at 96 (T628: its 2D floor and
    /// environment are rendered at the lower density that its pitch and lit-floor cost call for, brief C section 6). Mips stay off in M2 (limited to zero) until the M2 measurement says otherwise.
    /// </remarks>
    public static class F007ImportRules
    {
        public const string ArtRoot = "Assets/IdleFactory/Art/F007";
        public const string PrototypeRoot = ArtRoot + "/Prototype";

        /// <summary>The shipped F007 art (T673): look C and the indicator glyphs moved here from the prototype folder when F007-C became the shipped look.</summary>
        public const string ProductionRoot = ArtRoot + "/Production";

        /// <summary>
        /// The look-independent indicator glyphs (T611, R10) live beside the looks, in <c>Production/Indicators/</c>. They are authored at their final size on a
        /// 24 px per unit scale (a 26 px plate is 26/24 world units under every look), so they import at <see cref="IndicatorPpu"/> and not at the look's PPU.
        /// </summary>
        public const string IndicatorRoot = ProductionRoot + "/Indicators";

        /// <summary>Art pixels per world unit of the indicator glyphs (<c>IndicatorGlyphs.PlateSizePixels</c> pixels span 26/24 world units).</summary>
        public const int IndicatorPpu = 24;

        /// <summary>Filename markers: the shadow pass is a single-channel mask, the normal pass is data.</summary>
        public const string ShadowMarker = ".shadow.";
        public const string NormalMarker = ".normal.";

        /// <summary>Filename marker of the emissive mask layer (T621): additive, half resolution under look B.</summary>
        public const string EmissiveMarker = ".emissive.";

        public static F007LookImport For(F007Look look)
        {
            switch (look)
            {
                case F007Look.A:
                    return new F007LookImport(48, FilterMode.Point, 0, false, TextureImporterFormat.RGBA32, TextureImporterFormat.RGBA32);
                case F007Look.B:
                    return new F007LookImport(128, FilterMode.Bilinear, 0, true, TextureImporterFormat.ASTC_6x6, TextureImporterFormat.BC7, true);
                case F007Look.C:
                    // T628: look C draws its 2D world (floor, environment, slots, effects) at 96 PPU, the pitch of its layout (2.9166667 x 2.25 world units over 280 x 216 px tiles).
                    return new F007LookImport(96, FilterMode.Bilinear, 0, true, TextureImporterFormat.ASTC_6x6, TextureImporterFormat.BC7);
                default:
                    throw new ArgumentOutOfRangeException(nameof(look));
            }
        }

        /// <summary>True for a PNG under the F007 art path, and only there.</summary>
        public static bool IsGovernedPath(string assetPath)
        {
            return !string.IsNullOrEmpty(assetPath)
                && assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                && assetPath.StartsWith(ArtRoot + "/", StringComparison.Ordinal);
        }

        /// <summary>
        /// The look of a governed path: the folder directly under <c>Art/F007/Prototype/</c> or <c>Art/F007/Production/</c> (<c>A</c>, <c>B</c> or <c>C</c>). False for any other path,
        /// which includes every F004 and F006 asset.
        /// </summary>
        public static bool TryGetLook(string assetPath, out F007Look look)
        {
            look = F007Look.A;
            if (!IsGovernedPath(assetPath))
            {
                return false;
            }

            var root = assetPath.StartsWith(PrototypeRoot + "/", StringComparison.Ordinal) ? PrototypeRoot
                : assetPath.StartsWith(ProductionRoot + "/", StringComparison.Ordinal) ? ProductionRoot
                : null;
            if (root == null)
            {
                return false;
            }

            var rest = assetPath.Substring(root.Length + 1);
            var slash = rest.IndexOf('/');
            return slash > 0 && Enum.TryParse(rest.Substring(0, slash), false, out look) && Enum.IsDefined(typeof(F007Look), look);
        }

        /// <summary>True for a PNG under <see cref="IndicatorRoot"/>.</summary>
        public static bool IsIndicatorPath(string assetPath) =>
            IsGovernedPath(assetPath) && assetPath.StartsWith(IndicatorRoot + "/", StringComparison.Ordinal);

        /// <summary>The import rules of the indicator glyphs: point filter, no mips, uncompressed RGBA32 on both platforms, full rect (a pixel-exact plate).</summary>
        public static F007LookImport IndicatorImport() =>
            new F007LookImport(IndicatorPpu, FilterMode.Point, 0, false, TextureImporterFormat.RGBA32, TextureImporterFormat.RGBA32);

        /// <summary>
        /// The sibling manifest files that may carry the pivot of a PNG, most specific first: <c>&lt;stem&gt;.manifest.json</c>, then, for a frame
        /// <c>&lt;asset&gt;_NN.png</c> of an animation, <c>&lt;asset&gt;.manifest.json</c> (one manifest row per frame set; all its frames share the pivot).
        /// </summary>
        public static System.Collections.Generic.List<string> ManifestCandidates(string assetPath)
        {
            var result = new System.Collections.Generic.List<string>();
            var folder = Path.GetDirectoryName(assetPath) ?? string.Empty;
            var name = Path.GetFileName(assetPath);
            var dot = name.IndexOf('.');
            var stem = dot > 0 ? name.Substring(0, dot) : name;
            result.Add(Path.Combine(folder, stem + ".manifest.json").Replace('\\', '/'));
            var underscore = stem.LastIndexOf('_');
            if (underscore > 0 && underscore < stem.Length - 1 && int.TryParse(stem.Substring(underscore + 1), out _))
            {
                result.Add(Path.Combine(folder, stem.Substring(0, underscore) + ".manifest.json").Replace('\\', '/'));
            }

            return result;
        }

        /// <summary>The environment folders whose pieces are drawn as tiled runs (floor, ground, kerbs, walls, gantry, rails and the sky): the slot plates, marks, deposits and effects are single sprites and keep the look's mesh type.</summary>
        public static readonly string[] TiledEnvironmentFolders = { "Floor", "Boundary", "Infrastructure", "Background" };

        /// <summary>
        /// T623: Unity tiles only a sprite with a full-rect mesh, so a path under <c>/Environment/&lt;tiled folder&gt;/</c> imports full-rect even for a look that otherwise uses tight meshes (B; the C
        /// environment folders of T628 follow the same names). Other environment folders and the machine layers keep their mesh type.
        /// </summary>
        public static bool UsesFullRectMesh(string assetPath)
        {
            foreach (var folder in TiledEnvironmentFolders)
            {
                if (assetPath.IndexOf("/Environment/" + folder + "/", StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsShadowPass(string assetPath) => assetPath.IndexOf(ShadowMarker, StringComparison.OrdinalIgnoreCase) >= 0;

        public static bool IsNormalPass(string assetPath) => assetPath.IndexOf(NormalMarker, StringComparison.OrdinalIgnoreCase) >= 0;

        public static bool IsEmissivePass(string assetPath) => assetPath.IndexOf(EmissiveMarker, StringComparison.OrdinalIgnoreCase) >= 0;

        /// <summary>The art pixels per world unit of a PNG: half the look's PPU for the shadow and emissive layers of a look that stores them at half resolution.</summary>
        public static int PpuOf(F007LookImport rules, string assetPath) =>
            rules.HalfResolutionLayers && (IsShadowPass(assetPath) || IsEmissivePass(assetPath)) ? rules.Ppu / 2 : rules.Ppu;

        [Serializable]
        private sealed class PivotRow
        {
            public float[] pivot;
        }

        /// <summary>Reads the normalised pivot (origin bottom-left) from a render-hd manifest row.</summary>
        public static bool TryReadPivot(string manifestJson, out Vector2 pivot)
        {
            pivot = new Vector2(0.5f, 0.5f);
            if (string.IsNullOrEmpty(manifestJson))
            {
                return false;
            }

            var row = JsonUtility.FromJson<PivotRow>(manifestJson);
            if (row == null || row.pivot == null || row.pivot.Length != 2 || row.pivot[0] < 0f || row.pivot[0] > 1f || row.pivot[1] < 0f || row.pivot[1] > 1f)
            {
                return false;
            }

            pivot = new Vector2(row.pivot[0], row.pivot[1]);
            return true;
        }

        /// <summary>Writes the look's rules into an importer. The caller decides whether the path is governed.</summary>
        public static void Apply(TextureImporter importer, F007Look look, string assetPath, Vector2? pivot) =>
            Apply(importer, For(look), assetPath, pivot);

        /// <summary>Writes explicit rules (a look's, or <see cref="IndicatorImport"/>) into an importer.</summary>
        public static void Apply(TextureImporter importer, F007LookImport rules, string assetPath, Vector2? pivot)
        {
            var shadow = IsShadowPass(assetPath);
            var emissive = IsEmissivePass(assetPath) && rules.HalfResolutionLayers;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PpuOf(rules, assetPath);
            importer.filterMode = rules.Filter;
            importer.mipmapEnabled = rules.MipLevels > 0;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.crunchedCompression = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = !shadow;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.isReadable = false;
            importer.sRGBTexture = !IsNormalPass(assetPath) && !shadow;
            importer.maxTextureSize = 2048;

            var android = shadow ? TextureImporterFormat.Alpha8 : emissive ? TextureImporterFormat.ASTC_4x4 : rules.AndroidFormat;
            var windows = shadow ? TextureImporterFormat.Alpha8 : rules.WindowsFormat;
            var compressed = !shadow && rules.AndroidFormat != TextureImporterFormat.RGBA32;
            importer.textureCompression = compressed ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed;
            SetPlatform(importer, "Android", android, compressed);
            SetPlatform(importer, "Standalone", windows, compressed);

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = rules.TightMesh && !UsesFullRectMesh(assetPath) ? SpriteMeshType.Tight : SpriteMeshType.FullRect;
            if (pivot.HasValue)
            {
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot.Value;
            }

            importer.SetTextureSettings(settings);
            if (pivot.HasValue)
            {
                importer.spritePivot = pivot.Value;
            }
        }

        private static void SetPlatform(TextureImporter importer, string platform, TextureImporterFormat format, bool compressed)
        {
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = platform,
                overridden = true,
                maxTextureSize = 2048,
                format = format,
                textureCompression = compressed ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed,
                crunchedCompression = false,
            });
        }
    }

    /// <summary>
    /// T613: Sprite Atlas v2 settings per family and look (<c>Assets/IdleFactory/Art/F007/Atlases/&lt;look&gt;/&lt;family&gt;.spriteatlasv2</c>). The page rule in
    /// force stays the F004 one, at most 512 x 512 (1 MiB of RGBA32), until the T614 sweep passes on the Pixel and the owner accepts a change at M4. Compressed
    /// looks cap at the same page size, so their GPU memory is below the budget as well.
    /// </summary>
    public static class F007SpriteAtlasSettings
    {
        public const string AtlasFolder = F007ImportRules.ArtRoot + "/Atlases";

        /// <summary>The page cap in force; deliberately the F004 constants, so raising it is a change to one place and to its test.</summary>
        public const int MaxPageSize = F004SpriteAtlasSettings.MaxPageSize;

        public static int MaxPageBytes => F004SpriteAtlasSettings.MaxPageBytes;

        /// <summary>RGBA32-equivalent bytes of a square page (the unit of the page rule).</summary>
        public static int PageBytes(int pageSize) => pageSize * pageSize * 4;

        /// <summary>The atlas asset path of a family: <c>&lt;folder&gt;/&lt;look&gt;/&lt;family&gt;.spriteatlasv2</c> (one atlas per family and look).</summary>
        public static string AtlasPath(F007Look look, string family, string folder = AtlasFolder)
        {
            return folder + "/" + look + "/" + family + F004SpriteAtlasSettings.AtlasExtension;
        }

        /// <summary>A family key is lower-case letters, digits and hyphens, starting with a letter or digit.</summary>
        public static bool IsValidFamily(string family)
        {
            return !string.IsNullOrEmpty(family) && System.Text.RegularExpressions.Regex.IsMatch(family, "^[a-z0-9][a-z0-9-]*$");
        }

        /// <summary>
        /// Creates (or reconfigures) the Sprite Atlas v2 of one family in one look and packs the given folders or sprites into it, mirroring
        /// <see cref="F004SpriteAtlasSettings.CreateFamilyAtlas"/>. Pages stay at 512 px (1 MiB of RGBA32) and padding follows the look. The result is
        /// validated and an invalid atlas throws, so a family can never ship with a page plan the rules forbid. Not called by any build step yet: the
        /// production families arrive with their art (M5), and <paramref name="folder"/> exists so tests can work outside <c>Art/F007</c>.
        /// </summary>
        public static UnityEditor.U2D.SpriteAtlasImporter CreateFamilyAtlas(F007Look look, string family, string folder, params UnityEngine.Object[] packables)
        {
            if (!IsValidFamily(family))
            {
                throw new System.ArgumentException("family must be lower-case letters, digits and hyphens: '" + family + "'", nameof(family));
            }

            if (PageBytes(MaxPageSize) > MaxPageBytes)
            {
                throw new System.InvalidOperationException("the page cap " + MaxPageSize + " exceeds the page budget of " + MaxPageBytes + " B");
            }

            var path = AtlasPath(look, family, folder);
            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace((char)92, '/'));
            if (AssetImporter.GetAtPath(path) == null)
            {
                var asset = new UnityEditor.U2D.SpriteAtlasAsset();
                if (packables != null && packables.Length > 0)
                {
                    asset.Add(packables);
                }

                UnityEditor.U2D.SpriteAtlasAsset.Save(asset, path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }

            var importer = (UnityEditor.U2D.SpriteAtlasImporter)AssetImporter.GetAtPath(path);
            Configure(importer, look);
            importer.SaveAndReimport();
            importer = (UnityEditor.U2D.SpriteAtlasImporter)AssetImporter.GetAtPath(path);
            var problems = Validate(importer, look);
            if (problems.Count > 0)
            {
                throw new System.InvalidOperationException("F007 atlas " + path + " is invalid: " + string.Join("; ", problems));
            }

            return importer;
        }

        /// <summary>Same as the explicit-folder overload, in the production folder <see cref="AtlasFolder"/>.</summary>
        public static UnityEditor.U2D.SpriteAtlasImporter CreateFamilyAtlas(F007Look look, string family, params UnityEngine.Object[] packables)
        {
            return CreateFamilyAtlas(look, family, AtlasFolder, packables);
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            var parent = System.IO.Path.GetDirectoryName(folder).Replace((char)92, '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
        }

        /// <summary>Writes the look's atlas settings into an importer (does not save).</summary>
        public static void Configure(UnityEditor.U2D.SpriteAtlasImporter importer, F007Look look)
        {
            var rules = F007ImportRules.For(look);
            importer.packingSettings = new UnityEditor.U2D.SpriteAtlasPackingSettings
            {
                blockOffset = 1,
                padding = rules.AtlasPadding,
                enableRotation = false,
                enableTightPacking = rules.TightMesh,
                enableAlphaDilation = rules.Filter != FilterMode.Point,
            };
            importer.textureSettings = new UnityEditor.U2D.SpriteAtlasTextureSettings
            {
                readable = false,
                generateMipMaps = rules.MipLevels > 0,
                sRGB = true,
                filterMode = rules.Filter,
                anisoLevel = 0,
            };
            Set(importer, "DefaultTexturePlatform", rules.WindowsFormat);
            Set(importer, "Standalone", rules.WindowsFormat);
            Set(importer, "Android", rules.AndroidFormat);
        }

        private static void Set(UnityEditor.U2D.SpriteAtlasImporter importer, string platform, TextureImporterFormat format)
        {
            importer.SetPlatformSettings(new TextureImporterPlatformSettings
            {
                name = platform,
                overridden = true,
                maxTextureSize = MaxPageSize,
                format = format,
                textureCompression = format == TextureImporterFormat.RGBA32 ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed,
                crunchedCompression = false,
            });
        }

        /// <summary>Violations of the look's atlas contract; empty when the importer matches.</summary>
        public static System.Collections.Generic.List<string> Validate(UnityEditor.U2D.SpriteAtlasImporter importer, F007Look look)
        {
            var rules = F007ImportRules.For(look);
            var problems = new System.Collections.Generic.List<string>();
            if (importer.packingSettings.padding < rules.AtlasPadding)
            {
                problems.Add("padding " + importer.packingSettings.padding + " (needs at least " + rules.AtlasPadding + ")");
            }

            if (importer.textureSettings.filterMode != rules.Filter)
            {
                problems.Add("filter " + importer.textureSettings.filterMode + " (expected " + rules.Filter + ")");
            }

            foreach (var platform in F004SpriteAtlasSettings.Platforms)
            {
                var s = importer.GetPlatformSettings(platform);
                if (!s.overridden)
                {
                    problems.Add(platform + ": no explicit override");
                }
                else if (s.maxTextureSize > MaxPageSize)
                {
                    problems.Add(platform + ": max page " + s.maxTextureSize + " (limit " + MaxPageSize + ")");
                }
            }

            return problems;
        }
    }

    /// <summary>
    /// T613: applies <see cref="F007ImportRules"/> to every PNG under <c>Assets/IdleFactory/Art/F007/Prototype/&lt;A|B|C&gt;/</c> and to nothing else.
    /// F004 and F006 PNGs keep their own postprocessors and their .meta files unchanged. The pivot comes from the render-hd manifest row next to the PNG
    /// (<c>&lt;asset&gt;.manifest.json</c>) when present.
    /// </summary>
    public sealed class F007SpriteImportPostprocessor : AssetPostprocessor
    {
        /// <summary>Raise on every rule change so Unity re-imports every governed PNG.</summary>
        public const uint PostprocessorVersion = 2;

        public override uint GetVersion() => PostprocessorVersion;

        private void OnPreprocessTexture()
        {
            if (!F007ImportRules.IsGovernedPath(assetPath) || F007CMeshImport.IsMeshAsset(assetPath))
            {
                // The C mesh textures (Production/C/Mesh) are not sprites; F007CMeshImport owns them (T626).
                return;
            }

            if (F007ImportRules.IsIndicatorPath(assetPath))
            {
                // T617: the look-independent glyph family (centre pivot, 24 px per unit).
                F007ImportRules.Apply((TextureImporter)assetImporter, F007ImportRules.IndicatorImport(), assetPath, new Vector2(0.5f, 0.5f));
                return;
            }

            if (!F007ImportRules.TryGetLook(assetPath, out var look))
            {
                Debug.LogWarning("F007 import skipped " + assetPath + ": the PNG is not inside a look folder " + F007ImportRules.PrototypeRoot + "/<A|B|C>/ or " + F007ImportRules.ProductionRoot + "/<A|B|C>/.");
                return;
            }

            Vector2? pivot = null;
            foreach (var manifest in F007ImportRules.ManifestCandidates(assetPath))
            {
                context.DependsOnSourceAsset(manifest);
                if (pivot == null && File.Exists(manifest) && F007ImportRules.TryReadPivot(File.ReadAllText(manifest), out var read))
                {
                    pivot = read;
                }
            }

            F007ImportRules.Apply((TextureImporter)assetImporter, look, assetPath, pivot);
        }
    }
}
