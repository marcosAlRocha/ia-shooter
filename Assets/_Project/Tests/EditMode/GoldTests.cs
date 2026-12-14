using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Vanguard.Tests
{
    public class GoldTests
    {
        // ---- Bônus de Ganhos de Ouro (+10% por nível)
        [TestCase(10, 0, 10)]
        [TestCase(10, 1, 11)]
        [TestCase(10, 5, 15)]
        [TestCase(100, 10, 200)]
        [TestCase(1, 1, 1)]
        [TestCase(5, 3, 7)]
        [TestCase(0, 5, 0)]
        [TestCase(-3, 5, 0)]
        public void ApplyBonus_ScalesByLevel_NeverBelowBase(int amount, int level, int expected)
        {
            int result = GoldRules.ApplyBonus(amount, level, 0.1f);

            Assert.GreaterOrEqual(result, Mathf.Max(0, amount));
            Assert.That(result, Is.EqualTo(expected).Within(1), $"amount={amount} level={level}");
        }

        [Test]
        public void ApplyBonus_IsMonotonicInLevel()
        {
            int previous = 0;
            for (int level = 0; level <= 30; level++)
            {
                int value = GoldRules.ApplyBonus(40, level, 0.1f);
                Assert.GreaterOrEqual(value, previous);
                previous = value;
            }
        }

        [Test]
        public void ApplyBonus_IgnoresNegativeLevelAndRate()
        {
            Assert.AreEqual(10, GoldRules.ApplyBonus(10, -4, 0.1f));
            Assert.AreEqual(10, GoldRules.ApplyBonus(10, 4, -0.5f));
        }

        // ---- Bônus de vitória
        [TestCase(1, 20, 5, 20)]
        [TestCase(2, 20, 5, 25)]
        [TestCase(10, 20, 5, 65)]
        [TestCase(30, 20, 5, 165)]
        [TestCase(0, 20, 5, 20)]
        [TestCase(5, 0, 0, 0)]
        public void VictoryBonus_GrowsWithStage(int stage, int baseBonus, int perStage, int expected)
        {
            Assert.AreEqual(expected, GoldRules.VictoryBonus(stage, baseBonus, perStage));
        }

        // ---- Config em ScriptableObject
        [Test]
        public void DefaultConfig_HasPositiveValues()
        {
            GoldConfigSO config = ScriptableObject.CreateInstance<GoldConfigSO>();

            Assert.Greater(config.bonusPerLevel, 0f);
            Assert.Greater(config.victoryBonusBase, 0);
            Assert.GreaterOrEqual(config.victoryBonusPerStage, 0);
            Object.DestroyImmediate(config);
        }

        [Test]
        public void ShippedConfig_AndSceneWiring_Exist()
        {
            Assert.NotNull(AssetDatabase.LoadAssetAtPath<GoldConfigSO>("Assets/_Project/ScriptableObjects/Economy/GoldConfig.asset"));

            string scene = System.IO.File.ReadAllText(
                System.IO.Path.Combine(Application.dataPath, "_Project/Scenes/MainScene.unity"));
            StringAssert.Contains("m_Name: GoldManager", scene);

            int start = scene.IndexOf("goldBonusLevel:", System.StringComparison.Ordinal);
            Assert.GreaterOrEqual(start, 0);
            string block = scene.Substring(start, System.Math.Min(700, scene.Length - start));
            foreach (string field in new[] { "goldDropped", "victory", "stageStarted", "goldChanged" })
            {
                StringAssert.DoesNotContain($"{field}: {{fileID: 0}}", block, $"{field} sem referência no GoldManager.");
            }
        }
    }
}
