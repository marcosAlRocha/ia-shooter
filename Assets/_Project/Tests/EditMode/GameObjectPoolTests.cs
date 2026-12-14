using NUnit.Framework;
using UnityEngine;

namespace Vanguard.Tests
{
    public class GameObjectPoolTests
    {
        private GameObject prefab;
        private GameObject root;

        [SetUp]
        public void SetUp()
        {
            prefab = new GameObject("PrefabTest");
            root = new GameObject("PoolRoot");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(prefab);
            Object.DestroyImmediate(root);
        }

        [Test]
        public void Prewarm_CreatesInactiveInstances()
        {
            GameObjectPool pool = new GameObjectPool(prefab, root.transform, 4, 10);

            pool.Prewarm(4);

            Assert.AreEqual(4, pool.CountInactive);
            Assert.AreEqual(0, pool.CountActive);
        }

        [Test]
        public void Get_ReusesPrewarmedInstance_AndActivatesIt()
        {
            GameObjectPool pool = new GameObjectPool(prefab, root.transform, 2, 10);
            pool.Prewarm(2);

            GameObject instance = pool.Get(new Vector3(1, 2, 3), Quaternion.identity);

            Assert.IsTrue(instance.activeSelf);
            Assert.AreEqual(new Vector3(1, 2, 3), instance.transform.position);
            Assert.AreEqual(1, pool.CountInactive);
            Assert.AreEqual(2, pool.CountAll);
        }

        [Test]
        public void Release_DeactivatesAndReturnsToPool()
        {
            GameObjectPool pool = new GameObjectPool(prefab, root.transform, 2, 10);
            GameObject instance = pool.Get(Vector3.zero, Quaternion.identity);

            bool released = pool.Release(instance);

            Assert.IsTrue(released);
            Assert.IsFalse(instance.activeSelf);
            Assert.AreEqual(1, pool.CountInactive);
            Assert.AreEqual(0, pool.CountActive);
        }

        [Test]
        public void Release_OfForeignObject_ReturnsFalse()
        {
            GameObjectPool pool = new GameObjectPool(prefab, root.transform, 2, 10);
            GameObject stranger = new GameObject("Stranger");

            Assert.IsFalse(pool.Release(stranger));
            Object.DestroyImmediate(stranger);
        }

        [Test]
        public void Release_BeyondMaxSize_DestroysSurplus()
        {
            GameObjectPool pool = new GameObjectPool(prefab, root.transform, 2, 3);
            GameObject[] taken = new GameObject[5];
            for (int i = 0; i < taken.Length; i++) taken[i] = pool.Get(Vector3.zero, Quaternion.identity);

            for (int i = 0; i < taken.Length; i++) pool.Release(taken[i]);

            Assert.AreEqual(3, pool.CountInactive);
            Assert.AreEqual(3, pool.CountAll);
        }
    }
}
