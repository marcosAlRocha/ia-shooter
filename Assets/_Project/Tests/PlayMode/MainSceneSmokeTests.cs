using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    /// <summary>
    /// Roda a MainScene real (cabeamento feito pelos menus Vanguard/Setup) a partir do menu, apertando JOGAR,
    /// e confere que a fase 1 anda sozinha. Qualquer erro no Console durante a execução reprova o teste.
    /// </summary>
    public class MainSceneSmokeTests : SceneTestBase
    {
        [UnityTest]
        public IEnumerator Scene_StartsInTheMenu_WithEverythingWired()
        {
            Assert.NotNull(StageDirector.Instance, "StageDirector ausente na cena.");
            Assert.NotNull(StageFlowController.Instance, "StageFlowController ausente na cena.");
            Assert.NotNull(PlayerProgress.Instance, "PlayerProgress ausente na cena.");
            Assert.NotNull(SquadManager.Instance, "Tropa ausente na cena.");
            Assert.NotNull(SquadShooter.Instance, "Atirador ausente na tropa.");
            Assert.NotNull(DragInput.Instance);
            Assert.NotNull(GameManager.Instance);
            Assert.NotNull(GoldManager.Instance, "GoldManager ausente na cena.");

            Assert.AreEqual(GameState.Menu, GameManager.Instance.State);
            Assert.IsFalse(StageDirector.Instance.IsRunning, "A fase só começa quando o jogador aperta JOGAR.");
            Assert.AreEqual(0, WorldScroll.Speed);
            Assert.AreEqual(SquadManager.Instance.StartCount, SquadManager.Instance.ActiveCount, "Esquadrão parado no menu.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Stage1_RunsOnItsOwn_AfterPressingPlay()
        {
            Click("PlayButton");
            yield return null;

            // Este teste confere a linha do tempo do diretor, não a sobrevivência: a tropa fica parada e a horda a derrotaria
            // por volta dos 20 s (o tiro é sempre reto). Uma tropa grande atravessa a fase inteira.
            SquadManager.Instance.SetCount(2000);

            StageDirector director = StageDirector.Instance;
            Assert.IsTrue(director.IsRunning);
            Assert.AreEqual(1, director.CurrentStage.stageNumber);
            Assert.AreEqual(GameState.Playing, GameManager.Instance.State);
            Assert.AreEqual(director.CurrentStage.baseScrollSpeed, WorldScroll.Speed, 1e-4f, "Ato 1");
            Assert.AreEqual(0, GoldManager.Instance.RunGold, "A partida começa com 0 de ouro.");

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
                Assert.AreEqual(stage.baseScrollSpeed * stage.act2SpeedMultiplier, WorldScroll.Speed, 1e-3f,
                    $"Ato 2: +20% (estado={GameManager.Instance.State}, soldados={SquadManager.Instance.ActiveCount}, t={director.Elapsed:F1}s)");
            }
        }
    }
}
