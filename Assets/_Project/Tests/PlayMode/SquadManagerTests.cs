using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    public class SquadManagerTests
    {
        private GameObject poolHost;
        private GameObject soldierPrefab;
        private GameObject squadHost;
        private SquadManager squad;

        [SetUp]
        public void SetUp()
        {
            poolHost = new GameObject("PoolManagerTest");
            poolHost.AddComponent<PoolManager>();

            soldierPrefab = new GameObject("SoldierTest");
            soldierPrefab.SetActive(false); // protótipo fora da cena

            squadHost = new GameObject("SquadTest");
            squadHost.SetActive(false); // permite Configure antes do Awake/Start
            squad = squadHost.AddComponent<SquadManager>();
            squad.Configure(soldierPrefab, null, 10);
            squadHost.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            // Imediato: PoolManager.Instance é singleton e precisa ser liberado antes do próximo teste.
            UnityEngine.Object.DestroyImmediate(squadHost);
            UnityEngine.Object.DestroyImmediate(poolHost);
            UnityEngine.Object.DestroyImmediate(soldierPrefab);
        }

        private static int CountActiveSoldiers(Transform root)
        {
            int n = 0;
            foreach (Transform child in root)
            {
                if (child.gameObject.activeSelf && child.name.StartsWith("SoldierTest")) n++;
            }

            return n;
        }

        [UnityTest]
        public IEnumerator StartCount_SpawnsThatManySoldiers()
        {
            yield return null;

            Assert.AreEqual(10, squad.ActiveCount);
            Assert.AreEqual(10, squad.VisibleCount);
            Assert.AreEqual(10, CountActiveSoldiers(squadHost.transform));
        }

        [UnityTest]
        public IEnumerator Count_AboveVisualCap_KeepsOnly100Models_AndScalesDamage()
        {
            yield return null;

            squad.SetCount(250);

            Assert.AreEqual(250, squad.ActiveCount);
            Assert.AreEqual(100, squad.VisibleCount);
            Assert.AreEqual(100, CountActiveSoldiers(squadHost.transform));
            Assert.AreEqual(2.5f, squad.DamageMultiplier, 1e-4f);
        }

        [UnityTest]
        public IEnumerator Count_IsCappedAt9999()
        {
            yield return null;

            squad.SetCount(50000);

            Assert.AreEqual(9999, squad.ActiveCount);
            Assert.AreEqual(100, squad.VisibleCount);
        }

        [UnityTest]
        public IEnumerator Count_Decrease_ReturnsSoldiersToPool()
        {
            yield return null;
            squad.SetCount(100);

            squad.SetCount(5);

            Assert.AreEqual(5, squad.VisibleCount);
            Assert.AreEqual(5, CountActiveSoldiers(squadHost.transform));
        }

        [UnityTest]
        public IEnumerator Count_Zero_RemovesAllSoldiers()
        {
            yield return null;

            squad.SetCount(0);

            Assert.AreEqual(0, squad.VisibleCount);
            Assert.AreEqual(0, CountActiveSoldiers(squadHost.transform));
        }

        [UnityTest]
        public IEnumerator Tick_With100Soldiers_AllocatesNothing()
        {
            yield return null;
            squad.SetCount(100);
            for (int i = 0; i < 30; i++) squad.Tick(0.016f); // aquecimento (JIT)

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 120; i++) squad.Tick(0.016f);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0L, allocated, "Tick() não deve gerar lixo (GC Alloc = 0 B).");
        }

        [UnityTest]
        public IEnumerator Soldiers_ConvergeTowardFermatPositions()
        {
            yield return null;
            squad.SetCount(30);

            for (int i = 0; i < 120; i++) squad.Tick(0.016f);

            Transform last = squadHost.transform.GetChild(29);
            Vector3 expected = FermatSpiral.GetPosition(29, 0.28f);
            Assert.AreEqual(expected.x, last.localPosition.x, 0.02f);
            Assert.AreEqual(expected.z, last.localPosition.z, 0.02f);
        }
    }
}
