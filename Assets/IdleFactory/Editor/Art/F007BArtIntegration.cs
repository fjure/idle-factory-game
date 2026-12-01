using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using UnityEditor;
using UnityEngine;

namespace IdleFactory.Editor.Art
{
    /// <summary>
    /// T621 (F007, direction B; FR-008, FR-020, FR-021): the reproducible import of the first machine of look B and the <c>F007-B</c> look profile that names it.
    /// One run (1) copies the Miner layers (<c>art-source/f007/prototype/B/miner/layers</c>: the static base, the 14-frame overlay strip, the half-resolution emissive
    /// mask and shadow) into <c>Art/F007/Prototype/B/Machines/Miner/</c> with the sibling manifest rows the postprocessor reads for the pivot; the look-B rules
    /// (<see cref="F007ImportRules"/>) apply 128 PPU, bilinear, tight meshes, ASTC 6x6 on Android and BC7 on Windows to the body layers, and half the PPU, ASTC 4x4 and
    /// Alpha8 to the emissive and shadow layers; (2) creates the Sprite Atlas v2 of the beauty family (base and overlay frames; the emissive and shadow layers have
    /// their own formats and stay standalone textures); (3) builds <c>Art/F007/Profiles/F007-B.asset</c>, a prototype <see cref="LookProfile"/> whose requirement table
    /// lists exactly the keys that exist so far, with the glyphs of T611 shared with look A. The profile fails closed when a key is missing or has the wrong size.
    /// The runtime layer view that draws overlay, emissive and shadow around the base is not part of T621: the existing machine view draws the one key it asks for.
    /// Batch entry: <c>-executeMethod IdleFactory.Editor.Art.F007BArtIntegration.RunFromCommandLine</c> (optional <c>-f007bSteps import,atlas,profile</c>).
    /// </summary>
    public static class F007BArtIntegration
    {
        public const string SourceRoot = "art-source/f007/prototype/B/miner";
        public const string MachineFolder = F007ImportRules.PrototypeRoot + "/B/Machines/Miner";
        public const string ProfileFolder = F007ImportRules.ArtRoot + "/Profiles";
        public const string ProfilePath = ProfileFolder + "/F007-B.asset";
        public const string MinerAtlasFamily = "b-miner";
        public const string Asset = "f007-b-miner";

        /// <summary>The catalog keys of the four layers. The body key is the one the machine view draws for a Miner (shared with F006).</summary>
        public const string BaseKey = "F003-MACHINE-MINER";

        public const string OverlayKey = "F007-B-MACHINE-MINER-OVERLAY";
        public const string EmissiveKey = "F007-B-MACHINE-MINER-EMISSIVE";
        public const string ShadowKey = "F007-B-MACHINE-MINER-SHADOW";

        public const int Ppu = 128;

        public static string BasePath => MachineFolder + "/" + Asset + ".base.png";

        public static string EmissivePath => MachineFolder + "/" + Asset + ".emissive.png";

        public static string ShadowPath => MachineFolder + "/" + Asset + ".shadow.png";

        public static string OverlayPath(int index) => MachineFolder + "/" + Asset + "-overlay_" + index.ToString("00") + ".png";

        [Serializable]
        public sealed class LayerFile
        {
            public string file;
            public string sha256;
        }

        [Serializable]
        public sealed class LayerEntry
        {
            public string assetId;
            public string key;
            public string layer;
            public int ppu;
            public int fps;
            public int frames;
            public int[] canvas;
            public float[] pivot;
            public float[] originFromPivotPx;
            public int[] offsetInBaseCanvasPx;
            public int[] multiplyTint;
            public float shadowStrengthCap;
            public LayerFile[] files;
        }

        [Serializable]
        public sealed class LayerManifest
        {
            public LayerEntry[] entries;
        }

        [Serializable]
        private sealed class FrameManifestRow
        {
            public string assetId;
            public string key;
            public int ppu;
            public int fps;
            public int[] canvas;
            public float[] pivot;
        }

        public static LayerManifest ReadManifest() => JsonUtility.FromJson<LayerManifest>(File.ReadAllText(SourceRoot + "/manifest.json"));

        public static LayerEntry EntryOf(LayerManifest manifest, string layer) => manifest.entries.First(e => e.layer == layer);

