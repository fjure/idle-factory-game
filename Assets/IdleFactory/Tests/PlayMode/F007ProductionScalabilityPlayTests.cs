using System.Collections;
using System.Collections.Generic;
using IdleFactory.Unity.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace IdleFactory.Tests.PlayMode
{
    public sealed class F007ProductionScalabilityPlayTests
    {
        private static readonly string[] Families = { "miner", "smelter", "press", "assembler", "depot" };

        [UnityTest]
        public IEnumerator AllFivePrefabsPoolAndAnimateAcrossTwelveToTwoHundredMachines()
        {
#if UNITY_EDITOR
            var prefabs = new Dictionary<string, GameObject>();
            var pools = new Dictionary<string, DynamicVisualPool<GameObject>>();
            var root = new GameObject("F007_ScaleTestRoot");
            try
            {
                foreach (var family in Families)
                {
                    var path = $"Assets/IdleFactory/Art/F007/Prefabs/F007_{family}.prefab";
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    Assert.That(prefab, Is.Not.Null, $"Missing built prefab: {path}");
                    Assert.That(prefab.GetComponent<F007MachineAnimator>(), Is.Not.Null, $"Missing animator on {family}");
                    Assert.That(prefab.transform.Find("BlobShadow"), Is.Not.Null, $"Missing BlobShadow on {family}");
                    prefabs[family] = prefab;

                    var localPrefab = prefab;
                    pools[family] = new DynamicVisualPool<GameObject>(
                        () => Object.Instantiate(localPrefab, root.transform),
                        onRent: go => go.SetActive(true),
                        onReturn: go => go.SetActive(false));
                }

                var active = new List<(string family, GameObject go, F007MachineAnimator anim)>(200);
                var counts = new[] { 12, 25, 50, 100, 200 };
                foreach (var target in counts)
                {
                    while (active.Count < target)
                    {
                        var i = active.Count;
                        var fam = Families[i % Families.Length];
                        var go = pools[fam].Rent();
                        go.transform.position = new Vector3((i % 10) * 3.2f, 0f, (i / 10) * 3.2f);
                        active.Add((fam, go, go.GetComponent<F007MachineAnimator>()));
                    }

                    // Advance animation one frame across all rented machines
                    for (var i = 0; i < active.Count; i++)
                    {
                        active[i].anim.Advance(0.5f, running: true, reducedMotion: false);
                    }

                    yield return null;

                    var totalActive = 0;
                    var totalInst = 0;
                    foreach (var fam in Families)
                    {
                        var st = pools[fam].Snapshot();
                        totalActive += st.Active;
                        totalInst += st.Instantiated;
                    }

                    Assert.That(totalActive, Is.EqualTo(target), $"Active mismatch at target={target}");
                    Assert.That(totalInst, Is.EqualTo(target), $"Pool grew unexpectedly at target={target}");
                }

                // Return all and verify reuse allocates zero additional objects
                for (var i = 0; i < active.Count; i++)
                {
                    pools[active[i].family].Return(active[i].go);
                }

                active.Clear();
                for (var i = 0; i < 200; i++)
                {
                    var fam = Families[i % Families.Length];
                    active.Add((fam, pools[fam].Rent(), null));
                }

                var totalReused = 0;
                var totalInstAfter = 0;
                foreach (var fam in Families)
                {
                    var st = pools[fam].Snapshot();
                    totalReused += st.ReuseCount;
                    totalInstAfter += st.Instantiated;
                }

                Assert.That(totalInstAfter, Is.EqualTo(200), "Second rent pass must reuse all 200 instances.");
                Assert.That(totalReused, Is.EqualTo(200));
            }
            finally
            {
                Object.Destroy(root);
            }
#else
            yield return null;
#endif
        }
    }
}
