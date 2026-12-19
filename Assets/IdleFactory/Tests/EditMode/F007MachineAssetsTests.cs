using System.IO;
using NUnit.Framework;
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
    }
}
