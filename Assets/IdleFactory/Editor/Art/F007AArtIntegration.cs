using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using IdleFactory.Unity.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace IdleFactory.Editor.Art
{
    /// <summary>
    /// T617 and T618 (F007, direction A; FR-008, FR-020, FR-021, FR-027a, FR-027c): the reproducible import of the A machine families and of the T611 indicator glyphs, and the
    /// <c>F007-A</c> look profile that names them. One run (1) copies the frames of every family (<see cref="Families"/>: Miner, Smelter, Press, Assembler, the Miner at build-out
    /// stage 1 and at finish tier 1, and the Depot fill states, each under <c>art-source/f007/prototype/A/&lt;dir&gt;/pixel</c>) into <c>Art/F007/Prototype/A/Machines/&lt;Folder&gt;/</c> with one
    /// sibling manifest row per frame set, and the six indicator glyphs (<c>art-source/f007/prototype/indicators</c>) into <c>Art/F007/Prototype/Indicators/</c>;
    /// <see cref="F007SpriteImportPostprocessor"/> applies PPU 48 and the manifest pivot to a machine, PPU 24 and the centre pivot to the glyphs; (2) creates one Sprite Atlas v2 per
    /// family (one page of at most 1 MiB); (3) builds <c>Art/F007/Profiles/F007-A.asset</c>: a prototype <see cref="LookProfile"/> whose requirement table lists exactly the keys that
    /// exist so far (every key of every manifest, and the six glyphs, all required), so the profile fails closed when one of them is missing or has the wrong size. The sizes, pivots and
    /// frame counts of the rows are read from the pipeline manifests, never typed twice. The profile also moves the upgrade glyph off the shared spot (see <see cref="UpgradeGlyphCentreXF006Pixels"/>).
    /// Batch entry: <c>-executeMethod IdleFactory.Editor.Art.F007AArtIntegration.RunFromCommandLine</c> (optional <c>-f007aSteps import,atlas,profile</c>, default all three).
    /// </summary>
    public static class F007AArtIntegration
    {
        public const string SourceRoot = "art-source/f007/prototype";
        public const string MinerSource = SourceRoot + "/A/miner";
        public const string IndicatorSource = SourceRoot + "/indicators";
        public const string MachinesRoot = F007ImportRules.PrototypeRoot + "/A/Machines";
        public const string MachineFolder = MachinesRoot + "/Miner";

        /// <summary>T619: the folder of the environment, slot, accent, effect and deposit families (scripted route, <c>art-source/f007/prototype/A/environment/&lt;family&gt;</c>).</summary>
        public const string EnvironmentRoot = F007ImportRules.PrototypeRoot + "/A/Environment";

        /// <summary>The scene whose serialized catalog holds the look-independent sprites (UI icons, resources, items) that the A profile lists by reference.</summary>
        public const string ShippedScenePath = "Assets/IdleFactory/Scenes/CoreGameFoundation.unity";
        public const string IndicatorFolder = F007ImportRules.IndicatorRoot;
        public const string ProfileFolder = F007ImportRules.ArtRoot + "/Profiles";
        public const string ProfilePath = ProfileFolder + "/F007-A.asset";
        public const string MinerAtlasFamily = "a-miner";

        /// <summary>The catalog key of the Miner body (the key the machine view draws for a Miner, shared with F006) and of its lamps-off still.</summary>
        public const string MinerKey = "F003-MACHINE-MINER";

        public const string MinerStillKey = "F007-A-MACHINE-MINER-STILL";
        public const string SmelterKey = "F003-MACHINE-SMELTER";
        public const string PressKey = "F003-MACHINE-PRESS";
        public const string AssemblerKey = "F003-MACHINE-ASSEMBLER";
        public const string MinerStage1Key = "F007-A-MACHINE-MINER-S1";
        public const string MinerTier1Key = "F007-A-MACHINE-MINER-T1";

        /// <summary>The Depot fill-state keys (stage 1 of the site, EMPTY, LOW, HIGH, FULL): the keys the shipped deck plan draws, so the look can replace the art by key.</summary>
        public static readonly string[] DepotKeys = { "F006-DEPOT-S1-EMPTY", "F006-DEPOT-S1-LOW", "F006-DEPOT-S1-HIGH", "F006-DEPOT-S1-FULL" };

        public const string RunAssetId = "f007-a-miner-run";
        public const string StillAssetId = "f007-a-miner-still";
        public const int RunFrames = 8;
        public const float RunFramesPerSecond = 8f;

        /// <summary>The 160 x 128 machine canvas at 48 PPU and the F006 pivot (40, 15) at twice the density: (80, 30) of the canvas, a whole art pixel.</summary>
        public const int CanvasWidthPixels = 160;

        public const int CanvasHeightPixels = 128;
        public const int Ppu = 48;
        public const int PivotXPixels = 80;
        public const int PivotYFromBottomPixels = 30;

        /// <summary>
        /// T618 (checkpoint 2, finding 3): the upgrade glyph of look A is centred at (-8, -7) F006 art pixels from the footprint pivot, at the front of the footprint, so that its 26 px plate
        /// does not cover the boom (the shared anchor (-18, +12) put it over the boom and the drill motor). The same offset serves every A machine. The pipeline anchor is
        /// <c>pixel_a.UPGRADE_ANCHOR</c> (-16, -14 art px at D48).
        /// </summary>
        public const int UpgradeGlyphCentreXF006Pixels = -8;

        public const int UpgradeGlyphCentreYF006Pixels = -7;

        /// <summary>One machine family of look A: its pipeline folder, its Unity folder and its atlas name.</summary>
        public readonly struct Family
        {
            public Family(string sourceDir, string unityFolder, string atlasFamily, bool canvasLayer = true, string unityRoot = null)
            {
                SourceDir = sourceDir;
                UnityFolder = unityFolder;
                AtlasFamily = atlasFamily;
                CanvasLayer = canvasLayer;
                UnityRoot = unityRoot ?? MachinesRoot;
            }

            /// <summary>True when the rows of the family are canvas layers (80 x 64 px at 24, the machine canvas), false for sprites that sit on their own anchor.</summary>
            public bool CanvasLayer { get; }

            public string UnityRoot { get; }

            public string SourceDir { get; }

            public string UnityFolder { get; }

            public string AtlasFamily { get; }

            public string Source => SourceRoot + "/A/" + SourceDir;

            public string Folder => UnityRoot + "/" + UnityFolder;
        }

        public static readonly Family[] Families =
        {
            new Family("miner", "Miner", MinerAtlasFamily),
            new Family("smelter", "Smelter", "a-smelter"),
            new Family("press", "Press", "a-press"),
            new Family("assembler", "Assembler", "a-assembler"),
            new Family("miner-s1", "MinerStage1", "a-miner-s1"),
            new Family("miner-t1", "MinerTier1", "a-miner-t1"),
            new Family("depot", "Depot", "a-depot"),
        };

        /// <summary>
        /// T619: the families of the real-world look under A: floors and ground, boundary, infrastructure, background (the site), the slot plates with the selection frame and the lock labels,
        /// one accent loop per machine type, and the effects with the deposit art. Pivots, sizes and frame counts come from their manifests like every other family.
        /// </summary>
        public static readonly Family[] EnvironmentFamilies =
        {
            new Family("environment/floor", "Floor", "a-env-floor", false, EnvironmentRoot),
            new Family("environment/boundary", "Boundary", "a-env-boundary", false, EnvironmentRoot),
            new Family("environment/infra", "Infrastructure", "a-env-infra", false, EnvironmentRoot),
            new Family("environment/background", "Background", "a-env-background", false, EnvironmentRoot),
            new Family("environment/slots", "Slots", "a-slots", true, EnvironmentRoot),
            new Family("environment/accent-miner", "AccentMiner", "a-accent-miner", true, EnvironmentRoot),
            new Family("environment/accent-smelter", "AccentSmelter", "a-accent-smelter", true, EnvironmentRoot),
            new Family("environment/accent-press", "AccentPress", "a-accent-press", true, EnvironmentRoot),
            new Family("environment/accent-assembler", "AccentAssembler", "a-accent-assembler", true, EnvironmentRoot),
            new Family("environment/fx", "Effects", "a-fx", false, EnvironmentRoot),
        };

        /// <summary>The machine families and the environment families.</summary>
        public static IEnumerable<Family> AllFamilies => Families.Concat(EnvironmentFamilies);

        /// <summary>The key prefixes of the look-independent sprites a look lists by reference: the resources and items of the content, the UI icons, the settings gear and the hub glyph.</summary>
        public static readonly string[] SharedKeyPrefixes = { "F003-RES-", "F003-ITEM-", "F003-UI-ICON-", PresentationSpriteCatalog.SettingsIconKey, PresentationSpriteCatalog.OfficeIconKey };

        /// <summary>The look-independent keys: every registry row with one of <see cref="SharedKeyPrefixes"/>, in key order.</summary>
        public static List<string> SharedKeys() => PresentationSpriteCatalog.F006RegistryRows
            .Select(r => r.Key).Where(k => SharedKeyPrefixes.Any(p => k.StartsWith(p, StringComparison.Ordinal))).OrderBy(k => k, StringComparer.Ordinal).ToList();

        /// <summary>The glyph sprite size in art pixels at 24 per unit (<see cref="IndicatorGlyphs.PlateSizePixels"/>).</summary>
        public static readonly string[] GlyphAssetIds =
        {
            "f007-ind-waiting", "f007-ind-missing-input", "f007-ind-storage-full", "f007-ind-paused", "f007-ind-inactive", "f007-ind-upgrade",
        };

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
        private sealed class ManifestFrame
        {
            public string file;
            public string sha256;
        }

        [Serializable]
        private sealed class ManifestEntry
        {
            public string assetId;
            public string key;
            public int ppu;
            public int fps;
            public int[] canvas;
            public float[] pivot;
            public ManifestFrame[] frames;
            public string[] aliases;
        }

        [Serializable]
        private sealed class Manifest
        {
            public ManifestEntry[] entries;
        }

        private static Manifest ReadManifest(Family family) => JsonUtility.FromJson<Manifest>(File.ReadAllText(family.Source + "/manifest.json"));

        /// <summary>The requirement rows of the A keys that exist now: every key of every family manifest and the six glyphs. Every row is required.</summary>
        public static List<PresentationSpriteRequirement> Requirements()
        {
            var rows = new List<PresentationSpriteRequirement>();
            foreach (var family in AllFamilies)
            {
                foreach (var entry in ReadManifest(family).entries)
                {
                    var width = entry.canvas[0] / (float)entry.ppu;
                    var height = entry.canvas[1] / (float)entry.ppu;
                    foreach (var key in KeysOf(entry))
                    {
                        rows.Add(new PresentationSpriteRequirement(key, width, height, entry.pivot[0], entry.pivot[1], entry.frames.Length, entry.frames.Length, true, family.CanvasLayer));
                    }
                }
            }

            // T619: the look-independent keys keep the registry row they have under every look (same size, pivot and frame range).
            foreach (var key in SharedKeys())
            {
                PresentationSpriteCatalog.TryGetRegistryRequirement(key, out var row);
                rows.Add(row);
            }

            const float Plate = IndicatorGlyphs.PlateSizePixels / (float)F007ImportRules.IndicatorPpu;
            foreach (var key in IndicatorGlyphs.AllKeys)
            {
                rows.Add(new PresentationSpriteRequirement(key, Plate, Plate, 0.5f, 0.5f, 1, 1, true, false));
            }

            return rows;
        }

        /// <summary>
        /// The keys a manifest entry answers to: its own key, the aliases it lists, and, for a Depot stage 1 fill state, the stage 2 and 3 keys of the same fill state (the A depot has one art per
        /// fill state at every stage; the stage changes the site around it).
        /// </summary>
        private static IEnumerable<string> KeysOf(ManifestEntry entry)
        {
            yield return entry.key;
            foreach (var alias in entry.aliases ?? Array.Empty<string>())
            {
                yield return alias;
            }

            const string StageOne = "F006-DEPOT-S1-";
            if (entry.key.StartsWith(StageOne, StringComparison.Ordinal))
            {
                var fill = entry.key.Substring(StageOne.Length);
                yield return "F006-DEPOT-S2-" + fill;
                yield return "F006-DEPOT-S3-" + fill;
            }
        }

        /// <summary>The catalog keys of the machine families (every manifest entry), in family order.</summary>
        public static List<string> MachineKeys() => Families.SelectMany(f => ReadManifest(f).entries.Select(e => e.key)).ToList();

        public static string GlyphKeyOf(string assetId) => assetId.ToUpperInvariant();

        public static string RunFramePath(int index) => MachineFolder + "/" + RunAssetId + "_" + index.ToString("00") + ".png";

        public static string StillPath => MachineFolder + "/" + StillAssetId + "_00.png";

        public static string GlyphPath(string assetId) => IndicatorFolder + "/" + assetId + "_00.png";

        public static void RunFromCommandLine()
        {
            try
            {
                var arguments = Environment.GetCommandLineArgs();
                var steps = new[] { "import", "atlas", "profile" };
                for (var i = 0; i + 1 < arguments.Length; i++)
                {
                    if (arguments[i] == "-f007aSteps")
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
            Debug.Log("[F007AArtIntegration] done: steps " + string.Join(",", set));
        }

        /// <summary>Copies the sources byte for byte and writes the sibling manifest rows; the postprocessor imports them at the refresh.</summary>
        public static void ImportSources()
        {
            Directory.CreateDirectory(IndicatorFolder);
            foreach (var family in AllFamilies)
            {
                Directory.CreateDirectory(family.Folder);
                foreach (var entry in ReadManifest(family).entries)
                {
                    var row = new FrameManifestRow
                    {
                        assetId = entry.assetId, key = entry.key, ppu = entry.ppu, fps = entry.fps, canvas = entry.canvas, pivot = entry.pivot,
                    };
                    File.WriteAllText(family.Folder + "/" + entry.assetId + ".manifest.json", JsonUtility.ToJson(row, true) + "\n");
                    foreach (var frame in entry.frames)
                    {
                        CopyBytes(family.Source + "/" + frame.file, family.Folder + "/" + Path.GetFileName(frame.file), frame.sha256);
                    }
                }
            }

            foreach (var id in GlyphAssetIds)
            {
                CopyBytes(IndicatorSource + "/" + id + "/" + id + "_00.png", GlyphPath(id), null);
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static void CopyBytes(string source, string destination, string expectedSha256)
        {
            var bytes = File.ReadAllBytes(source);
            if (expectedSha256 != null)
            {
                using (var sha = System.Security.Cryptography.SHA256.Create())
                {
                    var hex = string.Concat(sha.ComputeHash(bytes).Select(b => b.ToString("x2")));
                    if (!string.Equals(hex, expectedSha256, StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException("The hash of " + source + " differs from its manifest row.");
                    }
                }
            }

            if (!File.Exists(destination) || !File.ReadAllBytes(destination).SequenceEqual(bytes))
            {
                File.WriteAllBytes(destination, bytes);
            }
        }

        /// <summary>One Sprite Atlas v2 per family: point filter, RGBA32, padding 2, one page of at most 512 x 512 (1 MiB). Reports the packed pages.</summary>
        public static void CreateAtlases()
        {
            foreach (var family in AllFamilies)
            {
                CreateAtlas(family);
            }
        }

        public static void CreateAtlas(Family family)
        {
            var folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(family.Folder);
            if (folder == null)
            {
                throw new InvalidOperationException("The folder " + family.Folder + " is not imported yet: run the import step first.");
            }

            F007SpriteAtlasSettings.CreateFamilyAtlas(F007Look.A, family.AtlasFamily, F007ImportRules.PrototypeRoot, folder);
            var path = F007SpriteAtlasSettings.AtlasPath(F007Look.A, family.AtlasFamily, F007ImportRules.PrototypeRoot);
            var atlas = AssetDatabase.LoadAssetAtPath<UnityEngine.U2D.SpriteAtlas>(path);
            if (atlas == null)
            {
                Debug.LogWarning("[F007AArtIntegration] the atlas " + path + " could not be loaded as a SpriteAtlas; page sizes are not reported.");
                return;
            }

            try
            {
                UnityEditor.U2D.SpriteAtlasUtility.PackAtlases(new[] { atlas }, EditorUserBuildSettings.activeBuildTarget);
                // The packed pages of a Sprite Atlas v2 are Texture2D sub-assets of the atlas file.
                var pages = AssetDatabase.LoadAllAssetRepresentationsAtPath(path).OfType<Texture2D>().ToArray();
                var bytes = 0L;
                var sizes = new List<string>();
                foreach (var page in pages)
                {
                    sizes.Add(page.width + "x" + page.height);
                    bytes += (long)page.width * page.height * 4;
                }

                Debug.Log("[F007AArtIntegration] atlas " + family.AtlasFamily + ": sprites " + atlas.spriteCount + ", pages " + pages.Length + " (" + string.Join(", ", sizes)
                          + "), " + (bytes / (1024.0 * 1024.0)).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " MiB as RGBA32");
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[F007AArtIntegration] packing the atlas for the page report failed (" + exception.GetType().Name + "): " + exception.Message);
            }
        }

        /// <summary>The Miner atlas alone (T617 entry point, kept for the tests and the batch log).</summary>
        public static void CreateMinerAtlas() => CreateAtlas(Families[0]);

        private static Sprite Load(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new InvalidOperationException("No sprite at " + path + ": run the import step first.");
            }

            return sprite;
        }

        /// <summary>Builds or updates <see cref="ProfilePath"/>: the F007-A prototype profile (isPrototype, 48 PPU, point filter, the plated indicator set) over the A keys that exist.</summary>
        public static LookProfile BuildProfile()
        {
            var table = LookProfileRequirementTable.FromRows(Requirements());
            var entries = new List<PresentationSpriteEntry>();
            foreach (var family in AllFamilies)
            {
                foreach (var entry in ReadManifest(family).entries)
                {
                    var sprites = entry.frames.Select(f => Load(family.Folder + "/" + Path.GetFileName(f.file))).ToList();
                    foreach (var key in KeysOf(entry))
                    {
                        entries.Add(entry.frames.Length > 1
                            ? new PresentationSpriteEntry(key, sprites, entry.fps)
                            : new PresentationSpriteEntry(key, sprites[0]));
                    }
                }
            }

            entries.AddRange(LoadSharedEntries());

            foreach (var id in GlyphAssetIds)
            {
                entries.Add(new PresentationSpriteEntry(GlyphKeyOf(id), Load(GlyphPath(id))));
            }

            var catalog = new PresentationSpriteCatalog();
            catalog.UseRequirementTable(table);
            catalog.Configure(entries);
            if (!catalog.IsValid)
            {
                throw new InvalidOperationException("The F007-A catalog is invalid: " + catalog.Error);
            }

            var built = LookProfile.Create(LookProfile.PrototypeAId, true, catalog, table, Ppu);
            built.ConfigureUpgradeGlyphCentre(UpgradeGlyphCentreXF006Pixels, UpgradeGlyphCentreYF006Pixels);
            built.ConfigureLayoutPitch(LayoutPitchSettings.F007A());
            var serialized = new SerializedObject(built);
            serialized.FindProperty("indicatorSet").stringValue = LookProfile.PlatedIndicatorSet;
            serialized.FindProperty("environmentFamily").stringValue = LookProfile.SiteEnvironmentFamily;
            serialized.FindProperty("ownsSiteEnvironment").boolValue = true;
            serialized.FindProperty("lightingMood").stringValue = "dusk, L2 Light2D accent over baked ramps (route 1, prototype build only)";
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

        /// <summary>
        /// The look-independent sprites of the shipped scene catalog (UI icons, resources, items), as entries of the A catalog. They are listed by reference, key by key, with the registry row they have under
        /// every look: the profile names them, the resolver supplies nothing (look-profile rule 3 stays: a missing key is an error, never another profile's art). World art, badges and markers are never listed.
        /// </summary>
        private static List<PresentationSpriteEntry> LoadSharedEntries()
        {
            var result = new List<PresentationSpriteEntry>();
            var scene = EditorSceneManager.OpenScene(ShippedScenePath, OpenSceneMode.Additive);
            try
            {
                CoreGameFoundationBootstrap bootstrap = null;
                foreach (var root in scene.GetRootGameObjects())
                {
                    bootstrap = root.GetComponentInChildren<CoreGameFoundationBootstrap>(true);
                    if (bootstrap != null)
                    {
                        break;
                    }
                }

                if (bootstrap == null)
                {
                    throw new InvalidOperationException("No CoreGameFoundationBootstrap in " + ShippedScenePath + ".");
                }

                var sceneCatalog = bootstrap.SpriteCatalog;
                if (!sceneCatalog.IsValid && !sceneCatalog.Validate())
                {
                    throw new InvalidOperationException("The shipped scene catalog is invalid: " + sceneCatalog.Error);
                }

                foreach (var key in SharedKeys())
                {
                    if (!sceneCatalog.TryGetEntry(key, out var source))
                    {
                        throw new InvalidOperationException("The shipped scene catalog has no entry " + key + ".");
                    }

                    var frames = Enumerable.Range(0, source.FrameCount).Select(source.GetFrame).ToList();
                    var entry = source.FrameCount > 1 ? new PresentationSpriteEntry(key, frames, source.FramesPerSecond) : new PresentationSpriteEntry(key, frames[0]);
                    result.Add(source.Placement != SpritePlacement.Inferred ? entry.WithPlacement(source.Placement) : entry);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }

            return result;
        }

        /// <summary>The first problem of the A profile asset as saved (null when it resolves): used by the test and by the batch log.</summary>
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
