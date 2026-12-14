using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    public class GoldManagerTests : CombatFixture
    {
        private IntEventSO goldDropped, goldChanged;
        private GameEventSO victory, stageStarted;
        private GoldManager gold;
        private GoldConfigSO config;
        private readonly List<int> totals = new List<int>();

        [SetUp]
        public void SetUp()
        {
            totals.Clear();
            goldDropped = Track(ScriptableObject.CreateInstance<IntEventSO>());
            goldChanged = Track(ScriptableObject.CreateInstance<IntEventSO>());
            victory = Track(ScriptableObject.CreateInstance<GameEventSO>());
            stageStarted = Track(ScriptableObject.CreateInstance<GameEventSO>());
            goldChanged.RegisterListener(v => totals.Add(v));

            config = Track(ScriptableObject.CreateInstance<GoldConfigSO>());
            config.bonusPerLevel = 0.1f;
            config.victoryBonusBase = 20;
            config.victoryBonusPerStage = 5;

            GameObject host = Track(new GameObject("GoldManagerTest"));
            host.SetActive(false);
            gold = host.AddComponent<GoldManager>();
            gold.Config = config;
            SetField(gold, "goldDropped", goldDropped);
            SetField(gold, "goldChanged", goldChanged);
            SetField(gold, "victory", victory);
            SetField(gold, "stageStarted", stageStarted);
            host.SetActive(true);
        }

        private StageDirector CreateDirectorWith(StageConfigSO stage)
        {
            GameObject host = Track(new GameObject("StageDirectorTest"));
            host.SetActive(false);
            StageDirector director = host.AddComponent<StageDirector>();
            director.Configure(null, null, null, null, null, null, null);
            host.SetActive(true);
            director.BeginStage(stage);
            return director;
        }

        // ---------------------------------------------------------------- Coleta

        [UnityTest]
        public IEnumerator Drop_IsCollectedAutomatically_AndPublishesTheTotal()
        {
            yield return null;

            goldDropped.Raise(5);
            goldDropped.Raise(3);

            Assert.AreEqual(8, gold.RunGold);
            Assert.AreEqual(new[] { 5, 8 }, totals.ToArray());
        }

        [UnityTest]
        public IEnumerator GoldBonusLevel_MultipliesEveryDrop()
        {
            yield return null;
            gold.GoldBonusLevel = 5; // +50%

            goldDropped.Raise(10);

            Assert.AreEqual(15, gold.RunGold);
        }

        [UnityTest]
        public IEnumerator NonPositiveDrop_IsIgnored_WithoutEvent()
        {
            yield return null;

            goldDropped.Raise(0);
            goldDropped.Raise(-4);

            Assert.AreEqual(0, gold.RunGold);
            Assert.IsEmpty(totals);
        }

        [UnityTest]
        public IEnumerator StageStarted_ResetsTheRun()
        {
            yield return null;
            goldDropped.Raise(10);

            stageStarted.Raise();

            Assert.AreEqual(0, gold.RunGold);
            Assert.AreEqual(0, totals[totals.Count - 1]);
        }

        // ---------------------------------------------------------------- Vitória

        [UnityTest]
        public IEnumerator Victory_PaysTheStageBonus_OnlyOnce()
        {
            yield return null;
            StageConfigSO stage = Track(ScriptableObject.CreateInstance<StageConfigSO>());
            stage.stageNumber = 3;
            stage.goldMultiplier = 1f;
            CreateDirectorWith(stage);

            victory.Raise();
            victory.Raise();

            Assert.AreEqual(30, gold.RunGold, "20 + 5 x (3-1), uma vez só.");
            Assert.AreEqual(30, gold.LastVictoryBonus);
        }

        [UnityTest]
        public IEnumerator Victory_BonusIsScaledByStageGoldAndBonusLevel()
        {
            yield return null;
            StageConfigSO stage = Track(ScriptableObject.CreateInstance<StageConfigSO>());
            stage.stageNumber = 1;
            stage.goldMultiplier = 2f;
            CreateDirectorWith(stage);
            gold.GoldBonusLevel = 10; // +100%

            victory.Raise();

            Assert.AreEqual(80, gold.RunGold, "20 x 2 (fase) x 2 (nível 10)");
        }

        [UnityTest]
        public IEnumerator Victory_WithoutDirector_UsesStageOne()
        {
            yield return null;

            victory.Raise();

            Assert.AreEqual(20, gold.RunGold);
        }

        [UnityTest]
        public IEnumerator NewStage_AllowsANewVictoryBonus()
        {
            yield return null;
            victory.Raise();
            stageStarted.Raise();

            victory.Raise();

            Assert.AreEqual(20, gold.RunGold);
        }

        // ---------------------------------------------------------------- Integração com inimigos e boss

        [UnityTest]
        public IEnumerator KillingAnEnemy_DropsGold_ScaledByStageAndLevel()
        {
            yield return null;
            gold.GoldBonusLevel = 10;
            EnemyDataSO data = CreateEnemyData(health: 10f, gold: 4);
            GameObject prefab = CreateEnemyPrefab(data, out _);
            SetField(prefab.GetComponent<EnemyBase>(), "goldDropped", goldDropped);
            Pool.Register(prefab, 2, 16);
            GameObject instance = Pool.Get(prefab, new Vector3(30f, 0f, 30f), Quaternion.identity);
            Assert.IsTrue(EnemyBase.TryGet(instance, out EnemyBase enemy));
            enemy.Spawn(new Vector3(30f, 0f, 30f), 1f, 1f, 1.5f); // gold x1,5 da fase

            enemy.ApplyProjectileDamage(50f, Vector3.zero);

            // 4 x 1,5 = 6 de drop base; o nível 10 dobra: 12.
            Assert.AreEqual(12, gold.RunGold);
        }

        [UnityTest]
        public IEnumerator EnemyThatTouchesTheSquad_DropsNoGold()
        {
            yield return null;
            EnemyDataSO data = CreateEnemyData(health: 10f, gold: 4, contactDamage: 1);
            GameObject prefab = CreateEnemyPrefab(data, out _);
            SetField(prefab.GetComponent<EnemyBase>(), "goldDropped", goldDropped);
            Pool.Register(prefab, 2, 16);
            GameObject instance = Pool.Get(prefab, Vector3.zero, Quaternion.identity);
            Assert.IsTrue(EnemyBase.TryGet(instance, out EnemyBase enemy));
            enemy.Spawn(Vector3.zero, 1f, 1f, 1f); // sobre a tropa
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.AreEqual(9, Squad.ActiveCount);
            Assert.AreEqual(0, gold.RunGold);
        }

        [UnityTest]
        public IEnumerator DefeatingTheBoss_PaysRewardThenVictoryBonus()
        {
            yield return null;
            StageConfigSO stage = Track(ScriptableObject.CreateInstance<StageConfigSO>());
            stage.stageNumber = 1;
            CreateDirectorWith(stage);

            BossDataSO bossData = Track(ScriptableObject.CreateInstance<BossDataSO>());
            bossData.baseHealth = 10f;
            bossData.goldReward = 50;
            GameObject prefab = CreateBossPrefab(bossData);
            BossController bossComponent = prefab.GetComponent<BossController>();
            SetField(bossComponent, "goldDropped", goldDropped);
            SetField(bossComponent, "bossDefeated", victory); // a vitória real chega pelo GameManager; aqui basta o evento
            Pool.Register(prefab, 1, 2);
            GameObject instance = Pool.Get(prefab, new Vector3(0f, 0f, 30f), Quaternion.identity);
            Assert.IsTrue(BossController.TryGet(instance, out BossController boss));
            boss.Spawn(new Vector3(0f, 0f, 30f), 1f, 1f);

            boss.ApplyProjectileDamage(100f, Vector3.zero);

            Assert.AreEqual(50 + 20, gold.RunGold, "Recompensa do boss + bônus de vitória da fase 1.");
        }

        // ---------------------------------------------------------------- Alocação

        [UnityTest]
        public IEnumerator Collecting_AllocatesNothing()
        {
            yield return null;
            for (int i = 0; i < 20; i++) gold.Collect(3); // aquece

            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 500; i++) gold.Collect(3);
            long allocated = System.GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0L, allocated);
        }
    }
}
