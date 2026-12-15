using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Vanguard.Tests
{
    public class StressSceneTests
    {
        private const string STRESS_SCENE = "Assets/_Project/Scenes/StressScene.unity";

        [Test]
        public void StressScene_HasTheRunnerWithMinigunAndStatsLabel()
        {
            Assert.NotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(STRESS_SCENE), "rode Vanguard/Setup/Stress");
            EditorSceneManager.OpenScene(STRESS_SCENE, OpenSceneMode.Single);

            StressTestRunner runner = Object.FindFirstObjectByType<StressTestRunner>();
            Assert.NotNull(runner, "StressTestRunner ausente na cena de stress");

            SerializedObject so = new SerializedObject(runner);
            var weapon = (WeaponDataSO)so.FindProperty("weapon").objectReferenceValue;
            Assert.NotNull(weapon, "arma do stress sem referência");
            Assert.AreEqual("Minigun", weapon.displayName);
            Assert.NotNull(so.FindProperty("statsLabel").objectReferenceValue, "texto de estatísticas sem referência");
            Assert.IsTrue(so.FindProperty("autoStart").boolValue, "a cena de stress inicia sozinha");

            // O backlog pede 100 soldados e 50 inimigos.
            Assert.AreEqual(100, so.FindProperty("soldiers").intValue);
            Assert.AreEqual(50, so.FindProperty("enemyGroups").intValue * so.FindProperty("enemiesPerGroup").intValue);
        }

        [Test]
        public void StressScene_KeepsTheSameManagersAsTheMainScene()
        {
            EditorSceneManager.OpenScene(STRESS_SCENE, OpenSceneMode.Single);

            Assert.NotNull(Object.FindFirstObjectByType<StageDirector>(), "StageDirector");
            Assert.NotNull(Object.FindFirstObjectByType<SquadManager>(), "SquadManager");
            Assert.NotNull(Object.FindFirstObjectByType<SquadShooter>(), "SquadShooter");
            Assert.NotNull(Object.FindFirstObjectByType<PoolManager>(), "PoolManager");
            Assert.NotNull(Object.FindFirstObjectByType<GameManager>(), "GameManager");
        }

        [Test]
        public void StressRunner_DoesNotAllocateInUpdate()
        {
            string text = File.ReadAllText(Path.GetFullPath("Assets/_Project/Scripts/Core/StressTestRunner.cs"));
            int start = text.IndexOf("private void Update()", System.StringComparison.Ordinal);
            int end = text.IndexOf("private void Finish", System.StringComparison.Ordinal);
            Assert.Greater(start, 0);
            Assert.Greater(end, start);

            // Update e UpdateLabel rodam a cada frame; o relatório (string) só existe em Finish, depois da medição.
            string perFrame = text.Substring(start, end - start);
            StringAssert.DoesNotContain("$\"", perFrame);
            StringAssert.DoesNotContain("ToString(", perFrame);
            StringAssert.DoesNotContain("GetComponent", perFrame);
            StringAssert.DoesNotContain("FindObject", perFrame);
            Assert.IsFalse(Regex.IsMatch(perFrame, @"\bnew\s+(?!Vector)[A-Z]"), "Update do runner não deve criar objetos");
        }

        [Test]
        public void PoolManager_ExposesCountersForTheStressCheck()
        {
            GameObject host = new GameObject("PoolManagerCounters");
            try
            {
                PoolManager pool = host.AddComponent<PoolManager>();
                GameObject prefab = new GameObject("PrefabForCounters");
                prefab.SetActive(false);
                try
                {
                    pool.Register(prefab, 4, 8);
                    Assert.AreEqual(4, pool.TotalInstances);
                    Assert.AreEqual(0, pool.TotalActive);

                    GameObject a = pool.Get(prefab, Vector3.zero, Quaternion.identity);
                    Assert.AreEqual(1, pool.TotalActive);
                    Assert.AreEqual(4, pool.TotalInstances, "reaproveitar do pool não cria instância");

                    pool.Release(a);
                    Assert.AreEqual(0, pool.TotalActive);
                }
                finally
                {
                    Object.DestroyImmediate(prefab);
                }
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
