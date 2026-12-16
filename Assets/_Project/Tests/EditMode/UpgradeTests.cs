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
            foreach (UpgradeType type in new[] { UpgradeType.StartSquad, UpgradeType.FirePower })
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
            UpgradeRules.TryBuy(data, config, UpgradeType.StartSquad);
            UpgradeRules.TryBuy(data, config, UpgradeType.StartSquad);

            Assert.AreEqual(2, data.startSquadLevel);
            Assert.AreEqual(1, data.firePowerLevel);
            Assert.AreEqual(0, data.goldBonusLevel, "Ganhos de Ouro não existe mais: o campo do save não é tocado.");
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
            data.gold = UpgradeRules.Cost(config.startSquad, 0);

            Assert.IsTrue(UpgradeRules.TryBuy(data, config, UpgradeType.StartSquad));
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
        public void FirePowerMultiplier_IsCompoundFourPercentPerLevelByDefault()
        {
            Assert.AreEqual(1f, UpgradeRules.FirePowerMultiplier(0, config.firePowerPerLevel), 1e-5f);
            Assert.AreEqual(1.04f, UpgradeRules.FirePowerMultiplier(1, config.firePowerPerLevel), 1e-5f);
            Assert.AreEqual(Mathf.Pow(1.04f, 8), UpgradeRules.FirePowerMultiplier(8, config.firePowerPerLevel), 1e-4f);
            Assert.AreEqual(3.2434f, UpgradeRules.FirePowerMultiplier(30, config.firePowerPerLevel), 1e-3f);
        }

        [Test]
        public void FirePowerMultiplier_EveryLevelGrowsFourPercentOfThePrevious()
        {
            // O objetivo do composto (Issue 6.14): o ganho por compra não cai com o nível, ao contrário do linear (+5% -> +2%).
            for (int level = 0; level < 30; level++)
            {
                float gain = UpgradeRules.FirePowerMultiplier(level + 1, 0.04f) / UpgradeRules.FirePowerMultiplier(level, 0.04f) - 1f;
                Assert.AreEqual(0.04f, gain, 1e-4f, $"nível {level} -> {level + 1}");
            }
        }

        [Test]
        public void FirePowerMultiplier_StaysCloseToTheOldLinearUpToLevel15_ThenPullsAhead()
        {
            // Mantém o poder do começo e do meio (calibrado e testado no aparelho) e reforça só os níveis caros.
            foreach (int level in new[] { 1, 4, 8, 12, 15 })
            {
                float oldLinear = 1f + 0.05f * level;
                float compound = UpgradeRules.FirePowerMultiplier(level, 0.04f);
                Assert.AreEqual(oldLinear, compound, oldLinear * 0.035f, $"nível {level}");
            }

            Assert.Greater(UpgradeRules.FirePowerMultiplier(20, 0.04f), 1f + 0.05f * 20 + 0.15f);
            Assert.Greater(UpgradeRules.FirePowerMultiplier(30, 0.04f), 1f + 0.05f * 30 + 0.6f);
        }

        [Test]
        public void Effects_IgnoreNegativeLevels()
        {
            Assert.AreEqual(0, UpgradeRules.StartSquadBonus(-5, 1));
            Assert.AreEqual(1f, UpgradeRules.FirePowerMultiplier(-5, 0.04f), 1e-5f);
            Assert.AreEqual(0, UpgradeRules.FirePowerPercent(-5, 0.1f));
        }

        [Test]
        public void FirePowerPercent_RoundsToWholeNumber()
        {
            Assert.AreEqual(0, UpgradeRules.FirePowerPercent(0, 0.04f));
            Assert.AreEqual(37, UpgradeRules.FirePowerPercent(8, 0.04f));   // 1,0400^8 = 1,3686
            Assert.AreEqual(80, UpgradeRules.FirePowerPercent(15, 0.04f));  // 1,8009
            Assert.AreEqual(224, UpgradeRules.FirePowerPercent(30, 0.04f)); // 3,2434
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
            MenuState state = MenuFlowController.Build(data, 0, 30, config, 10);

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

            MenuState state = MenuFlowController.Build(data, 2, 30, config, 10);

            Assert.AreEqual(3, state.selectedStage);
            Assert.AreEqual(7, state.unlockedStage);
            Assert.AreEqual(14, state.startSquad.effect);
            Assert.AreEqual(12, state.firePower.effect, "nível 3 composto: 1,04^3 = 1,1249 -> +12%");
            Assert.IsTrue(state.startSquad.affordable);
            Assert.AreEqual(UpgradeRules.Cost(config.firePower, 3), state.firePower.cost);
        }

        [Test]
        public void MenuState_MaxedUpgrade_HasNoCostAndIsNotAffordable()
        {
            config.firePower = Curve(10, 1f, 2);
            SaveData data = SaveData.CreateNew();
            data.gold = 9999;
            data.firePowerLevel = 2;

            MenuState state = MenuFlowController.Build(data, 0, 30, config, 10);

            Assert.IsTrue(state.firePower.maxed);
            Assert.AreEqual(0, state.firePower.cost);
            Assert.IsFalse(state.firePower.affordable);
        }

        [Test]
        public void MenuState_GetByType_ReturnsMatchingUpgrade()
        {
            SaveData data = SaveData.CreateNew();
            data.firePowerLevel = 5;
            MenuState state = MenuFlowController.Build(data, 0, 30, config, 10);

            Assert.AreEqual(5, state.Get((int)UpgradeType.FirePower).level);
            Assert.AreEqual(0, state.Get((int)UpgradeType.StartSquad).level);
        }

        [Test]
        public void MenuState_WithoutConfig_StillReportsStagesAndGold()
        {
            SaveData data = SaveData.CreateNew();
            data.gold = 12;
            MenuState state = MenuFlowController.Build(data, 0, 30, null, 10);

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
            Assert.AreEqual(0.04f, config.firePowerPerLevel, 1e-5f, "Poder de Fogo: x1,04 composto por nível (Issue 6.14)");
            foreach (UpgradeType type in new[] { UpgradeType.StartSquad, UpgradeType.FirePower })
            {
                Assert.IsNotEmpty(config.Curve(type).tiers, $"{type}: preço fixo por faixas (Economia v2)");
            }
        }

        // ---------------------------------------------------------------- Economia v2: preço fixo por faixas

        [Test]
        public void Cost_Tiers_AreFixedPerTier_AndLastTierRepeats()
        {
            UpgradeCurve curve = new UpgradeCurve
            {
                maxLevel = 30,
                tiers = new[] { new CostTier { untilLevel = 3, cost = 10 }, new CostTier { untilLevel = 5, cost = 100 } }
            };

            Assert.AreEqual(10, UpgradeRules.Cost(curve, 0));
            Assert.AreEqual(10, UpgradeRules.Cost(curve, 2));
            Assert.AreEqual(100, UpgradeRules.Cost(curve, 3));
            Assert.AreEqual(100, UpgradeRules.Cost(curve, 4));
            Assert.AreEqual(100, UpgradeRules.Cost(curve, 29), "depois da última faixa vale o preço dela");
            Assert.AreEqual(10, UpgradeRules.Cost(curve, -4), "nível negativo é tratado como 0");
        }

        [Test]
        public void ShippedConfig_HasFixedTieredPrices_WithWallAtTheEnd()
        {
            AssertTiers(config.startSquad, 30, new[] { (8, 75), (18, 1000), (30, 6000) });
            AssertTiers(config.firePower, 30, new[] { (8, 150), (15, 1500), (30, 9000) });
        }

        [Test]
        public void ShippedAsset_MatchesTheDefaults()
        {
            UpgradeConfigSO asset = AssetDatabase.LoadAssetAtPath<UpgradeConfigSO>("Assets/_Project/ScriptableObjects/Economy/UpgradeConfig.asset");
            Assert.NotNull(asset);
            AssertTiers(asset.startSquad, 30, new[] { (8, 75), (18, 1000), (30, 6000) });
            AssertTiers(asset.firePower, 30, new[] { (8, 150), (15, 1500), (30, 9000) });
        }

        [Test]
        public void ShippedPrices_MaximizeEverythingInAbout9CompletedRuns()
        {
            // Uma partida completa rende ~25 mil de ouro (Docs/economia_modelo.py); a parede deve pedir ~9 partidas.
            long total = 0;
            foreach (UpgradeCurve curve in new[] { config.startSquad, config.firePower })
            {
                for (int level = 0; level < UpgradeRules.MaxLevel(curve); level++) total += UpgradeRules.Cost(curve, level);
            }

            Assert.AreEqual(229300L, total);
        }

        [Test]
        public void ShippedGoldConfig_PaysNoVictoryBonus()
        {
            GoldConfigSO gold = AssetDatabase.LoadAssetAtPath<GoldConfigSO>("Assets/_Project/ScriptableObjects/Economy/GoldConfig.asset");
            Assert.NotNull(gold);
            Assert.AreEqual(0, gold.victoryBonusBase, "o ouro vem só dos inimigos derrotados");
            Assert.AreEqual(0, gold.victoryBonusPerStage);
        }

        private static void AssertTiers(UpgradeCurve curve, int maxLevel, (int untilLevel, int cost)[] expected)
        {
            Assert.AreEqual(maxLevel, curve.maxLevel);
            Assert.AreEqual(expected.Length, curve.tiers.Length);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i].untilLevel, curve.tiers[i].untilLevel, $"faixa {i}: nível");
                Assert.AreEqual(expected[i].cost, curve.tiers[i].cost, $"faixa {i}: preço");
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
