using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Vanguard.Tests
{
    public class UpgradeTests
    {
        private UpgradeConfigSO config;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<UpgradeConfigSO>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(config);
        }

        private static UpgradeCurve Curve(int baseCost, float growth, int maxLevel)
        {
            return new UpgradeCurve { baseCost = baseCost, costGrowth = growth, maxLevel = maxLevel };
        }

        // ---------------------------------------------------------------- Custo

        [Test]
        public void Cost_Level0_IsBaseCost()
        {
            Assert.AreEqual(50, UpgradeRules.Cost(Curve(50, 1.5f, 10), 0));
        }

        [Test]
        public void Cost_GrowsWithLevel()
        {
            UpgradeCurve curve = Curve(100, 1.5f, 10);
            Assert.AreEqual(100, UpgradeRules.Cost(curve, 0));
            Assert.AreEqual(150, UpgradeRules.Cost(curve, 1));
            Assert.AreEqual(225, UpgradeRules.Cost(curve, 2));
        }

        [Test]
        public void Cost_IsMonotonicAndNeverBelowOne()
        {
            foreach (UpgradeType type in new[] { UpgradeType.StartSquad, UpgradeType.FirePower, UpgradeType.GoldBonus })
            {
                UpgradeCurve curve = config.Curve(type);
                int previous = 0;
                for (int level = 0; level <= UpgradeRules.MaxLevel(curve); level++)
                {
                    int cost = UpgradeRules.Cost(curve, level);
                    Assert.GreaterOrEqual(cost, 1);
                    Assert.GreaterOrEqual(cost, previous, $"{type} nível {level}");
                    previous = cost;
                }
            }
        }

        [Test]
        public void Cost_SaturatesInsteadOfOverflowing()
        {
            Assert.AreEqual(int.MaxValue, UpgradeRules.Cost(Curve(1000, 5f, 999), 999));
        }

        [Test]
        public void Cost_InvalidCurveValues_AreClamped()
        {
            Assert.AreEqual(1, UpgradeRules.Cost(Curve(0, 0.2f, 5), 3));
        }

        // ---------------------------------------------------------------- Compra

        [Test]
        public void TryBuy_DebitsGoldAndRaisesLevel()
        {
            SaveData data = SaveData.CreateNew();
            data.gold = 500;
            int cost = UpgradeRules.Cost(config.startSquad, 0);

            Assert.IsTrue(UpgradeRules.TryBuy(data, config, UpgradeType.StartSquad));

            Assert.AreEqual(1, data.startSquadLevel);
            Assert.AreEqual(500 - cost, data.gold);
        }

        [Test]
        public void TryBuy_EachTypeRaisesItsOwnLevel()
        {
            SaveData data = SaveData.CreateNew();
            data.gold = 100000;

            UpgradeRules.TryBuy(data, config, UpgradeType.FirePower);
            UpgradeRules.TryBuy(data, config, UpgradeType.GoldBonus);
            UpgradeRules.TryBuy(data, config, UpgradeType.GoldBonus);

            Assert.AreEqual(0, data.startSquadLevel);
            Assert.AreEqual(1, data.firePowerLevel);
            Assert.AreEqual(2, data.goldBonusLevel);
        }

        [Test]
        public void TryBuy_WithoutEnoughGold_ChangesNothing()
        {
            SaveData data = SaveData.CreateNew();
            data.gold = UpgradeRules.Cost(config.firePower, 0) - 1;
            int goldBefore = data.gold;

            Assert.IsFalse(UpgradeRules.TryBuy(data, config, UpgradeType.FirePower));

            Assert.AreEqual(0, data.firePowerLevel);
            Assert.AreEqual(goldBefore, data.gold);
        }

        [Test]
        public void TryBuy_ExactGold_Works_AndLeavesZero()
        {
            SaveData data = SaveData.CreateNew();
            data.gold = UpgradeRules.Cost(config.goldBonus, 0);

            Assert.IsTrue(UpgradeRules.TryBuy(data, config, UpgradeType.GoldBonus));
            Assert.AreEqual(0, data.gold);
        }

        [Test]
        public void TryBuy_AtMaxLevel_IsRefused()
        {
            config.startSquad = Curve(10, 1f, 3);
            SaveData data = SaveData.CreateNew();
            data.gold = 1000;

            Assert.IsTrue(UpgradeRules.TryBuy(data, config, UpgradeType.StartSquad));
            Assert.IsTrue(UpgradeRules.TryBuy(data, config, UpgradeType.StartSquad));
            Assert.IsTrue(UpgradeRules.TryBuy(data, config, UpgradeType.StartSquad));
            Assert.IsFalse(UpgradeRules.TryBuy(data, config, UpgradeType.StartSquad));

            Assert.AreEqual(3, data.startSquadLevel);
            Assert.AreEqual(970, data.gold);
        }

        [Test]
        public void TryBuy_NullArguments_ReturnFalse()
        {
            Assert.IsFalse(UpgradeRules.TryBuy(null, config, UpgradeType.StartSquad));
            Assert.IsFalse(UpgradeRules.TryBuy(SaveData.CreateNew(), null, UpgradeType.StartSquad));
        }

        [Test]
        public void MaxLevel_NeverExceedsSaveCap()
        {
            Assert.AreEqual(SaveData.MAX_LEVEL, UpgradeRules.MaxLevel(Curve(1, 1f, 100000)));
        }

        // ---------------------------------------------------------------- Efeito

        [Test]
        public void StartSquadBonus_IsOnePerLevelByDefault()
        {
            Assert.AreEqual(0, UpgradeRules.StartSquadBonus(0, config.squadPerLevel));
            Assert.AreEqual(7, UpgradeRules.StartSquadBonus(7, config.squadPerLevel));
        }

        [Test]
        public void FirePowerMultiplier_IsFivePercentPerLevelByDefault()
        {
            Assert.AreEqual(1f, UpgradeRules.FirePowerMultiplier(0, config.firePowerPerLevel), 1e-5f);
            Assert.AreEqual(1.5f, UpgradeRules.FirePowerMultiplier(10, config.firePowerPerLevel), 1e-5f);
        }

        [Test]
        public void Effects_IgnoreNegativeLevels()
        {
            Assert.AreEqual(0, UpgradeRules.StartSquadBonus(-5, 1));
            Assert.AreEqual(1f, UpgradeRules.FirePowerMultiplier(-5, 0.05f), 1e-5f);
            Assert.AreEqual(0, UpgradeRules.Percent(-5, 0.1f));
        }

        [Test]
        public void Percent_RoundsToWholeNumber()
        {
            Assert.AreEqual(15, UpgradeRules.Percent(3, 0.05f));
            Assert.AreEqual(30, UpgradeRules.Percent(3, 0.1f));
        }

        // ---------------------------------------------------------------- Seleção de fase

        [Test]
        public void StageStep_StaysBetweenFirstAndUnlocked()
        {
            Assert.AreEqual(0, StageSelectionRules.Step(0, -1, 4));
            Assert.AreEqual(1, StageSelectionRules.Step(0, 1, 4));
            Assert.AreEqual(4, StageSelectionRules.Step(4, 1, 4));
            Assert.AreEqual(3, StageSelectionRules.Step(4, -1, 4));
        }

        [Test]
        public void StageStep_WithOnlyFirstUnlocked_NeverMoves()
        {
            Assert.AreEqual(0, StageSelectionRules.Step(0, 1, 0));
            Assert.AreEqual(0, StageSelectionRules.Step(0, -1, 0));
        }

        [Test]
        public void AfterResult_Victory_SuggestsNextStage()
        {
            Assert.AreEqual(5, StageSelectionRules.AfterResult(4, true, 5, 30));
        }

        [Test]
        public void AfterResult_Defeat_KeepsPlayedStage()
        {
            Assert.AreEqual(4, StageSelectionRules.AfterResult(4, false, 4, 30));
        }

        [Test]
        public void AfterResult_VictoryOnReplayedOldStage_MovesOneForwardButNeverPastUnlocked()
        {
            Assert.AreEqual(3, StageSelectionRules.AfterResult(2, true, 9, 30));
            Assert.AreEqual(9, StageSelectionRules.AfterResult(9, true, 9, 10));
        }

        [Test]
        public void AfterResult_VictoryOnLastStage_StaysThere()
        {
            Assert.AreEqual(29, StageSelectionRules.AfterResult(29, true, 29, 30));
        }

        // ---------------------------------------------------------------- Estado do menu

        [Test]
        public void MenuState_FreshSave_ShowsStageOneAndAffordabilityFromGold()
        {
            SaveData data = SaveData.CreateNew();
            MenuState state = MenuFlowController.Build(data, 0, 30, config, 10, 0.1f);

            Assert.AreEqual(1, state.selectedStage);
            Assert.AreEqual(1, state.unlockedStage);
            Assert.AreEqual(30, state.stageCount);
            Assert.AreEqual(0, state.gold);
            Assert.IsFalse(state.startSquad.affordable);
            Assert.AreEqual(10, state.startSquad.effect);
            Assert.AreEqual(0, state.firePower.effect);
            Assert.AreEqual(UpgradeRules.Cost(config.startSquad, 0), state.startSquad.cost);
        }

        [Test]
        public void MenuState_ReflectsLevelsGoldAndEffects()
        {
            SaveData data = SaveData.CreateNew();
            data.currentStage = 6;
            data.gold = 100000;
            data.startSquadLevel = 4;
            data.firePowerLevel = 3;
            data.goldBonusLevel = 2;

            MenuState state = MenuFlowController.Build(data, 2, 30, config, 10, 0.1f);

            Assert.AreEqual(3, state.selectedStage);
            Assert.AreEqual(7, state.unlockedStage);
            Assert.AreEqual(14, state.startSquad.effect);
            Assert.AreEqual(15, state.firePower.effect);
            Assert.AreEqual(20, state.goldBonus.effect);
            Assert.IsTrue(state.startSquad.affordable);
            Assert.AreEqual(UpgradeRules.Cost(config.firePower, 3), state.firePower.cost);
        }

        [Test]
        public void MenuState_MaxedUpgrade_HasNoCostAndIsNotAffordable()
        {
            config.goldBonus = Curve(10, 1f, 2);
            SaveData data = SaveData.CreateNew();
            data.gold = 9999;
            data.goldBonusLevel = 2;

            MenuState state = MenuFlowController.Build(data, 0, 30, config, 10, 0.1f);

            Assert.IsTrue(state.goldBonus.maxed);
            Assert.AreEqual(0, state.goldBonus.cost);
            Assert.IsFalse(state.goldBonus.affordable);
        }

        [Test]
        public void MenuState_GetByType_ReturnsMatchingUpgrade()
        {
            SaveData data = SaveData.CreateNew();
            data.firePowerLevel = 5;
            MenuState state = MenuFlowController.Build(data, 0, 30, config, 10, 0.1f);

            Assert.AreEqual(5, state.Get((int)UpgradeType.FirePower).level);
            Assert.AreEqual(0, state.Get((int)UpgradeType.StartSquad).level);
        }

        [Test]
        public void MenuState_WithoutConfig_StillReportsStagesAndGold()
        {
            SaveData data = SaveData.CreateNew();
            data.gold = 12;
            MenuState state = MenuFlowController.Build(data, 0, 30, null, 10, 0.1f);

            Assert.AreEqual(12, state.gold);
            Assert.AreEqual(1, state.selectedStage);
        }

        // ---------------------------------------------------------------- Integração com o save

        [Test]
        public void BuyingUpgrades_SurvivesSaveRoundTrip()
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "vanguard_upgrade_" + System.Guid.NewGuid() + ".json");
            try
            {
                SaveSystem system = new SaveSystem(path);
                SaveData data = SaveData.CreateNew();
                data.gold = 100000;
                UpgradeRules.TryBuy(data, config, UpgradeType.StartSquad);
                UpgradeRules.TryBuy(data, config, UpgradeType.FirePower);
                Assert.IsTrue(system.Save(data));

                SaveData loaded = system.Load();

                Assert.AreEqual(1, loaded.startSquadLevel);
                Assert.AreEqual(1, loaded.firePowerLevel);
                Assert.AreEqual(data.gold, loaded.gold);
            }
            finally
            {
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
        }

        // ---------------------------------------------------------------- Dados

        [Test]
        public void DefaultConfig_FollowsBacklogSpec()
        {
            Assert.AreEqual(1, config.squadPerLevel, "Tropa Inicial: +1 por nível");
            Assert.AreEqual(0.05f, config.firePowerPerLevel, 1e-5f, "Poder de Fogo: +5% por nível");
            foreach (UpgradeType type in new[] { UpgradeType.StartSquad, UpgradeType.FirePower, UpgradeType.GoldBonus })
            {
                Assert.Greater(config.Curve(type).costGrowth, 1f, $"{type}: custo deve ser crescente");
            }
        }

        // ---------------------------------------------------------------- Cena e código

        [Test]
        public void MainScene_MenuIsWiredToEventsAndConfig()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainScene.unity", OpenSceneMode.Single);

            MenuFlowController flow = Object.FindFirstObjectByType<MenuFlowController>();
            Assert.NotNull(flow, "rode Vanguard/Setup/Stages");
            SerializedObject flowSo = new SerializedObject(flow);
            foreach (string field in new[] { "catalog", "upgrades", "requestStageStep", "requestBuyUpgrade", "stageNumberChanged", "menuStateChanged" })
            {
                Assert.NotNull(flowSo.FindProperty(field).objectReferenceValue, $"MenuFlowController.{field}");
            }

            PlayerProgress progress = Object.FindFirstObjectByType<PlayerProgress>();
            Assert.NotNull(new SerializedObject(progress).FindProperty("upgrades").objectReferenceValue, "PlayerProgress.upgrades");

            MainMenuUpgrades menu = Object.FindFirstObjectByType<MainMenuUpgrades>(FindObjectsInactive.Include);
            Assert.NotNull(menu, "rode Vanguard/Setup/UI");
            SerializedObject menuSo = new SerializedObject(menu);
            foreach (string field in new[] { "goldLabel", "stageCountLabel", "previousStageButton", "nextStageButton", "menuStateChanged" })
            {
                Assert.NotNull(menuSo.FindProperty(field).objectReferenceValue, $"MainMenuUpgrades.{field}");
            }

            SerializedProperty rows = menuSo.FindProperty("rows");
            Assert.AreEqual(UpgradeRules.COUNT, rows.arraySize);
            for (int i = 0; i < rows.arraySize; i++)
            {
                SerializedProperty row = rows.GetArrayElementAtIndex(i);
                Assert.AreEqual(i, row.FindPropertyRelative("type").intValue, "uma linha por UpgradeType, em ordem");
                foreach (string field in new[] { "levelLabel", "effectLabel", "costLabel", "buyButton" })
                {
                    Assert.NotNull(row.FindPropertyRelative(field).objectReferenceValue, $"linha {i}: {field}");
                }
            }
        }

        [Test]
        public void MainScene_BuyButtonsSendTheirUpgradeType()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainScene.unity", OpenSceneMode.Single);
            MainMenuUpgrades menu = Object.FindFirstObjectByType<MainMenuUpgrades>(FindObjectsInactive.Include);
            SerializedProperty rows = new SerializedObject(menu).FindProperty("rows");

            for (int i = 0; i < rows.arraySize; i++)
            {
                var button = (UnityEngine.UI.Button)rows.GetArrayElementAtIndex(i).FindPropertyRelative("buyButton").objectReferenceValue;
                SerializedObject relay = new SerializedObject(button.GetComponent<IntEventButton>());
                Assert.AreEqual("RequestBuyUpgrade", relay.FindProperty("channel").objectReferenceValue.name);
                Assert.AreEqual(i, relay.FindProperty("value").intValue);
            }
        }

        [Test]
        public void MenuUiScripts_DoNotAllocateOrUseUpdate()
        {
            foreach (string name in new[] { "MainMenuUpgrades.cs", "IntEventButton.cs" })
            {
                string text = File.ReadAllText(Path.GetFullPath("Assets/_Project/Scripts/UI/" + name));
                Assert.IsFalse(Regex.IsMatch(text, @"void\s+Update\s*\("), $"{name} não deve ter Update");
                StringAssert.DoesNotContain("GetComponent", text.Replace("[RequireComponent", "").Replace("button = GetComponent<Button>();", ""));
            }
        }
    }
}
