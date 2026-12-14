using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    public class EnemyBaseTests : CombatFixture
    {
        private IntEventSO goldEvent;
        private int goldRaised;
        private int goldCalls;

        [SetUp]
        public void SetUp()
        {
            goldEvent = Track(ScriptableObject.CreateInstance<IntEventSO>());
            goldRaised = 0;
            goldCalls = 0;
            goldEvent.RegisterListener(v => { goldRaised += v; goldCalls++; });
        }

        private GameObject Prefab(EnemyDataSO data, out ContactDamage contact)
        {
            GameObject prefab = CreateEnemyPrefab(data, out contact);
            EnemyBase enemy = prefab.GetComponent<EnemyBase>();
            SetField(enemy, "goldDropped", goldEvent);
            Pool.Register(prefab, 4, 64);
            return prefab;
        }

        [UnityTest]
        public IEnumerator Spawn_AppliesHealthMultiplier()
        {
            yield return null;
            GameObject prefab = Prefab(CreateEnemyData(health: 20f), out _);

            EnemyBase enemy = SpawnEnemy(prefab, new Vector3(0f, 0f, 30f), healthMult: 2f);

            Assert.IsTrue(enemy.IsAlive);
            Assert.AreEqual(40f, enemy.Health);
        }

        [UnityTest]
        public IEnumerator Tick_MovesLinearlyTowardSquad_UsingSpeedAndMultiplier()
        {
            yield return null;
            GameObject prefab = Prefab(CreateEnemyData(speed: 2f), out _);
            EnemyBase enemy = SpawnEnemy(prefab, new Vector3(1f, 0f, 30f), speedMult: 1.5f);

            enemy.Tick(2f);

            Assert.AreEqual(1f, enemy.transform.position.x, "Movimento só em Z.");
            Assert.AreEqual(30f - 2f * 1.5f * 2f, enemy.transform.position.z, 1e-4f);
        }

        [UnityTest]
        public IEnumerator Tick_AddsWorldScrollSpeed()
        {
            yield return null;
            GameObject prefab = Prefab(CreateEnemyData(speed: 2f), out _);
            EnemyBase enemy = SpawnEnemy(prefab, new Vector3(0f, 0f, 30f));
            WorldScroll.Speed = 4f;

            enemy.Tick(1f);

            Assert.AreEqual(30f - 6f, enemy.transform.position.z, 1e-4f);
        }

        [UnityTest]
        public IEnumerator Death_ByDamage_DropsScaledGold_RaisesDied_AndReturnsToPool()
        {
            yield return null;
            GameObject prefab = Prefab(CreateEnemyData(health: 20f, gold: 2), out _);
            EnemyBase enemy = SpawnEnemy(prefab, new Vector3(0f, 0f, 30f), goldMult: 1.5f);
            bool died = false;
            enemy.Died += _ => died = true;

            enemy.ApplyProjectileDamage(25f, Vector3.zero);

            Assert.IsFalse(enemy.IsAlive);
            Assert.IsTrue(died);
            Assert.AreEqual(3, goldRaised, "2 x 1,5");
            Assert.AreEqual(1, goldCalls);
            Assert.IsFalse(enemy.gameObject.activeSelf, "Volta ao pool.");
        }

        [UnityTest]
        public IEnumerator Damage_AfterDeath_IsIgnored_NoDoubleGold()
        {
            yield return null;
            GameObject prefab = Prefab(CreateEnemyData(health: 5f), out _);
            EnemyBase enemy = SpawnEnemy(prefab, new Vector3(0f, 0f, 30f));

            enemy.ApplyProjectileDamage(10f, Vector3.zero);
            enemy.ApplyProjectileDamage(10f, Vector3.zero);

            Assert.AreEqual(1, goldCalls);
        }

        [UnityTest]
        public IEnumerator Armored_NeedsFocusedFire_ComparedToCommon()
        {
            yield return null;
            GameObject commonPrefab = Prefab(CreateEnemyData(health: 10f), out _);
            GameObject armoredPrefab = Prefab(CreateEnemyData(health: 100f, speed: 1.2f, contactDamage: 8, gold: 5), out _);
            EnemyBase common = SpawnEnemy(commonPrefab, new Vector3(-2f, 0f, 30f));
            EnemyBase armored = SpawnEnemy(armoredPrefab, new Vector3(2f, 0f, 30f));

            common.ApplyProjectileDamage(10f, Vector3.zero); // 1 tiro de rifle
            for (int i = 0; i < 9; i++) armored.ApplyProjectileDamage(10f, Vector3.zero);

            Assert.IsFalse(common.IsAlive);
            Assert.IsTrue(armored.IsAlive, "9 tiros não matam o blindado.");

            armored.ApplyProjectileDamage(10f, Vector3.zero);
            Assert.IsFalse(armored.IsAlive, "O 10º tiro mata.");
        }

        [UnityTest]
        public IEnumerator PassingTheSquad_ReturnsToPool_WithoutGoldOrDamage()
        {
            yield return null;
            GameObject prefab = Prefab(CreateEnemyData(speed: 10f), out _);
            EnemyBase enemy = SpawnEnemy(prefab, new Vector3(30f, 0f, -7f)); // longe da tropa em X

            enemy.Tick(0.5f);

            Assert.IsFalse(enemy.gameObject.activeSelf);
            Assert.AreEqual(0, goldCalls);
            Assert.AreEqual(10, Squad.ActiveCount);
        }

        [UnityTest]
        public IEnumerator ContactWithSquad_ByPhysics_DamagesSquad_AndReturnsWithoutGold()
        {
            yield return null;
            GameObject prefab = Prefab(CreateEnemyData(contactDamage: 4), out _);
            EnemyBase enemy = SpawnEnemy(prefab, new Vector3(0f, 0f, 0f));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.AreEqual(6, Squad.ActiveCount);
            Assert.IsFalse(enemy.gameObject.activeSelf);
            Assert.AreEqual(0, goldCalls, "Morrer encostando na tropa não dropa ouro.");
        }

        [UnityTest]
        public IEnumerator Respawn_FromPool_ResetsHealthAndContact()
        {
            yield return null;
            GameObject prefab = Prefab(CreateEnemyData(health: 20f), out _);
            EnemyBase first = SpawnEnemy(prefab, new Vector3(30f, 0f, 30f));
            first.ApplyProjectileDamage(100f, Vector3.zero);

            EnemyBase second = SpawnEnemy(prefab, new Vector3(30f, 0f, 30f));

            Assert.AreSame(first, second, "Reaproveita a mesma instância.");
            Assert.IsTrue(second.IsAlive);
            Assert.AreEqual(20f, second.Health);
        }

        [UnityTest]
        public IEnumerator SpawnAndKill_100Times_NeverCreatesExtraInstances()
        {
            yield return null;
            GameObject prefab = Prefab(CreateEnemyData(health: 5f), out _);
            GameObjectPool pool = Pool.Register(prefab, 4, 64);
            int before = pool.CountAll;

            for (int i = 0; i < 100; i++)
            {
                EnemyBase enemy = SpawnEnemy(prefab, new Vector3(30f, 0f, 30f));
                enemy.ApplyProjectileDamage(10f, Vector3.zero);
            }

            Assert.AreEqual(before, pool.CountAll, "Nascem e morrem só via pool: nenhuma instância nova.");
            Assert.AreEqual(0, pool.CountActive);
        }

        [UnityTest]
        public IEnumerator HitByRealProjectile_TakesDamage()
        {
            yield return null;
            GameObject prefab = Prefab(CreateEnemyData(health: 20f), out _);
            EnemyBase enemy = SpawnEnemy(prefab, new Vector3(0f, 0f, 8f));

            GameObject projectilePrefab = Track(new GameObject("ProjectileTest"));
            projectilePrefab.AddComponent<Projectile>();
            projectilePrefab.SetActive(false);
            Pool.Register(projectilePrefab, 2, 16);
            yield return new WaitForFixedUpdate();

            GameObject shot = Pool.Get(projectilePrefab, new Vector3(0f, 0f, 2f), Quaternion.identity);
            Assert.IsTrue(Projectile.TryGet(shot, out Projectile projectile));
            projectile.Launch(Vector3.forward, 8f, 30f, 25f, 0f);
            for (int i = 0; i < 20 && projectile.IsActive; i++) projectile.Tick(0.05f);

            Assert.AreEqual(12f, enemy.Health);
        }
    }
}
