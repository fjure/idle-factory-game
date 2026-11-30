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
    /// T617 (F007, direction A; FR-008, FR-020, FR-021): the reproducible import of the first machine of look A and of the T611 indicator glyphs, and the
    /// <c>F007-A</c> look profile that names them. One run (1) copies the Miner frames (<c>art-source/f007/prototype/A/miner/pixel</c>) into
    /// <c>Art/F007/Prototype/A/Machines/Miner/</c> with one sibling manifest row per frame set, and the six indicator glyphs
    /// (<c>art-source/f007/prototype/indicators</c>) into <c>Art/F007/Prototype/Indicators/</c>; <see cref="F007SpriteImportPostprocessor"/> applies PPU 48 and the
    /// manifest pivot to the machine, PPU 24 and the centre pivot to the glyphs; (2) creates the one Sprite Atlas v2 of the Miner family (nine frames, one page of at
    /// most 1 MiB); (3) builds <c>Art/F007/Profiles/F007-A.asset</c>: a prototype <see cref="LookProfile"/> whose requirement table lists exactly the keys that
    /// exist so far (the Miner body and still, and the six glyphs, all required), so the profile fails closed when one of them is missing or has the wrong size.
    /// Later A machines add their rows with their art. Batch entry:
    /// <c>-executeMethod IdleFactory.Editor.Art.F007AArtIntegration.RunFromCommandLine</c> (optional <c>-f007aSteps import,atlas,profile</c>, default all three).
    /// </summary>
    public static class F007AArtIntegration
    {
        public const string SourceRoot = "art-source/f007/prototype";
        public const string MinerSource = SourceRoot + "/A/miner";
        public const string IndicatorSource = SourceRoot + "/indicators";
        public const string MachineFolder = F007ImportRules.PrototypeRoot + "/A/Machines/Miner";
        public const string IndicatorFolder = F007ImportRules.IndicatorRoot;
        public const string ProfileFolder = F007ImportRules.ArtRoot + "/Profiles";
        public const string ProfilePath = ProfileFolder + "/F007-A.asset";
        public const string MinerAtlasFamily = "a-miner";

        /// <summary>The catalog key of the Miner body (the key the machine view draws for a Miner, shared with F006) and of its lamps-off still.</summary>
        public const string MinerKey = "F003-MACHINE-MINER";

        public const string MinerStillKey = "F007-A-MACHINE-MINER-STILL";

        public const string RunAssetId = "f007-a-miner-run";
        public const string StillAssetId = "f007-a-miner-still";
        public const int RunFrames = 8;
        public const float RunFramesPerSecond = 8f;

        /// <summary>The 160 x 128 canvas at 48 PPU and the F006 pivot (40, 15) at twice the density: (80, 30) of the canvas, a whole art pixel.</summary>
        public const int CanvasWidthPixels = 160;

        public const int CanvasHeightPixels = 128;
        public const int Ppu = 48;
        public const int PivotXPixels = 80;
        public const int PivotYFromBottomPixels = 30;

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

        /// <summary>The requirement rows of the A keys that exist now: the Miner body (8 frames), its still and the six glyphs. Every row is required.</summary>
        public static List<PresentationSpriteRequirement> Requirements()
        {
            var rows = new List<PresentationSpriteRequirement>();
            const float Width = CanvasWidthPixels / (float)Ppu;
            const float Height = CanvasHeightPixels / (float)Ppu;
            const float PivotX = PivotXPixels / (float)CanvasWidthPixels;
            const float PivotY = PivotYFromBottomPixels / (float)CanvasHeightPixels;
            rows.Add(new PresentationSpriteRequirement(MinerKey, Width, Height, PivotX, PivotY, RunFrames, RunFrames, true, true));
            rows.Add(new PresentationSpriteRequirement(MinerStillKey, Width, Height, PivotX, PivotY, 1, 1, true, true));
            const float Plate = IndicatorGlyphs.PlateSizePixels / (float)F007ImportRules.IndicatorPpu;
            foreach (var key in IndicatorGlyphs.AllKeys)
            {
                rows.Add(new PresentationSpriteRequirement(key, Plate, Plate, 0.5f, 0.5f, 1, 1, true, false));
            }

            return rows;
        }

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
                CreateMinerAtlas();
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
            Directory.CreateDirectory(MachineFolder);
            Directory.CreateDirectory(IndicatorFolder);
            var manifest = JsonUtility.FromJson<MinerManifest>(File.ReadAllText(MinerSource + "/manifest.json"));
            foreach (var entry in manifest.entries)
            {
                var row = new FrameManifestRow
                {
                    assetId = entry.assetId, key = entry.key, ppu = entry.ppu, fps = entry.fps, canvas = entry.canvas, pivot = entry.pivot,
                };
                File.WriteAllText(MachineFolder + "/" + entry.assetId + ".manifest.json", JsonUtility.ToJson(row, true) + "\n");
                foreach (var frame in entry.frames)
                {
                    CopyBytes(MinerSource + "/" + frame.file, MachineFolder + "/" + Path.GetFileName(frame.file), frame.sha256);
                }
            }

            foreach (var id in GlyphAssetIds)
            {
                CopyBytes(IndicatorSource + "/" + id + "/" + id + "_00.png", GlyphPath(id), null);
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        [Serializable]
        private sealed class MinerFrame
        {
            public string file;
            public string sha256;
        }

        [Serializable]
        private sealed class MinerEntry
        {
            public string assetId;
            public string key;
            public int ppu;
            public int fps;
            public int[] canvas;
            public float[] pivot;
            public MinerFrame[] frames;
        }

        [Serializable]
        private sealed class MinerManifest
        {
            public MinerEntry[] entries;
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

        /// <summary>The Sprite Atlas v2 of the Miner family: the nine frames, point filter, RGBA32, padding 2, one page of at most 512 x 512 (1 MiB). Reports the packed pages.</summary>
        public static void CreateMinerAtlas()
        {
            var folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(MachineFolder);
            if (folder == null)
            {
                throw new InvalidOperationException("The Miner folder is not imported yet: run the import step first.");
            }

            F007SpriteAtlasSettings.CreateFamilyAtlas(F007Look.A, MinerAtlasFamily, F007ImportRules.PrototypeRoot, folder);
            var path = F007SpriteAtlasSettings.AtlasPath(F007Look.A, MinerAtlasFamily, F007ImportRules.PrototypeRoot);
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

                Debug.Log("[F007AArtIntegration] atlas " + MinerAtlasFamily + ": sprites " + atlas.spriteCount + ", pages " + pages.Length + " (" + string.Join(", ", sizes)
                          + "), " + (bytes / (1024.0 * 1024.0)).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " MiB as RGBA32");
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[F007AArtIntegration] packing the atlas for the page report failed (" + exception.GetType().Name + "): " + exception.Message);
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

        /// <summary>Builds or updates <see cref="ProfilePath"/>: the F007-A prototype profile (isPrototype, 48 PPU, point filter, the plated indicator set) over the A keys that exist.</summary>
        public static LookProfile BuildProfile()
        {
            var table = LookProfileRequirementTable.FromRows(Requirements());
            var entries = new List<PresentationSpriteEntry>
            {
                new PresentationSpriteEntry(MinerKey, Enumerable.Range(0, RunFrames).Select(i => Load(RunFramePath(i))), RunFramesPerSecond),
                new PresentationSpriteEntry(MinerStillKey, Load(StillPath)),
            };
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
            var serialized = new SerializedObject(built);
            serialized.FindProperty("indicatorSet").stringValue = LookProfile.PlatedIndicatorSet;
            serialized.FindProperty("environmentFamily").stringValue = "f007-a-deck";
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
