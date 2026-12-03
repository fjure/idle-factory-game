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

        /// <summary>T623: the pipeline folder of the environment, slot, deposit and effect families and the Unity folder that holds them (look B, route render-hd for the 3D pieces, scripted for the rest).</summary>
        public const string EnvironmentSource = "art-source/f007/prototype/B/environment";

        public const string EnvironmentRoot = F007ImportRules.PrototypeRoot + "/B/Environment";

        /// <summary>The blend materials of the emissive and shadow layers: the two materials of the layered machine view (shared with the dev showcase).</summary>
        public const string AdditiveMaterialPath = "Assets/IdleFactory/DevTools/Rendering/F007LayerAdditive.mat";

        public const string MultiplyMaterialPath = "Assets/IdleFactory/DevTools/Rendering/F007LayerMultiply.mat";

        /// <summary>The environment families: pipeline folder name to Unity folder name.</summary>
        public static readonly (string Source, string Unity)[] EnvironmentFolders =
        {
            ("floor", "Floor"), ("boundary", "Boundary"), ("infra", "Infrastructure"), ("background", "Background"), ("slots", "Slots"), ("marks", "Marks"), ("deposits", "Deposits"), ("fx", "Effects"),
        };

        /// <summary>Which environment families are canvas layers (placed on the footprint pivot of a slot): the plates and the marks drawn over them. The rest sit on their own anchor.</summary>
        private static bool IsCanvasFamily(string source) => source == "slots" || source == "marks";

        /// <summary>
        /// T622 (checkpoint 2, parent scope 2): the upgrade glyph of look B is centred at (-8, -8) F006 art pixels from the footprint pivot (y up), at the front of the footprint on the plinth.
        /// For Smelter, Press, Assembler and Depot the 26 px plate covers no moving overlay pixel; for the T621 Miner it does not hold: the carriage sweep reaches the deck front and about 13 percent of
        /// the plate lies over it (known gap, B.md 9.3; the counts before and after are in <c>art-source/f007/prototype/B/machines/glyph.json</c>). The one value of this constant, the <c>F007-B</c> profile asset and the <c>upgradeGlyphAnchor</c> of every B manifest (5.333 px per F006 px at 128 PPU).
        /// </summary>
        public const int UpgradeGlyphCentreXF006Pixels = -8;

        public const int UpgradeGlyphCentreYF006Pixels = -8;

        public const string MachinesSourceRoot = "art-source/f007/prototype/B/machines";
        public const string MachinesRoot = F007ImportRules.PrototypeRoot + "/B/Machines";

        /// <summary>The Depot keys: the body with the fill window EMPTY (the key of the shipped deck plan), the three fill stills and the two half-resolution layers.</summary>
        public const string DepotBaseKey = "F006-DEPOT-S1-EMPTY";

        public static readonly string[] DepotFillKeys = { "F007-B-DEPOT-FILL-LOW", "F007-B-DEPOT-FILL-HIGH", "F007-B-DEPOT-FILL-FULL" };
        public const string DepotEmissiveKey = "F007-B-DEPOT-EMISSIVE";
        public const string DepotShadowKey = "F007-B-DEPOT-SHADOW";
        public const string MinerStage1Key = "F007-B-MACHINE-MINER-S1";
        public const string MinerTier1Key = "F007-B-MACHINE-MINER-T1";

        /// <summary>One family of look B: its pipeline folder, Unity folder, asset stem and atlas name. The Miner lives in its own T621 folders.</summary>
        public readonly struct Family
        {
            public Family(string sourceDir, string unityFolder, string atlasFamily, string stem, string source, string folder)
            {
                SourceDir = sourceDir;
                UnityFolder = unityFolder;
                AtlasFamily = atlasFamily;
                Stem = stem;
                Source = source;
                Folder = folder;
            }

            public string SourceDir { get; }

            public string UnityFolder { get; }

            public string AtlasFamily { get; }

            public string Stem { get; }

            public string Source { get; }

            public string Folder { get; }
        }

        private static Family MakeFamily(string dir, string unity) =>
            new Family(dir, unity, "b-" + dir, "f007-b-" + dir, MachinesSourceRoot + "/" + dir, MachinesRoot + "/" + unity);

        /// <summary>Every B family in the profile: the T621 Miner first, then the T622 families.</summary>
        public static readonly Family[] Families =
        {
            new Family("miner", "Miner", MinerAtlasFamily, Asset, SourceRoot, MachineFolder),
            MakeFamily("smelter", "Smelter"),
            MakeFamily("press", "Press"),
            MakeFamily("assembler", "Assembler"),
            MakeFamily("depot", "Depot"),
            MakeFamily("miner-s1", "MinerStage1"),
            MakeFamily("miner-t1", "MinerTier1"),
        };

        /// <summary>
        /// The one-machine 192 px test (brief B section 14, dev only): the Miner base rendered at 192 px per world unit, imported at the B rule of 128 PPU and drawn by the showcase at 2/3 scale,
        /// which is 192 PPU. It lives under the Prototype folder and in the prototype profile only, so no release build carries it (<c>check-release-build.ps1</c>).
        /// </summary>
        public const string Ppu192Source = "art-source/f007/prototype/B/miner/comparison";

        public const string Ppu192Folder = F007ImportRules.PrototypeRoot + "/B/Ppu192";
        public const string Ppu192Key = "F007-B-MACHINE-MINER-PPU192";
        public const string Ppu192Stem = "f007-b-miner-ppu192";
        public const string Ppu192Scale = "0.6667 (128 / 192)";

        public static string Ppu192Path => Ppu192Folder + "/" + Ppu192Stem + ".png";

        public static LayerEntry Ppu192Entry() => JsonUtility.FromJson<LayerManifest>(File.ReadAllText(Ppu192Source + "/ppu192-manifest.json")).entries[0];

        public static Family FamilyOf(string sourceDir) => Families.First(f => f.SourceDir == sourceDir);

        public static LayerManifest ReadManifest(Family family) => JsonUtility.FromJson<LayerManifest>(File.ReadAllText(family.Source + "/manifest.json"));

        public static string SourceUpgradeGlyphAnchorKey => "upgradeGlyphAnchor";

        /// <summary>The Unity asset path of a layer file of a family (the file name is the manifest's).</summary>
        public static string AssetPathOf(Family family, LayerFile file) => family.Folder + "/" + Path.GetFileName(file.file);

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
            public float[] pivotPx;
            public float[] upgradeGlyphAnchor;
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

        [Serializable]
        private sealed class EnvFrame
        {
            public string file;
            public string sha256;
        }

        [Serializable]
        private sealed class EnvEntry
        {
            public string assetId;
            public string key;
            public int ppu;
            public int fps;
            public int[] canvas;
            public float[] pivot;
            public EnvFrame[] frames;
            public string[] aliases;
        }

        [Serializable]
        private sealed class EnvManifest
        {
            public EnvEntry[] entries;
        }

        /// <summary>One environment family: its pipeline folder name and its Unity folder.</summary>
        public readonly struct EnvFamily
        {
            public EnvFamily(string source, string unity)
            {
                Source = source;
                Unity = unity;
            }

            public string Source { get; }

            public string Unity { get; }

            public string SourceDir => EnvironmentSource + "/" + Source;

            public string Folder => EnvironmentRoot + "/" + Unity;

            public string AtlasFamily => "b-env-" + Source;
        }

        public static IEnumerable<EnvFamily> EnvFamilies => EnvironmentFolders.Select(f => new EnvFamily(f.Source, f.Unity));

        private static EnvManifest ReadEnvManifest(EnvFamily family) => JsonUtility.FromJson<EnvManifest>(File.ReadAllText(family.SourceDir + "/manifest.json"));

        private static IEnumerable<string> KeysOf(EnvEntry entry)
        {
            yield return entry.key;
            foreach (var alias in entry.aliases ?? Array.Empty<string>())
            {
                yield return alias;
            }
        }

        /// <summary>The catalog keys of every environment entry (a key and its aliases), in family order.</summary>
        public static List<string> EnvironmentKeys() => EnvFamilies.SelectMany(f => ReadEnvManifest(f).entries.SelectMany(KeysOf)).ToList();

        /// <summary>The canvas, pivot and frame count of an environment key from its pipeline manifest, or null when no family lists it.</summary>
        public static (int[] Canvas, float[] Pivot, int Frames, int Fps)? EnvironmentRowOf(string key)
        {
            foreach (var family in EnvFamilies)
            {
                foreach (var entry in ReadEnvManifest(family).entries)
                {
                    if (KeysOf(entry).Contains(key))
                    {
                        return (entry.canvas, entry.pivot, entry.frames.Length, entry.fps);
                    }
                }
            }

            return null;
        }

        public static LayerManifest ReadManifest() => JsonUtility.FromJson<LayerManifest>(File.ReadAllText(SourceRoot + "/manifest.json"));

        public static LayerEntry EntryOf(LayerManifest manifest, string layer) => manifest.entries.First(e => e.layer == layer);

        /// <summary>
        /// The requirement rows of the B keys that exist now: the four Miner layers and the six glyphs. The sizes and pivots are the manifest's own, so the table is
        /// derived from the pipeline output and never typed twice. Every row is required.
        /// </summary>
        public static List<PresentationSpriteRequirement> Requirements()
        {
            var rows = new List<PresentationSpriteRequirement>();
            foreach (var family in Families)
            {
                foreach (var entry in ReadManifest(family).entries)
                {
                    rows.Add(new PresentationSpriteRequirement(
                        entry.key, entry.canvas[0] / (float)entry.ppu, entry.canvas[1] / (float)entry.ppu, entry.pivot[0], entry.pivot[1], entry.frames, entry.frames, true,
                        entry.layer == "base"));
                }
            }

            var test = Ppu192Entry();
            rows.Add(new PresentationSpriteRequirement(test.key, test.canvas[0] / (float)test.ppu, test.canvas[1] / (float)test.ppu, test.pivot[0], test.pivot[1], 1, 1, true, false));
            foreach (var family in EnvFamilies)
            {
                foreach (var entry in ReadEnvManifest(family).entries)
                {
                    foreach (var key in KeysOf(entry))
                    {
                        rows.Add(new PresentationSpriteRequirement(
                            key, entry.canvas[0] / (float)entry.ppu, entry.canvas[1] / (float)entry.ppu, entry.pivot[0], entry.pivot[1], entry.frames.Length, entry.frames.Length, true, IsCanvasFamily(family.Source)));
                    }
                }
            }

            // T623: the look-independent keys (resources, items, UI icons) keep the registry row they have under every look, listed by reference like look A does.
            foreach (var key in F007AArtIntegration.SharedKeys())
            {
                PresentationSpriteCatalog.TryGetRegistryRequirement(key, out var shared);
                rows.Add(shared);
            }

            const float Plate = IndicatorGlyphs.PlateSizePixels / (float)F007ImportRules.IndicatorPpu;
            foreach (var key in IndicatorGlyphs.AllKeys)
            {
                rows.Add(new PresentationSpriteRequirement(key, Plate, Plate, 0.5f, 0.5f, 1, 1, true, false));
            }

            return rows;
        }

        /// <summary>The catalog keys of every machine layer of look B (every manifest entry of every family), in family order.</summary>
        public static List<string> MachineKeys() => Families.SelectMany(f => ReadManifest(f).entries.Select(e => e.key)).ToList();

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
                CreateAtlases();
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
            foreach (var family in Families)
            {
                Directory.CreateDirectory(family.Folder);
                var manifest = ReadManifest(family);
                foreach (var entry in manifest.entries)
                {
                    var row = new FrameManifestRow { assetId = entry.assetId, key = entry.key, ppu = entry.ppu, fps = entry.fps, canvas = entry.canvas, pivot = entry.pivot };
                    // The base, emissive and shadow layers share the stem of the family and the one pivot; the overlay frames share <stem>-overlay.manifest.json with their own centre
                    // pivot; a fill still is one file with its own manifest row.
                    string manifestName;
                    if (entry.layer == "overlay")
                    {
                        manifestName = family.Stem + "-overlay.manifest.json";
                    }
                    else if (entry.layer == "fill")
                    {
                        manifestName = entry.assetId + ".manifest.json";
                    }
                    else
                    {
                        manifestName = family.Stem + ".manifest.json";
                    }

                    if (entry.layer != "overlay" || !File.Exists(family.Folder + "/" + manifestName))
                    {
                        File.WriteAllText(family.Folder + "/" + manifestName, JsonUtility.ToJson(row, true) + "\n");
                    }

                    foreach (var frame in entry.files)
                    {
                        CopyBytes(family.Source + "/" + frame.file, family.Folder + "/" + Path.GetFileName(frame.file), frame.sha256);
                    }
                }
            }

            foreach (var family in EnvFamilies)
            {
                Directory.CreateDirectory(family.Folder);
                foreach (var entry in ReadEnvManifest(family).entries)
                {
                    var row = new FrameManifestRow { assetId = entry.assetId, key = entry.key, ppu = entry.ppu, fps = entry.fps, canvas = entry.canvas, pivot = entry.pivot };
                    File.WriteAllText(family.Folder + "/" + entry.assetId + ".manifest.json", JsonUtility.ToJson(row, true) + "\n");
                    foreach (var frame in entry.frames)
                    {
                        CopyBytes(family.SourceDir + "/" + frame.file, family.Folder + "/" + Path.GetFileName(frame.file), frame.sha256);
                    }
                }
            }

            var test = Ppu192Entry();
            Directory.CreateDirectory(Ppu192Folder);
            var testRow = new FrameManifestRow { assetId = test.assetId, key = test.key, ppu = test.ppu, fps = 1, canvas = test.canvas, pivot = test.pivot };
            File.WriteAllText(Ppu192Folder + "/" + Ppu192Stem + ".manifest.json", JsonUtility.ToJson(testRow, true) + "\n");
            CopyBytes(Ppu192Source + "/" + test.files[0].file, Ppu192Path, test.files[0].sha256);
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
        public static void CreateMinerAtlas() => CreateAtlas(Families[0]);

        public static void CreateAtlases()
        {
            foreach (var family in Families)
            {
                CreateAtlas(family);
            }

            foreach (var family in EnvFamilies)
            {
                CreateEnvironmentAtlas(family);
            }
        }

        /// <summary>One Sprite Atlas v2 per environment family (the look-B rules: bilinear, compressed per platform, padding 2, pages of at most 512 x 512). Reports the packed pages.</summary>
        public static void CreateEnvironmentAtlas(EnvFamily family)
        {
            var folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(family.Folder);
            if (folder == null)
            {
                throw new InvalidOperationException("The folder " + family.Folder + " is not imported yet: run the import step first.");
            }

            F007SpriteAtlasSettings.CreateFamilyAtlas(F007Look.B, family.AtlasFamily, F007ImportRules.PrototypeRoot, folder);
            var path = F007SpriteAtlasSettings.AtlasPath(F007Look.B, family.AtlasFamily, F007ImportRules.PrototypeRoot);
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
                Debug.Log("[F007BArtIntegration] atlas " + family.AtlasFamily + ": sprites " + atlas.spriteCount + ", pages " + pages.Length + " (" + string.Join(", ", pages.Select(p => p.width + "x" + p.height)) + ")");
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[F007BArtIntegration] packing the atlas for the page report failed (" + exception.GetType().Name + "): " + exception.Message);
            }
        }

        public static void CreateAtlas(Family family)
        {
            var manifest = ReadManifest(family);
            var packables = new List<UnityEngine.Object>();
            foreach (var entry in manifest.entries.Where(e => e.layer == "base" || e.layer == "overlay" || e.layer == "fill"))
            {
                packables.AddRange(entry.files.Select(f => (UnityEngine.Object)Load(AssetPathOf(family, f))));
            }

            F007SpriteAtlasSettings.CreateFamilyAtlas(F007Look.B, family.AtlasFamily, F007ImportRules.PrototypeRoot, packables.ToArray());
            var path = F007SpriteAtlasSettings.AtlasPath(F007Look.B, family.AtlasFamily, F007ImportRules.PrototypeRoot);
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

                Debug.Log("[F007BArtIntegration] atlas " + family.AtlasFamily + ": sprites " + atlas.spriteCount + ", pages " + pages.Length + " (" + string.Join(", ", sizes)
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
            var table = LookProfileRequirementTable.FromRows(Requirements());
            var entries = new List<PresentationSpriteEntry>();
            foreach (var family in Families)
            {
                foreach (var entry in ReadManifest(family).entries)
                {
                    var sprites = entry.files.Select(f => Load(AssetPathOf(family, f))).ToList();
                    entries.Add(entry.frames > 1 ? new PresentationSpriteEntry(entry.key, sprites, entry.fps) : new PresentationSpriteEntry(entry.key, sprites[0]));
                }
            }

            entries.Add(new PresentationSpriteEntry(Ppu192Key, Load(Ppu192Path)));
            foreach (var family in EnvFamilies)
            {
                foreach (var entry in ReadEnvManifest(family).entries)
                {
                    var sprites = entry.frames.Select(f => Load(family.Folder + "/" + Path.GetFileName(f.file))).ToList();
                    foreach (var key in KeysOf(entry))
                    {
                        entries.Add(entry.frames.Length > 1 ? new PresentationSpriteEntry(key, sprites, entry.fps) : new PresentationSpriteEntry(key, sprites[0]));
                    }
                }
            }

            entries.AddRange(F007AArtIntegration.LoadSharedEntries());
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
            built.ConfigureUpgradeGlyphCentre(UpgradeGlyphCentreXF006Pixels, UpgradeGlyphCentreYF006Pixels);
            built.ConfigureLayoutPitch(LayoutPitchSettings.F007B());
            built.ConfigureLayeredMachines(LayeredBindings(), AssetDatabase.LoadAssetAtPath<Material>(AdditiveMaterialPath), AssetDatabase.LoadAssetAtPath<Material>(MultiplyMaterialPath));
            var serialized = new SerializedObject(built);
            serialized.FindProperty("indicatorSet").stringValue = LookProfile.PlatedIndicatorSet;
            serialized.FindProperty("environmentFamily").stringValue = LookProfile.SiteEnvironmentFamilyB;
            serialized.FindProperty("ownsSiteEnvironment").boolValue = true;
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

        /// <summary>The Depot fill states of the keys the world asks for (the shipped deck plan names them per stage).</summary>
        public static readonly string[] DepotFills = { "EMPTY", "LOW", "HIGH", "FULL" };

        /// <summary>
        /// T623: the layered machines of the profile, one binding per catalog key the world asks for: the four machine body keys, and the Depot key of every stage and fill state (the stage changes the
        /// site, not the depot art). Every layout is read from the pipeline manifests, never typed.
        /// </summary>
        public static LayeredMachineBinding[] LayeredBindings()
        {
            var bindings = new List<LayeredMachineBinding>();
            foreach (var machine in new[] { "miner", "smelter", "press", "assembler" })
            {
                var layout = F007FirstMachineLayouts.LayoutForBMachine(machine);
                bindings.Add(new LayeredMachineBinding(layout.BaseKey, layout));
            }

            for (var stage = 1; stage <= WorldCompositionSettings.StageCount; stage++)
            {
                foreach (var fill in DepotFills)
                {
                    bindings.Add(new LayeredMachineBinding("F006-DEPOT-S" + stage + "-" + fill, F007FirstMachineLayouts.LayoutForBDepot(fill)));
                }
            }

            return bindings.ToArray();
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
            if (!profile.SpriteCatalog.Validate())
            {
                return profile.SpriteCatalog.Error;
            }

            return profile.LayeredMachines?.CatalogProblem(profile.SpriteCatalog);
        }
    }
}