        /// <summary>
        /// The requirement rows of the B keys that exist now: the four Miner layers and the six glyphs. The sizes and pivots are the manifest's own, so the table is
        /// derived from the pipeline output and never typed twice. Every row is required.
        /// </summary>
        public static List<PresentationSpriteRequirement> Requirements()
        {
            var manifest = ReadManifest();
            var rows = new List<PresentationSpriteRequirement>();
            foreach (var entry in manifest.entries)
            {
                rows.Add(new PresentationSpriteRequirement(
                    entry.key, entry.canvas[0] / (float)entry.ppu, entry.canvas[1] / (float)entry.ppu, entry.pivot[0], entry.pivot[1], entry.frames, entry.frames, true,
                    entry.layer == "base"));
            }

            const float Plate = IndicatorGlyphs.PlateSizePixels / (float)F007ImportRules.IndicatorPpu;
            foreach (var key in IndicatorGlyphs.AllKeys)
            {
                rows.Add(new PresentationSpriteRequirement(key, Plate, Plate, 0.5f, 0.5f, 1, 1, true, false));
            }

            return rows;
        }

        public static void RunFromCommandLine()
        {
            try
            {
                var arguments = Environment.GetCommandLineArgs();
                var steps = new[] { "import", "atlas", "profile" };
                for (var i = 0; i + 1 < arguments.Length; i++)
                {
                    if (arguments[i] == "-f007bSteps")
                    {
                        steps = arguments[i + 1].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                    }
                }

                Run(steps);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        public static void Run(IEnumerable<string> steps)
        {
            var set = new HashSet<string>(steps, StringComparer.Ordinal);
            if (set.Contains("import"))
            {
                ImportSources();
            }

            if (set.Contains("atlas"))
            {
                CreateMinerAtlas();
            }

            if (set.Contains("profile"))
            {
                BuildProfile();
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[F007BArtIntegration] done: steps " + string.Join(",", set));
        }

        /// <summary>Copies the layers byte for byte (each hash is checked against the manifest) and writes the sibling manifest rows; the postprocessor imports them at the refresh.</summary>
        public static void ImportSources()
        {
            Directory.CreateDirectory(MachineFolder);
            var manifest = ReadManifest();
            foreach (var entry in manifest.entries)
            {
                var row = new FrameManifestRow { assetId = entry.assetId, key = entry.key, ppu = entry.ppu, fps = entry.fps, canvas = entry.canvas, pivot = entry.pivot };
                // The base, emissive and shadow layers share the stem f007-b-miner (the postprocessor reads up to the first dot) and the one pivot; the overlay frames
                // share f007-b-miner-overlay.manifest.json with their own centre pivot.
                var manifestName = entry.layer == "overlay" ? Asset + "-overlay.manifest.json" : Asset + ".manifest.json";
                if (entry.layer != "overlay" || !File.Exists(MachineFolder + "/" + manifestName))
                {
                    File.WriteAllText(MachineFolder + "/" + manifestName, JsonUtility.ToJson(row, true) + "\n");
                }

                foreach (var frame in entry.files)
                {
                    CopyBytes(SourceRoot + "/" + frame.file, MachineFolder + "/" + Path.GetFileName(frame.file), frame.sha256);
                }
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static void CopyBytes(string source, string destination, string expectedSha256)
        {
            var bytes = File.ReadAllBytes(source);
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                var hex = string.Concat(sha.ComputeHash(bytes).Select(b => b.ToString("x2")));
                if (!string.Equals(hex, expectedSha256, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("The hash of " + source + " differs from its manifest row.");
                }
            }

            if (!File.Exists(destination) || !File.ReadAllBytes(destination).SequenceEqual(bytes))
            {
                File.WriteAllBytes(destination, bytes);
            }
        }

        private static Sprite Load(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new InvalidOperationException("No sprite at " + path + ": run the import step first.");
            }

            return sprite;
        }

        /// <summary>The beauty sprites of the Miner (the base and the overlay frames): the packables of the atlas.</summary>
        public static List<Sprite> BeautySprites(int overlayFrames)
        {
            var sprites = new List<Sprite> { Load(BasePath) };
            sprites.AddRange(Enumerable.Range(0, overlayFrames).Select(i => Load(OverlayPath(i))));
            return sprites;
        }

        /// <summary>
        /// The Sprite Atlas v2 of the beauty family: the base and the overlay frames, bilinear, no mips, compressed per platform, padding 2, pages of at most 512 x 512 (1 MiB as
        /// RGBA32). The emissive and shadow layers are not packed (own formats). Reports the packed pages.
        /// </summary>
        public static void CreateMinerAtlas()
        {
            var manifest = ReadManifest();
            var packables = BeautySprites(EntryOf(manifest, "overlay").frames).Cast<UnityEngine.Object>().ToArray();
            F007SpriteAtlasSettings.CreateFamilyAtlas(F007Look.B, MinerAtlasFamily, F007ImportRules.PrototypeRoot, packables);
            var path = F007SpriteAtlasSettings.AtlasPath(F007Look.B, MinerAtlasFamily, F007ImportRules.PrototypeRoot);
            var atlas = AssetDatabase.LoadAssetAtPath<UnityEngine.U2D.SpriteAtlas>(path);
            if (atlas == null)
            {
                Debug.LogWarning("[F007BArtIntegration] the atlas " + path + " could not be loaded as a SpriteAtlas; page sizes are not reported.");
                return;
            }

            try
            {
                UnityEditor.U2D.SpriteAtlasUtility.PackAtlases(new[] { atlas }, EditorUserBuildSettings.activeBuildTarget);
                var pages = AssetDatabase.LoadAllAssetRepresentationsAtPath(path).OfType<Texture2D>().ToArray();
                var bytes = 0L;
                var sizes = new List<string>();
                foreach (var page in pages)
                {
                    sizes.Add(page.width + "x" + page.height);
                    bytes += (long)page.width * page.height * 4;
                }

                Debug.Log("[F007BArtIntegration] atlas " + MinerAtlasFamily + ": sprites " + atlas.spriteCount + ", pages " + pages.Length + " (" + string.Join(", ", sizes)
                          + "), " + (bytes / (1024.0 * 1024.0)).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " MiB as RGBA32");
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[F007BArtIntegration] packing the atlas for the page report failed (" + exception.GetType().Name + "): " + exception.Message);
            }
        }

        /// <summary>Builds or updates <see cref="ProfilePath"/>: the F007-B prototype profile (isPrototype, 128 PPU, bilinear, the plated indicator set) over the B keys that exist.</summary>
        public static LookProfile BuildProfile()
        {
            var manifest = ReadManifest();
            var table = LookProfileRequirementTable.FromRows(Requirements());
            var overlay = EntryOf(manifest, "overlay");
            var entries = new List<PresentationSpriteEntry>
            {
                new PresentationSpriteEntry(BaseKey, Load(BasePath)),
                new PresentationSpriteEntry(OverlayKey, Enumerable.Range(0, overlay.frames).Select(i => Load(OverlayPath(i))), overlay.fps),
                new PresentationSpriteEntry(EmissiveKey, Load(EmissivePath)),
                new PresentationSpriteEntry(ShadowKey, Load(ShadowPath)),
            };
            foreach (var id in F007AArtIntegration.GlyphAssetIds)
            {
                entries.Add(new PresentationSpriteEntry(F007AArtIntegration.GlyphKeyOf(id), Load(F007AArtIntegration.GlyphPath(id))));
            }

            var catalog = new PresentationSpriteCatalog();
            catalog.UseRequirementTable(table);
            catalog.Configure(entries);
            if (!catalog.IsValid)
            {
                throw new InvalidOperationException("The F007-B catalog is invalid: " + catalog.Error);
            }

            var built = LookProfile.Create(LookProfile.PrototypeBId, true, catalog, table, Ppu);
            built.ConfigureRendering(LookWorldRenderer.Renderer2D, LookCameraPolicy.IntegerScale, LookFiltering.Bilinear);
            var serialized = new SerializedObject(built);
            serialized.FindProperty("indicatorSet").stringValue = LookProfile.PlatedIndicatorSet;
            serialized.FindProperty("environmentFamily").stringValue = "f007-b-deck";
            serialized.FindProperty("lightingMood").stringValue = "neutral-cool dusk, key upper left, lamps through an additive emissive mask without bloom, soft multiply shadow layer (prototype build only)";
            serialized.ApplyModifiedPropertiesWithoutUndo();

            if (!AssetDatabase.IsValidFolder(ProfileFolder))
            {
                AssetDatabase.CreateFolder(F007ImportRules.ArtRoot, "Profiles");
            }

            var existing = AssetDatabase.LoadAssetAtPath<LookProfile>(ProfilePath);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(built, ProfilePath);
                return built;
            }

            EditorUtility.CopySerialized(built, existing);
            EditorUtility.SetDirty(existing);
            UnityEngine.Object.DestroyImmediate(built);
            return existing;
        }

        /// <summary>The first problem of the B profile asset as saved (null when it resolves): used by the test and by the batch log.</summary>
        public static string ProfileProblem()
        {
            var profile = AssetDatabase.LoadAssetAtPath<LookProfile>(ProfilePath);
            if (profile == null)
            {
                return "no profile asset at " + ProfilePath;
            }

            var problem = profile.FirstProblem();
            if (problem != null)
            {
                return problem;
            }

            profile.SpriteCatalog.UseRequirementTable(profile.RequirementTable);
            return profile.SpriteCatalog.Validate() ? null : profile.SpriteCatalog.Error;
        }
    }
}
