using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Vanguard.Tests
{
    /// <summary>Valida os assets reais gerados por Vanguard/Setup/Stages.</summary>
    public class StageAssetTests
    {
        private const string FOLDER = "Assets/_Project/ScriptableObjects/Stages/";

        private static StageCatalogSO LoadCatalog()
        {
            StageCatalogSO catalog = AssetDatabase.LoadAssetAtPath<StageCatalogSO>(FOLDER + "StageCatalog.asset");
            Assert.NotNull(catalog, "Catálogo ausente: rode Vanguard/Setup/Stages.");
            return catalog;
        }

        [Test]
        public void Catalog_HasThirtyOrderedStages()
        {
            StageCatalogSO catalog = LoadCatalog();
            DifficultyCurveSO curve = AssetDatabase.LoadAssetAtPath<DifficultyCurveSO>(FOLDER + "DifficultyCurve.asset");

            Assert.AreEqual(30, curve.stageCount);
            Assert.AreEqual(curve.stageCount, catalog.Count);
            for (int i = 0; i < catalog.Count; i++)
            {
                Assert.NotNull(catalog.stages[i]);
                Assert.AreEqual(i + 1, catalog.stages[i].stageNumber);
            }
        }

        [Test]
        public void AllShippedStages_AreValid()
        {
            StageCatalogSO catalog = LoadCatalog();
            List<string> errors = new List<string>();

            foreach (StageConfigSO stage in catalog.stages) StageValidator.Validate(stage, errors);

            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void ShippedStages_AreWhatTheGeneratorWouldProduce()
        {
            StageCatalogSO catalog = LoadCatalog();
            DifficultyCurveSO curve = AssetDatabase.LoadAssetAtPath<DifficultyCurveSO>(FOLDER + "DifficultyCurve.asset");
            WeaponDataSO[] weapons =
            {
                AssetDatabase.LoadAssetAtPath<WeaponDataSO>("Assets/_Project/ScriptableObjects/Weapons/Shotgun.asset"),
                AssetDatabase.LoadAssetAtPath<WeaponDataSO>("Assets/_Project/ScriptableObjects/Weapons/Minigun.asset"),
                AssetDatabase.LoadAssetAtPath<WeaponDataSO>("Assets/_Project/ScriptableObjects/Weapons/RocketLauncher.asset")
            };

            StageConfigSO expected = ScriptableObject.CreateInstance<StageConfigSO>();
            foreach (StageConfigSO shipped in catalog.stages)
            {
                if (shipped.manualOverride) continue;

                StageGenerator.Fill(expected, curve, shipped.stageNumber, weapons);
                Assert.AreEqual(expected.events.Count, shipped.events.Count, $"Fase {shipped.stageNumber} desatualizada.");
                Assert.AreEqual(expected.duration, shipped.duration);
                Assert.AreEqual(expected.bossHealthMultiplier, shipped.bossHealthMultiplier);
            }

            Object.DestroyImmediate(expected);
        }

        [Test]
        public void Milestones_AreFlagged()
        {
            StageCatalogSO catalog = LoadCatalog();

            foreach (StageConfigSO stage in catalog.stages)
            {
                Assert.AreEqual(stage.stageNumber % 10 == 0, stage.isMilestone, $"Fase {stage.stageNumber}");
            }
        }

        [Test]
        public void GateAndCratePrefabs_MoveWithTheWorld()
        {
            foreach (string path in new[]
                     { "Assets/_Project/Prefabs/Gates/MathGate.prefab", "Assets/_Project/Prefabs/Gates/WeaponCrate.prefab" })
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.NotNull(prefab.GetComponent<LaneMover>(), $"{path} precisa de LaneMover.");
            }
        }

        [Test]
        public void MainScene_HasTheDirectorWired_AndNoDemoObjects()
        {
            string text = System.IO.File.ReadAllText(
                System.IO.Path.Combine(Application.dataPath, "_Project/Scenes/MainScene.unity"));

            StringAssert.Contains("m_Name: StageDirector", text);
            StringAssert.DoesNotContain("--- Demo ---", text);
            StringAssert.DoesNotContain("Demo_", text);
        }

        [Test]
        public void StageDirector_IsFullyWired()
        {
            string[] guids = AssetDatabase.FindAssets("t:Scene MainScene");
            Assert.IsNotEmpty(guids);

            string text = System.IO.File.ReadAllText(
                System.IO.Path.Combine(Application.dataPath, "_Project/Scenes/MainScene.unity"));
            int start = text.IndexOf("catalog:", System.StringComparison.Ordinal);
            Assert.GreaterOrEqual(start, 0);

            string block = text.Substring(start, Mathf.Min(1400, text.Length - start));
            foreach (string field in new[]
                     { "catalog", "gatePrefab", "enemyPrefab", "armoredPrefab", "barrelPrefab", "concretePrefab", "cratePrefab", "bossPrefab" })
            {
                StringAssert.DoesNotContain($"{field}: {{fileID: 0}}", block, $"{field} sem referência no StageDirector.");
            }
        }
    }
}
