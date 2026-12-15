using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    public class BossTests : CombatFixture
    {
        private GameObject gameManagerHost;
        private GameManager gameManager;
        private GameEventSO bossSpawned, bossDefeated, squadEliminated, victoryEvent, gameOverEvent;
        private IntEventSO stateChanged, goldDropped;
        private FloatEventSO bossHealth;
        private readonly List<float> healthEvents = new List<float>();
        private readonly List<int> states = new List<int>();
        private int victoryCalls, gameOverCalls, goldRaised;

        [SetUp]
        public void SetUp()
        {
            healthEvents.Clear();
            states.Clear();
            victoryCalls = 0;
            gameOverCalls = 0;
            goldRaised = 0;

            bossSpawned = Track(ScriptableObject.CreateInstance<GameEventSO>());
            bossDefeated = Track(ScriptableObject.CreateInstance<GameEventSO>());
            squadEliminated = Track(ScriptableObject.CreateInstance<GameEventSO>());
            victoryEvent = Track(ScriptableObject.CreateInstance<GameEventSO>());
            gameOverEvent = Track(ScriptableObject.CreateInstance<GameEventSO>());
            stateChanged = Track(ScriptableObject.CreateInstance<IntEventSO>());
            goldDropped = Track(ScriptableObject.CreateInstance<IntEventSO>());
            bossHealth = Track(ScriptableObject.CreateInstance<FloatEventSO>());

            bossHealth.RegisterListener(v => healthEvents.Add(v));
            stateChanged.RegisterListener(v => states.Add(v));
            victoryEvent.RegisterListener(() => victoryCalls++);
            gameOverEvent.RegisterListener(() => gameOverCalls++);
            goldDropped.RegisterListener(v => goldRaised += v);

            // O atirador da tropa precisa conhecer o evento de eliminação para o GameOver.
            SetField(Squad, "squadEliminated", squadEliminated);

            gameManagerHost = new GameObject("GameManagerTest");
            gameManagerHost.SetActive(false);
            gameManager = gameManagerHost.AddComponent<GameManager>();
            SetField(gameManager, "squadEliminated", squadEliminated);
            SetField(gameManager, "bossSpawned", bossSpawned);
            SetField(gameManager, "bossDefeated", bossDefeated);
            SetField(gameManager, "gameStateChanged", stateChanged);
            SetField(gameManager, "victory", victoryEvent);
            SetField(gameManager, "gameOver", gameOverEvent);
            gameManagerHost.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(gameManagerHost);
        }

        private BossDataSO CreateBossData(float health = 100f, float speed = 1f, int gold = 50)
        {
            BossDataSO data = Track(ScriptableObject.CreateInstance<BossDataSO>());
            data.baseHealth = health;
            data.approachSpeed = speed;
            data.goldReward = gold;
            return data;
        }

        private GameObject CreateBossPrefab(BossDataSO data)
        {
            GameObject go = Track(new GameObject("BossPrefabTest"));
            go.layer = LayerMask.NameToLayer(ProjectLayers.ENEMIES);
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(BossController.LANE_HALF_WIDTH * 2f, 2.5f, 2f);

            go.SetActive(false);
            BossController boss = go.AddComponent<BossController>();
            boss.Data = data;
            SetField(boss, "triggerCollider", box);
            SetField(boss, "bossSpawned", bossSpawned);
            SetField(boss, "bossDefeated", bossDefeated);
            SetField(boss, "bossHealthChanged", bossHealth);
            SetField(boss, "goldDropped", goldDropped);
            return go;
        }

        private BossController SpawnBoss(GameObject prefab, Vector3 position, float healthMult = 1f, float goldMult = 1f)
        {
            GameObject instance = Pool.Get(prefab, position, Quaternion.identity);
            Assert.IsTrue(BossController.TryGet(instance, out BossController boss));
            boss.Spawn(position, healthMult, goldMult);
            return boss;
        }

        private GameObject Prefab(BossDataSO data)
        {
            GameObject prefab = CreateBossPrefab(data);
            Pool.Register(prefab, 1, 4);
            return prefab;
        }

        // ---------------------------------------------------------------- Vida e posição

        [UnityTest]
        public IEnumerator Spawn_ScalesHealthByStageMultiplier()
        {
            yield return null;
            GameObject prefab = Prefab(CreateBossData(health: 100f));

            BossController boss = SpawnBoss(prefab, new Vector3(0f, 0f, 30f), healthMult: 3f);

            Assert.AreEqual(300f, boss.MaxHealth);
            Assert.AreEqual(300f, boss.Health);
        }

        [UnityTest]
        public IEnumerator Spawn_CentersOnLane_AndCoversTheWholeWidth()
        {
            yield return null;
            GameObject prefab = Prefab(CreateBossData());

            BossController boss = SpawnBoss(prefab, new Vector3(5f, 0f, 30f));
            yield return new WaitForFixedUpdate();
            Bounds bounds = boss.GetComponent<Collider>().bounds;

            Assert.AreEqual(0f, boss.transform.position.x);
            Assert.LessOrEqual(bounds.min.x, -BossController.LANE_HALF_WIDTH);
            Assert.GreaterOrEqual(bounds.max.x, BossController.LANE_HALF_WIDTH);
        }

        [UnityTest]
        public IEnumerator Tick_ApproachesTheSquad()
        {
            yield return null;
            GameObject prefab = Prefab(CreateBossData(speed: 2f));
            BossController boss = SpawnBoss(prefab, new Vector3(0f, 0f, 30f));

            boss.Tick(3f);

            Assert.AreEqual(24f, boss.transform.position.z, 1e-4f);
        }

        // ---------------------------------------------------------------- Estados do jogo

        [UnityTest]
        public IEnumerator Spawn_MovesGameFromPlayingToBossFight()
        {
            yield return null;
            Assert.IsTrue(gameManager.SetState(GameState.Playing));
            GameObject prefab = Prefab(CreateBossData());

            SpawnBoss(prefab, new Vector3(0f, 0f, 30f));

            Assert.AreEqual(GameState.BossFight, gameManager.State);
            Assert.AreEqual((int)GameState.BossFight, states[states.Count - 1]);
        }

        [UnityTest]
        public IEnumerator Spawn_WhileInMenu_DoesNotEnterBossFight()
        {
            yield return null;
            GameObject prefab = Prefab(CreateBossData());

            SpawnBoss(prefab, new Vector3(0f, 0f, 30f));

            Assert.AreEqual(GameState.Menu, gameManager.State);
        }

        // ---------------------------------------------------------------- Vitória

        [UnityTest]
        public IEnumerator Damage_PublishesNormalizedHealth()
        {
            yield return null;
            GameObject prefab = Prefab(CreateBossData(health: 100f));
            BossController boss = SpawnBoss(prefab, new Vector3(0f, 0f, 30f));

            boss.ApplyProjectileDamage(50f, Vector3.zero);

            Assert.AreEqual(1f, healthEvents[0], 1e-5f);
            Assert.AreEqual(0.5f, healthEvents[healthEvents.Count - 1], 1e-5f);
        }

        [UnityTest]
        public IEnumerator ZeroHealth_GivesVictory_PaysGold_AndReturnsToPool()
        {
            yield return null;
            gameManager.SetState(GameState.Playing);
            GameObject prefab = Prefab(CreateBossData(health: 100f, gold: 50));
            BossController boss = SpawnBoss(prefab, new Vector3(0f, 0f, 30f), goldMult: 2f);
            bool defeatedEvent = false;
            boss.Defeated += _ => defeatedEvent = true;

            boss.ApplyProjectileDamage(100f, Vector3.zero);

            Assert.IsFalse(boss.IsAlive);
            Assert.IsTrue(defeatedEvent);
            Assert.AreEqual(GameState.Victory, gameManager.State);
            Assert.AreEqual(1, victoryCalls);
            Assert.AreEqual(100, goldRaised, "50 x 2");
            Assert.AreEqual(0f, healthEvents[healthEvents.Count - 1]);
            Assert.IsFalse(boss.gameObject.activeSelf, "Volta ao pool.");
        }

        [UnityTest]
        public IEnumerator DamageAfterDefeat_IsIgnored_VictoryOnce()
        {
            yield return null;
            gameManager.SetState(GameState.Playing);
            GameObject prefab = Prefab(CreateBossData(health: 10f));
            BossController boss = SpawnBoss(prefab, new Vector3(0f, 0f, 30f));

            boss.ApplyProjectileDamage(50f, Vector3.zero);
            boss.ApplyProjectileDamage(50f, Vector3.zero);

            Assert.AreEqual(1, victoryCalls);
        }

        [UnityTest]
        public IEnumerator ShotBySquad_IsEventuallyDefeated_AndGameIsWon()
        {
            yield return null;
            gameManager.SetState(GameState.Playing);

            GameObject projectilePrefab = Track(new GameObject("ProjectileTest"));
            projectilePrefab.AddComponent<Projectile>();
            projectilePrefab.SetActive(false);
            WeaponDataSO rifle = Track(ScriptableObject.CreateInstance<WeaponDataSO>());
            rifle.fireRate = 8f; rifle.damage = 10f; rifle.range = 25f; rifle.poolSize = 16;
            SquadShooter shooter = SquadHost.AddComponent<SquadShooter>();
            shooter.Configure(Squad, rifle, projectilePrefab);
            yield return null; // Start do atirador registra o pool

            GameObject prefab = Prefab(CreateBossData(health: 60f, speed: 0.5f));
            BossController boss = SpawnBoss(prefab, new Vector3(0f, 0f, 15f));
            yield return new WaitForFixedUpdate();

            for (int i = 0; i < 1500 && boss.IsAlive && !boss.HasReachedSquad; i++)
            {
                shooter.Tick(0.01f);
                boss.Tick(0.01f);
                foreach (Projectile p in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None))
                {
                    if (p.IsActive) p.Tick(0.01f);
                }
            }

            Assert.IsFalse(boss.IsAlive);
            Assert.IsFalse(boss.HasReachedSquad);
            Assert.AreEqual(GameState.Victory, gameManager.State);
        }

        [UnityTest]
        public IEnumerator Boss_IsHitAtBothLaneEdges()
        {
            yield return null;
            GameObject prefab = Prefab(CreateBossData(health: 100f));
            BossController boss = SpawnBoss(prefab, new Vector3(0f, 0f, 12f));
            GameObject projectilePrefab = Track(new GameObject("ProjectileTest"));
            projectilePrefab.AddComponent<Projectile>();
            projectilePrefab.SetActive(false);
            Pool.Register(projectilePrefab, 2, 16);
            yield return new WaitForFixedUpdate();

            foreach (float x in new[] { -4.2f, 4.2f })
            {
                GameObject shot = Pool.Get(projectilePrefab, new Vector3(x, 1f, 2f), Quaternion.identity);
                Assert.IsTrue(Projectile.TryGet(shot, out Projectile projectile));
                projectile.Launch(Vector3.forward, 10f, 30f, 25f, 0f);
                for (int i = 0; i < 40 && projectile.IsActive; i++) projectile.Tick(0.05f);
            }

            Assert.AreEqual(80f, boss.Health, "Os dois tiros nas bordas acertaram.");
        }

        // ---------------------------------------------------------------- Derrota

        [UnityTest]
        public IEnumerator ReachingTheSquad_WipesItAndEndsInGameOver()
        {
            yield return null;
            gameManager.SetState(GameState.Playing);
            GameObject prefab = Prefab(CreateBossData());
            BossController boss = SpawnBoss(prefab, new Vector3(0f, 0f, 0f)); // sobre a tropa
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.IsTrue(boss.HasReachedSquad);
            Assert.AreEqual(0, Squad.ActiveCount);
            Assert.AreEqual(GameState.GameOver, gameManager.State);
            Assert.AreEqual(1, gameOverCalls);
            Assert.AreEqual(0, victoryCalls);
        }

        [UnityTest]
        public IEnumerator SquadAtLaneEdge_CannotDodgeTheBoss()
        {
            yield return null;
            gameManager.SetState(GameState.Playing);
            GameObject prefab = Prefab(CreateBossData());
            SquadHost.transform.position = new Vector3(BossController.LANE_HALF_WIDTH, 0f, 0f);
            BossController boss = SpawnBoss(prefab, new Vector3(0f, 0f, 0f));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.IsTrue(boss.HasReachedSquad, "A pista inteira é coberta: não há onde desviar.");
            Assert.AreEqual(GameState.GameOver, gameManager.State);
        }

        [UnityTest]
        public IEnumerator BossThatReachedSquad_StopsAdvancing()
        {
            yield return null;
            gameManager.SetState(GameState.Playing);
            GameObject prefab = Prefab(CreateBossData(speed: 5f));
            BossController boss = SpawnBoss(prefab, new Vector3(0f, 0f, 0f));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;
            float z = boss.transform.position.z;

            boss.Tick(1f);

            Assert.AreEqual(z, boss.transform.position.z);
        }

        [UnityTest]
        public IEnumerator Respawn_FromPool_ResetsState()
        {
            yield return null;
            GameObject prefab = Prefab(CreateBossData(health: 100f));
            BossController first = SpawnBoss(prefab, new Vector3(0f, 0f, 30f));
            first.ApplyProjectileDamage(1000f, Vector3.zero);

            BossController second = SpawnBoss(prefab, new Vector3(0f, 0f, 30f));

            Assert.AreSame(first, second);
            Assert.IsTrue(second.IsAlive);
            Assert.IsFalse(second.HasReachedSquad);
            Assert.AreEqual(100f, second.Health);
        }

        // ---------------------------------------------------------------- Balanceamento: a fase 10 deixou de ser impossível

        private IEnumerator FightStage10Boss(int squadSize, System.Action<bool, float> result)
        {
            yield return null;
            gameManager.SetState(GameState.Playing);

            DifficultyCurveSO curve = Track(ScriptableObject.CreateInstance<DifficultyCurveSO>());
            StageConfigSO stage = Track(ScriptableObject.CreateInstance<StageConfigSO>());
            StageGenerator.Fill(stage, curve, 10, new WeaponDataSO[0]);

            // Mesmos números do preset Rifle: 1 de dano por soldado, 4 volleys/s, alcance 25 m.
            GameObject projectilePrefab = Track(new GameObject("ProjectileTest"));
            projectilePrefab.AddComponent<Projectile>();
            projectilePrefab.SetActive(false);
            WeaponDataSO rifle = Track(ScriptableObject.CreateInstance<WeaponDataSO>());
            rifle.fireRate = 4f; rifle.damage = 1f; rifle.range = 25f; rifle.projectileSpeed = 32f; rifle.poolSize = 16;
            SquadShooter shooter = SquadHost.AddComponent<SquadShooter>();
            shooter.Configure(Squad, rifle, projectilePrefab);
            yield return null;
            Squad.SetCount(squadSize);
            for (int i = 0; i < 100; i++) Squad.Tick(0.016f);

            BossDataSO bossData = Track(ScriptableObject.CreateInstance<BossDataSO>());
            bossData.baseHealth = curve.bossReferenceHealth;
            bossData.approachSpeed = 0.8f;
            GameObject prefab = CreateBossPrefab(bossData);
            BossController boss = SpawnBoss(prefab, new Vector3(0f, 0f, 30f), healthMult: stage.bossHealthMultiplier);
            yield return new WaitForFixedUpdate();

            float elapsed = 0f;
            const float DT = 0.05f;
            while (elapsed < 60f && boss.IsAlive && !boss.HasReachedSquad && boss.transform.position.z > 0f)
            {
                shooter.Tick(DT);
                boss.Tick(DT);
                Physics.SyncTransforms(); // o teste move o collider por transform: os raycasts precisam ver a nova posição
                foreach (Projectile p in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None))
                {
                    if (p.IsActive) p.Tick(DT);
                }

                elapsed += DT;
            }

            result(!boss.IsAlive && boss.transform.position.z > 0f, elapsed);
        }

        [UnityTest]
        public IEnumerator Stage10Boss_FallsToTheSquadTheStageLetsYouBuild_BeforeReachingIt()
        {
            DifficultyCurveSO curve = Track(ScriptableObject.CreateInstance<DifficultyCurveSO>());
            StageConfigSO stage = Track(ScriptableObject.CreateInstance<StageConfigSO>());
            StageGenerator.Fill(stage, curve, 10, new WeaponDataSO[0]);
            int expected = Mathf.RoundToInt(StageBalance.ExpectedSquad(stage, curve.startSquad, curve.squadSurvival.Evaluate(curve.Normalize(10))));

            bool won = false;
            float seconds = 0f;
            yield return FightStage10Boss(expected, (w, s) => { won = w; seconds = s; });

            Assert.IsTrue(won, $"Uma tropa de {expected} soldados (a esperada na fase 10) derruba o boss.");
            Assert.Less(seconds, 37.5f, "Antes de ele encostar na tropa.");
            Assert.AreEqual(GameState.Victory, gameManager.State);
        }

        [UnityTest]
        public IEnumerator Stage10Boss_StillBeatsTheStartingSquad_SoGrowingTheSquadMatters()
        {
            bool won = true;
            float seconds = 0f;
            yield return FightStage10Boss(10, (w, s) => { won = w; seconds = s; });

            Assert.IsFalse(won, "Com só os 10 soldados iniciais o boss da fase 10 ainda vence: é preciso crescer pelos portões.");
            Assert.Greater(seconds, 0f);
        }
    }
}
