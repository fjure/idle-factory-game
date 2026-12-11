using System;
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
    /// T627 (F007 direction C; FR-008, FR-020, FR-021): the remaining C machines in the engine, below the render step. The profile binds ten mesh machines by key and fails closed when one is missing
    /// (rule 3), every prefab carries the node contract of its machine spec, every moving machine has its own beat with enough distinct poses, a machine that is not running or under reduced motion holds its rest
    /// pose (checkpoint-2 finding 2), the silhouette masks that the Unity render step committed keep every pair of machine types at an IoU of at most 0.70, and the imported assets are the pipeline's bytes.
    /// </summary>
    public sealed class F007CMachinesTests
    {
        // The ten keys, listed literally (not from the catalog) so that a renamed or dropped key fails here.
        private static readonly string[] Keys =
        {
            "F003-MACHINE-MINER", "F007-C-MACHINE-MINER-S1", "F007-C-MACHINE-MINER-T1", "F003-MACHINE-SMELTER", "F003-MACHINE-PRESS", "F003-MACHINE-ASSEMBLER",
            "F007-C-DEPOT-EMPTY", "F007-C-DEPOT-LOW", "F007-C-DEPOT-HIGH", "F007-C-DEPOT-FULL",
        };

        private static readonly string[] MovingKeys = { "F003-MACHINE-MINER", "F007-C-MACHINE-MINER-S1", "F007-C-MACHINE-MINER-T1", "F003-MACHINE-SMELTER", "F003-MACHINE-PRESS", "F003-MACHINE-ASSEMBLER" };
        private const string MachinesRoot = "art-source/f007/prototype/C/machines";

        private static LookProfile Asset() => AssetDatabase.LoadAssetAtPath<LookProfile>(F007CArtIntegration.ProfilePath);

        // ---------------------------------------------------------------------------------------------- resolution (rule 3)

        [Test]
        public void TheCatalogAndTheProfileCoverExactlyTheTenKeysAndEveryKeyResolvesToAPrefabWithItsOwnSpec()
        {
            Assert.That(MeshMachineCatalog.AllKeys(), Is.EquivalentTo(Keys));
            var profile = Asset();
            Assert.That(profile.HasMeshBindings, Is.True);
            Assert.That(profile.MeshBindingProblem(), Is.Null);
            Assert.That(profile.FirstProblem(), Is.Null);
            Assert.That(profile.MeshMachines.Select(b => b.key), Is.EquivalentTo(Keys));
            var prefabs = Keys.Select(k => profile.MeshPrefabFor(k)).ToArray();
            Assert.That(prefabs, Has.All.Not.Null);
            Assert.That(prefabs.Distinct().Count(), Is.EqualTo(10), "one prefab per key, none shared");
            Assert.That(profile.MeshSet, Is.EquivalentTo(prefabs));
            foreach (var key in Keys)
            {
                Assert.That(AssetDatabase.GetAssetPath(profile.MeshPrefabFor(key)), Is.EqualTo(F007CArtIntegration.RowOf(key).PrefabPath), key);
                Assert.That(MeshMachineCatalog.For(key), Is.Not.Null, key);
            }

            Assert.That(profile.MeshPrefabFor("F003-MACHINE-NOT-A-MACHINE"), Is.Null, "an unknown key never resolves to another machine");
        }

        [TestCase("F003-MACHINE-MINER")]
        [TestCase("F007-C-MACHINE-MINER-S1")]
        [TestCase("F007-C-MACHINE-MINER-T1")]
        [TestCase("F003-MACHINE-SMELTER")]
        [TestCase("F003-MACHINE-PRESS")]
        [TestCase("F003-MACHINE-ASSEMBLER")]
        [TestCase("F007-C-DEPOT-EMPTY")]
        [TestCase("F007-C-DEPOT-LOW")]
        [TestCase("F007-C-DEPOT-HIGH")]
        [TestCase("F007-C-DEPOT-FULL")]
        public void RemovingOneKeyFromTheProfileBreaksItsResolutionAndTheShowcaseShowsTheCodedErrorNeverAnotherMachine(string removed)
        {
            var profile = Asset();
            var kept = profile.MeshMachines.Where(b => b.key != removed).ToArray();
            Assert.That(kept.Length, Is.EqualTo(9));
            var broken = LookProfile.Create(LookProfile.PrototypeCId, true, profile.SpriteCatalog, profile.RequirementTable, profile.PixelsPerUnit);
            try
            {
                broken.ConfigureRendering(LookWorldRenderer.Universal, LookCameraPolicy.IntegerScale, LookFiltering.Bilinear);
                broken.ConfigureMeshes(kept.Select(b => b.prefab).ToArray(), profile.WorldRendererAsset, profile.SortOrders, profile.MeshDepth);
                broken.ConfigureMeshMachines(kept);
                broken.ConfigureLayoutPitch(new LayoutPitchSettings { pitchWorld = new Vector2(2.9166667f, 2.25f) });
                Assert.That(broken.MeshPrefabFor(removed), Is.Null, "the removed key resolves to nothing, not to the Miner or a neighbour");
                Assert.That(broken.FirstProblem(), Does.Contain(removed), "the profile names the key it lacks");
                var entry = FirstMachineShowcaseModel.DescribeMesh("C", broken);
                Assert.That(entry.Status, Is.EqualTo(FirstMachineStatus.Invalid));
                Assert.That(entry.Message, Does.Contain(removed));
                Assert.That(entry.IsReady, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(broken);
            }
        }

        [Test]
        public void ADuplicateOrUnknownBindingIsAProblemAndTheLegacySingleMinerSetStillResolvesOnlyTheMiner()
        {
            var profile = Asset();
            var duplicated = profile.MeshMachines.Concat(new[] { profile.MeshMachines[0] }).ToArray();
            var broken = LookProfile.Create(LookProfile.PrototypeCId, true, profile.SpriteCatalog, profile.RequirementTable, profile.PixelsPerUnit);
            var legacy = LookProfile.Create(LookProfile.PrototypeCId, true, profile.SpriteCatalog, profile.RequirementTable, profile.PixelsPerUnit);
            try
            {
                broken.ConfigureMeshes(duplicated.Select(b => b.prefab).ToArray(), null, profile.SortOrders, profile.MeshDepth);
                broken.ConfigureMeshMachines(duplicated);
                Assert.That(broken.MeshBindingProblem(), Does.Contain("twice"));
                broken.ConfigureMeshMachines(new[] { new MeshMachineBinding("F003-MACHINE-FOO", profile.MeshMachines[0].prefab) });
                Assert.That(broken.MeshBindingProblem(), Does.Contain("no known mesh machine key"));
                legacy.ConfigureMeshes(new[] { profile.MeshMachines[0].prefab }, null, profile.SortOrders, profile.MeshDepth);
                Assert.That(legacy.HasMeshBindings, Is.False);
                Assert.That(legacy.MeshPrefabFor(MeshMachineCatalog.MinerKey), Is.SameAs(profile.MeshMachines[0].prefab));
                Assert.That(legacy.MeshPrefabFor(MeshMachineCatalog.SmelterKey), Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(broken);
                Object.DestroyImmediate(legacy);
            }
        }

        // ---------------------------------------------------------------------------------------------- node contract and the view

        private static MeshMachineView NewView(string key, out GameObject host)
        {
            var profile = Asset();
            host = new GameObject("view " + key);
            var view = host.AddComponent<MeshMachineView>();
            var clay = AssetDatabase.LoadAssetAtPath<Material>(F007CArtIntegration.ClayMaterialPath);
            Assert.That(view.Configure(profile.MeshPrefabFor(key), profile.SortOrders, profile.MeshDepth, clay, MeshMachineCatalog.For(key)), Is.True, key + ": " + view.Problem);
            view.Place(Vector2.zero, 0f, 0);
            return view;
        }

        [Test]
        public void EveryPrefabConfiguresItsViewWithTheNodesOfItsSpecAndTheMinerContractNoLongerGatesTheOthers()
        {
            foreach (var key in Keys)
            {
                var view = NewView(key, out var host);
                try
                {
                    var spec = MeshMachineCatalog.For(key);
                    Assert.That(view.Spec, Is.SameAs(spec));
                    Assert.That(view.CarriageTransform != null, Is.EqualTo(spec.HasRig), key);
                    Assert.That(view.SpinnerTransform != null, Is.EqualTo(spec.HasRig), key);
                    Assert.That(view.MeshRenderers.Length, Is.EqualTo(spec.HasRig ? 3 : 1), key);
                    Assert.That(view.MeshRenderers.Select(r => r.sharedMaterial).Distinct().Count(), Is.EqualTo(1), key + " draws with one material instance");
                    Assert.That(view.WorldRect.width, Is.GreaterThan(1.0f), key);
                    Assert.That(view.RootDepth, Is.GreaterThan(0f), key + " sits at the S3 depth");
                }
                finally
                {
                    Object.DestroyImmediate(host);
                }
            }
        }

        [Test]
        public void AViewConfiguredWithTheWrongSpecFailsClosedOnTheMissingNodeAndDrawsNothing()
        {
            var profile = Asset();
            var host = new GameObject("wrong");
            try
            {
                var view = host.AddComponent<MeshMachineView>();
                // the Depot prefab has no Carriage: asking for a rig machine must refuse, not invent nodes
                var ok = view.Configure(profile.MeshPrefabFor(MeshMachineCatalog.DepotFullKey), profile.SortOrders, profile.MeshDepth, null, MeshMachineCatalog.For(MeshMachineCatalog.SmelterKey));
                Assert.That(ok, Is.False);
                Assert.That(view.Problem, Does.StartWith(MeshMachineView.MeshMissingCode).And.Contain("Carriage"));
                Assert.That(view.IsConfigured, Is.False);
                Assert.That(view.Configure(profile.MeshPrefabFor(MeshMachineCatalog.PressKey), profile.SortOrders, profile.MeshDepth, null, MeshMachineCatalog.For(MeshMachineCatalog.PressKey)), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        // ---------------------------------------------------------------------------------------------- motion

        [TestCase(MeshMotionProfile.Miner)]
        [TestCase(MeshMotionProfile.Smelter)]
        [TestCase(MeshMotionProfile.Press)]
        [TestCase(MeshMotionProfile.Assembler)]
        public void EveryLoopHasEnoughDistinctPosesFromItsFourteenFramesAndItsRestPoseIsFrameZero(MeshMotionProfile profile)
        {
            var poses = Enumerable.Range(0, MeshMotion.Frames).Select(f => (S: Mathf.Round(MeshMotion.CarriageS(profile, f) * 1000f) / 1000f, Spin: Mathf.Round(MeshMotion.SpinDegrees(profile, f) * 10f) / 10f)).ToArray();
            var distinct = poses.Distinct().Count();
            var carriages = poses.Select(p => p.S).Distinct().Count();
            Assert.That(distinct, Is.GreaterThanOrEqualTo(12), profile + ": at least 12 of 14 frames show a different pose (" + distinct + ")");
            Assert.That(carriages, Is.GreaterThanOrEqualTo(5), profile + ": the carriage reaches at least 5 distinct places on the whole frames, the others are dwells (" + carriages + ")");
            Assert.That(MeshMotion.CarriageS(profile, 0f), Is.EqualTo(MeshMotion.RestS(profile)).Within(1e-5f), "frame 0 is the rest pose of the export");
            Assert.That(MeshMotion.SpinDegrees(profile, 0f), Is.Zero);
            var min = Enumerable.Range(0, 280).Min(i => MeshMotion.CarriageS(profile, i / 20f));
            var max = Enumerable.Range(0, 280).Max(i => MeshMotion.CarriageS(profile, i / 20f));
            Assert.That(min, Is.GreaterThanOrEqualTo(MeshMotion.SMin(profile) - 1e-4f));
            Assert.That(max, Is.LessThanOrEqualTo(MeshMotion.SMax(profile) + 1e-4f));
            Assert.That(max - min, Is.GreaterThan(0.45f), profile + ": the carriage travels a visible part of its rail");
            Assert.That(MeshMotion.SpinDegrees(profile, 13.99f), Is.GreaterThan(MeshMotion.SpinPeriodDegrees(profile) * 1.5f), profile + ": the turning part turns more than one period of its symmetry per loop");
        }

        [Test]
        public void TheThreeNewMachinesHaveDifferentLoopsAndNoneRepeatsTheMinerBeat()
        {
            var profiles = new[] { MeshMotionProfile.Smelter, MeshMotionProfile.Press, MeshMotionProfile.Assembler };
            Assert.That(profiles.Select(MeshMotion.LoopMilliseconds).Distinct().Count(), Is.EqualTo(3));
            foreach (var profile in profiles)
            {
                var same = Enumerable.Range(0, MeshMotion.Frames).Count(f => Mathf.Approximately(MeshMotion.CarriageS(profile, f), MeshMotion.CarriageS(MeshMotionProfile.Miner, f)));
                Assert.That(same, Is.LessThanOrEqualTo(4), profile + " does not repeat the Miner's carriage curve");
            }
        }

        [Test]
        public void TheMotionConstantsEqualTheMotionBlockOfEveryMachineManifest()
        {
            foreach (var key in MovingKeys)
            {
                var row = F007CArtIntegration.RowOf(key);
                var spec = MeshMachineCatalog.For(key);
                var json = row.Folder == null ? F007CArtIntegration.NodesJson() : F007CArtIntegration.MachineNodesJson(row);
                var railBlock = JsonUtility.FromJson<NodesFile>(json).rail;
                Assert.That(railBlock.sMin, Is.EqualTo(MeshMotion.SMin(spec.Motion)).Within(1e-5f), key);
                Assert.That(railBlock.sMax, Is.EqualTo(MeshMotion.SMax(spec.Motion)).Within(1e-5f), key);
                if (row.Folder != null)
                {
                    Assert.That(railBlock.sRest, Is.EqualTo(MeshMotion.RestS(spec.Motion)).Within(1e-5f), key);
                    var motion = JsonUtility.FromJson<NodesFile>(json).motion;
                    Assert.That(motion.spinPeriodDegrees, Is.EqualTo(MeshMotion.SpinPeriodDegrees(spec.Motion)).Within(1e-5f), key);
                    Assert.That(motion.spinRidesCarriage, Is.EqualTo(MeshMotion.SpinRidesCarriage(spec.Motion)), key);
                }
            }
        }

        [Serializable]
        private sealed class NodesFile
        {
            public RailBlock rail;
            public MotionBlock motion;
        }

        [Serializable]
        private sealed class RailBlock
        {
            public float sMin;
            public float sMax;
            public float sRest;
        }

        [Serializable]
        private sealed class MotionBlock
        {
            public string profile;
            public float spinPeriodDegrees;
            public bool spinRidesCarriage;
        }

        [Test]
        public void AMachineThatIsNotRunningAndReducedMotionHoldTheRestPoseOnEveryMovingMachineWhileARunningOneMoves()
        {
            foreach (var key in MovingKeys)
            {
                var view = NewView(key, out var host);
                try
                {
                    var loop = MeshMotion.LoopMilliseconds(view.Spec.Motion);
                    view.Advance(0, true, true);
                    var rest = (view.CarriageTransform.localPosition, view.SpinnerTransform.localPosition, view.SpinnerTransform.localRotation);
                    var mid = loop * 6 / MeshMotion.Frames;
                    view.Advance(mid, false, true);
                    Assert.That(view.CarriageTransform.localPosition, Is.Not.EqualTo(rest.Item1), key + ": a running machine moves its carriage");
                    Assert.That(view.SpinnerTransform.localRotation, Is.Not.EqualTo(rest.Item3), key + ": a running machine turns its spinner");
                    view.Advance(mid, false, false);
                    Assert.That(view.CarriageTransform.localPosition, Is.EqualTo(rest.Item1), key + ": not running holds the carriage on the rail rest place");
                    Assert.That(view.SpinnerTransform.localPosition, Is.EqualTo(rest.Item2), key);
                    Assert.That(view.SpinnerTransform.localRotation, Is.EqualTo(rest.Item3), key + ": not running holds the spin still");
                    view.Advance(mid, false, true);
                    view.Advance(mid, true, true);
                    Assert.That(view.CarriageTransform.localPosition, Is.EqualTo(rest.Item1), key + ": reduced motion holds the rail");
                    Assert.That(view.SpinnerTransform.localRotation, Is.EqualTo(rest.Item3), key + ": reduced motion holds the spin");
                    view.Advance(mid, true, false);
                    Assert.That(view.CarriageTransform.localPosition, Is.EqualTo(rest.Item1));
                    Assert.That(view.CarriageS, Is.EqualTo(MeshMotion.RestS(view.Spec.Motion)).Within(1e-5f));
                    Assert.That(view.SpinDegrees, Is.Zero);
                }
                finally
                {
                    Object.DestroyImmediate(host);
                }
            }
        }

        [Test]
        public void TheDepotHasNothingToMoveAtAnyTimeAndTheOldTwoArgumentAdvanceStillRunsTheMiner()
        {
            foreach (var key in new[] { "F007-C-DEPOT-EMPTY", "F007-C-DEPOT-LOW", "F007-C-DEPOT-HIGH", "F007-C-DEPOT-FULL" })
            {
                var view = NewView(key, out var host);
                try
                {
                    var before = view.ModelRoot.GetComponentsInChildren<Transform>().Select(t => t.localPosition).ToArray();
                    view.Advance(900, false, true);
                    Assert.That(view.ModelRoot.GetComponentsInChildren<Transform>().Select(t => t.localPosition).ToArray(), Is.EqualTo(before), key);
                    Assert.That(view.CarriageTransform, Is.Null);
                }
                finally
                {
                    Object.DestroyImmediate(host);
                }
            }

            var miner = NewView(MeshMachineCatalog.MinerKey, out var minerHost);
            try
            {
                miner.Advance(875, false);
                Assert.That(miner.CarriageS, Is.EqualTo(MinerMotion.CarriageS(MinerMotion.FramePosition(875))).Within(1e-5f), "the two-argument form is the running Miner of T626");
            }
            finally
            {
                Object.DestroyImmediate(minerHost);
            }
        }

        // ---------------------------------------------------------------------------------------------- silhouette masks of the render step, imported assets

        private const int Width = 540;
        private const int Height = 1205;
        private static readonly string[] Ids = { "miner", "miner-s1", "miner-t1", "smelter", "press", "assembler", "depot-empty", "depot-low", "depot-high", "depot-full" };

        private static bool[] ReadMask(string id)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.That(texture.LoadImage(File.ReadAllBytes(MachinesRoot + "/reference/silhouette-" + id + ".png")), Is.True, id);
                Assert.That(new Vector2Int(texture.width, texture.height), Is.EqualTo(new Vector2Int(Width, Height)));
                return texture.GetPixels32().Select(c => c.r > 127).ToArray();
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        private static bool[] Half(bool[] m)
        {
            var half = new bool[(Width / 2) * (Height / 2)];
            for (var y = 0; y < Height / 2; y++)
            {
                for (var x = 0; x < Width / 2; x++)
                {
                    var i = 2 * y * Width + 2 * x;
                    half[y * (Width / 2) + x] = m[i] || m[i + 1] || m[i + Width] || m[i + Width + 1];
                }
            }

            return half;
        }

        private static float Iou(bool[] a, bool[] b)
        {
            var inter = 0;
            var union = 0;
            for (var i = 0; i < a.Length; i++)
            {
                inter += a[i] && b[i] ? 1 : 0;
                union += a[i] || b[i] ? 1 : 0;
            }

            return union == 0 ? 1f : inter / (float)union;
        }

        private static string TypeOf(string id) => id.StartsWith("depot", StringComparison.Ordinal) ? "depot" : id.StartsWith("miner", StringComparison.Ordinal) ? "miner" : id;

        [Test]
        public void EveryPairOfMachineTypesOverlapsByAtMostSeventyPercentOnTheMasksOfTheRenderStepAtScaleOneAndOneHalf()
        {
            var masks = Ids.ToDictionary(id => id, ReadMask);
            var halves = masks.ToDictionary(kv => kv.Key, kv => Half(kv.Value));
            var worst = 0f;
            var pairs = 0;
            for (var i = 0; i < Ids.Length; i++)
            {
                for (var j = i + 1; j < Ids.Length; j++)
                {
                    if (TypeOf(Ids[i]) == TypeOf(Ids[j]))
                    {
                        continue;
                    }

                    pairs++;
                    var full = Iou(masks[Ids[i]], masks[Ids[j]]);
                    var half = Iou(halves[Ids[i]], halves[Ids[j]]);
                    worst = Mathf.Max(worst, full, half);
                    Assert.That(full, Is.LessThanOrEqualTo(0.70f), Ids[i] + " against " + Ids[j] + " at scale 1.0");
                    Assert.That(half, Is.LessThanOrEqualTo(0.70f), Ids[i] + " against " + Ids[j] + " at scale 0.5");
                    TestContext.WriteLine(Ids[i] + "/" + Ids[j] + " " + full.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture) + " " + half.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture));
                }
            }

            Assert.That(pairs, Is.EqualTo(10 * 9 / 2 - 3 - 6), "ten machines, three of the Miner family and six of the Depot family are one type each");
            TestContext.WriteLine("worst machine-type silhouette IoU on the committed masks: " + worst.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture));
            Assert.That(File.ReadAllText(MachinesRoot + "/silhouette-iou.json"), Does.Contain("\"limit\": 0.7"));
        }

        [Test]
        public void TheImportedMeshAssetsAreThePipelineBytesAndEveryPrefabCarriesItsBlob()
        {
            foreach (var row in F007CArtIntegration.Machines.Where(m => m.Folder != null))
            {
                var manifest = F007CArtIntegration.ReadMachineManifest(row);
                foreach (var file in manifest.files.Where(f => f.file.EndsWith(".fbx") || f.file.EndsWith(".blob.png")))
                {
                    var imported = File.ReadAllBytes(F007CArtIntegration.MeshFolder + "/" + file.file);
                    using (var sha = System.Security.Cryptography.SHA256.Create())
                    {
                        Assert.That(string.Concat(sha.ComputeHash(imported).Select(b => b.ToString("x2"))), Is.EqualTo(file.sha256), file.file);
                    }
                }

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(row.PrefabPath);
                Assert.That(prefab.transform.Find("Blob").GetComponent<SpriteRenderer>().sprite, Is.Not.Null, row.PrefabPath);
                Assert.That(prefab.GetComponentsInChildren<MeshRenderer>(true).Select(r => AssetDatabase.GetAssetPath(r.sharedMaterial)).Distinct().Single(), Is.EqualTo(F007CArtIntegration.ToonMaterialPathOf(row.RampSet)));
            }
        }

        // ---------------------------------------------------------------------------------------------- one clay grey, one glyph centre

        [Test]
        public void TheClayGreyTheBuilderWritesIsTheOneOfTheCommittedClayMaterial()
        {
            var committed = AssetDatabase.LoadAssetAtPath<Material>(F007CArtIntegration.ClayMaterialPath).GetColor("_ClayColor");
            Assert.That(committed.r, Is.EqualTo(F007CArtIntegration.ClayGrey).Within(1e-4f));
            Assert.That(committed.g, Is.EqualTo(F007CArtIntegration.ClayGrey).Within(1e-4f));
            Assert.That(committed.b, Is.EqualTo(F007CArtIntegration.ClayGrey).Within(1e-4f));
        }

        [Serializable]
        private sealed class AnchorFile
        {
            public int[] upgradeGlyphAnchorF006Px;
        }

        [Test]
        public void TheUpgradeGlyphCentreIsOneValueInTheIntegrationConstantTheProfileAssetAndEveryMachineManifest()
        {
            var profile = Asset();
            const float Px = 1f / 24f;
            var offset = profile.CueAnchors.UpgradeGlyphOffset;
            Assert.That(offset.x, Is.EqualTo(F007CArtIntegration.UpgradeGlyphCentreXF006Pixels * Px).Within(1e-5f), "the profile asset carries the constant (x)");
            Assert.That(offset.y, Is.EqualTo(F007CArtIntegration.UpgradeGlyphCentreYF006Pixels * Px).Within(1e-5f), "the profile asset carries the constant (y)");
            Assert.That(profile.CueAnchors.IsF006, Is.False, "C overrides the shared spot");
            foreach (var row in F007CArtIntegration.Machines.Where(m => m.Folder != null))
            {
                var anchor = JsonUtility.FromJson<AnchorFile>(File.ReadAllText(row.SourceDir + "/manifest.json")).upgradeGlyphAnchorF006Px;
                Assert.That(anchor, Is.EqualTo(new[] { F007CArtIntegration.UpgradeGlyphCentreXF006Pixels, F007CArtIntegration.UpgradeGlyphCentreYF006Pixels }), row.AssetId + " manifest");
            }
        }

        [Test]
        public void TheShowcaseModelResolvesTheMinerThroughTheKeyAndTheMeshInfoNamesTheMachine()
        {
            var entry = FirstMachineShowcaseModel.DescribeMesh("C", Asset());
            Assert.That(entry.IsReady, Is.True, entry.Message);
            Assert.That(entry.MeshPrefab, Is.SameAs(Asset().MeshPrefabFor(MeshMachineCatalog.MinerKey)));
            Assert.That(FirstMachineShowcaseModel.MeshInfoText("C", "F007-C", 96, 2, 2, MachineVisualState.Running, false, 1f, 0f, 1f, 0, false, "Smelter"), Does.Contain("C F007-C Smelter"));
            Assert.That(MeshMachineCatalog.Next(MeshMachineCatalog.DepotFullKey).Key, Is.EqualTo(MeshMachineCatalog.MinerKey), "the cycle wraps");
        }
    }
}
