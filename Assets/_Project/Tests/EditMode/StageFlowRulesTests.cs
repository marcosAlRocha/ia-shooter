using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Vanguard.Tests
{
    public class StageFlowRulesTests
    {
        private const int CATALOG = 30;

        // ---- Regras de progresso (StageResultRules)
        [Test]
        public void Victory_AddsGold_AndUnlocksTheNextStage()
        {
            SaveData data = SaveData.CreateNew();

            bool advanced = StageResultRules.Apply(data, true, 0, 60, CATALOG);

            Assert.IsTrue(advanced);
            Assert.AreEqual(60, data.gold);
            Assert.AreEqual(1, data.currentStage);
        }

        [Test]
        public void Defeat_KeepsTheCollectedGold_ButDoesNotAdvance()
        {
            SaveData data = SaveData.CreateNew();

            bool advanced = StageResultRules.Apply(data, false, 0, 30, CATALOG);

            Assert.IsFalse(advanced);
            Assert.AreEqual(30, data.gold);
            Assert.AreEqual(0, data.currentStage);
        }

        [Test]
        public void ReplayingACompletedStage_DoesNotRegressOrAdvanceAgain()
        {
            SaveData data = SaveData.CreateNew();
            data.currentStage = 5;

            Assert.IsFalse(StageResultRules.Apply(data, true, 2, 10, CATALOG), "Fase 3 já superada.");
            Assert.AreEqual(5, data.currentStage);

            Assert.IsFalse(StageResultRules.Apply(data, true, 4, 10, CATALOG), "Fase 5 libera a 6, que já está liberada.");
            Assert.AreEqual(5, data.currentStage);
            Assert.AreEqual(20, data.gold);
        }

        [Test]
        public void CurrentStage_AdvancesExactlyOne_NotToThePlayedStagePlusSkips()
        {
            SaveData data = SaveData.CreateNew();
            data.currentStage = 3;

            Assert.IsTrue(StageResultRules.Apply(data, true, 3, 0, CATALOG));

            Assert.AreEqual(4, data.currentStage);
        }

        [Test]
        public void LastStage_NeverAdvancesPastTheCatalog()
        {
            SaveData data = SaveData.CreateNew();
            data.currentStage = CATALOG - 1;

            bool advanced = StageResultRules.Apply(data, true, CATALOG - 1, 100, CATALOG);

            Assert.IsFalse(advanced);
            Assert.AreEqual(CATALOG - 1, data.currentStage);
            Assert.AreEqual(100, data.gold);
        }

        [Test]
        public void Gold_SaturatesAndIgnoresNegativeRunGold()
        {
            SaveData data = SaveData.CreateNew();
            data.gold = int.MaxValue - 1;

            StageResultRules.Apply(data, true, 0, 50, CATALOG);
            Assert.AreEqual(int.MaxValue, data.gold);

            data.gold = 5;
            StageResultRules.Apply(data, false, 0, -10, CATALOG);
            Assert.AreEqual(5, data.gold);
        }

        // ---- Cena e assets
        [Test]
        public void SceneEvents_ForTheFlow_Exist()
        {
            foreach (string name in new[]
                     { "StageResult", "StageNumberChanged", "RequestPlay", "RequestNextStage", "RequestRetry", "RequestMenu" })
            {
                Assert.NotNull(AssetDatabase.LoadAssetAtPath<ScriptableObject>(
                    $"Assets/_Project/ScriptableObjects/Events/{name}.asset"), $"Evento '{name}' ausente.");
            }
        }

        [Test]
        public void Scene_HasTheUiAndFlowWired_AndDirectorDoesNotAutoStart()
        {
            string scene = System.IO.File.ReadAllText(
                System.IO.Path.Combine(Application.dataPath, "_Project/Scenes/MainScene.unity"));

            foreach (string name in new[]
                     { "m_Name: MenuPanel", "m_Name: VictoryPanel", "m_Name: DefeatPanel", "m_Name: PlayButton",
                       "m_Name: NextButton", "m_Name: RetryButton", "m_Name: MenuButton", "m_Name: StageFlowController",
                       "m_Name: PlayerProgress", "m_Name: EventSystem" })
            {
                StringAssert.Contains(name, scene);
            }

            StringAssert.Contains("autoStart: 0", scene, "A fase só começa pelo botão JOGAR.");
        }

        [Test]
        public void StageFlowController_IsFullyWired()
        {
            string scene = System.IO.File.ReadAllText(
                System.IO.Path.Combine(Application.dataPath, "_Project/Scenes/MainScene.unity"));
            int start = scene.IndexOf("requestPlay:", System.StringComparison.Ordinal);
            Assert.GreaterOrEqual(start, 0);

            string block = scene.Substring(Mathf.Max(0, start - 500), System.Math.Min(1500, scene.Length - Mathf.Max(0, start - 500)));
            foreach (string field in new[]
                     { "catalog", "victory", "gameOver", "requestPlay", "requestNextStage", "requestRetry", "requestMenu", "stageResult" })
            {
                StringAssert.DoesNotContain($"{field}: {{fileID: 0}}", block, $"{field} sem referência no StageFlowController.");
            }
        }

        [Test]
        public void UiScripts_NeverReferenceGameplayTypes()
        {
            string root = System.IO.Path.Combine(Application.dataPath, "_Project", "Scripts", "UI");
            string[] forbidden =
            {
                "SquadManager", "StageDirector", "GoldManager", "GameManager", "StageFlowController",
                "PlayerProgress", "BossController", "EnemyBase", "SquadShooter"
            };

            foreach (string file in System.IO.Directory.GetFiles(root, "*.cs"))
            {
                string code = System.IO.File.ReadAllText(file);
                foreach (string type in forbidden)
                {
                    StringAssert.DoesNotContain(type, code, $"{System.IO.Path.GetFileName(file)} referencia {type}: use Event Channels.");
                }
            }
        }
    }
}
