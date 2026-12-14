using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    public class SquadShooterTests
    {
        private GameObject poolHost;
        private GameObject soldierPrefab;
        private GameObject projectilePrefab;
        private GameObject squadHost;
        private SquadManager squad;
        private SquadShooter shooter;
        private GameObject gameManagerHost;
        private readonly List<UnityEngine.Object> extras = new List<UnityEngine.Object>();

        [SetUp]
        public void SetUp()
        {
            poolHost = new GameObject("PoolManagerTest");
            poolHost.AddComponent<PoolManager>();

            soldierPrefab = new GameObject("SoldierTest");
            soldierPrefab.SetActive(false);

            projectilePrefab = new GameObject("ProjectileTest");
            projectilePrefab.AddComponent<Projectile>();
            projectilePrefab.SetActive(false);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object o in extras) UnityEngine.Object.DestroyImmediate(o);
            extras.Clear();
            if (gameManagerHost != null) UnityEngine.Object.DestroyImmediate(gameManagerHost);
            UnityEngine.Object.DestroyImmediate(squadHost);
            UnityEngine.Object.DestroyImmediate(poolHost);
            UnityEngine.Object.DestroyImmediate(soldierPrefab);
            UnityEngine.Object.DestroyImmediate(projectilePrefab);
        }

        private static WeaponDataSO Weapon(float rate, float damage, int count = 1, float spread = 0f,
            SpreadMode mode = SpreadMode.Fixed, float range = 25f, float splash = 0f, float speed = 30f)
        {
            WeaponDataSO w = ScriptableObject.CreateInstance<WeaponDataSO>();
            w.fireRate = rate; w.damage = damage; w.projectileCount = count;
            w.spreadAngle = spread; w.spreadMode = mode; w.range = range;
            w.splashRadius = splash; w.projectileSpeed = speed; w.poolSize = 16;
            return w;
        }

        private void BuildSquad(int soldiers, WeaponDataSO weapon)
        {
            extras.Add(weapon);
            squadHost = new GameObject("SquadTest");
            squadHost.SetActive(false);
            squad = squadHost.AddComponent<SquadManager>();
            squad.Configure(soldierPrefab, null, soldiers);
            shooter = squadHost.AddComponent<SquadShooter>();
            shooter.Configure(squad, weapon, projectilePrefab);
            squadHost.SetActive(true);
        }

        /// <summary>Avança o mundo: o atirador e todos os projéteis ativos.</summary>
        private void Step(float dt)
        {
            shooter.Tick(dt);
            foreach (Projectile p in UnityEngine.Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            {
                if (p.IsActive) p.Tick(dt);
            }
        }

        private static List<Projectile> ActiveProjectiles()
        {
            List<Projectile> list = new List<Projectile>();
            foreach (Projectile p in UnityEngine.Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            {
                if (p.IsActive) list.Add(p);
            }

            return list;
        }

        private int ShotsAfter(float seconds)
        {
            const float DT = 0.01f;
            int steps = Mathf.RoundToInt(seconds / DT);
            int start = shooter.ShotsFired;
            for (int i = 0; i < steps; i++) Step(DT);
            return shooter.ShotsFired - start;
        }

        // ---------------------------------------------------------------- Cadência

        [UnityTest]
        public IEnumerator Rifle_FiresAtItsRate()
        {
            BuildSquad(10, Weapon(4f, 10f));
            yield return null;

            int shots = ShotsAfter(1f);

            Assert.That(shots, Is.InRange(4, 5), "4 tiros/s (o primeiro sai imediatamente).");
        }

        [UnityTest]
        public IEnumerator Minigun_Fires3xTheRifleRate()
        {
            BuildSquad(10, Weapon(12f, 6f));
            yield return null;

            int shots = ShotsAfter(1f);

            Assert.That(shots, Is.InRange(12, 13));
        }

        [UnityTest]
        public IEnumerator FireRate_DoesNotDependOnSquadSize()
        {
            BuildSquad(10, Weapon(4f, 10f));
            yield return null;
            int small = ShotsAfter(2f);

            squad.SetCount(250);
            int large = ShotsAfter(2f);

            Assert.AreEqual(small, large, 1);
        }

        // ---------------------------------------------------------------- Dano

        [UnityTest]
        public IEnumerator Damage_Above100Soldiers_IsMultipliedBySquadSize()
        {
            BuildSquad(250, Weapon(4f, 10f));
            yield return null;

            Step(0.01f);

            List<Projectile> shot = ActiveProjectiles();
            Assert.AreEqual(1, shot.Count);
            Assert.AreEqual(25f, shot[0].Damage, 1e-3f, "10 * (250 / 100)");
            Assert.AreEqual(25f, shooter.CurrentProjectileDamage, 1e-3f);
        }

        [UnityTest]
        public IEnumerator Damage_UpTo100Soldiers_IsNotMultiplied()
        {
            BuildSquad(60, Weapon(4f, 10f));
            yield return null;

            Step(0.01f);

            Assert.AreEqual(10f, ActiveProjectiles()[0].Damage, 1e-3f);
        }

        // ---------------------------------------------------------------- Armas

        [UnityTest]
        public IEnumerator Shotgun_FiresFivePelletsInPlusMinus15Cone()
        {
            BuildSquad(10, Weapon(1.5f, 6f, count: 5, spread: 15f, range: 12f));
            yield return null;

            Step(0.01f);

            List<Projectile> pellets = ActiveProjectiles();
            Assert.AreEqual(5, pellets.Count);

            List<float> angles = new List<float>();
            foreach (Projectile p in pellets)
            {
                angles.Add(Mathf.Atan2(p.Direction.x, p.Direction.z) * Mathf.Rad2Deg);
            }

            angles.Sort();
            float[] expected = { -15f, -7.5f, 0f, 7.5f, 15f };
            for (int i = 0; i < 5; i++) Assert.AreEqual(expected[i], angles[i], 0.1f);
        }

        [UnityTest]
        public IEnumerator Minigun_PelletsStayWithinPlusMinus3Degrees()
        {
            BuildSquad(10, Weapon(12f, 6f, spread: 3f, mode: SpreadMode.Random));
            yield return null;

            ShotsAfter(0.5f);

            List<Projectile> shot = ActiveProjectiles();
            Assert.Greater(shot.Count, 3);
            HashSet<int> distinct = new HashSet<int>();
            foreach (Projectile p in shot)
            {
                float angle = Mathf.Atan2(p.Direction.x, p.Direction.z) * Mathf.Rad2Deg;
                Assert.That(angle, Is.InRange(-3.01f, 3.01f));
                distinct.Add(Mathf.RoundToInt(angle * 100f));
            }

            Assert.Greater(distinct.Count, 1, "Dispersão aleatória deve variar.");
        }

        [UnityTest]
        public IEnumerator Rocket_DealsSplashDamageToEveryoneNearImpact()
        {
            BuildSquad(10, Weapon(0.8f, 40f, splash: 3f, speed: 18f));
            yield return null;
            TestTarget a = TestTarget.Create(ProjectLayers.ENEMIES, new Vector3(0f, 0f, 8f));
            TestTarget b = TestTarget.Create(ProjectLayers.ENEMIES, new Vector3(1.8f, 0f, 8f));
            extras.Add(a.gameObject);
            extras.Add(b.gameObject);
            yield return new WaitForFixedUpdate();

            for (int i = 0; i < 60 && a.hits == 0; i++) Step(0.02f);

            Assert.AreEqual(40f, a.damageTaken);
            Assert.AreEqual(40f, b.damageTaken, "O vizinho a 1,8 m também leva o dano em área.");
        }

        [UnityTest]
        public IEnumerator Weapon_OutOfRange_NeverHits()
        {
            BuildSquad(10, Weapon(4f, 10f, range: 12f));
            yield return null;
            TestTarget far = TestTarget.Create(ProjectLayers.ENEMIES, new Vector3(0f, 0f, 20f), size: 8f);
            extras.Add(far.gameObject);
            yield return new WaitForFixedUpdate();

            ShotsAfter(3f);

            Assert.AreEqual(0, far.hits);
        }

        [UnityTest]
        public IEnumerator SetWeapon_SwitchesBehaviour()
        {
            BuildSquad(10, Weapon(4f, 10f));
            yield return null;

            WeaponDataSO shotgun = Weapon(1.5f, 6f, count: 5, spread: 15f);
            extras.Add(shotgun);
            shooter.SetWeapon(shotgun);
            int before = shooter.ShotsFired;
            Step(0.01f);

            Assert.AreEqual(shotgun, shooter.Weapon);
            Assert.AreEqual(5, shooter.ShotsFired - before);
        }

        // ---------------------------------------------------------------- Estado do jogo

        [UnityTest]
        public IEnumerator DoesNotFire_InMenu_ButFiresWhenPlaying()
        {
            gameManagerHost = new GameObject("GameManagerTest");
            gameManagerHost.AddComponent<GameManager>();
            BuildSquad(10, Weapon(4f, 10f));
            yield return null; // GameManager.Start fixa o estado inicial (Menu)

            Assert.AreEqual(0, ShotsAfter(0.5f));

            Assert.IsTrue(GameManager.Instance.SetState(GameState.Playing));
            Assert.Greater(ShotsAfter(0.5f), 0);
        }

        [UnityTest]
        public IEnumerator DoesNotFire_WithEmptySquad()
        {
            BuildSquad(10, Weapon(4f, 10f));
            yield return null;
            squad.SetCount(0);

            Assert.AreEqual(0, ShotsAfter(1f));
        }

        // ---------------------------------------------------------------- Alocação

        [UnityTest]
        public IEnumerator Shooting_With100Soldiers_AllocatesNothing()
        {
            BuildSquad(100, Weapon(12f, 6f, spread: 3f, mode: SpreadMode.Random));
            yield return null;
            for (int i = 0; i < 120; i++) shooter.Tick(0.016f); // aquece pool e JIT

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 240; i++) shooter.Tick(0.016f);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0L, allocated, "SquadShooter.Tick() não pode gerar GC Alloc.");
        }
    }
}
