using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using IdleFactory.Editor.Art;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace IdleFactory.Tests.EditMode.F007
{
    /// <summary>
    /// T655 (F007 R1, "V2 colours, V1 light" on look C; FR-020, FR-021, FR-030, FR-031), the data half:
    ///  * the ramp rows are A's per-material ramps (steel, copper, brick, teal, concrete) and cast iron has its own ramp that is darker, warmer and rougher than steel;
    ///  * every machine has the toon material of its ramp set, with the gain, and both floor variants carry the same deck gain;
    ///  * the key light is warm while the ambient fill stays cool;
    ///  * every machine loop is 1.4 times as long as the T626 and T627 loops, stays a function of the shared clock, and reduced motion still holds frame 0.
    /// The render half (deck band, machine-to-pad separation, lamp state) is <c>IdleFactory.Tests.PlayMode.F007.F007CR1LookTests</c>.
    /// </summary>
    public sealed class F007CR1RampsTests
    {
        private static Color32[] ReadPng(string assetPath)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            Assert.That(texture.LoadImage(File.ReadAllBytes(assetPath)), Is.True, assetPath);
            var pixels = texture.GetPixels32();
            var size = new Vector2Int(texture.width, texture.height);
            Object.DestroyImmediate(texture);
            Assert.That(size, Is.EqualTo(new Vector2Int(4, 5)), assetPath);
            return pixels;
        }

        private static float Y8(Vector3 c) => 0.2126f * c.x + 0.7152f * c.y + 0.0722f * c.z;

        /// <summary>The colour a ramp band shows on the row's reference swatch: the stored multiplier times the gain times the swatch albedo (display values, as the shader multiplies them).</summary>
        private static Vector3 Band(Color32[] ramp, int row, int band, Vector3 reference) =>
            new Vector3(ramp[row * 4 + band].r / 255f * F007CArtIntegration.R1RampGain * reference.x, ramp[row * 4 + band].g / 255f * F007CArtIntegration.R1RampGain * reference.y, ramp[row * 4 + band].b / 255f * F007CArtIntegration.R1RampGain * reference.z);

        [Test]
        public void TheR1RampsAreAsPalettePerMaterialRampsAndIronIsDarkerWarmerAndRougherThanSteel()
        {
            // The swatch albedo of the reference swatches (steel: paint, copper: copper, concrete: concrete, cast iron: cast), read from the committed atlas: swatch i sits at column i % 8, block row i / 8 of 16 px blocks counted from the bottom (GetPixel is bottom-up).
            var atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
            Assert.That(atlas.LoadImage(File.ReadAllBytes(F007CArtIntegration.AlbedoPath)), Is.True);
            Vector3 Swatch(int material)
            {
                var index = 2 * material;
                var c = atlas.GetPixel((index % 8) * 16 + 8, (index / 8) * 16 + 8);
                return new Vector3(c.r, c.g, c.b);
            }

            var steelRef = Swatch(0);
            var copperRef = Swatch(5);
            var concreteRef = Swatch(7);
            var ironRef = Swatch(10);
            Object.DestroyImmediate(atlas);

            var baseRamp = ReadPng(F007CArtIntegration.R1RampPath(F007CArtIntegration.R1BaseSet));
            var miner = ReadPng(F007CArtIntegration.R1RampPath(F007CArtIntegration.R1MinerSet));
            var smelter = ReadPng(F007CArtIntegration.R1RampPath(F007CArtIntegration.R1SmelterSet));
            var assembler = ReadPng(F007CArtIntegration.R1RampPath(F007CArtIntegration.R1AssemblerSet));
            // Image row 0 is the top (v = 1, the last ramp row): GetPixels32 is bottom-up, so row 0 of the array is the first ramp row (steel).
            const int steel = 0, copper = 1, concrete = 2, iron = 3;
            for (var band = 0; band < 4; band++)
            {
                var s = Band(baseRamp, steel, band, steelRef);
                var i = Band(baseRamp, iron, band, ironRef);
                Assert.That(Y8(i), Is.LessThan(Y8(s)), "band " + band + ": iron is darker than steel");
                Assert.That(i.x - i.z, Is.GreaterThan(0.01f), "band " + band + ": iron is warm (red above blue)");
                Assert.That(s.x - s.z, Is.LessThan(0f), "band " + band + ": steel is cool (blue above red)");
            }

            float Step(Color32[] ramp, int row, Vector3 reference, int from, int to) => Y8(Band(ramp, row, to, reference)) / Y8(Band(ramp, row, from, reference));
            Assert.That(Step(baseRamp, iron, ironRef, 0, 2), Is.LessThan(Step(baseRamp, steel, steelRef, 0, 2)), "iron is rougher: its shade-to-light span is narrower than steel's");
            Assert.That(Step(baseRamp, iron, ironRef, 2, 3), Is.LessThan(1.1f), "iron has no polish strip: its sheen barely lifts the light band");
            Assert.That(Step(baseRamp, copper, copperRef, 1, 2), Is.GreaterThanOrEqualTo(1.4f), "copper keeps its steep light-to-mid step");
            Assert.That(baseRamp[iron * 4].a, Is.GreaterThan(baseRamp[steel * 4].a), "iron has the strongest rim weight");
            Assert.That(Step(baseRamp, concrete, concreteRef, 0, 2), Is.LessThan(Step(baseRamp, steel, steelRef, 0, 2)), "concrete stays the compressed row");

            // The smelter set turns the concrete row into A's brick (warm, red above blue); the assembler set turns the steel row into A's teal (green above red).
            var brick = Band(smelter, concrete, 2, concreteRef);
            Assert.That(brick.x - brick.z, Is.GreaterThan(0.1f), "the smelter body is brick");
            var teal = Band(assembler, steel, 2, steelRef);
            Assert.That(teal.y - teal.x, Is.GreaterThan(0.2f), "the assembler plate is teal");
            // The Miner family is copper: its steel row (the painted plate) is A's copper ramp and its accents are one step brighter.
            var minerBody = Band(miner, steel, 2, steelRef);
            Assert.That(minerBody.x - minerBody.z, Is.GreaterThan(0.25f), "the Miner plate is copper (red well above blue)");
            Assert.That(Y8(Band(miner, copper, 2, copperRef)), Is.GreaterThan(Y8(minerBody)), "the Miner accent copper is brighter than its body");
            var steelBase = Band(baseRamp, steel, 2, steelRef);
            Assert.That(steelBase.z - steelBase.x, Is.GreaterThan(0.1f), "the other machines keep the cool steel");
        }

        [Test]
        public void EachMachineHasTheToonMaterialOfItsRampSetWithTheGainTheLampColourAndTheDeckGain()
        {
            foreach (var row in F007CArtIntegration.Machines)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(row.ToonMaterialPath);
                Assert.That(material, Is.Not.Null, row.ToonMaterialPath);
                Assert.That(AssetDatabase.GetAssetPath(material.GetTexture("_RampTex")), Is.EqualTo(F007CArtIntegration.R1RampPath(row.RampSet)), row.Key);
                Assert.That(material.GetFloat("_RampGain"), Is.EqualTo(F007CArtIntegration.R1RampGain));
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(row.PrefabPath);
                foreach (var renderer in prefab.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Assert.That(renderer.sharedMaterial, Is.SameAs(material), row.Key + ": the prefab draws with the material of its ramp set");
                }
            }

            Assert.That(F007CArtIntegration.Machines.First(m => m.Key == MeshMachineCatalog.SmelterKey).RampSet, Is.EqualTo(F007CArtIntegration.R1SmelterSet));
            Assert.That(F007CArtIntegration.Machines.First(m => m.Key == MeshMachineCatalog.AssemblerKey).RampSet, Is.EqualTo(F007CArtIntegration.R1AssemblerSet));
            foreach (var path in new[] { F007CArtIntegration.FloorKeyMaterialPath, F007CArtIntegration.FloorLampMaterialPath })
            {
                Assert.That(AssetDatabase.LoadAssetAtPath<Material>(path).GetColor("_DeckGain"), Is.EqualTo(F007CArtIntegration.DeckGain), path + ": both floor variants carry the same deck gain, so a chunk edge has no step");
            }
        }

        [Test]
        public void TheKeyLightIsWarmAndTheFillStaysCoolAndEveryMachineLoopIsOnePointFourTimesTheT626Pace()
        {
            Color.RGBToHSV(DuskKeyLight.Colour, out var hue, out var saturation, out _);
            Assert.That(hue * 360f, Is.InRange(30f, 54f), "the key is in the WB amber window");
            Assert.That(saturation, Is.InRange(0.05f, 0.3f), "and stays a gentle tint");
            Color.RGBToHSV(DuskKeyLight.AmbientColour, out var ambientHue, out _, out _);
            Assert.That(ambientHue * 360f, Is.InRange(206f, 230f), "the ambient fill stays the cool WB fill");

            var oldLoops = new Dictionary<MeshMotionProfile, long>
            {
                { MeshMotionProfile.Miner, 1750 }, { MeshMotionProfile.Smelter, 2000 }, { MeshMotionProfile.Press, 1500 }, { MeshMotionProfile.Assembler, 2400 },
            };
            foreach (var pair in oldLoops)
            {
                Assert.That(MeshMotion.LoopMilliseconds(pair.Key), Is.EqualTo((long)Mathf.Round(pair.Value * MeshMotion.PaceFactor)), pair.Key + " loop");
                // The loop is a pure function of the shared presentation clock: the pose at t and at t + one loop is the same, and reduced motion or a stopped machine holds frame 0 at any time.
                var loop = MeshMotion.LoopMilliseconds(pair.Key);
                MeshMotion.Pose(pair.Key, loop / 3, false, true, out var s0, out var spin0);
                MeshMotion.Pose(pair.Key, loop / 3 + loop, false, true, out var s1, out var spin1);
                Assert.That(s1, Is.EqualTo(s0).Within(1e-4f), pair.Key + " repeats on the shared clock");
                Assert.That(spin1, Is.EqualTo(spin0).Within(1e-3f));
                MeshMotion.Pose(pair.Key, loop / 3, true, true, out var held, out var heldSpin);
                MeshMotion.Pose(pair.Key, 0, true, true, out var frame0, out var frame0Spin);
                Assert.That(held, Is.EqualTo(frame0), pair.Key + ": reduced motion holds frame 0");
                Assert.That(heldSpin, Is.EqualTo(frame0Spin));
            }
        }
    }
}
