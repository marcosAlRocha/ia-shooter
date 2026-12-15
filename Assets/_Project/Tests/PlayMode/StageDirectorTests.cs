using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    public class StageDirectorTests : CombatFixture
    {
        private StageDirector director;
        private GameObject gatePrefab, enemyPrefab, armoredPrefab, barrelPrefab, concretePrefab, cratePrefab, bossPrefab;
        private GameObject gameManagerHost;
        private GameEventSO bossSpawnedEvent, bossDefeatedEvent, squadEliminatedEvent;

        [SetUp]
        public void SetUp()
        {
            EnemyDataSO common = CreateEnemyData(health: 10f, speed: 2f);
            EnemyDataSO armored = CreateEnemyData(health: 100f, speed: 1f);
            gatePrefab = CreateGatePrefab();
            enemyPrefab = CreateEnemyPrefab(common, out _);
            armoredPrefab = CreateEnemyPrefab(armored, out _);
            barrelPrefab = CreateBarrelPrefab(CreateBarrelData());
            concretePrefab = CreateConcretePrefab();
            cratePrefab = CreateCratePrefab();
            BossDataSO bossData = Track(ScriptableObject.CreateInstance<BossDataSO>());
            bossData.baseHealth = 100f;
            bossPrefab = CreateBossPrefab(bossData);

            bossSpawnedEvent = Track(ScriptableObject.CreateInstance<GameEventSO>());
            bossDefeatedEvent = Track(ScriptableObject.CreateInstance<GameEventSO>());
            squadEliminatedEvent = Track(ScriptableObject.CreateInstance<GameEventSO>());
            SetField(bossPrefab.GetComponent<BossController>(), "bossSpawned", bossSpawnedEvent);
            SetField(bossPrefab.GetComponent<BossController>(), "bossDefeated", bossDefeatedEvent);
            SetField(Squad, "squadEliminated", squadEliminatedEvent);

            GameObject host = Track(new GameObject("StageDirectorTest"));
            host.SetActive(false);
            director = host.AddComponent<StageDirector>();
            director.Configure(gatePrefab, enemyPrefab, armoredPrefab, barrelPrefab, concretePrefab, cratePrefab, bossPrefab);
            host.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            if (gameManagerHost != null) UnityEngine.Object.DestroyImmediate(gameManagerHost);
        }

        private void CreateGameManager()
        {
            gameManagerHost = new GameObject("GameManagerTest");
            gameManagerHost.SetActive(false);
            GameManager manager = gameManagerHost.AddComponent<GameManager>();
            SetField(manager, "bossSpawned", bossSpawnedEvent);
            SetField(manager, "bossDefeated", bossDefeatedEvent);
            SetField(manager, "squadEliminated", squadEliminatedEvent);
            gameManagerHost.SetActive(true);
        }

        private StageConfigSO Stage(params StageEvent[] events)
        {
            StageConfigSO stage = Track(ScriptableObject.CreateInstance<StageConfigSO>());
            stage.duration = 80f;
            stage.act2Start = 20f;
            stage.act3Start = 50f;
            stage.baseScrollSpeed = 5f;
            stage.act2SpeedMultiplier = 1.2f;
            stage.enemyHealthMultiplier = 2f;
            stage.enemySpeedMultiplier = 1.5f;
            stage.goldMultiplier = 3f;
            stage.bossHealthMultiplier = 4f;
            stage.events.AddRange(events);
            stage.SortEvents();
            return stage;
        }

        private int Active(GameObject prefab)
        {
            return Pool.Register(prefab, 1, 64).CountActive;
        }

        private static StageEvent GateEvent(float time, GateSpec left, GateSpec right)
        {
            return new StageEvent { time = time, type = StageEventType.GatePair, left = left, right = right, count = 1 };
        }

        private static StageEvent Event(float time, StageEventType type, float x = 0f, int count = 1, float spacing = 1.2f)
        {
            return new StageEvent { time = time, type = type, laneX = x, count = count, spacing = spacing };
        }

        // ---------------------------------------------------------------- Tempo

        [UnityTest]
        public IEnumerator Event_SpawnsExactlyWhenItsTimeArrives()
        {
            yield return null;
            director.BeginStage(Stage(Event(1f, StageEventType.Enemy)));

            director.Tick(0.9f);
            Assert.AreEqual(0, Active(enemyPrefab));

            director.Tick(0.2f);
            Assert.AreEqual(1, Active(enemyPrefab));
        }

        [UnityTest]
        public IEnumerator SeveralDueEvents_SpawnInTheSameTick_InOrder()
        {
            yield return null;
            director.BeginStage(Stage(Event(1f, StageEventType.Enemy), Event(2f, StageEventType.Barrel), Event(3f, StageEventType.Concrete)));

            director.Tick(5f);

            Assert.AreEqual(3, director.NextEventIndex);
            Assert.AreEqual(1, Active(enemyPrefab));
            Assert.AreEqual(1, Active(barrelPrefab));
            Assert.AreEqual(1, Active(concretePrefab));
        }

        [UnityTest]
        public IEnumerator Events_AreInterpretedFromData_NotFromCode()
        {
            yield return null;
            StageConfigSO empty = Stage();

            director.BeginStage(empty);
            director.Tick(100f);

            Assert.AreEqual(0, Active(enemyPrefab));
            Assert.AreEqual(0, Active(gatePrefab));
        }

        // ---------------------------------------------------------------- Atos e velocidade

        [UnityTest]
        public IEnumerator ScrollSpeed_Rises20PercentAtAct2()
        {
            yield return null;
            director.BeginStage(Stage(Event(70f, StageEventType.Enemy)));
            Assert.AreEqual(5f, WorldScroll.Speed, 1e-4f);

            director.Tick(10f);
            Assert.AreEqual(5f, WorldScroll.Speed, 1e-4f, "Ato 1");

            director.Tick(11f); // 21 s: Ato 2
            Assert.AreEqual(6f, WorldScroll.Speed, 1e-4f, "Ato 2: +20%");

            director.Tick(30f); // 51 s: Ato 3
            Assert.AreEqual(6f, WorldScroll.Speed, 1e-4f);
        }

        [UnityTest]
        public IEnumerator BeginStage_EntersPlaying()
        {
            yield return null;
            CreateGameManager();
            yield return null;
            Assert.AreEqual(GameState.Menu, GameManager.Instance.State);

            director.BeginStage(Stage(Event(5f, StageEventType.Enemy)));

            Assert.AreEqual(GameState.Playing, GameManager.Instance.State);
        }

        // ---------------------------------------------------------------- Itens

        [UnityTest]
        public IEnumerator GatePair_SpawnsTwoLinkedGates_WithTheEventValues()
        {
            yield return null;
            GateSpec left = new GateSpec { operation = GateOperation.Add, value = -8, evolvable = true, stepPerHit = 4 };
            GateSpec right = new GateSpec { operation = GateOperation.Multiply, value = 3 };
            director.BeginStage(Stage(GateEvent(0.5f, left, right)));

            director.Tick(1f);

            Assert.AreEqual(2, Active(gatePrefab));
            MathGate[] gates = UnityEngine.Object.FindObjectsByType<MathGate>(FindObjectsSortMode.None);
            MathGate l = null, r = null;
            foreach (MathGate g in gates)
            {
                if (!g.gameObject.activeInHierarchy) continue;
                if (g.transform.position.x < 0f) l = g; else r = g;
            }

            Assert.NotNull(l);
            Assert.NotNull(r);
            Assert.AreEqual(StageGenerator.LeftGateX, l.transform.position.x);
            Assert.AreEqual(StageGenerator.RightGateX, r.transform.position.x);
            Assert.AreEqual(StageDirector.SPAWN_Z, l.transform.position.z);
            Assert.AreEqual(-8, l.Value);
            Assert.IsTrue(l.IsEvolvable);
            Assert.AreEqual(GateOperation.Multiply, r.Operation);
            Assert.AreEqual(3, r.Value);
            Assert.AreSame(r, l.PairedGate);
            Assert.AreSame(l, r.PairedGate);
        }

        [UnityTest]
        public IEnumerator EnemyGroup_IsSpreadAroundLane_WithStageMultipliers()
        {
            yield return null;
            director.BeginStage(Stage(Event(0.1f, StageEventType.Enemy, x: 1f, count: 3, spacing: 1.5f)));

            director.Tick(0.2f);

            Assert.AreEqual(3, Active(enemyPrefab));
            List<float> xs = new List<float>();
            foreach (EnemyBase e in UnityEngine.Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                if (!e.gameObject.activeInHierarchy) continue;
                xs.Add(e.transform.position.x);
                Assert.AreEqual(20f, e.Health, "10 de vida base x 2 da fase");
            }

            xs.Sort();
            Assert.AreEqual(-0.5f, xs[0], 1e-4f);
            Assert.AreEqual(1f, xs[1], 1e-4f);
            Assert.AreEqual(2.5f, xs[2], 1e-4f);
        }

        [UnityTest]
        public IEnumerator ArmoredEvent_UsesTheArmoredPrefab()
        {
            yield return null;
            director.BeginStage(Stage(Event(0.1f, StageEventType.ArmoredEnemy)));

            director.Tick(0.2f);

            Assert.AreEqual(1, Active(armoredPrefab));
            Assert.AreEqual(0, Active(enemyPrefab));
        }

        [UnityTest]
        public IEnumerator Crate_GetsTheEventWeapon()
        {
            yield return null;
            WeaponDataSO weapon = Track(ScriptableObject.CreateInstance<WeaponDataSO>());
            StageEvent crateEvent = Event(0.1f, StageEventType.WeaponCrate, x: -2f);
            crateEvent.weapon = weapon;
            director.BeginStage(Stage(crateEvent));

            director.Tick(0.2f);

            Assert.AreEqual(1, Active(cratePrefab));
            foreach (WeaponCrate c in UnityEngine.Object.FindObjectsByType<WeaponCrate>(FindObjectsSortMode.None))
            {
                if (c.gameObject.activeInHierarchy) Assert.AreSame(weapon, c.Weapon);
            }
        }

        // ---------------------------------------------------------------- Boss

        [UnityTest]
        public IEnumerator BossEvent_SpawnsOnce_StopsTheWorld_AndStartsBossFight()
        {
            yield return null;
            CreateGameManager();
            yield return null;
            director.BeginStage(Stage(Event(2f, StageEventType.Boss)));
            Assert.AreEqual(5f, WorldScroll.Speed, 1e-4f);

            director.Tick(3f);

            Assert.IsTrue(director.BossHasSpawned);
            Assert.AreEqual(1, Active(bossPrefab));
            Assert.AreEqual(0f, WorldScroll.Speed, "Arena do boss: o mundo para.");
            Assert.AreEqual(GameState.BossFight, GameManager.Instance.State);

            BossController boss = UnityEngine.Object.FindFirstObjectByType<BossController>();
            Assert.AreEqual(400f, boss.MaxHealth, "100 de vida base x 4 da fase");
        }

        [UnityTest]
        public IEnumerator Director_StopsWhenTheGameEnds()
        {
            yield return null;
            CreateGameManager();
            yield return null;
            director.BeginStage(Stage(Event(50f, StageEventType.Enemy)));
            director.Tick(1f);

            Squad.TakeDamage(Squad.ActiveCount); // GameOver
            director.Tick(1f);

            Assert.IsFalse(director.IsRunning);
            Assert.AreEqual(0f, WorldScroll.Speed);
        }

        // ---------------------------------------------------------------- Fase completa e alocação

        [UnityTest]
        public IEnumerator GeneratedStages_RunToTheBoss_ThroughThePoolOnly()
        {
            yield return null;
            DifficultyCurveSO curve = Track(ScriptableObject.CreateInstance<DifficultyCurveSO>());

            foreach (int number in new[] { 1, 15, 30 })
            {
                StageConfigSO stage = Track(ScriptableObject.CreateInstance<StageConfigSO>());
                WeaponDataSO weapon = Track(ScriptableObject.CreateInstance<WeaponDataSO>());
                StageGenerator.Fill(stage, curve, number, new[] { weapon });

                director.BeginStage(stage);
                for (int i = 0; i < 4000 && !director.BossHasSpawned; i++) director.Tick(0.05f);

                Assert.IsTrue(director.BossHasSpawned, $"Fase {number}: o boss deve aparecer.");
                Assert.AreEqual(stage.events.Count, director.NextEventIndex, $"Fase {number}: todos os eventos disparados.");
                Assert.LessOrEqual(director.Elapsed, stage.duration, $"Fase {number}: boss antes da duração.");

                // Descarta o boss para a próxima fase da simulação (o resto volta ao pool pelo LaneMover).
                foreach (BossController b in UnityEngine.Object.FindObjectsByType<BossController>(FindObjectsSortMode.None))
                {
                    if (b.gameObject.activeInHierarchy) Pool.Release(b.gameObject);
                }
            }
        }

        [UnityTest]
        public IEnumerator Tick_BetweenEvents_AllocatesNothing()
        {
            yield return null;
            director.BeginStage(Stage(Event(10000f, StageEventType.Enemy)));
            for (int i = 0; i < 60; i++) director.Tick(0.016f); // aquece

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 600; i++) director.Tick(0.016f);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0L, allocated);
        }

        // ---------------------------------------------------------------- Variantes de boss

        private StageDirector CreateDirectorWithBossVariants(GameObject[] variants)
        {
            GameObject host = Track(new GameObject("StageDirectorVariantsTest"));
            host.SetActive(false);
            StageDirector variantDirector = host.AddComponent<StageDirector>();
            variantDirector.Configure(gatePrefab, enemyPrefab, armoredPrefab, barrelPrefab, concretePrefab, cratePrefab,
                bossPrefab, variants);
            host.SetActive(true);
            return variantDirector;
        }

        private GameObject[] CreateThreeBossVariants()
        {
            BossDataSO data = Track(ScriptableObject.CreateInstance<BossDataSO>());
            data.baseHealth = 100f;
            return new[] { CreateBossPrefab(data), CreateBossPrefab(data), CreateBossPrefab(data) };
        }

        [UnityTest]
        public IEnumerator BossVariant_PicksTheModelOfTheStage()
        {
            GameObject[] variants = CreateThreeBossVariants();
            StageDirector variantDirector = CreateDirectorWithBossVariants(variants);
            yield return null;

            StageConfigSO stage = Stage(Event(1f, StageEventType.Boss));
            stage.bossVariant = 2;
            variantDirector.BeginStage(stage);
            variantDirector.Tick(2f);

            Assert.AreEqual(0, Active(variants[0]));
            Assert.AreEqual(0, Active(variants[1]));
            Assert.AreEqual(1, Active(variants[2]), "variante 2 (Colossus)");
            Assert.AreEqual(0, Active(bossPrefab), "o prefab padrão não é usado quando há variantes");
        }

        [UnityTest]
        public IEnumerator BossVariant_EachIndexSpawnsItsOwnPrefab()
        {
            GameObject[] variants = CreateThreeBossVariants();
            StageDirector variantDirector = CreateDirectorWithBossVariants(variants);
            yield return null;

            for (int v = 0; v < 3; v++)
            {
                StageConfigSO stage = Stage(Event(0.5f, StageEventType.Boss));
                stage.bossVariant = v;
                variantDirector.BeginStage(stage);
                variantDirector.Tick(1f);

                Assert.AreEqual(1, Active(variants[v]), $"variante {v}");
                foreach (BossController boss in UnityEngine.Object.FindObjectsByType<BossController>(FindObjectsSortMode.None))
                {
                    if (boss.gameObject.activeInHierarchy) Pool.Release(boss.gameObject);
                }
            }
        }

        [UnityTest]
        public IEnumerator BossVariant_WithoutVariantPrefabs_FallsBackToTheDefaultBoss()
        {
            yield return null; // o diretor do SetUp não tem variantes
            StageConfigSO stage = Stage(Event(0.5f, StageEventType.Boss));
            stage.bossVariant = 2;

            director.BeginStage(stage);
            director.Tick(1f);

            Assert.AreEqual(1, Active(bossPrefab));
        }

        [UnityTest]
        public IEnumerator BossVariant_OutOfRange_FallsBackToTheDefaultBoss()
        {
            GameObject[] variants = CreateThreeBossVariants();
            StageDirector variantDirector = CreateDirectorWithBossVariants(variants);
            yield return null;
            StageConfigSO stage = Stage(Event(0.5f, StageEventType.Boss));
            stage.bossVariant = 9;

            variantDirector.BeginStage(stage);
            variantDirector.Tick(1f);

            Assert.AreEqual(1, Active(bossPrefab));
        }
    }
}
