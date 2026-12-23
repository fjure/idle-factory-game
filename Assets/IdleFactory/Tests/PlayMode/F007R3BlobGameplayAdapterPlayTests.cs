using System.Collections;
using System.Collections.Generic;
using IdleFactory.Unity.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace IdleFactory.Tests.PlayMode
{
    public sealed class F007R3BlobGameplayAdapterPlayTests
    {
        [UnityTest]
        public IEnumerator AdapterAcquiresAnimatesReleasesAndReusesAllFiveProductionFamilies()
        {
#if UNITY_EDITOR
            var host = new GameObject("F007_AdapterTest");
            try
            {
                var adapter = host.AddComponent<F007R3BlobMachineAdapter>();
                adapter.ConfigurePrefabs(
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/IdleFactory/Art/F007/Prefabs/F007_miner.prefab"),
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/IdleFactory/Art/F007/Prefabs/F007_smelter.prefab"),
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/IdleFactory/Art/F007/Prefabs/F007_press.prefab"),
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/IdleFactory/Art/F007/Prefabs/F007_assembler.prefab"),
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/IdleFactory/Art/F007/Prefabs/F007_depot.prefab"),
                    host.transform);

                Assert.That(adapter.HasFamily("iron_miner"), Is.True);
                Assert.That(adapter.HasFamily("iron_smelter"), Is.True);
                Assert.That(adapter.HasFamily("iron_press"), Is.True);
                Assert.That(adapter.HasFamily("iron_assembler"), Is.True);
                Assert.That(adapter.HasFamily("depot"), Is.True);
                Assert.That(adapter.HasFamily("compressor"), Is.False, "Token match must not confuse compressor with press.");
                Assert.That(adapter.HasFamily("unknown_widget"), Is.False);
                Assert.That(adapter.Acquire("unknown_widget", Vector3.zero, Quaternion.identity), Is.Null);

                var ids = new[] { "iron_miner", "iron_smelter", "iron_press", "iron_assembler", "depot" };
                var placed = new List<GameObject>(12);
                for (var i = 0; i < 12; i++)
                {
                    var go = adapter.Acquire(ids[i % ids.Length], new Vector3((i % 4) * 3f, 0f, (i / 4) * 3f), Quaternion.identity, running: true);
                    Assert.That(go, Is.Not.Null);
                    placed.Add(go);
                }

                adapter.AdvanceAll(1.0f, reducedMotion: false);
                adapter.SetRunning(placed[0], false);
                adapter.AdvanceAll(1.5f, reducedMotion: true);
                yield return null;

                Assert.That(adapter.ActiveCount, Is.EqualTo(12));
                Assert.That(adapter.TotalStats().Instantiated, Is.EqualTo(12));

                for (var i = 0; i < placed.Count; i++)
                {
                    adapter.Release(placed[i]);
                }

                Assert.That(adapter.ActiveCount, Is.EqualTo(0));
                Assert.That(adapter.TotalStats().Available, Is.EqualTo(12));

                // Re-place all 12 and confirm zero extra instantiations
                for (var i = 0; i < 12; i++)
                {
                    adapter.Acquire(ids[i % ids.Length], Vector3.zero, Quaternion.identity, running: true);
                }

                var stats = adapter.TotalStats();
                Assert.That(stats.Instantiated, Is.EqualTo(12));
                Assert.That(stats.ReuseCount, Is.EqualTo(12));

                // Re-configuring with active rented instances must cleanly release/clear without throwing
                adapter.ConfigurePrefabs(
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/IdleFactory/Art/F007/Prefabs/F007_miner.prefab"),
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/IdleFactory/Art/F007/Prefabs/F007_smelter.prefab"),
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/IdleFactory/Art/F007/Prefabs/F007_press.prefab"),
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/IdleFactory/Art/F007/Prefabs/F007_assembler.prefab"),
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/IdleFactory/Art/F007/Prefabs/F007_depot.prefab"),
                    host.transform);
                Assert.That(adapter.ActiveCount, Is.EqualTo(0));
                Assert.That(adapter.TotalStats().Instantiated, Is.EqualTo(0));

                // Verify SyncSlots places, replaces, and releases cleanly
                var visuals = new List<SlotVisual>
                {
                    new SlotVisual(0, SlotCondition.Occupied, "plate", "iron_miner", SlotGridModel.BadgeRunningKey, "", false, false, false, 1, "Miner"),
                    new SlotVisual(1, SlotCondition.Occupied, "plate", "iron_press", "paused", "", false, false, false, 1, "Press"),
                    new SlotVisual(2, SlotCondition.Occupied, "plate", "depot", SlotGridModel.BadgeRunningKey, "", false, false, false, 1, "Depot")
                };
                adapter.SyncSlots(visuals, idx => new Vector3(idx * 3f, idx * 2.25f, 0f));
                Assert.That(adapter.ActiveCount, Is.EqualTo(3));
                var v0 = adapter.BoundViewOf(0);
                var v2 = adapter.BoundViewOf(2);
                Assert.That(v0, Is.Not.Null);
                Assert.That(adapter.BoundViewOf(1), Is.Not.Null);
                Assert.That(v2, Is.Not.Null);
                Assert.That(v0.transform.position.z, Is.LessThan(-0.5f), "3D machines must sit in front of the z=0 deck sprite plane.");
                Assert.That(v2.transform.position.z, Is.GreaterThan(v0.transform.position.z), "Back-row machines must sort deeper along +Z.");
                Assert.That(v0.transform.localScale.x, Is.InRange(0.5f, 1.0f), "Machine scale must fit SlotGridLayout plate.");
                Assert.That(Quaternion.Angle(v0.transform.rotation, Quaternion.identity), Is.GreaterThan(10f), "Dimetric ground rotation must be applied.");

                visuals.RemoveAt(1);
                adapter.SyncSlots(visuals, idx => new Vector3(idx * 3f, idx * 2.25f, 0f));
                Assert.That(adapter.ActiveCount, Is.EqualTo(2));
                Assert.That(adapter.BoundViewOf(1), Is.Null);
            }
            finally
            {
                Object.Destroy(host);
            }
#else
            yield return null;
#endif
        }
    }
}
