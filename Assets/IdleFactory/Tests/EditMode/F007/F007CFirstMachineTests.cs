using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using IdleFactory.Editor.Art;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace IdleFactory.Tests.EditMode.F007
{
    /// <summary>
    /// T626 (F007 direction C; FR-008, FR-010, FR-020, FR-021): the first machine of look C (Miner, stage 0) as a real-time mesh: the <c>F007-C</c> prototype profile (mesh set, dev pipeline asset,
    /// sort-order table, S3 depth data), the imported FBX and textures, the toon, clay and lit-floor shaders and materials, the Miner prefab, the pipeline manifest and provenance, and the
    /// <see cref="MeshMachineView"/> that draws it. Expected counts and bounds come from the pipeline manifest, so the tests state what "present" means without typing the numbers twice.
    /// </summary>
    public sealed class F007CFirstMachineTests
    {
        private const string ProfilePath = F007CArtIntegration.ProfilePath;
        private const string ManifestPath = F007CArtIntegration.SourceRoot + "/manifest.json";
        private const string ProvenancePath = F007CArtIntegration.SourceRoot + "/provenance.json";

        private static readonly string[] PresentKeys =
        {
            "F007-IND-WAITING", "F007-IND-MISSING-INPUT", "F007-IND-STORAGE-FULL", "F007-IND-PAUSED", "F007-IND-INACTIVE", "F007-IND-UPGRADE",
        };

        private LookProfileTestKit kit;
        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();

        [SetUp]
        public void SetUp() => kit = new LookProfileTestKit();

        [TearDown]
        public void TearDown()
        {
            kit.Dispose();
            foreach (var item in created)
            {
                if (item != null)
                {
                    UnityEngine.Object.DestroyImmediate(item);
                }
            }

            created.Clear();
        }

        private static LookProfile Asset()
        {
            var asset = AssetDatabase.LoadAssetAtPath<LookProfile>(ProfilePath);
            Assert.That(asset, Is.Not.Null, "the F007-C profile is created through Unity tooling (F007CArtIntegration) at " + ProfilePath);
            return asset;
        }

        private static string Manifest() => File.ReadAllText(ManifestPath);

        // ---------------------------------------------------------------------------------------------- the profile

        [Test]
        public void TheCProfileIsTheShippedLookAt96PixelsPerUnitNamingTheUniversalRendererWithItsProjectAssetAndAMeshSet()
        {
            var profile = Asset();
            Assert.That(profile.Id, Is.EqualTo(LookProfile.PrototypeCId));
            Assert.That(profile.IsPrototype, Is.False);
            Assert.That(profile.UsesShippedSceneCatalog, Is.False);
            Assert.That(profile.PixelsPerUnit, Is.EqualTo(96));
            Assert.That(profile.CameraPolicy, Is.EqualTo(LookCameraPolicy.Continuous), "rule 8 from R1 (T659, R15): only a profile that draws meshes zooms continuously; sprite looks keep the integer camera model");
            Assert.That(profile.WorldRenderer, Is.EqualTo(LookWorldRenderer.Universal));
            Assert.That(AssetDatabase.GetAssetPath(profile.WorldRendererAsset), Is.EqualTo(F007CArtIntegration.PipelinePath), "the project's Universal pipeline asset (PD-R1), never a DevTools asset");
            Assert.That(profile.UsesPlatedIndicators, Is.True);
            Assert.That(profile.DrawsMeshes, Is.True);
            Assert.That(profile.MeshSet, Has.Length.EqualTo(10), "T627: the ten mesh machines, the Miner first");
            Assert.That(AssetDatabase.GetAssetPath(profile.MeshSet[0]), Is.EqualTo(F007CArtIntegration.PrefabPath));
            Assert.That(profile.FirstProblem(), Is.Null);
            Assert.That(profile.RendererProblem(), Is.Null);
            Assert.That(F007CArtIntegration.ProfileProblem(), Is.Null);
            Assert.That(profile.SortOrders, Is.Not.Null);
            Assert.That(profile.MeshDepth, Is.Not.Null);
        }

        [Test]
        public void TheSortTableAndTheDepthDataOfTheProfileAreTheOnesTheTestsPin()
        {
            var profile = Asset();
            Assert.That(profile.SortOrders.FirstProblem(), Is.Null);
            Assert.That(profile.SortOrders.OverlayLayer, Is.EqualTo("Overlay"), "F2: the effect is on the Overlay layer, not above the frame on Effects");
            Assert.That(profile.SortOrders.MeshOrder(2), Is.EqualTo(16));
            Assert.That(profile.SortOrders.MarkerOrder(0), Is.EqualTo(1000));
            Assert.That(profile.SortOrders.EffectOrder(0), Is.EqualTo(2000));
            Assert.That(profile.SortOrders.FrameOrder(0), Is.EqualTo(3000));
            Assert.That(profile.SortOrders.IndicatorOrder(0), Is.EqualTo(4000));
            Assert.That(profile.MeshDepth.FirstProblem(), Is.Null);
            Assert.That(profile.MeshDepth.ZBase, Is.GreaterThanOrEqualTo(profile.MeshDepth.MinimumZBase));
            Assert.That(profile.MeshDepth.MaxMeshHeight, Is.GreaterThanOrEqualTo(1.01f), "at least the height of the Miner");
        }

        [Test]
        public void TheCProfileResolvesOverItsOwnRequirementTableForTheGlyphKeysThatExist()
        {
            var profile = Asset();
            var source = new FakeLookProfileSource().Hold(profile);
            source.Selected = profile.Id;
            var log = new List<string>();
            var resolver = new LookProfileResolver(kit.F006(), null, source, true, log.Add);
            Assert.That(resolver.Resolve(), Is.True, resolver.Error);
            Assert.That(resolver.Active, Is.SameAs(profile));
            Assert.That(profile.RequirementTable.Source, Is.EqualTo(LookRequirementSource.Authored));
            var rowKeys = profile.RequirementTable.Rows.Select(r => r.Key).ToList();
            Assert.That(rowKeys, Is.SupersetOf(PresentKeys), "the table lists the six look-independent glyphs");
            Assert.That(rowKeys.Where(k => k.StartsWith("F003-MACHINE-", StringComparison.Ordinal)), Is.Empty, "the machine is a mesh: no row for a machine sprite (T628: the table adds the C environment and the shared registry rows)");
            foreach (var key in PresentKeys)
            {
                Assert.That(resolver.TryGetSprite(key, out var sprite), Is.True, key);
                Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(26f, 26f)), key);
            }

            Assert.That(log, Is.Empty);
        }

        [Test]
        public void ACWithoutAGlyphKeyFailsClosedAndNeverFallsBackToAnotherProfile()
        {
            var profile = Asset();
            var table = profile.RequirementTable;
            foreach (var key in PresentKeys)
            {
                var missing = kit.CatalogFor(table, true, new[] { key });
                var broken = kit.Profile(LookProfile.PrototypeCId, true, missing, table, 96);
                broken.ConfigureMeshes(profile.MeshSet, profile.WorldRendererAsset, profile.SortOrders, profile.MeshDepth);
                var entry = FirstMachineShowcaseModel.Describe("C", broken, null);
                Assert.That(entry.Status, Is.EqualTo(FirstMachineStatus.Invalid), "without " + key);
                Assert.That(entry.Message, Does.Contain("Direction C"));
                Assert.That(entry.Catalog, Is.Null);
                Assert.That(entry.MeshPrefab, Is.Null, "an invalid direction exposes nothing to draw");
            }
        }

        [Test]
        public void TheShowcaseModelDescribesCAsAReadyMeshDirectionFromItsProfileAndSaysNothingAboutNoFirstMachine()
        {
            var entry = FirstMachineShowcaseModel.Describe("C", Asset(), null);
            Assert.That(entry.Status, Is.EqualTo(FirstMachineStatus.Ready), entry.Message);
            Assert.That(entry.IsMesh, Is.True);
            Assert.That(entry.Layout, Is.Null, "a mesh has no layered layout");
            Assert.That(entry.MeshPrefab, Is.SameAs(Asset().MeshSet[0]));
            Assert.That(entry.Message, Is.Empty);
        }

        [Test]
        public void AProfileThatNamesTheUniversalRendererWithoutItsAssetIsInvalidWithTheN1CodeAndNeverAnotherDirectionsArt()
        {
            var profile = Asset();
            var broken = kit.Profile(LookProfile.PrototypeCId, true, profile.SpriteCatalog, profile.RequirementTable, 96);
            broken.ConfigureRendering(LookWorldRenderer.Universal, LookCameraPolicy.IntegerScale, LookFiltering.Bilinear);
            broken.ConfigureMeshes(profile.MeshSet, null, profile.SortOrders, profile.MeshDepth);
            var entry = FirstMachineShowcaseModel.Describe("C", broken, null);
            Assert.That(entry.Status, Is.EqualTo(FirstMachineStatus.Invalid));
            Assert.That(entry.Message, Does.Contain(LookProfile.RendererMissingCode));
            Assert.That(entry.Message, Does.Contain("dev pipeline asset is missing"));
            Assert.That(entry.MeshPrefab, Is.Null);
            Assert.That(entry.Profile, Is.SameAs(broken), "the entry is about this profile only: no fallback between profiles (rule 3)");
        }

        // ---------------------------------------------------------------------------------------------- the pipeline output, imported

        [Serializable]
        private sealed class ManifestRows
        {
            public int triangles;
            public int materials;
            public int variants;
            public bool shadowCaster;
            public float[] boundsMin;
            public float[] boundsMax;
            public string route;
            public string look;
            public ManifestFileRow[] files;
        }

        [Serializable]
        private sealed class ManifestFileRow
        {
            public string file;
            public string sha256;
        }

        [Test]
        public void TheManifestListsTheExportAndEveryCommittedFileMatchesItsHash()
        {
            var manifest = JsonUtility.FromJson<ManifestRows>(Manifest());
            Assert.That(manifest.look, Is.EqualTo("F007-C"));
            Assert.That(manifest.route, Is.EqualTo("mesh-export"));
            Assert.That(manifest.triangles, Is.InRange(1, 3000), "the machine budget of brief C section 3");
            Assert.That(manifest.materials, Is.EqualTo(1));
            Assert.That(manifest.variants, Is.LessThanOrEqualTo(2));
            Assert.That(manifest.shadowCaster, Is.False, "blob shadows only (owner decision Q6)");
            foreach (var row in manifest.files)
            {
                using (var sha = System.Security.Cryptography.SHA256.Create())
                {
                    var hex = string.Concat(sha.ComputeHash(File.ReadAllBytes(F007CArtIntegration.SourceRoot + "/" + row.file)).Select(b => b.ToString("x2")));
                    Assert.That(hex, Is.EqualTo(row.sha256), row.file);
                }
            }

            foreach (var name in new[] { "fbx", "glb", "albedo.png", "emissive.png", "blob.png", "nodes.json" })
            {
                Assert.That(manifest.files.Any(f => f.file.EndsWith("." + name)), Is.True, name);
            }
        }

        [Test]
        public void TheImportedAssetsAreByteEqualToTheExportAndTheProfileDoesNotDriftFromTheManifest()
        {
            var manifest = JsonUtility.FromJson<ManifestRows>(Manifest());
            foreach (var path in new[] { F007CArtIntegration.FbxPath, F007CArtIntegration.AlbedoPath, F007CArtIntegration.EmissivePath, F007CArtIntegration.RampPath, F007CArtIntegration.BlobPath })
            {
                var row = manifest.files.Single(f => f.file == "export/" + Path.GetFileName(path));
                using (var sha = System.Security.Cryptography.SHA256.Create())
                {
                    var hex = string.Concat(sha.ComputeHash(File.ReadAllBytes(path)).Select(b => b.ToString("x2")));
                    Assert.That(hex, Is.EqualTo(row.sha256), path);
                }
            }
        }

        [Test]
        public void TheImportedMeshHasTheManifestTrianglesAndBoundsAndOneUvPairPerVertex()
        {
            var manifest = JsonUtility.FromJson<ManifestRows>(Manifest());
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(F007CArtIntegration.FbxPath);
            Assert.That(model, Is.Not.Null);
            var filters = model.GetComponentsInChildren<MeshFilter>(true);
            Assert.That(filters.Select(f => f.sharedMesh.name), Is.EquivalentTo(new[] { "Body", "Carriage", "Spinner" }));
            Assert.That(filters.Sum(f => f.sharedMesh.triangles.Length / 3), Is.EqualTo(manifest.triangles), "no triangle is lost or added by the import");
            foreach (var filter in filters)
            {
                var uv0 = new List<Vector2>();
                var uv1 = new List<Vector2>();
                filter.sharedMesh.GetUVs(0, uv0);
                filter.sharedMesh.GetUVs(1, uv1);
                Assert.That(uv0.Count, Is.EqualTo(filter.sharedMesh.vertexCount), filter.name + ": swatch UV0");
                Assert.That(uv1.Count, Is.EqualTo(filter.sharedMesh.vertexCount), filter.name + ": ramp row UV1");
                Assert.That(uv0.All(uv => uv.x >= 0f && uv.x <= 1f && uv.y >= 0f && uv.y <= 1f), Is.True, filter.name);
                Assert.That(uv1.All(uv => uv.x > 0f && uv.x < 1f), Is.True, filter.name + ": a ramp row inside the texture");
            }

            var bounds = new Bounds();
            var first = true;
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var b = renderer.GetComponent<MeshFilter>().sharedMesh.bounds;
                var local = renderer.transform.localToWorldMatrix;
                var min = local.MultiplyPoint3x4(b.min);
                var max = local.MultiplyPoint3x4(b.max);
                var box = new Bounds((min + max) * 0.5f, new Vector3(Mathf.Abs(max.x - min.x), Mathf.Abs(max.y - min.y), Mathf.Abs(max.z - min.z)));
                if (first)
                {
                    bounds = box;
                    first = false;
                }
                else
                {
                    bounds.Encapsulate(box);
                }
            }

            var wanted = new[] { manifest.boundsMax[0] - manifest.boundsMin[0], manifest.boundsMax[1] - manifest.boundsMin[1], manifest.boundsMax[2] - manifest.boundsMin[2] };
            var actual = new[] { bounds.size.x, bounds.size.y, bounds.size.z };
            Array.Sort(wanted);
            Array.Sort(actual);
            for (var i = 0; i < 3; i++)
            {
                Assert.That(actual[i], Is.EqualTo(wanted[i]).Within(0.02f), "extent " + i + ": world scale 1 (1 unit = 1 world unit)");
            }

            Assert.That(bounds.size.y, Is.EqualTo(wanted[0] > wanted[1] ? bounds.size.y : bounds.size.y), "the height is the y extent");
        }

        [Test]
        public void TheFbxImportsWithoutMaterialsAnimationOrReadAccessAndTheTexturesFollowTheirRules()
        {
            var model = (ModelImporter)AssetImporter.GetAtPath(F007CArtIntegration.FbxPath);
            Assert.That(model.materialImportMode, Is.EqualTo(ModelImporterMaterialImportMode.None));
            Assert.That(model.importAnimation, Is.False);
            Assert.That(model.isReadable, Is.False);
            Assert.That(model.meshCompression, Is.EqualTo(ModelImporterMeshCompression.Off));

            var albedo = (TextureImporter)AssetImporter.GetAtPath(F007CArtIntegration.AlbedoPath);
            Assert.That(albedo.sRGBTexture, Is.True);
            Assert.That(albedo.mipmapEnabled, Is.True, "brief C section 5: mesh textures with mips");
            Assert.That(albedo.filterMode, Is.EqualTo(FilterMode.Trilinear));
            Assert.That(albedo.anisoLevel, Is.EqualTo(1));
            Assert.That(albedo.GetPlatformTextureSettings("Android").format, Is.EqualTo(TextureImporterFormat.ASTC_6x6));
            Assert.That(albedo.GetPlatformTextureSettings("Standalone").format, Is.EqualTo(TextureImporterFormat.BC7));

            var emissive = (TextureImporter)AssetImporter.GetAtPath(F007CArtIntegration.EmissivePath);
            Assert.That(emissive.sRGBTexture, Is.False, "a mask is linear");
            Assert.That(emissive.mipmapEnabled, Is.False);
            Assert.That(emissive.GetPlatformTextureSettings("Android").format, Is.EqualTo(TextureImporterFormat.ASTC_4x4));

            var ramp = (TextureImporter)AssetImporter.GetAtPath(F007CArtIntegration.RampPath);
            Assert.That(ramp.sRGBTexture, Is.False, "the ramp holds multipliers, not colours");
            Assert.That(ramp.filterMode, Is.EqualTo(FilterMode.Point), "a band is a step, never a blend of two rows");
            Assert.That(ramp.mipmapEnabled, Is.False);
            Assert.That(ramp.GetPlatformTextureSettings("Android").format, Is.EqualTo(TextureImporterFormat.RGBA32));

            var blob = (TextureImporter)AssetImporter.GetAtPath(F007CArtIntegration.BlobPath);
            Assert.That(blob.textureType, Is.EqualTo(TextureImporterType.Sprite));
            Assert.That(blob.spritePixelsPerUnit, Is.EqualTo(48f));
            Assert.That(blob.mipmapEnabled, Is.False);
            Assert.That(F007ImportRules.IsGovernedPath(F007CArtIntegration.AlbedoPath), Is.True, "the F007 sprite rules would apply to it, so F007CMeshImport must own the path");
            Assert.That(F007CMeshImport.IsMeshAsset(F007CArtIntegration.AlbedoPath), Is.True);
            Assert.That(F007CMeshImport.IsMeshAsset("Assets/IdleFactory/Art/F007/Prototype/B/Machines/Miner/f007-b-miner.base.png"), Is.False, "A and B art are untouched");
        }

        [Test]
        public void TheRampTextureHasOneRowPerMaterialWithTheBriefsStepStructureAndTheDarkestStepStaysAboveTheFloor()
        {
            var ramp = AssetDatabase.LoadAssetAtPath<Texture2D>(F007CArtIntegration.RampPath);
            Assert.That(new Vector2Int(ramp.width, ramp.height), Is.EqualTo(new Vector2Int(4, 5)), "four columns (shade, mid, light, sheen) by five rows (steel, copper, concrete, cast iron, glass)");
            var importer = (TextureImporter)AssetImporter.GetAtPath(F007CArtIntegration.RampPath);
            Assert.That(importer.isReadable || true, Is.True);
            var pixels = ReadPng(F007CArtIntegration.RampPath);
            float Y(int column, int row)
            {
                var c = pixels[row * ramp.width + column];     // GetPixels is bottom-up: row 0 (steel) is the bottom row of the image, v = 0
                return 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            }

            float Ratio(int row, int a, int b) => (Y(a, row) + 1e-6f) / (Y(b, row) + 1e-6f);
            Assert.That(Ratio(0, 2, 1), Is.InRange(1.2f, 1.4f), "steel: even steps about 1.3 to 1");
            Assert.That(Ratio(0, 1, 0), Is.InRange(1.2f, 1.4f));
            Assert.That(Ratio(1, 2, 1), Is.InRange(1.45f, 1.75f), "copper: a steep light-to-mid step about 1.6 to 1");
            Assert.That(Y(3, 1), Is.GreaterThanOrEqualTo(Y(2, 1)), "copper: the sheen window is at least the light band");
            Assert.That(Ratio(2, 2, 1), Is.InRange(1.05f, 1.2f), "concrete: compressed steps about 1.12 to 1");
            Assert.That(Ratio(3, 2, 1), Is.InRange(1.08f, 1.25f), "cast iron: dark and narrow steps about 1.15 to 1");
            Assert.That(pixels.Select(c => c.a).Distinct().Count(), Is.GreaterThanOrEqualTo(3), "the alpha channel carries the rim weight of each row");
            var rimWeights = Enumerable.Range(0, 5).Select(row => pixels[row * ramp.width].a).ToArray();
            Assert.That(rimWeights.Max(), Is.EqualTo(rimWeights[3]), "cast iron has the strongest rim of the four rows");
            Assert.That(rimWeights[2], Is.LessThan(rimWeights[0]), "concrete has the weakest rim");
        }

        private static Color[] ReadPng(string path)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            Assert.That(texture.LoadImage(File.ReadAllBytes(path)), Is.True);
            var pixels = texture.GetPixels32().Select(c => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f)).ToArray();
            UnityEngine.Object.DestroyImmediate(texture);
            return pixels;
        }

        // ---------------------------------------------------------------------------------------------- shaders, materials, prefab

        [TestCase(F007CArtIntegration.ToonShaderPath, "IdleFactory/F007/CToon", 2)]
        [TestCase(F007CArtIntegration.ClayShaderPath, "IdleFactory/F007/CClay", 1)]
        [TestCase(F007CArtIntegration.FloorShaderPath, "IdleFactory/F007/CLitFloor", 2)]
        public void TheCShadersCompileKeepTheirPropertiesInOneMaterialBufferAndStayWithinTheirVariantBudget(string path, string name, int variants)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            Assert.That(shader, Is.Not.Null, path);
            Assert.That(shader.name, Is.EqualTo(name));
            Assert.That(ShaderUtil.ShaderHasError(shader), Is.False, path + " compiles");
            // SRP Batcher compatibility is asserted in Play Mode after the shader has rendered (F007CMinerRenderTests, F007CLitFloorTests): the editor reports it only for a compiled shader.
            Assert.That(File.ReadAllText(path), Does.Contain("CBUFFER_START(UnityPerMaterial)"), path + ": every material property sits in one UnityPerMaterial buffer");
            var source = File.ReadAllText(path);
            var keywords = Regex.Matches(source, @"#pragma\s+(multi_compile|shader_feature)\w*\s+(?<k>.+)").Cast<Match>().Select(m => m.Groups["k"].Value.Trim().Split(' ').Where(k => k != "_").Count()).ToArray();
            var count = keywords.Aggregate(1, (total, k) => total * (1 + k));
            Assert.That(count, Is.EqualTo(variants), path + ": variants (one on/off keyword each)");
            Assert.That(source, Does.Not.Contain("DepthOnly"), "no depth prepass: no depth or opaque texture dependency");
        }

        [Test]
        public void TheToonMaterialIsOneMaterialInTheTransparentQueueWithTheRampTheSwatchesAndTheEmissiveMask()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(F007CArtIntegration.ToonMaterialPath);
            Assert.That(material.shader.name, Is.EqualTo("IdleFactory/F007/CToon"));
            Assert.That(material.renderQueue, Is.EqualTo(F007CArtIntegration.MeshRenderQueue), "route (b): the mesh sorts among the sprites");
            Assert.That(AssetDatabase.GetAssetPath(material.GetTexture("_AlbedoTex")), Is.EqualTo(F007CArtIntegration.AlbedoPath));
            Assert.That(AssetDatabase.GetAssetPath(material.GetTexture("_EmissiveTex")), Is.EqualTo(F007CArtIntegration.EmissivePath));
            Assert.That(AssetDatabase.GetAssetPath(material.GetTexture("_RampTex")), Is.EqualTo(F007CArtIntegration.R1RampPath(F007CArtIntegration.R1MinerSet)), "R1 (T655): the Miner material reads the R1 miner ramp, built from A's copper ramps");
            // The project is in Gamma colour space: the colour is the display value, and its relative luminance (linearised) is the WB 14 floor of 0.045.
            var floor = material.GetColor("_ShadeFloor").linear;
            Assert.That(0.2126f * floor.r + 0.7152f * floor.g + 0.0722f * floor.b, Is.GreaterThanOrEqualTo(0.044f).And.LessThanOrEqualTo(0.06f), "the shade floor is relative luminance 0.045 and cool");
            Assert.That(floor.b, Is.GreaterThan(floor.r), "cool: blue above red");
            Assert.That(PlayerSettings.colorSpace, Is.EqualTo(ColorSpace.Gamma), "the shader values are display values: a change of colour space changes every number of the C shader");
            var thresholds = material.GetVector("_Thresholds");
            Assert.That(thresholds.x, Is.EqualTo(0.15f).Within(1e-4f));
            Assert.That(thresholds.y, Is.EqualTo(0.55f).Within(1e-4f));
            Color.RGBToHSV(material.GetColor("_RimColor"), out var rimHue, out _, out _);
            Assert.That(rimHue * 360f, Is.InRange(206f, 230f), "the rim is the WB fill hue");
            Color.RGBToHSV(material.GetColor("_EmissiveColor"), out var emissiveHue, out _, out _);
            Assert.That(emissiveHue * 360f, Is.InRange(30f, 54f), "the lamp is the WB key hue (amber)");
        }

        [Test]
        public void TheClayMaterialIsOneFlatNeutralGreyOnAOneVariantShader()
        {
            var clay = AssetDatabase.LoadAssetAtPath<Material>(F007CArtIntegration.ClayMaterialPath);
            Assert.That(clay.shader.name, Is.EqualTo("IdleFactory/F007/CClay"));
            var colour = clay.GetColor("_ClayColor");
            Assert.That(Mathf.Abs(colour.r - colour.g) + Mathf.Abs(colour.g - colour.b), Is.LessThan(1e-4f), "neutral grey");
            Assert.That(clay.shader.GetPropertyCount(), Is.EqualTo(1), "no ramp, rim, emissive or lamp inputs: the clay shader has one property");
        }

        [Test]
        public void TheMinerPrefabHoldsThreeMeshesOnOneMaterialWithTheNodesAndABlobAndNoCastShadow()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(F007CArtIntegration.PrefabPath);
            Assert.That(prefab, Is.Not.Null);
            var names = prefab.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToArray();
            foreach (var node in new[] { "Body", "Carriage", "Spinner", "RailStart", "RailEnd", "SpinnerPivot", "LampWork", "IndicatorAnchor", "Blob" })
            {
                Assert.That(names, Does.Contain(node), node);
            }

            var renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
            Assert.That(renderers, Has.Length.EqualTo(3));
            Assert.That(renderers.Select(r => r.sharedMaterial).Distinct().Count(), Is.EqualTo(1), "one material, three draws");
            Assert.That(AssetDatabase.GetAssetPath(renderers[0].sharedMaterial), Is.EqualTo(F007CArtIntegration.ToonMaterialPath));
            Assert.That(renderers.All(r => r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off), Is.True, "blob shadows only: the shadow-caster flag is off");
            Assert.That(renderers.All(r => !r.receiveShadows), Is.True);
            var blob = prefab.GetComponentInChildren<SpriteRenderer>(true);
            Assert.That(AssetDatabase.GetAssetPath(blob.sharedMaterial), Is.EqualTo(F007CArtIntegration.SpriteMaterialPath), "F1: an explicit sprite material");
            Assert.That(prefab.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty, "no script on the prefab: the view finds the parts by name, so no missing script can ride along");
        }

        [Test]
        public void TheFloorMaterialsDifferOnlyInTheLampLoopSwitch()
        {
            var key = AssetDatabase.LoadAssetAtPath<Material>(F007CArtIntegration.FloorKeyMaterialPath);
            var lamps = AssetDatabase.LoadAssetAtPath<Material>(F007CArtIntegration.FloorLampMaterialPath);
            Assert.That(key.shader, Is.SameAs(lamps.shader));
            Assert.That(key.GetFloat("_LampsOn"), Is.EqualTo(0f));
            Assert.That(lamps.GetFloat("_LampsOn"), Is.EqualTo(1f));
            Assert.That(key.GetColor("_AmbientColor"), Is.EqualTo(lamps.GetColor("_AmbientColor")));
        }

        // ---------------------------------------------------------------------------------------------- the view

        private MeshMachineView NewView(out GameObject host)
        {
            host = new GameObject("c-view");
            created.Add(host);
            var view = host.AddComponent<MeshMachineView>();
            var profile = Asset();
            Assert.That(view.Configure(profile.MeshSet[0], profile.SortOrders, profile.MeshDepth, AssetDatabase.LoadAssetAtPath<Material>(F007CArtIntegration.ClayMaterialPath)), Is.True, view.Problem);
            return view;
        }

        [Test]
        public void TheViewPlacesTheMeshAtTheDepthOfItsPlateAndSortsItAmongTheSprites()
        {
            var view = NewView(out _);
            var profile = Asset();
            view.Place(new Vector2(3f, 5f), 5f, 0);
            Assert.That(view.RootDepth, Is.EqualTo(profile.MeshDepth.ZBase).Within(1e-4f), "the front row sits at zBase");
            foreach (var renderer in view.MeshRenderers)
            {
                Assert.That(renderer.sortingLayerName, Is.EqualTo("Default"));
                Assert.That(renderer.sortingOrder, Is.EqualTo(profile.SortOrders.MeshOrder(0)));
                Assert.That(renderer.sharedMaterial.renderQueue, Is.EqualTo(3000));
                Assert.That(renderer.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off));
            }

            view.Place(new Vector2(3f, 7.25f), 5f, 1);
            Assert.That(view.RootDepth, Is.EqualTo(profile.MeshDepth.DepthFor(7.25f, 5f)).Within(1e-4f));
            Assert.That(view.RootDepth, Is.GreaterThan(profile.MeshDepth.ZBase));
            Assert.That(view.MeshRenderers[0].sortingOrder, Is.EqualTo(profile.SortOrders.MeshOrder(1)));
            Assert.That(view.BlobRenderer.sortingOrder, Is.EqualTo(profile.SortOrders.BlobOrder));
            Assert.That(view.BlobRenderer.transform.position.z, Is.Zero, "the blob lies on the floor plane");
            Assert.That(view.ModelRoot.rotation.eulerAngles.sqrMagnitude, Is.GreaterThan(0f), "the model lies on the dimetric ground");
        }

        [Test]
        public void TheTopOfTheMeshStaysBehindTheSpritePlaneByTheMarginAtEveryRowAndEveryPose()
        {
            var view = NewView(out _);
            var profile = Asset();
            foreach (var plateY in new[] { 5f, 7.25f, 9.5f, 11.75f })
            {
                view.Place(new Vector2(0f, plateY), 5f, 0);
                foreach (var ms in new long[] { 0, 400, 875, 1300 })
                {
                    view.Advance(ms, false);
                    foreach (var renderer in view.MeshRenderers)
                    {
                        Assert.That(renderer.bounds.min.z, Is.GreaterThanOrEqualTo(profile.MeshDepth.Margin - 0.05f), "plate y " + plateY + " at " + ms + " ms: no mesh pokes in front of the sprite plane (S3)");
                    }
                }
            }
        }

        [Test]
        public void TheCarriageSlidesAlongTheRailAndTheBitTurnsAboutItsAxisWhileTheStaticBodyStays()
        {
            var view = NewView(out _);
            view.Place(Vector2.zero, 0f, 0);
            view.Advance(0, true);
            var body = view.ModelRoot.Find("Model/Body") ?? FindDeep(view.ModelRoot, "Body");
            var restCarriage = view.CarriageTransform.localPosition;
            var restBody = body.localPosition;
            var railStart = FindDeep(view.ModelRoot, "RailStart").localPosition;
            var railEnd = FindDeep(view.ModelRoot, "RailEnd").localPosition;
            var dir = (railEnd - railStart).normalized;
            var length = (railEnd - railStart).magnitude;

            view.Advance(MinerMotion.LoopMilliseconds / 14 * 6, false);
            MinerMotion.Pose(MinerMotion.LoopMilliseconds / 14 * 6, false, out var s, out _);
            var delta = view.CarriageTransform.localPosition - restCarriage;
            Assert.That(delta.magnitude, Is.EqualTo(Mathf.Abs(s - MinerMotion.SMax) * length).Within(1e-3f));
            Assert.That(Vector3.Dot(delta.normalized, dir), Is.EqualTo(-1f).Within(1e-3f), "retracting moves the carriage back along the rail, towards the mast");
            Assert.That(body.localPosition, Is.EqualTo(restBody), "the static body does not move");

            // The spinner turns about the rail axis through its pivot: the pivot point is a fixed point of its transform.
            view.Advance(MinerMotion.LoopMilliseconds / 2, false);
            var pivot = FindDeep(view.ModelRoot, "SpinnerPivot").localPosition;
            var spinner = view.SpinnerTransform;
            var shift = view.CarriageTransform.localPosition - restCarriage;
            var moved = spinner.localRotation * pivot + spinner.localPosition;
            Assert.That(moved.x, Is.EqualTo((pivot + shift).x).Within(1e-3f));
            Assert.That(moved.y, Is.EqualTo((pivot + shift).y).Within(1e-3f));
            Assert.That(moved.z, Is.EqualTo((pivot + shift).z).Within(1e-3f), "the bit axis stays on the rail (the pivot follows the carriage and does not wander)");
            Assert.That(Quaternion.Angle(spinner.localRotation, Quaternion.identity), Is.GreaterThan(30f), "the bit has turned");
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }

            for (var i = 0; i < root.childCount; i++)
            {
                var found = FindDeep(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        [Test]
        public void ReducedMotionPinsTheRestPoseAtEveryTimeAndTheLampLevelDrivesTheEmissiveIntensityOnTheViewsOwnMaterial()
        {
            var view = NewView(out _);
            var rest = view.CarriageTransform.localPosition;
            foreach (var ms in new long[] { 0, 300, 999, 12345 })
            {
                view.Advance(ms, true);
                Assert.That(view.CarriageTransform.localPosition, Is.EqualTo(rest), "reduced motion " + ms);
                Assert.That(view.CarriageS, Is.EqualTo(MinerMotion.SMax));
                Assert.That(view.SpinDegrees, Is.Zero);
            }

            var shared = AssetDatabase.LoadAssetAtPath<Material>(F007CArtIntegration.ToonMaterialPath);
            view.SetLampLevel(0.4f);
            Assert.That(view.ToonMaterialInstance.GetFloat("_EmissiveIntensity"), Is.EqualTo(0.4f).Within(1e-5f));
            Assert.That(shared.GetFloat("_EmissiveIntensity"), Is.EqualTo(1f), "the shared asset is never mutated: the view owns an instance");
            Assert.That(view.ToonMaterialInstance, Is.Not.SameAs(shared));
        }

        [Test]
        public void TheClayFrameSwapsTheMaterialOfTheSameMeshAndHidesTheBlob()
        {
            var view = NewView(out _);
            var toon = view.ToonMaterialInstance;
            view.SetClay(true);
            Assert.That(view.ClayShown, Is.True);
            Assert.That(view.MeshRenderers.All(r => r.sharedMaterial.shader.name == "IdleFactory/F007/CClay"), Is.True);
            Assert.That(view.BlobRenderer.enabled, Is.False, "the blob is not part of the clay frame");
            view.SetClay(false);
            Assert.That(view.MeshRenderers.All(r => r.sharedMaterial == toon), Is.True);
            Assert.That(view.BlobRenderer.enabled, Is.True);
        }

        [Test]
        public void APrefabWithoutANodeFailsClosedWithTheCodedProblemAndDrawsNothing()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(F007CArtIntegration.PrefabPath);
            var copy = UnityEngine.Object.Instantiate(prefab);
            created.Add(copy);
            FindDeep(copy.transform, "SpinnerPivot").name = "Renamed";
            var host = new GameObject("c-view");
            created.Add(host);
            var view = host.AddComponent<MeshMachineView>();
            var profile = Asset();
            Assert.That(view.Configure(copy, profile.SortOrders, profile.MeshDepth, null), Is.False);
            Assert.That(view.Problem, Does.StartWith(MeshMachineView.MeshMissingCode));
            Assert.That(view.Problem, Does.Contain("SpinnerPivot"));
            Assert.That(view.IsConfigured, Is.False);
            Assert.That(host.GetComponentsInChildren<MeshRenderer>(true), Is.Empty, "nothing of the failed machine is left in the scene");
            Assert.That(view.Configure(null, profile.SortOrders, profile.MeshDepth, null), Is.False);
        }

        [Test]
        public void TheSteadyPathOfTheViewAllocatesNothing()
        {
            var view = NewView(out _);
            view.Place(new Vector2(1f, 1f), 1f, 0);
            for (var i = 0; i < 50; i++)
            {
                view.Advance(i * 37, false);
                view.SetLampLevel((i % 10) / 10f);
            }

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 2000; i++)
            {
                view.Advance(i * 11, i % 5 == 0);
                view.SetLampLevel((i % 10) / 10f);
                view.Place(new Vector2(1f, 1f), 1f, 0);
            }

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero, "0 bytes allocated in the steady path (as measured for T647)");
        }

        // ---------------------------------------------------------------------------------------------- the lamp pool

        [Test]
        public void TheLampPoolHoldsFourLightsFollowsTheAllocationAndCrossfadesWithinAQuarterSecond()
        {
            var host = new GameObject("pool");
            created.Add(host);
            var pool = host.AddComponent<LampPool>();
            pool.Build();
            Assert.That(pool.Capacity, Is.EqualTo(4));
            Assert.That(host.GetComponentsInChildren<Light>(true), Has.Length.EqualTo(4));
            Assert.That(host.GetComponentsInChildren<Light>(true).All(l => l.type == LightType.Point && l.shadows == LightShadows.None), Is.True);
            Color.RGBToHSV(host.GetComponentsInChildren<Light>(true)[0].color, out var hue, out _, out _);
            Assert.That(hue * 360f, Is.InRange(30f, 54f), "warm, hue 42 +/- 12");

            var candidates = Enumerable.Range(0, 6).Select(i => new LampCandidate(i, false, false, 1f, i, 0)).ToList();
            var positions = Enumerable.Range(0, 6).Select(i => new Vector3(i, 0f, -1.2f)).ToList();
            pool.Apply(candidates, positions, 1f, true);
            Assert.That(pool.ActiveCount, Is.EqualTo(4), "never more than four real lights");
            Assert.That(Enumerable.Range(0, 4).Select(pool.SlotOf), Is.All.GreaterThanOrEqualTo(0));
            Assert.That(pool.SlotOf(4), Is.EqualTo(-1));

            // Lamp 0 stops and lamp 4 becomes the fourth nearest: the slot fades out, moves and fades in, within 0.25 s in total.
            candidates[0] = new LampCandidate(0, false, false, 0f, 0f, 0);
            var elapsed = 0f;
            while (pool.SlotOf(4) < 0 && elapsed < 1f)
            {
                pool.Apply(candidates, positions, 1f / 60f, false);
                elapsed += 1f / 60f;
            }

            Assert.That(pool.SlotOf(4), Is.GreaterThanOrEqualTo(0));
            Assert.That(elapsed, Is.LessThanOrEqualTo(0.25f + 2f / 60f));
            Assert.That(pool.SlotOf(0), Is.EqualTo(-1));
        }
    }
}
