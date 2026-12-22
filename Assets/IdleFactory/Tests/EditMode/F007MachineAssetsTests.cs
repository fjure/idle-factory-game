using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace IdleFactory.Tests.EditMode
{
    public sealed class F007MachineAssetsTests
    {
        [TestCase("miner")]
        [TestCase("smelter")]
        [TestCase("press")]
        [TestCase("assembler")]
        [TestCase("depot")]
        public void AllFiveProduction3DMachinesHaveFbxAndBakedR1Textures(string family)
        {
            var dir = Path.Combine(Application.dataPath, "IdleFactory", "Art", "F007", family);
            Assert.That(Directory.Exists(dir), Is.True, $"Missing production art directory: {dir}");
            Assert.That(File.Exists(Path.Combine(dir, $"x4_{family}.fbx")), Is.True, $"Missing FBX for {family}");
            Assert.That(File.Exists(Path.Combine(dir, $"x4_{family}_baked.png")), Is.True, $"Missing baked albedo for {family}");
            Assert.That(File.Exists(Path.Combine(dir, $"x4_{family}_mask.png")), Is.True, $"Missing packed mask for {family}");
        }

        /// <summary>FR-027a: every build-out stage has its own model, textures and prefab, and stays inside the LOD0 triangle budget of the R1 machines (20,000).</summary>
        [Test]
        public void EveryBuildOutStageHasItsModelPrefabAndTriangleBudget([Values("miner", "smelter", "press", "assembler")] string family, [Values(1, 2, 3)] int stage)
        {
            var name = family + "_s" + stage;
            var root = "Assets/IdleFactory/Art/F007/";
            foreach (var suffix in new[] { ".fbx", "_baked.png", "_mask.png" })
            {
                Assert.That(File.Exists(root + name + "/x4_" + name + suffix), Is.True, name + suffix);
            }

            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(root + "Prefabs/F007_" + name + ".prefab");
            Assert.That(prefab, Is.Not.Null, name);
            long triangles = 0;
            foreach (var renderer in prefab.GetComponent<LODGroup>().GetLODs()[0].renderers)
            {
                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                for (var i = 0; i < mesh.subMeshCount; i++)
                {
                    triangles += mesh.GetIndexCount(i) / 3;
                }
            }

            Assert.That(triangles, Is.InRange(1000, 20000), name);
        }

        [Test]
        public void PlinthAndBlobPoolTexturesExistInProductionArtFolder()
        {
            var root = Path.Combine(Application.dataPath, "IdleFactory", "Art", "F007");
            Assert.That(File.Exists(Path.Combine(root, "plinth", "x4_plinth.fbx")), Is.True);
            Assert.That(File.Exists(Path.Combine(root, "plinth", "x4_plinth_baked.png")), Is.True);
            Assert.That(File.Exists(Path.Combine(root, "plinth", "x4_plinth_mask.png")), Is.True);
            Assert.That(File.Exists(Path.Combine(root, "pools", "x4_blob.png")), Is.True);
            Assert.That(File.Exists(Path.Combine(root, "pools", "x4_pool_floor.png")), Is.True);
            Assert.That(File.Exists(Path.Combine(root, "r1_bake.json")), Is.True);
            Assert.That(File.Exists(Path.Combine(root, "tris.json")), Is.True);
        }

        [Test]
        public void EveryShippedMachineTextureIsPackedForThePhoneAtItsBudgetedSize()
        {
            var checkedTextures = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D x4_", new[] { "Assets/IdleFactory/Art/F007" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var size = path.EndsWith("_baked.png") ? 1024 : path.EndsWith("_mask.png") ? 512 : 0;
                if (size == 0)
                {
                    continue;
                }

                var android = ((TextureImporter)AssetImporter.GetAtPath(path)).GetPlatformTextureSettings("Android");
                Assert.That(android.overridden, Is.True, path);
                Assert.That(android.format, Is.EqualTo(TextureImporterFormat.ASTC_6x6), path);
                Assert.That(android.maxTextureSize, Is.LessThanOrEqualTo(size), path);
                checkedTextures++;
            }

            Assert.That(checkedTextures, Is.GreaterThanOrEqualTo(32), "four types at four stages, colour and mask");
        }
    }
}
