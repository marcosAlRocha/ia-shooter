using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    /// <summary>
    /// Roda a MainScene real (cabeamento feito pelos menus Vanguard/Setup) e confere que a fase 1 anda sozinha.
    /// Qualquer erro no Console durante a execução reprova o teste.
    /// </summary>
    public class MainSceneSmokeTests
    {
        private const string SCENE = "MainScene";

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;

            // Descarrega a cena: os singletons dela (PoolManager, GameManager, tropa...) não podem vazar para os outros testes.
            Scene scene = SceneManager.GetSceneByName(SCENE);
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);

            WorldScroll.Speed = 0f;
        }

        [UnityTest]
        public IEnumerator Stage1_RunsOnItsOwn_InTheRealScene()
        {
            yield return SceneManager.LoadSceneAsync(SCENE, LoadSceneMode.Additive);
            yield return null;
            yield return null;

            StageDirector director = StageDirector.Instance;
            Assert.NotNull(director, "StageDirector ausente na cena.");
            Assert.NotNull(SquadManager.Instance, "Tropa ausente na cena.");
            Assert.NotNull(SquadShooter.Instance, "Atirador ausente na tropa.");
            Assert.NotNull(DragInput.Instance);
            Assert.NotNull(GoldManager.Instance, "GoldManager ausente na cena.");
            Assert.AreEqual(0, GoldManager.Instance.RunGold, "A partida começa com 0 de ouro.");
            Assert.NotNull(GameManager.Instance);

            Assert.IsTrue(director.IsRunning);
            Assert.AreEqual(1, director.CurrentStage.stageNumber);
            Assert.AreEqual(GameState.Playing, GameManager.Instance.State);
            Assert.AreEqual(director.CurrentStage.baseScrollSpeed, WorldScroll.Speed, 1e-4f, "Ato 1");

            Time.timeScale = 5f;
            float deadline = Time.realtimeSinceStartup + 6f;
            while (director.Elapsed < 22f && Time.realtimeSinceStartup < deadline) yield return null;

            Assert.GreaterOrEqual(director.Elapsed, 20f, "A fase deve avançar.");
            Assert.Greater(director.NextEventIndex, 5, "Eventos devem ter sido disparados.");
            Assert.Greater(SquadShooter.Instance.ShotsFired, 5, "A tropa deve estar atirando.");
            Assert.Greater(ProjectileTargets.Count, 0, "Há alvos vivos na pista.");

            StageConfigSO stage = director.CurrentStage;
            if (director.Elapsed >= stage.act2Start && !director.BossHasSpawned)
            {
                Assert.AreEqual(stage.baseScrollSpeed * stage.act2SpeedMultiplier, WorldScroll.Speed, 1e-3f, "Ato 2: +20%");
            }
        }
    }
}
