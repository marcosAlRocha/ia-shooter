using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    /// <summary>
    /// Carrega a cena de stress de verdade (Vanguard/Setup/Stress), sem nenhuma montagem por código, e confere que ela
    /// roda sozinha até o relatório com o cenário do backlog: 100 soldados, 50 inimigos e projéteis no ar.
    /// </summary>
    public class StressSceneRunTests
    {
        private const string SCENE = "StressScene";
        private string saveDirectory;

        [UnitySetUp]
        public IEnumerator Load()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "VanguardStressTests_" + Guid.NewGuid().ToString("N"));
            // A cena de stress não entra no Build Settings (e portanto no APK): carrega pelo caminho, só no Editor.
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/_Project/Scenes/StressScene.unity", new LoadSceneParameters(LoadSceneMode.Additive));
#else
            yield return SceneManager.LoadSceneAsync(SCENE, LoadSceneMode.Additive);
#endif

            // O jogo nunca grava no save do jogador durante o teste.
            PlayerProgress.Instance.UseSaveSystem(new SaveSystem(Path.Combine(saveDirectory, SaveSystem.FILE_NAME)));
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            Time.timeScale = 1f;
            Scene scene = SceneManager.GetSceneByName(SCENE);
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);

            WorldScroll.Speed = 0f;
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        [UnityTest]
        public IEnumerator StressScene_RunsByItself_WithTheBacklogScenario()
        {
            StressTestRunner runner = UnityEngine.Object.FindAnyObjectByType<StressTestRunner>();
            Assert.NotNull(runner, "a cena de stress precisa ter o StressTestRunner");
            Assert.AreEqual(100, runner.Soldiers);
            Assert.AreEqual(50, runner.EnemyCount);

            int projectilePeak = 0;
            int enemyPeak = 0;
            float deadline = Time.realtimeSinceStartup + 90f;
            float nextSample = 0f;

            while (!runner.IsDone && Time.realtimeSinceStartup < deadline)
            {
                if (runner.IsMeasuring && Time.realtimeSinceStartup >= nextSample)
                {
                    nextSample = Time.realtimeSinceStartup + 0.5f;
                    projectilePeak = Mathf.Max(projectilePeak, UnityEngine.Object.FindObjectsByType<Projectile>().Length);

                    int alive = 0;
                    foreach (EnemyBase enemy in UnityEngine.Object.FindObjectsByType<EnemyBase>())
                    {
                        if (enemy.IsAlive) alive++;
                    }

                    enemyPeak = Mathf.Max(enemyPeak, alive);
                }

                yield return null;
            }

            Assert.IsTrue(runner.IsDone, "a cena de stress não chegou ao relatório sozinha");

            StressReport report = runner.Report;
            Assert.AreEqual(GameState.Playing, GameManager.Instance.State, "a tropa seguiu viva durante todo o cenário");
            Assert.AreEqual(100, SquadManager.Instance.ActiveCount);
            Assert.AreEqual(50, enemyPeak, "50 inimigos vivos ao mesmo tempo");
            Assert.GreaterOrEqual(projectilePeak, 200, "o ar deve ficar cheio de projéteis");
            Assert.AreEqual(report.poolInstancesStart, report.poolInstancesEnd, "nenhum Instantiate em combate");
            Assert.Greater(report.frames, 30);
        }
    }
}
