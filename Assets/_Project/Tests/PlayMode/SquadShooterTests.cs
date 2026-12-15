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

        /// <summary>Faz todos os projéteis no ar terminarem o trajeto (sem acertar ninguém).</summary>
        private static void ClearAir()
        {
            foreach (Projectile p in ActiveProjectiles()) p.Tick(5f);
        }

        private int VolleysAfter(float seconds)
        {
            const float DT = 0.01f;
            int steps = Mathf.RoundToInt(seconds / DT);
            int start = shooter.VolleysFired;
            for (int i = 0; i < steps; i++) Step(DT);
            return shooter.VolleysFired - start;
        }

        // ---------------------------------------------------------------- Cadência

        [UnityTest]
        public IEnumerator Rifle_FiresVolleysAtItsRate()
        {
            BuildSquad(10, Weapon(4f, 1f));
            yield return null;

            int volleys = VolleysAfter(1f);

            Assert.That(volleys, Is.InRange(4, 5), "4 volleys/s (o primeiro sai imediatamente).");
        }

        [UnityTest]
        public IEnumerator Minigun_Fires3xTheRifleRate()
        {
            BuildSquad(10, Weapon(12f, 0.6f));
            yield return null;

            int volleys = VolleysAfter(1f);

            Assert.That(volleys, Is.InRange(12, 13));
        }

        [UnityTest]
        public IEnumerator VolleyRate_DoesNotDependOnSquadSize()
        {
            BuildSquad(10, Weapon(4f, 1f));
            yield return null;
            int small = VolleysAfter(2f);

            squad.SetCount(250);
            int large = VolleysAfter(2f);

            Assert.AreEqual(small, large, 1);
        }

        // ---------------------------------------------------------------- Todos os soldados atiram

        [UnityTest]
        public IEnumerator EverySoldier_FiresInTheVolley()
        {
            BuildSquad(10, Weapon(4f, 1f));
            yield return null;
            for (int i = 0; i < 120; i++) squad.Tick(0.016f); // a formação se abre
            ClearAir();
            shooter.ResetWeapon(); // cooldown zerado: o próximo Tick dispara um único volley

            shooter.Tick(0.001f);

            List<Projectile> shots = ActiveProjectiles();
            Assert.AreEqual(10, shots.Count, "Um projétil por soldado.");
            HashSet<Vector3Int> origins = new HashSet<Vector3Int>();
            foreach (Projectile p in shots)
            {
                Vector3 at = p.transform.position * 100f; // centímetros: soldados da espiral nunca coincidem
                origins.Add(new Vector3Int(Mathf.RoundToInt(at.x), Mathf.RoundToInt(at.y), Mathf.RoundToInt(at.z)));
            }

            Assert.AreEqual(10, origins.Count, "Cada projétil sai de um soldado diferente.");
        }

        [UnityTest]
        public IEnumerator With100Soldiers_AllTakeTurnsShooting()
        {
            BuildSquad(100, Weapon(4f, 1f));
            yield return null;
            for (int i = 0; i < 120; i++) squad.Tick(0.016f);
            ClearAir();

            // Em alguns volleys, os muzzles passam por todos os soldados visíveis.
            HashSet<Vector3Int> muzzles = new HashSet<Vector3Int>();
            int volleys = Mathf.CeilToInt(100f / VolleyMath.ProjectilesPerVolley(shooter.Weapon, squad.VisibleCount)) + 1;
            for (int v = 0; v < volleys; v++)
            {
                shooter.Tick(0.3f);
                foreach (Projectile p in ActiveProjectiles())
                {
                    if (p.TraveledDistance < 0.001f)
                    {
                        Vector3 at = p.transform.position * 100f;
                        muzzles.Add(new Vector3Int(Mathf.RoundToInt(at.x), Mathf.RoundToInt(at.y), Mathf.RoundToInt(at.z)));
                    }
                }

                foreach (Projectile p in ActiveProjectiles()) p.Tick(5f); // limpa o ar
            }

            Assert.AreEqual(100, muzzles.Count, "Todos os 100 soldados visíveis atiraram.");
        }

        // ---------------------------------------------------------------- Poder de fogo cresce com a tropa

        [UnityTest]
        public IEnumerator VolleyDamage_GrowsLinearlyWithTheSquad()
        {
            BuildSquad(10, Weapon(4f, 1f));
            yield return null;

            float total10 = TotalDamageOfOneVolley();
            squad.SetCount(40);
            float total40 = TotalDamageOfOneVolley();
            squad.SetCount(100);
            float total100 = TotalDamageOfOneVolley();

            Assert.AreEqual(10f, total10, 1e-3f, "10 soldiers x 1 de dano");
            Assert.AreEqual(40f, total40, 1e-3f);
            Assert.AreEqual(100f, total100, 1e-3f);
        }

        [UnityTest]
        public IEnumerator VolleyDamage_Above100Soldiers_KeepsGrowingLinearly()
        {
            BuildSquad(10, Weapon(4f, 1f));
            yield return null;

            squad.SetCount(250);
            float total = TotalDamageOfOneVolley();

            Assert.AreEqual(250f, total, 1e-2f, "250 soldiers x 1 de dano, repartido entre os projéteis.");
            Assert.AreEqual(100, squad.VisibleCount);
            Assert.AreEqual(250f / VolleyMath.ProjectilesPerVolley(shooter.Weapon, 100), shooter.CurrentProjectileDamage, 1e-2f,
                "Acima do teto visual cada projétil leva activeCount/visual a mais de dano.");
        }

        private float TotalDamageOfOneVolley()
        {
            foreach (Projectile p in ActiveProjectiles()) p.Tick(5f); // limpa o ar (inclui o volley do frame de acomodação)
            shooter.ResetWeapon();                                     // zera o cooldown: o próximo Tick dispara um único volley
            shooter.Tick(0.001f);

            float total = 0f;
            foreach (Projectile p in ActiveProjectiles()) total += p.Damage;
            foreach (Projectile p in ActiveProjectiles()) p.Tick(5f);
            return total;
        }

        // ---------------------------------------------------------------- Armas

        [UnityTest]
        public IEnumerator Shotgun_EachSoldierFiresThePelletPattern_InPlusMinus15Cone()
        {
            BuildSquad(10, Weapon(1.5f, 0.6f, count: 5, spread: 15f, range: 12f));
            yield return null;

            shooter.Tick(0.01f);

            List<Projectile> pellets = ActiveProjectiles();
            Assert.AreEqual(50, pellets.Count, "10 soldiers x 5 projéteis do cone.");

            Dictionary<int, int> byAngle = new Dictionary<int, int>();
            foreach (Projectile p in pellets)
            {
                int key = Mathf.RoundToInt(Mathf.Atan2(p.Direction.x, p.Direction.z) * Mathf.Rad2Deg * 2f); // meio grau
                byAngle[key] = byAngle.TryGetValue(key, out int n) ? n + 1 : 1;
            }

            Assert.AreEqual(5, byAngle.Count, "Os cinco ângulos do cone.");
            foreach (int key in new[] { -30, -15, 0, 15, 30 }) Assert.AreEqual(10, byAngle[key], $"ângulo {key / 2f}");
        }

        [UnityTest]
        public IEnumerator Minigun_PelletsStayWithinPlusMinus3Degrees()
        {
            BuildSquad(10, Weapon(12f, 0.6f, spread: 3f, mode: SpreadMode.Random));
            yield return null;

            VolleysAfter(0.2f);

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
            BuildSquad(10, Weapon(0.8f, 4f, splash: 3f, speed: 18f));
            yield return null;
            // Alvos largos: todos os foguetes da tropa (que saem de soldados em x diferentes) acertam.
            TestTarget a = TestTarget.Create(ProjectLayers.ENEMIES, new Vector3(0f, 0f, 8f), size: 4f);
            TestTarget b = TestTarget.Create(ProjectLayers.ENEMIES, new Vector3(1.8f, 0f, 8f), size: 4f);
            extras.Add(a.gameObject);
            extras.Add(b.gameObject);
            yield return new WaitForFixedUpdate();

            for (int i = 0; i < 60; i++) Step(0.02f); // 1,2 s: todos os foguetes do volley já chegaram

            Assert.Greater(a.damageTaken, 0f);
            Assert.AreEqual(a.damageTaken, b.damageTaken, 1e-3f, "O vizinho a 1,8 m leva o mesmo dano em área.");
            Assert.AreEqual(40f, a.damageTaken, 1e-2f, "10 foguetes x 4 = o dano de um foguete de 40 de antes.");
        }

        [UnityTest]
        public IEnumerator Weapon_OutOfRange_NeverHits()
        {
            BuildSquad(10, Weapon(4f, 1f, range: 12f));
            yield return null;
            TestTarget far = TestTarget.Create(ProjectLayers.ENEMIES, new Vector3(0f, 0f, 20f), size: 8f);
            extras.Add(far.gameObject);
            yield return new WaitForFixedUpdate();

            VolleysAfter(3f);

            Assert.AreEqual(0, far.hits);
        }

        [UnityTest]
        public IEnumerator SetWeapon_SwitchesBehaviour()
        {
            BuildSquad(10, Weapon(4f, 1f));
            yield return null;

            WeaponDataSO shotgun = Weapon(1.5f, 0.6f, count: 5, spread: 15f);
            extras.Add(shotgun);
            shooter.SetWeapon(shotgun);
            int before = shooter.ShotsFired;
            Step(0.01f);

            Assert.AreEqual(shotgun, shooter.Weapon);
            Assert.AreEqual(50, shooter.ShotsFired - before, "10 soldiers x 5 projéteis");
        }

        // ---------------------------------------------------------------- Estado do jogo

        [UnityTest]
        public IEnumerator DoesNotFire_InMenu_ButFiresWhenPlaying()
        {
            gameManagerHost = new GameObject("GameManagerTest");
            gameManagerHost.AddComponent<GameManager>();
            BuildSquad(10, Weapon(4f, 1f));
            yield return null; // GameManager fixa o estado inicial (Menu)

            Assert.AreEqual(0, VolleysAfter(0.5f));

            Assert.IsTrue(GameManager.Instance.SetState(GameState.Playing));
            Assert.Greater(VolleysAfter(0.5f), 0);
        }

        [UnityTest]
        public IEnumerator DoesNotFire_WithEmptySquad()
        {
            BuildSquad(10, Weapon(4f, 1f));
            yield return null;
            squad.SetCount(0);

            Assert.AreEqual(0, VolleysAfter(1f));
        }

        // ---------------------------------------------------------------- Alocação e orçamento

        [UnityTest]
        public IEnumerator Shooting_With100Soldiers_AllocatesNothing()
        {
            BuildSquad(100, Weapon(12f, 0.6f, spread: 3f, mode: SpreadMode.Random));
            yield return null;
            for (int i = 0; i < 120; i++) shooter.Tick(0.016f); // aquece pool e JIT

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 240; i++) shooter.Tick(0.016f);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0L, allocated, "SquadShooter.Tick() não pode gerar GC Alloc.");
        }

        [UnityTest]
        public IEnumerator FullSquad_NeverExceedsTheProjectileBudget_AndNeverCreatesNewInstances()
        {
            WeaponDataSO minigun = Weapon(12f, 0.6f, spread: 3f, mode: SpreadMode.Random, speed: 34f);
            BuildSquad(100, minigun);
            yield return null;
            GameObjectPool pool = poolHost.GetComponent<PoolManager>().Register(projectilePrefab, 1, 300);
            int created = pool.CountAll;
            for (int i = 0; i < 120; i++) squad.Tick(0.016f);

            int peak = 0;
            for (int i = 0; i < 400; i++) // ~8 s a 50 passos/s
            {
                Step(0.02f);
                peak = Mathf.Max(peak, ActiveProjectiles().Count);
            }

            Assert.LessOrEqual(peak, VolleyMath.MAX_ACTIVE + 20, "Orçamento de projéteis no ar.");
            Assert.AreEqual(created, pool.CountAll, "Nenhum Instantiate em combate: o pool foi dimensionado antes.");
        }
    }
}
