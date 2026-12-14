using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    public class ExplosiveBarrelTests : CombatFixture
    {
        private ExplosiveBarrel SpawnBarrel(GameObject prefab, Vector3 position)
        {
            GameObject instance = Pool.Get(prefab, position, Quaternion.identity);
            ExplosiveBarrel barrel = instance.GetComponent<ExplosiveBarrel>();
            barrel.ResetBarrel();
            return barrel;
        }

        private TestTarget Enemy(Vector3 position)
        {
            return Track(TestTarget.Create(ProjectLayers.ENEMIES, position)).GetComponent<TestTarget>();
        }

        [UnityTest]
        public IEnumerator Shot_ExplodesAndDamagesEnemiesInsideRadiusOnly()
        {
            yield return null;
            GameObject prefab = CreateBarrelPrefab(CreateBarrelData(health: 10f, radius: 3.5f, damage: 30f));
            Pool.Register(prefab, 2, 16);
            ExplosiveBarrel barrel = SpawnBarrel(prefab, new Vector3(10f, 0f, 20f));
            TestTarget near = TestTarget.Create(ProjectLayers.ENEMIES, new Vector3(12f, 0f, 20f));
            TestTarget far = TestTarget.Create(ProjectLayers.ENEMIES, new Vector3(18f, 0f, 20f));
            Track(near.gameObject);
            Track(far.gameObject);
            yield return new WaitForFixedUpdate();

            barrel.ApplyProjectileDamage(10f, Vector3.zero);

            Assert.IsTrue(barrel.HasExploded);
            Assert.AreEqual(30f, near.damageTaken);
            Assert.AreEqual(0f, far.damageTaken);
            Assert.IsFalse(barrel.gameObject.activeSelf, "Volta ao pool.");
        }

        [UnityTest]
        public IEnumerator ShotBelowHealth_DoesNotExplode()
        {
            yield return null;
            GameObject prefab = CreateBarrelPrefab(CreateBarrelData(health: 10f));
            Pool.Register(prefab, 2, 16);
            ExplosiveBarrel barrel = SpawnBarrel(prefab, new Vector3(10f, 0f, 20f));

            barrel.ApplyProjectileDamage(4f, Vector3.zero);

            Assert.IsFalse(barrel.HasExploded);
            Assert.AreEqual(6f, barrel.Health);
        }

        [UnityTest]
        public IEnumerator ChainReaction_NeighbourBarrelsExplode_WithoutLooping()
        {
            yield return null;
            GameObject prefab = CreateBarrelPrefab(CreateBarrelData(health: 10f, radius: 3.5f, damage: 30f));
            Pool.Register(prefab, 4, 16);
            ExplosiveBarrel a = SpawnBarrel(prefab, new Vector3(10f, 0f, 20f));
            ExplosiveBarrel b = SpawnBarrel(prefab, new Vector3(12f, 0f, 20f)); // dentro do raio de A
            ExplosiveBarrel c = SpawnBarrel(prefab, new Vector3(14f, 0f, 20f)); // dentro do raio de B, fora do de A
            ExplosiveBarrel lonely = SpawnBarrel(prefab, new Vector3(30f, 0f, 20f));
            yield return new WaitForFixedUpdate();

            a.ApplyProjectileDamage(10f, Vector3.zero);

            Assert.IsTrue(a.HasExploded);
            Assert.IsTrue(b.HasExploded);
            Assert.IsTrue(c.HasExploded, "A explosão de B alcança C.");
            Assert.IsFalse(lonely.HasExploded);
        }

        [UnityTest]
        public IEnumerator Explodes_OnlyOnce()
        {
            yield return null;
            GameObject prefab = CreateBarrelPrefab(CreateBarrelData(health: 10f));
            Pool.Register(prefab, 2, 16);
            ExplosiveBarrel barrel = SpawnBarrel(prefab, new Vector3(10f, 0f, 20f));
            int explosions = 0;
            barrel.Exploded += _ => explosions++;

            barrel.ApplyProjectileDamage(50f, Vector3.zero);
            barrel.ApplyProjectileDamage(50f, Vector3.zero);

            Assert.AreEqual(1, explosions);
        }

        [UnityTest]
        public IEnumerator SquadInsideRadius_LosesSoldiers()
        {
            yield return null;
            GameObject prefab = CreateBarrelPrefab(CreateBarrelData(radius: 3.5f, squadDamage: 5));
            Pool.Register(prefab, 2, 16);
            ExplosiveBarrel barrel = SpawnBarrel(prefab, new Vector3(0f, 0f, 3f));
            yield return new WaitForFixedUpdate();

            barrel.ApplyProjectileDamage(50f, Vector3.zero);

            Assert.AreEqual(5, Squad.ActiveCount);
        }

        [UnityTest]
        public IEnumerator SquadOutsideRadius_IsUnharmed()
        {
            yield return null;
            GameObject prefab = CreateBarrelPrefab(CreateBarrelData(radius: 3.5f, squadDamage: 5));
            Pool.Register(prefab, 2, 16);
            ExplosiveBarrel barrel = SpawnBarrel(prefab, new Vector3(0f, 0f, 20f));
            yield return new WaitForFixedUpdate();

            barrel.ApplyProjectileDamage(50f, Vector3.zero);

            Assert.AreEqual(10, Squad.ActiveCount);
        }

        [UnityTest]
        public IEnumerator ContactWithSquad_ByPhysics_ExplodesAndHurtsSquad()
        {
            yield return null;
            GameObject prefab = CreateBarrelPrefab(CreateBarrelData(squadDamage: 4));
            Pool.Register(prefab, 2, 16);
            ExplosiveBarrel barrel = SpawnBarrel(prefab, new Vector3(0f, 0f, 0f));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.IsTrue(barrel.HasExploded);
            Assert.AreEqual(6, Squad.ActiveCount);
        }

        [UnityTest]
        public IEnumerator Explosion_KillsEnemyThroughItsOwnDeathRules()
        {
            yield return null;
            EnemyDataSO data = CreateEnemyData(health: 20f);
            GameObject enemyPrefab = CreateEnemyPrefab(data, out _);
            Pool.Register(enemyPrefab, 2, 16);
            EnemyBase enemy = SpawnEnemy(enemyPrefab, new Vector3(11f, 0f, 20f));
            GameObject barrelPrefab = CreateBarrelPrefab(CreateBarrelData(radius: 3.5f, damage: 30f));
            Pool.Register(barrelPrefab, 2, 16);
            ExplosiveBarrel barrel = SpawnBarrel(barrelPrefab, new Vector3(10f, 0f, 20f));
            yield return new WaitForFixedUpdate();

            barrel.ApplyProjectileDamage(50f, Vector3.zero);

            Assert.IsFalse(enemy.IsAlive);
        }

        [UnityTest]
        public IEnumerator Detonation_AllocatesNothing()
        {
            yield return null;
            Track(TestTarget.Create(ProjectLayers.ENEMIES, new Vector3(10f, 0f, 20f)).gameObject);
            Track(TestTarget.Create(ProjectLayers.OBSTACLES, new Vector3(11f, 0f, 20f)).gameObject);
            yield return new WaitForFixedUpdate();

            for (int i = 0; i < 20; i++) ExplosionUtility.Detonate(new Vector3(10f, 0f, 20f), 3f, 1f); // aquece

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++) ExplosionUtility.Detonate(new Vector3(10f, 0f, 20f), 3f, 1f);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0L, allocated, "OverlapSphereNonAlloc com buffers pré-alocados: 0 B.");
        }
    }

    public class LaneMoverTests : CombatFixture
    {
        [UnityTest]
        public IEnumerator Tick_MovesAtWorldScrollPlusOwnSpeed()
        {
            yield return null;
            GameObject go = Track(new GameObject("Mover"));
            go.SetActive(false);
            LaneMover mover = go.AddComponent<LaneMover>();
            mover.OwnSpeed = 1f;
            go.transform.position = new Vector3(0f, 0f, 20f);
            go.SetActive(true);
            WorldScroll.Speed = 3f;

            mover.Tick(2f);

            Assert.AreEqual(20f - 8f, go.transform.position.z, 1e-4f);
        }

        [UnityTest]
        public IEnumerator Tick_BeyondDespawnZ_ReturnsToPool()
        {
            yield return null;
            GameObject prefab = Track(new GameObject("MoverPrefab"));
            prefab.SetActive(false);
            prefab.AddComponent<LaneMover>();
            Pool.Register(prefab, 2, 16);
            GameObject instance = Pool.Get(prefab, new Vector3(0f, 0f, -7.5f), Quaternion.identity);
            WorldScroll.Speed = 2f;

            instance.GetComponent<LaneMover>().Tick(1f);

            Assert.IsFalse(instance.activeSelf);
        }

        [UnityTest]
        public IEnumerator Tick_WithStoppedWorld_KeepsStaticItemsInPlace()
        {
            yield return null;
            GameObject go = Track(new GameObject("Static"));
            go.SetActive(false);
            LaneMover mover = go.AddComponent<LaneMover>();
            go.transform.position = new Vector3(1f, 0f, 15f);
            go.SetActive(true);

            mover.Tick(5f);

            Assert.AreEqual(15f, go.transform.position.z);
        }
    }
}
