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
    /// T626 (F007, direction C; FR-008, FR-010, FR-020, FR-021): the reproducible import of the first machine of look C and the <c>F007-C</c> look profile that names it. One run
    /// (1) copies the Miner export (<c>art-source/f007/prototype/C/miner/export</c>: the FBX, the swatch atlas, the emissive mask, the shared ramp and the blob, each hash checked
    /// against <c>manifest.json</c>) into <c>Art/F007/Production/C/Mesh/</c>, where <see cref="F007CMeshImport"/> applies the model and texture rules; (2) creates the materials (the C toon material
    /// with the ramp, the clay material, the explicit sprite material of finding F1 and the two lit-floor materials) next to the shaders in <c>Art/F007/Production/C/Rendering/</c>; (3) builds the
    /// Miner prefab <c>Art/F007/Production/C/Machines/F007CMiner.prefab</c> (the FBX with the toon material and the blob sprite) and (4) the <c>F007-C</c> profile (the shipped look): the mesh set, the
    /// Universal pipeline asset, the sort-order table (F2), the S3 depth data and the glyph rows of its catalog. The profile fails closed like every other (rule 3).
    /// Batch entry: <c>-executeMethod IdleFactory.Editor.Art.F007CArtIntegration.RunFromCommandLine</c> (optional <c>-f007cSteps import,materials,prefab,profile</c>).
    /// </summary>
    public static class F007CArtIntegration
    {
        public const string SourceRoot = "art-source/f007/prototype/C/miner";
        public const string CRoot = F007ImportRules.ProductionRoot + "/C";
        public const string MeshFolder = CRoot + "/Mesh";
        public const string RenderingFolder = CRoot + "/Rendering";
        public const string MachineFolder = CRoot + "/Machines";
        public const string ProfileFolder = F007ImportRules.ArtRoot + "/Profiles";
        public const string ProfilePath = ProfileFolder + "/F007-C.asset";
        public const string PipelinePath = "Assets/IdleFactory/Rendering/IdleFactoryUniversalURP.asset";
        public const string Asset = "f007-c-miner";

        /// <summary>T628: the pipeline folder of the environment, slot, deposit and effect families of look C (route render-hd at 96 PPU for the 3D pieces, scripted for the rest) and the Unity folder that holds them.</summary>
        public const string EnvironmentSource = "art-source/f007/prototype/C/environment";

        public const string EnvironmentRoot = CRoot + "/Environment";

        /// <summary>The environment families, the same folder names as look B: pipeline folder name to Unity folder name.</summary>
        public static readonly (string Source, string Unity)[] EnvironmentFolders = F007BArtIntegration.EnvironmentFolders;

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

        public static string EnvSourceDir(string source) => EnvironmentSource + "/" + source;

        public static string EnvFolder(string unity) => EnvironmentRoot + "/" + unity;

        public static string EnvAtlasFamily(string source) => "c-env-" + source;

        private static EnvManifest ReadEnvManifest(string source) => JsonUtility.FromJson<EnvManifest>(File.ReadAllText(EnvSourceDir(source) + "/manifest.json"));

        private static IEnumerable<string> KeysOf(EnvEntry entry)
        {
            yield return entry.key;
            foreach (var alias in entry.aliases ?? Array.Empty<string>())
            {
                yield return alias;
            }
        }

        /// <summary>The catalog keys of every environment entry (a key and its aliases), in family order.</summary>
        public static List<string> EnvironmentKeys() => EnvironmentFolders.SelectMany(f => ReadEnvManifest(f.Source).entries.SelectMany(KeysOf)).ToList();

        /// <summary>The canvas, pivot and frame count of an environment key from its pipeline manifest, or null when no family lists it.</summary>
        public static (int[] Canvas, float[] Pivot, int Frames, int Fps)? EnvironmentRowOf(string key)
        {
            foreach (var family in EnvironmentFolders)
            {
                foreach (var entry in ReadEnvManifest(family.Source).entries)
                {
                    if (KeysOf(entry).Contains(key))
                    {
                        return (entry.canvas, entry.pivot, entry.frames.Length, entry.fps);
                    }
                }
            }

            return null;
        }

        private static bool IsCanvasFamily(string source) => source == "slots" || source == "marks";

        /// <summary>T627: the pipeline folder of the remaining machines (<c>&lt;id&gt;/manifest.json</c> and the exports next to it).</summary>
        public const string MachinesSourceRoot = "art-source/f007/prototype/C/machines";

        /// <summary>One mesh machine of the profile: its content key, the pipeline folder and asset id (null for the Miner stage 0, which has its own folder) and the prefab it becomes.</summary>
        public sealed class MachineRow
        {
            public MachineRow(string key, string folder, string asset, string prefabName, string rampSet = R1BaseSet)
            {
                Key = key;
                Folder = folder;
                AssetId = asset;
                PrefabPath = MachineFolder + "/" + prefabName + ".prefab";
                RampSet = rampSet;
            }

            /// <summary>R1 (T655): the colour ramp set of this machine (<see cref="R1BaseSet"/>, <see cref="R1SmelterSet"/> or <see cref="R1AssemblerSet"/>); it picks the toon material.</summary>
            public string RampSet { get; }

            public string ToonMaterialPath => ToonMaterialPathOf(RampSet);

            public string Key { get; }

            public string Folder { get; }

            public string AssetId { get; }

            public string PrefabPath { get; }

            public string FbxPath => MeshFolder + "/" + AssetId + ".fbx";

            public string BlobPath => MeshFolder + "/" + AssetId + ".blob.png";

            public string SourceDir => Folder == null ? SourceRoot + "/export" : MachinesSourceRoot + "/" + Folder;
        }

        /// <summary>The ten mesh machines of the C profile, the Miner first (the order of <see cref="MeshMachineCatalog"/>).</summary>
        public static readonly MachineRow[] Machines =
        {
            new MachineRow(MeshMachineCatalog.MinerKey, null, "f007-c-miner", "F007CMiner", R1MinerSet),
            new MachineRow(MeshMachineCatalog.MinerS1Key, "miner-s1", "f007-c-miner-s1", "F007CMinerS1", R1MinerSet),
            new MachineRow(MeshMachineCatalog.MinerT1Key, "miner-t1", "f007-c-miner-t1", "F007CMinerT1", R1MinerSet),
            new MachineRow(MeshMachineCatalog.SmelterKey, "smelter", "f007-c-smelter", "F007CSmelter", R1SmelterSet),
            new MachineRow(MeshMachineCatalog.PressKey, "press", "f007-c-press", "F007CPress"),
            new MachineRow(MeshMachineCatalog.AssemblerKey, "assembler", "f007-c-assembler", "F007CAssembler", R1AssemblerSet),
            new MachineRow(MeshMachineCatalog.DepotEmptyKey, "depot-empty", "f007-c-depot-empty", "F007CDepotEmpty"),
            new MachineRow(MeshMachineCatalog.DepotLowKey, "depot-low", "f007-c-depot-low", "F007CDepotLow"),
            new MachineRow(MeshMachineCatalog.DepotHighKey, "depot-high", "f007-c-depot-high", "F007CDepotHigh"),
            new MachineRow(MeshMachineCatalog.DepotFullKey, "depot-full", "f007-c-depot-full", "F007CDepotFull"),
        };

        public static MachineRow RowOf(string key) => Machines.First(m => m.Key == key);

        /// <summary>The manifest of a T627 machine (<c>machines/&lt;id&gt;/manifest.json</c>), as the pipeline wrote it.</summary>
        public static Manifest ReadMachineManifest(MachineRow row) => JsonUtility.FromJson<Manifest>(File.ReadAllText(row.SourceDir + "/manifest.json"));

        /// <summary>The node data of a machine (<c>*.nodes.json</c>) as text, for the tests (Blender-space node positions, the rail, the motion block).</summary>
        public static string MachineNodesJson(MachineRow row) => File.ReadAllText(row.SourceDir + "/" + row.AssetId + ".nodes.json");
        public const int Ppu = 96;

        /// <summary>
        /// T627 (checkpoint-2 finding 3): the upgrade glyph of look C is centred at (14, 3) F006 art pixels from the footprint pivot (y up): on the right face of every machine, where no rail or spinner reaches.
        /// The 26 px plate (1.08 world units, 104 screen pixels at 96 PPU) is large against a 1.4 to 2.9 unit machine, so a perfectly clear spot for all ten machines does not exist: the plate centre lies on the Body
        /// silhouette of every machine, and a moving part reaches under at most 10 percent of the plate (the Press ram sleeve about 8, the Assembler trolley about 3, the Miner family about 2, the others 0; known gap,
        /// counts in <c>test-results/t627/glyph-placement.txt</c> of the render test). The one value of this constant, the <c>F007-C</c> profile asset and the render test.
        /// </summary>
        public const int UpgradeGlyphCentreXF006Pixels = 14;

        public const int UpgradeGlyphCentreYF006Pixels = 3;

        /// <summary>The grey of the neutral clay frame (T648 raised it from 0.5 to 0.75 in the committed material; T627 remediation: the builder writes the same value, a test compares them).</summary>
        public const float ClayGrey = 0.75f;

        public static string FbxPath => MeshFolder + "/" + Asset + ".fbx";

        public static string AlbedoPath => MeshFolder + "/" + Asset + ".albedo.png";

        public static string EmissivePath => MeshFolder + "/" + Asset + ".emissive.png";

        public static string RampPath => MeshFolder + "/f007-c-ramp.png";

        public static string BlobPath => MeshFolder + "/" + Asset + ".blob.png";

        public const string ToonShaderPath = RenderingFolder + "/F007CToon.shader";
        public const string ClayShaderPath = RenderingFolder + "/F007CClay.shader";
        public const string FloorShaderPath = RenderingFolder + "/F007CLitFloor.shader";
        public const string ToonMaterialPath = RenderingFolder + "/F007CMinerToon.mat";
        public const string ClayMaterialPath = RenderingFolder + "/F007CClay.mat";
        public const string SpriteMaterialPath = RenderingFolder + "/F007CSpriteUnlit.mat";
        public const string FloorKeyMaterialPath = RenderingFolder + "/F007CFloorKey.mat";

        /// <summary>
        /// R1 (T655): the colour ramps of look C, rebuilt from A's per-material palette ramps by <c>art-source/f007/prototype/C/r1/r1_ramps.py</c>. The base set serves the Press and the Depot, the miner set (A's copper on the steel row) the Miner family, the smelter
        /// set turns the concrete row into A's brick, the assembler set turns the steel row into A's teal. One toon material per set (the Smelter and the Assembler no longer share the Miner's material).
        /// </summary>
        public const string R1Source = "art-source/f007/prototype/C/r1";
        public const string R1BaseSet = "base";
        public const string R1MinerSet = "miner";
        public const string R1SmelterSet = "smelter";
        public const string R1AssemblerSet = "assembler";
        public static readonly string[] R1Sets = { R1BaseSet, R1MinerSet, R1SmelterSet, R1AssemblerSet };

        /// <summary>The R1 ramp texture of a set, in the mesh folder (the name ends in <c>-ramp.png</c>, so the mesh importer reads it as a linear, point-filtered, uncompressed ramp).</summary>
        public static string R1RampPath(string set) => MeshFolder + "/f007-c-r1-" + set + "-ramp.png";

        public static string ToonMaterialPathOf(string set) => set == R1MinerSet ? ToonMaterialPath : RenderingFolder + "/F007C" + char.ToUpperInvariant(set[0]) + set.Substring(1) + "Toon.mat";

        /// <summary>The factor the R1 ramps are stored divided by (<c>GAIN</c> of r1_ramps.py); the toon material's <c>_RampGain</c>.</summary>
        public const float R1RampGain = 2f;

        /// <summary>The emissive colour of the lamp lenses: A's <c>lit_0</c> (#ffd36b), the lit lamp of the palette.</summary>
        public static readonly Color LampLit0 = new Color32(0xff, 0xd3, 0x6b, 0xff);

        /// <summary>
        /// The per-channel gain of the lit deck (<c>_DeckGain</c>): the unlit deck tile is cool blue-grey, and the owner picked V2's warm grey-tan floor under V1's light (R1 remediation, C.md section 20). The
        /// gain turns the key-and-ambient lit deck into about (118, 112, 113), the colour sampled from the picked mockup (<c>mockups/r1/R1-chosen-phoneP.png</c>): the first R1 build measured the ungained lit deck at
        /// (100.8, 110.0, 136.8), so the target divided by that is (1.17, 1.02, 0.83). Red above 1 also lets the warm key and the lamp pools read on the deck. <c>F007CR1LookTests</c> records the measured value.
        /// </summary>
        public static readonly Color DeckGain = new Color(1.17f, 1.02f, 0.83f, 1f);
        public const string FloorLampMaterialPath = RenderingFolder + "/F007CFloorLamps.mat";
        public const string PrefabPath = MachineFolder + "/F007CMiner.prefab";

        /// <summary>The material queue of route (b) of the C1 spike: the mesh is drawn in the transparent queue (still opaque, ZWrite on) so that its sorting layer and order place it among the sprites.</summary>
        public const int MeshRenderQueue = 3000;

        [Serializable]
        public sealed class ManifestFile
        {
            public string file;
            public string sha256;
        }

        [Serializable]
        public sealed class Manifest
        {
            public string assetId;
            public int triangles;
            public int materials;
            public int variants;
            public bool shadowCaster;
            public float[] boundsMin;
            public float[] boundsMax;
            public int[] blobPx;
            public ManifestFile[] files;
        }

        public static Manifest ReadManifest() => JsonUtility.FromJson<Manifest>(File.ReadAllText(SourceRoot + "/manifest.json"));

        /// <summary>The Blender-space node positions and the rail, as the pipeline wrote them (<c>export/f007-c-miner.nodes.json</c>), read as text for the tests.</summary>
        public static string NodesJson() => File.ReadAllText(SourceRoot + "/export/" + Asset + ".nodes.json");

        /// <summary>
        /// The requirement rows of the keys that exist: the six look-independent glyphs, the environment, slot, deposit and effect keys of the C pipeline manifests (T628; the machine is a mesh, so no sprite row)
        /// and the shared look-independent registry rows, all required. Sizes and pivots are the manifests' own, never typed twice.
        /// </summary>
        public static List<PresentationSpriteRequirement> Requirements()
        {
            var rows = new List<PresentationSpriteRequirement>();
            foreach (var family in EnvironmentFolders)
            {
                foreach (var entry in ReadEnvManifest(family.Source).entries)
                {
                    foreach (var key in KeysOf(entry))
                    {
                        rows.Add(new PresentationSpriteRequirement(
                            key, entry.canvas[0] / (float)entry.ppu, entry.canvas[1] / (float)entry.ppu, entry.pivot[0], entry.pivot[1], entry.frames.Length, entry.frames.Length, true, IsCanvasFamily(family.Source)));
                    }
                }
            }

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

        public static void RunFromCommandLine()
        {
            try
            {
                var arguments = Environment.GetCommandLineArgs();
                var steps = new[] { "import", "materials", "prefab", "atlas", "profile" };
                for (var i = 0; i + 1 < arguments.Length; i++)
                {
                    if (arguments[i] == "-f007cSteps")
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

            if (set.Contains("materials"))
            {
                CreateMaterials();
            }

            if (set.Contains("prefab"))
            {
                BuildPrefab();
            }

            if (set.Contains("atlas"))
            {
                CreateEnvironmentAtlases();
            }

            if (set.Contains("profile"))
            {
                BuildProfile();
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[F007CArtIntegration] done: steps " + string.Join(",", set));
        }

        /// <summary>Copies the export files byte for byte (each hash checked against the manifest) into <see cref="MeshFolder"/>. The GLB is a check artefact and stays in <c>art-source</c>.</summary>
        public static void ImportSources()
        {
            Directory.CreateDirectory(MeshFolder);
            var manifest = ReadManifest();
            var wanted = new[] { Asset + ".fbx", Asset + ".albedo.png", Asset + ".emissive.png", "f007-c-ramp.png", Asset + ".blob.png" };
            foreach (var name in wanted)
            {
                var entry = manifest.files.FirstOrDefault(f => f.file == "export/" + name) ?? throw new InvalidOperationException("The manifest has no row for " + name);
                CopyBytes(SourceRoot + "/" + entry.file, MeshFolder + "/" + name, entry.sha256);
            }

            var r1Manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(R1Source + "/manifest.json"));
            foreach (var set in R1Sets)
            {
                var name = "f007-c-r1-" + set + "-ramp.png";
                var entry = r1Manifest.files.FirstOrDefault(f => f.file == "export/" + name) ?? throw new InvalidOperationException("The R1 manifest has no row for " + name);
                CopyBytes(R1Source + "/" + entry.file, MeshFolder + "/" + name, entry.sha256);
            }

            foreach (var row in Machines.Where(m => m.Folder != null))
            {
                var machineManifest = ReadMachineManifest(row);
                foreach (var name in new[] { row.AssetId + ".fbx", row.AssetId + ".blob.png" })
                {
                    var entry = machineManifest.files.FirstOrDefault(f => f.file == name) ?? throw new InvalidOperationException("The manifest of " + row.AssetId + " has no row for " + name);
                    CopyBytes(row.SourceDir + "/" + entry.file, MeshFolder + "/" + name, entry.sha256);
                }
            }

            foreach (var family in EnvironmentFolders)
            {
                var folder = EnvFolder(family.Unity);
                Directory.CreateDirectory(folder);
                foreach (var entry in ReadEnvManifest(family.Source).entries)
                {
                    var row = new FrameManifestRow { assetId = entry.assetId, key = entry.key, ppu = entry.ppu, fps = entry.fps, canvas = entry.canvas, pivot = entry.pivot };
                    File.WriteAllText(folder + "/" + entry.assetId + ".manifest.json", JsonUtility.ToJson(row, true) + "\n");
                    foreach (var frame in entry.frames)
                    {
                        CopyBytes(EnvSourceDir(family.Source) + "/" + frame.file, folder + "/" + Path.GetFileName(frame.file), frame.sha256);
                    }
                }
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        /// <summary>One Sprite Atlas v2 per environment family (the C rules: bilinear, compressed per platform, padding 2, pages of at most 512 x 512). Reports the packed pages.</summary>
        public static void CreateEnvironmentAtlases()
        {
            foreach (var family in EnvironmentFolders)
            {
                var folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(EnvFolder(family.Unity));
                if (folder == null)
                {
                    throw new InvalidOperationException("The folder " + EnvFolder(family.Unity) + " is not imported yet: run the import step first.");
                }

                var atlasFamily = EnvAtlasFamily(family.Source);
                F007SpriteAtlasSettings.CreateFamilyAtlas(F007Look.C, atlasFamily, F007ImportRules.ProductionRoot, folder);
                var path = F007SpriteAtlasSettings.AtlasPath(F007Look.C, atlasFamily, F007ImportRules.ProductionRoot);
                var atlas = AssetDatabase.LoadAssetAtPath<UnityEngine.U2D.SpriteAtlas>(path);
                if (atlas == null)
                {
                    Debug.LogWarning("[F007CArtIntegration] the atlas " + path + " could not be loaded as a SpriteAtlas; page sizes are not reported.");
                    continue;
                }

                try
                {
                    UnityEditor.U2D.SpriteAtlasUtility.PackAtlases(new[] { atlas }, EditorUserBuildSettings.activeBuildTarget);
                    var pages = AssetDatabase.LoadAllAssetRepresentationsAtPath(path).OfType<Texture2D>().ToArray();
                    Debug.Log("[F007CArtIntegration] atlas " + atlasFamily + ": sprites " + atlas.spriteCount + ", pages " + pages.Length + " (" + string.Join(", ", pages.Select(p => p.width + "x" + p.height)) + ")");
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("[F007CArtIntegration] packing the atlas for the page report failed (" + exception.GetType().Name + "): " + exception.Message);
                }
            }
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

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                throw new InvalidOperationException("No " + typeof(T).Name + " at " + path + ": run the earlier steps first.");
            }

            return asset;
        }

        private static Material EnsureMaterial(string path, Shader shader)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                material = new Material(shader) { name = Path.GetFileNameWithoutExtension(path), enableInstancing = false };
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            return material;
        }

        public static void CreateMaterials()
        {
            foreach (var set in R1Sets)
            {
                var toon = EnsureMaterial(ToonMaterialPathOf(set), Load<Shader>(ToonShaderPath));
                toon.SetTexture("_AlbedoTex", Load<Texture2D>(AlbedoPath));
                toon.SetTexture("_EmissiveTex", Load<Texture2D>(EmissivePath));
                toon.SetTexture("_RampTex", Load<Texture2D>(R1RampPath(set)));
                // The project is in Gamma colour space, so a colour is the value the frame shows: the shade floor of Y 0.045 (relative luminance, WB 14) is the display colour (0.2214, 0.2350, 0.2700).
                toon.SetColor("_ShadeFloor", new Color(0.2214f, 0.2350f, 0.2700f, 1f));
                toon.SetColor("_RimColor", new Color(0.55f, 0.66f, 0.90f, 1f));
                toon.SetColor("_EmissiveColor", LampLit0);
                toon.SetVector("_Thresholds", new Vector4(0.15f, 0.55f, 0.02f, 0.66f));
                toon.SetVector("_RimParams", new Vector4(0.80f, 0.06f, 0.55f, 2.0f));
                toon.SetFloat("_EmissiveIntensity", 1f);
                toon.SetFloat("_RampGain", R1RampGain);
                toon.SetFloat("_RootDepth", 0f);
                toon.renderQueue = MeshRenderQueue;
                EditorUtility.SetDirty(toon);
            }

            var clay = EnsureMaterial(ClayMaterialPath, Load<Shader>(ClayShaderPath));
            clay.SetColor("_ClayColor", new Color(ClayGrey, ClayGrey, ClayGrey, 1f));
            EditorUtility.SetDirty(clay);

            var sprite = EnsureMaterial(SpriteMaterialPath, Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? throw new InvalidOperationException("The URP sprite shader is missing."));
            EditorUtility.SetDirty(sprite);

            var floor = Load<Shader>(FloorShaderPath);
            var key = EnsureMaterial(FloorKeyMaterialPath, floor);
            key.SetFloat("_LampsOn", 0f);
            key.SetColor("_DeckGain", DeckGain);
            EditorUtility.SetDirty(key);
            var lamps = EnsureMaterial(FloorLampMaterialPath, floor);
            lamps.SetFloat("_LampsOn", 1f);
            lamps.SetColor("_DeckGain", DeckGain);
            EditorUtility.SetDirty(lamps);
            AssetDatabase.SaveAssets();
        }

        /// <summary>The Miner prefab: the FBX instance with the toon material on every renderer, and a <c>Blob</c> sprite child (the soft contact shadow, with the explicit sprite material).</summary>
        public static GameObject BuildPrefab()
        {
            GameObject miner = null;
            foreach (var row in Machines)
            {
                var built = BuildPrefab(row);
                miner = miner ?? built;
            }

            return miner;
        }

        /// <summary>One machine prefab: the FBX instance with the shared toon material on every renderer and a <c>Blob</c> sprite child of the machine's own blob.</summary>
        public static GameObject BuildPrefab(MachineRow row)
        {
            Directory.CreateDirectory(MachineFolder);
            var model = Load<GameObject>(row.FbxPath);
            var toon = Load<Material>(row.ToonMaterialPath);
            var root = new GameObject(Path.GetFileNameWithoutExtension(row.PrefabPath));
            try
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                instance.name = "Model";
                foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
                {
                    renderer.sharedMaterial = toon;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }

                var blobObject = new GameObject("Blob");
                blobObject.transform.SetParent(root.transform, false);
                var blob = blobObject.AddComponent<SpriteRenderer>();
                blob.sprite = Load<Sprite>(row.BlobPath);
                blob.sharedMaterial = Load<Material>(SpriteMaterialPath);
                return PrefabUtility.SaveAsPrefabAsset(root, row.PrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        /// <summary>Builds or updates <see cref="ProfilePath"/>: the F007-C profile, the shipped look (not a prototype, 96 PPU, bilinear, the plated indicator set, the Universal renderer, the mesh set).</summary>
        public static LookProfile BuildProfile()
        {
            var table = LookProfileRequirementTable.FromRows(Requirements());
            var entries = new List<PresentationSpriteEntry>();
            foreach (var id in F007AArtIntegration.GlyphAssetIds)
            {
                entries.Add(new PresentationSpriteEntry(F007AArtIntegration.GlyphKeyOf(id), Load<Sprite>(F007AArtIntegration.GlyphPath(id))));
            }

            foreach (var family in EnvironmentFolders)
            {
                foreach (var entry in ReadEnvManifest(family.Source).entries)
                {
                    var sprites = entry.frames.Select(f => Load<Sprite>(EnvFolder(family.Unity) + "/" + Path.GetFileName(f.file))).ToList();
                    foreach (var key in KeysOf(entry))
                    {
                        entries.Add(entry.frames.Length > 1 ? new PresentationSpriteEntry(key, sprites, entry.fps) : new PresentationSpriteEntry(key, sprites[0]));
                    }
                }
            }

            entries.AddRange(F007AArtIntegration.LoadSharedEntries());
            var catalog = new PresentationSpriteCatalog();
            catalog.UseRequirementTable(table);
            catalog.Configure(entries);
            if (!catalog.IsValid)
            {
                throw new InvalidOperationException("The F007-C catalog is invalid: " + catalog.Error);
            }

            var built = LookProfile.Create(LookProfile.PrototypeCId, false, catalog, table, Ppu);
            built.ConfigureRendering(LookWorldRenderer.Universal, LookCameraPolicy.Continuous, LookFiltering.Bilinear);
            var bindings = Machines.Select(m => new MeshMachineBinding(m.Key, Load<GameObject>(m.PrefabPath))).ToArray();
            // T628: the bindings are the one store of the mesh set (the legacy prefab array stays empty).
            built.ConfigureMeshes(null, Load<UnityEngine.Rendering.RenderPipelineAsset>(PipelinePath), SortOrderTable.ForPrototypeC(), MeshDepthSettings.ForPrototypeC());
            built.ConfigureMeshMachines(bindings);
            built.ConfigureMeshMaterials(Load<Material>(SpriteMaterialPath), Load<Material>(FloorKeyMaterialPath), Load<Material>(FloorLampMaterialPath));
            built.ConfigureUpgradeGlyphCentre(UpgradeGlyphCentreXF006Pixels, UpgradeGlyphCentreYF006Pixels);
            built.ConfigureLayoutPitch(new LayoutPitchSettings { pitchWorld = new Vector2(2.9166667f, 2.25f), depthSelectsOverlap = true });
            var serialized = new SerializedObject(built);
            serialized.FindProperty("indicatorSet").stringValue = LookProfile.PlatedIndicatorSet;
            serialized.FindProperty("indicatorScreenPoints").floatValue = IndicatorGlyphs.TargetPoints;
            serialized.FindProperty("environmentFamily").stringValue = LookProfile.SiteEnvironmentFamilyC;
            serialized.FindProperty("ownsSiteEnvironment").boolValue = true;
            serialized.FindProperty("lightingMood").stringValue = "warm dusk key (hue 40) from the screen left at 40 degrees, up to four warm lamps in A's lit_0 amber (the depot, the selected machine and the nearest running ones), lit 2D floor in chunks, blob contact shadows, no real shadows (prototype build only)";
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

        /// <summary>The first problem of the C profile asset as saved (null when it resolves): the profile's own checks, N1 and the catalog.</summary>
        public static string ProfileProblem()
        {
            var profile = AssetDatabase.LoadAssetAtPath<LookProfile>(ProfilePath);
            if (profile == null)
            {
                return "no profile asset at " + ProfilePath;
            }

            var problem = profile.FirstProblem() ?? profile.RendererProblem();
            if (problem != null)
            {
                return problem;
            }

            profile.SpriteCatalog.UseRequirementTable(profile.RequirementTable);
            return profile.SpriteCatalog.Validate() ? null : profile.SpriteCatalog.Error;
        }
    }

    /// <summary>
    /// T626: the import rules of the C mesh assets under <c>Art/F007/Production/C/Mesh/</c> (brief C sections 3 and 6a). The FBX imports at world scale with no materials, no animation and no read access;
    /// the swatch atlas is sRGB with mips and trilinear filtering (ASTC 6x6 on Android, BC7 on Windows), the emissive mask and the shared ramp are linear (the mask ASTC 4x4 and BC7, no mips; the ramp
    /// uncompressed, point filtered), and the blob is a bilinear 48 pixel per unit sprite. <see cref="F007SpriteImportPostprocessor"/> leaves these paths alone.
    /// </summary>
    public sealed class F007CMeshImport : AssetPostprocessor
    {
        public const string Folder = F007CArtIntegration.MeshFolder + "/";

        public static bool IsMeshAsset(string assetPath) =>
            !string.IsNullOrEmpty(assetPath) && assetPath.StartsWith(Folder, StringComparison.Ordinal);

        public static bool IsAlbedo(string assetPath) => assetPath.EndsWith(".albedo.png", StringComparison.Ordinal);

        public static bool IsEmissive(string assetPath) => assetPath.EndsWith(".emissive.png", StringComparison.Ordinal);

        public static bool IsRamp(string assetPath) => assetPath.EndsWith("-ramp.png", StringComparison.Ordinal);

        public static bool IsBlob(string assetPath) => assetPath.EndsWith(".blob.png", StringComparison.Ordinal);

        private void OnPreprocessModel()
        {
            if (!IsMeshAsset(assetPath) || !assetPath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.importVisibility = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.isReadable = false;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.optimizeMeshPolygons = true;
            importer.optimizeMeshVertices = true;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.None;
            importer.weldVertices = false;
            importer.swapUVChannels = false;
            importer.generateSecondaryUV = false;
        }

        private void OnPreprocessTexture()
        {
            if (!IsMeshAsset(assetPath) || !assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 512;
            importer.anisoLevel = 1;
            if (IsBlob(assetPath))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 48f;
                importer.spritePivot = new Vector2(0.5f, 0.5f);
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                SetFormats(importer, TextureImporterFormat.ASTC_6x6, TextureImporterFormat.BC7);
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                return;
            }

            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = false;
            if (IsRamp(assetPath))
            {
                importer.sRGBTexture = false;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Point;
                SetFormats(importer, TextureImporterFormat.RGBA32, TextureImporterFormat.RGBA32);
            }
            else if (IsEmissive(assetPath))
            {
                importer.sRGBTexture = false;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                SetFormats(importer, TextureImporterFormat.ASTC_4x4, TextureImporterFormat.BC7);
            }
            else
            {
                importer.sRGBTexture = true;
                importer.mipmapEnabled = true;
                importer.filterMode = FilterMode.Trilinear;
                SetFormats(importer, TextureImporterFormat.ASTC_6x6, TextureImporterFormat.BC7);
            }
        }

        private static void SetFormats(TextureImporter importer, TextureImporterFormat android, TextureImporterFormat windows)
        {
            foreach (var pair in new[] { ("Android", android), ("Standalone", windows) })
            {
                var settings = importer.GetPlatformTextureSettings(pair.Item1);
                settings.overridden = true;
                settings.maxTextureSize = 512;
                settings.format = pair.Item2;
                importer.SetPlatformTextureSettings(settings);
            }
        }
    }
}
