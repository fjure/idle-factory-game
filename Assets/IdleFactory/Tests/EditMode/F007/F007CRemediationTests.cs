using System;
using System.Collections.Generic;
using System.Linq;
using IdleFactory.Editor.Art;
using IdleFactory.Unity.Presentation;
using IdleFactory.Unity.Presentation.Look;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace IdleFactory.Tests.EditMode.F007
{
    /// <summary>T626 remediation round 1: the profile accessors of sprite looks, the strict prefab validation of <see cref="MeshMachineView"/>, the clay queue, and the zero-allocation steady path of the lamp pool, the allocator and the floor chunk mask loop.</summary>
    public sealed class F007CRemediationTests
    {
        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var item in created)
            {
                if (item != null)
                {
                    UnityEngine.Object.DestroyImmediate(item);
                }
            }

            created.Clear();
        }

        private static LookProfile Load(string path) => AssetDatabase.LoadAssetAtPath<LookProfile>(path);

        [Test]
        public void TheSortTableAndTheDepthDataAreNullForEverySpriteLookAndTheCProfileStillRequiresThem()
        {
            foreach (var path in new[] { "Assets/IdleFactory/Art/F007/Profiles/F006.asset", F007AArtIntegration.ProfilePath, F007BArtIntegration.ProfilePath })
            {
                var profile = Load(path);
                Assert.That(profile.DrawsMeshes, Is.False, path);
                Assert.That(profile.SortOrders, Is.Null, path + ": Unity may default-instantiate the serialized field, the accessor must not expose it");
                Assert.That(profile.MeshDepth, Is.Null, path);
            }

            var c = Load(F007CArtIntegration.ProfilePath);
            Assert.That(c.SortOrders, Is.Not.Null);
            Assert.That(c.MeshDepth, Is.Not.Null);
            var prefab = new GameObject("p");
            created.Add(prefab);
            var bare = LookProfile.Create(LookProfile.PrototypeCId, true, new PresentationSpriteCatalog(), null);
            created.Add(bare);
            bare.ConfigureMeshes(new[] { prefab }, null, null, null);
            Assert.That(bare.SortOrders, Is.Null, "an unset table reads as null");
            Assert.That(bare.FirstProblem(), Does.Contain("sort-order"), "C's FirstProblem still requires the table");
        }

        private MeshMachineView NewView(GameObject prefab, Material clay, out bool configured)
        {
            var host = new GameObject("view");
            created.Add(host);
            var view = host.AddComponent<MeshMachineView>();
            var profile = Load(F007CArtIntegration.ProfilePath);
            configured = view.Configure(prefab, profile.SortOrders, profile.MeshDepth, clay);
            return view;
        }

        [Test]
        public void APrefabWithADuplicatedNodeNameOrMixedMaterialsOrABlobWithoutASpriteRendererFailsClosed()
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(F007CArtIntegration.PrefabPath);

            var duplicate = UnityEngine.Object.Instantiate(source);
            created.Add(duplicate);
            var extra = new GameObject("SpinnerPivot");
            extra.transform.SetParent(duplicate.transform, false);
            NewView(duplicate, null, out var okDuplicate);
            Assert.That(okDuplicate, Is.False);

            var mixed = UnityEngine.Object.Instantiate(source);
            created.Add(mixed);
            mixed.GetComponentsInChildren<MeshRenderer>(true)[1].sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(F007CArtIntegration.ClayMaterialPath);
            var mixedView = NewView(mixed, null, out var okMixed);
            Assert.That(okMixed, Is.False);
            Assert.That(mixedView.Problem, Does.StartWith(MeshMachineView.MeshMissingCode));
            Assert.That(mixedView.Problem, Does.Contain("one material"));

            var noSprite = UnityEngine.Object.Instantiate(source);
            created.Add(noSprite);
            UnityEngine.Object.DestroyImmediate(noSprite.GetComponentInChildren<SpriteRenderer>(true));
            var noSpriteView = NewView(noSprite, null, out var okNoSprite);
            Assert.That(okNoSprite, Is.False);
            Assert.That(noSpriteView.Problem, Does.Contain("Blob"));

            var good = NewView(source, null, out var okGood);
            Assert.That(okGood, Is.True, good.Problem);
        }

        [Test]
        public void TheClayInstanceSitsInTheSameRenderQueueAsTheToonMaterialSoTheFloorCannotCoverIt()
        {
            var clay = AssetDatabase.LoadAssetAtPath<Material>(F007CArtIntegration.ClayMaterialPath);
            var view = NewView(AssetDatabase.LoadAssetAtPath<GameObject>(F007CArtIntegration.PrefabPath), clay, out var ok);
            Assert.That(ok, Is.True);
            Assert.That(clay.renderQueue, Is.Not.EqualTo(3000), "the shared clay asset keeps its own queue; the view's instance must not");
            view.SetClay(true);
            Assert.That(view.MeshRenderers.All(r => r.sharedMaterial.renderQueue == view.ToonMaterialInstance.renderQueue), Is.True, "clay frame: the toon queue (3000, route b)");
            Assert.That(view.MeshRenderers[0].sharedMaterial.renderQueue, Is.EqualTo(3000));
            Assert.That(clay.renderQueue, Is.Not.EqualTo(3000), "the shared asset is never mutated");
        }

        [Test]
        public void TheLampPoolTheAllocatorAndTheFloorChunkMaskLoopAllocateZeroBytesInTheSteadyState()
        {
            var host = new GameObject("pool");
            created.Add(host);
            var pool = host.AddComponent<LampPool>();
            pool.Build();
            var candidates = new List<LampCandidate>();
            var positions = new List<Vector3>();
            for (var i = 0; i < 12; i++)
            {
                candidates.Add(new LampCandidate(i, false, false, 1f, i + 1f, i % 4));
                positions.Add(new Vector3(i * 0.7f, i * 0.3f, -1.2f));
            }

            candidates.Add(new LampCandidate(100, true, false, 1f, 0f, 0));
            positions.Add(new Vector3(-2f, 0f, -1.2f));
            var chosen = new List<int>();
            var rects = new List<Rect>();
            for (var i = 0; i < 98; i++)
            {
                rects.Add(new Rect((i % 14) * 5.8f - 20f, (i / 14) * 4.5f - 14f, 5.8f, 4.5f));
            }

            var lampPositions = new List<Vector2>();
            var lampLevels = new List<float>();
            var key = AssetDatabase.LoadAssetAtPath<Material>(F007CArtIntegration.FloorKeyMaterialPath);
            var lamps = AssetDatabase.LoadAssetAtPath<Material>(F007CArtIntegration.FloorLampMaterialPath);
            var renderers = new SpriteRenderer[98];
            for (var i = 0; i < 98; i++)
            {
                var go = new GameObject("c" + i);
                go.transform.SetParent(host.transform, false);
                renderers[i] = go.AddComponent<SpriteRenderer>();
                renderers[i].sharedMaterial = key;
            }

            void Step(float dt)
            {
                pool.Apply(candidates, positions, dt, false);
                LampAllocator.Allocate(candidates, chosen);
                lampPositions.Clear();
                lampLevels.Clear();
                for (var i = 0; i < pool.Capacity; i++)
                {
                    var light = pool.LightAt(i);
                    lampPositions.Add(light != null ? (Vector2)light.transform.position : Vector2.zero);
                    lampLevels.Add(light != null && light.enabled ? 1f : 0f);
                }

                for (var i = 0; i < rects.Count; i++)
                {
                    var wanted = LitFloorChunkPlan.LampMask(rects[i], lampPositions, lampLevels, MeshMachineView.LampHover, pool.Range) != 0 ? lamps : key;
                    if (!ReferenceEquals(renderers[i].sharedMaterial, wanted))
                    {
                        renderers[i].sharedMaterial = wanted;
                    }
                }
            }

            for (var i = 0; i < 60; i++)
            {
                Step(1f / 60f);
            }

            Assert.That(pool.ActiveCount, Is.EqualTo(4));
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 1000; i++)
            {
                Step(1f / 60f);
            }

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero, "13 candidates, 98 chunks: the steady path of pool, allocator and chunk mask allocates nothing");
        }
    }
}
