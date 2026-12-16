using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    /// <summary>Fluxo de fim de fase na MainScene real, clicando nos botões.</summary>
    public class StageFlowTests : SceneTestBase
    {
        private static GameManager Game => GameManager.Instance;

        // ---------------------------------------------------------------- Menu

        [UnityTest]
        public IEnumerator Menu_ShowsTheSavedStage_AndHidesTheResultScreens()
        {
            SaveData save = SaveData.CreateNew();
            save.currentStage = 4;
            UseSave(save);
            yield return null;

            Assert.IsTrue(IsVisible("MenuPanel"));
            Assert.IsFalse(IsVisible("VictoryPanel"));
            Assert.IsFalse(IsVisible("DefeatPanel"));
            Assert.AreEqual("FASE 5", TextOf("MenuPanel/StageLabel"));
        }

        [UnityTest]
        public IEnumerator Play_StartsTheSavedStage_AndHidesTheMenu()
        {
            SaveData save = SaveData.CreateNew();
            save.currentStage = 4;
            UseSave(save);

            Click("PlayButton");
            yield return null;

            Assert.AreEqual(5, StageDirector.Instance.CurrentStage.stageNumber);
            Assert.AreEqual(GameState.Playing, Game.State);
            Assert.IsFalse(IsVisible("MenuPanel"));
        }

        // ---------------------------------------------------------------- Vitória

        [UnityTest]
        public IEnumerator Victory_ShowsTheScreen_SavesGoldAndUnlocksTheNextStage()
        {
            Click("PlayButton");
            yield return null;
            GoldManager.Instance.Collect(40);

            Game.SetState(GameState.Victory);
            yield return null;

            Assert.IsTrue(IsVisible("VictoryPanel"));
            Assert.IsFalse(IsVisible("DefeatPanel"));
            Assert.IsTrue(IsVisible("NextButton"));
            StringAssert.Contains("FASE 1 CONCLUÍDA", TextOf("VictoryPanel/Title"));
            StringAssert.Contains("+40", TextOf("VictoryPanel/Gold"), "40 coletados, sem bônus de vitória (Economia v2)");
            Assert.IsFalse(IsVisible("Bonus"), "sem bônus de vitória, a linha some");

            SaveData saved = new SaveSystem(SavePath).Load();
            Assert.AreEqual(40, saved.gold);
            Assert.AreEqual(1, saved.currentStage, "A fase 2 foi liberada.");
            StringAssert.Contains("40", TextOf("VictoryPanel/Total"));
        }

        [UnityTest]
        public IEnumerator Victory_ThenNextStage_StartsStage2_WithACleanBoard()
        {
            Click("PlayButton");
            yield return null;
            GoldManager.Instance.Collect(40);
            SquadManager.Instance.TakeDamage(4);
            Game.SetState(GameState.Victory);
            yield return null;

            Click("NextButton");
            yield return null;

            Assert.AreEqual(2, StageDirector.Instance.CurrentStage.stageNumber);
            Assert.AreEqual(GameState.Playing, Game.State);
            Assert.IsFalse(IsVisible("VictoryPanel"));
            Assert.AreEqual(SquadManager.Instance.StartCount, SquadManager.Instance.ActiveCount, "Tropa de volta ao tamanho inicial.");
            Assert.AreEqual(0, GoldManager.Instance.RunGold, "Ouro da partida zerado (o total fica no save).");
            Assert.AreEqual(0, StageDirector.Instance.NextEventIndex);
        }

        [UnityTest]
        public IEnumerator LastStage_HasNoNextButton_AndDoesNotAdvancePastTheCatalog()
        {
            SaveData save = SaveData.CreateNew();
            save.currentStage = 29;
            UseSave(save);
            Click("PlayButton");
            yield return null;
            Assert.AreEqual(30, StageDirector.Instance.CurrentStage.stageNumber);

            Game.SetState(GameState.Victory);
            yield return null;

            Assert.IsFalse(IsVisible("NextButton"), "Não há fase 31.");
            Assert.AreEqual(29, new SaveSystem(SavePath).Load().currentStage);
        }

        [UnityTest]
        public IEnumerator ReplayingAStage_NeverRegressesNorDoubleAdvancesTheProgress()
        {
            SaveData save = SaveData.CreateNew();
            save.currentStage = 6; // fase 7
            UseSave(save);
            Click("PlayButton");
            yield return null;
            Game.SetState(GameState.Victory);
            yield return null;
            Assert.AreEqual(7, new SaveSystem(SavePath).Load().currentStage, "Venceu a fase 7: libera a 8.");

            Click("RetryButton"); // rejoga a fase 7
            yield return null;
            Assert.AreEqual(7, StageDirector.Instance.CurrentStage.stageNumber);
            Game.SetState(GameState.Victory);
            yield return null;

            Assert.AreEqual(7, new SaveSystem(SavePath).Load().currentStage, "Rejogar não avança de novo nem regride.");
        }

        // ---------------------------------------------------------------- Derrota

        [UnityTest]
        public IEnumerator Defeat_ShowsTheScreen_KeepsCollectedGold_ButDoesNotAdvance()
        {
            Click("PlayButton");
            yield return null;
            GoldManager.Instance.Collect(30);

            SquadManager.Instance.TakeDamage(SquadManager.Instance.ActiveCount); // tropa zerada -> GameOver
            yield return null;

            Assert.AreEqual(GameState.GameOver, Game.State);
            Assert.IsTrue(IsVisible("DefeatPanel"));
            Assert.IsFalse(IsVisible("VictoryPanel"));
            StringAssert.Contains("+30", TextOf("DefeatPanel/Gold"));

            SaveData saved = new SaveSystem(SavePath).Load();
            Assert.AreEqual(30, saved.gold, "O ouro coletado é mantido, sem bônus de vitória.");
            Assert.AreEqual(0, saved.currentStage, "Derrota não avança de fase.");
        }

        [UnityTest]
        public IEnumerator Defeat_ThenRetry_RestartsTheSameStage()
        {
            Click("PlayButton");
            yield return null;
            SquadManager.Instance.TakeDamage(SquadManager.Instance.ActiveCount);
            yield return null;

            Click("RetryButton");
            yield return null;

            Assert.AreEqual(1, StageDirector.Instance.CurrentStage.stageNumber);
            Assert.AreEqual(GameState.Playing, Game.State);
            Assert.IsFalse(IsVisible("DefeatPanel"));
            Assert.AreEqual(SquadManager.Instance.StartCount, SquadManager.Instance.ActiveCount);
            Assert.IsTrue(StageDirector.Instance.IsRunning);
        }

        [UnityTest]
        public IEnumerator Retry_ClearsTheLane_AndRestoresTheSquadAndWeapon()
        {
            Click("PlayButton");
            yield return null;

            // Deixa a fase rodar até aparecerem itens e a tropa mudar de arma.
            Time.timeScale = 5f;
            float deadline = Time.realtimeSinceStartup + 4f;
            while (StageDirector.Instance.NextEventIndex < 3 && Time.realtimeSinceStartup < deadline) yield return null;
            Time.timeScale = 1f;
            WeaponDataSO other = ScriptableObject.CreateInstance<WeaponDataSO>();
            other.displayName = "Outra";
            SquadShooter.Instance.SetWeapon(other);
            Assert.AreEqual("Outra", SquadShooter.Instance.Weapon.displayName);
            SquadManager.Instance.TakeDamage(SquadManager.Instance.ActiveCount);
            yield return null;
            Assert.Greater(StageDirector.Instance.NextEventIndex, 0);

            Click("RetryButton");
            yield return null;

            int liveEnemies = 0;
            foreach (EnemyBase e in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None)) if (e.gameObject.activeInHierarchy) liveEnemies++;
            Assert.AreEqual(0, liveEnemies, "Nada do jogo anterior sobra na pista.");
            Assert.AreEqual("Rifle", SquadShooter.Instance.Weapon.displayName, "A arma volta à inicial.");
            Assert.AreEqual(0f, DragInput.Instance.TargetX);
            Assert.AreEqual(0, StageDirector.Instance.NextEventIndex);
        }

        // ---------------------------------------------------------------- Menu depois da fase

        [UnityTest]
        public IEnumerator Victory_ThenMenu_ShowsTheNextStageNumber_AndKeepsTheSquadIdle()
        {
            Click("PlayButton");
            yield return null;
            Game.SetState(GameState.Victory);
            yield return null;

            Click("MenuButton");
            yield return null;

            Assert.AreEqual(GameState.Menu, Game.State);
            Assert.IsTrue(IsVisible("MenuPanel"));
            Assert.IsFalse(IsVisible("VictoryPanel"));
            Assert.AreEqual("FASE 2", TextOf("MenuPanel/StageLabel"));
            Assert.IsFalse(StageDirector.Instance.IsRunning);
            Assert.AreEqual(0f, WorldScroll.Speed);
            Assert.AreEqual(SquadManager.Instance.StartCount, SquadManager.Instance.ActiveCount);
        }

        [UnityTest]
        public IEnumerator FullLoop_MenuPlayVictoryMenuPlay_Works()
        {
            Click("PlayButton");
            yield return null;
            Game.SetState(GameState.Victory);
            yield return null;
            Click("MenuButton");
            yield return null;

            Click("PlayButton");
            yield return null;

            Assert.AreEqual(2, StageDirector.Instance.CurrentStage.stageNumber, "O JOGAR do menu retoma a fase liberada.");
            Assert.AreEqual(GameState.Playing, Game.State);
        }

        [UnityTest]
        public IEnumerator GoldCollectedAfterTheEnd_IsNotWrittenToTheSave()
        {
            Click("PlayButton");
            yield return null;
            GoldManager.Instance.Collect(10);

            Game.SetState(GameState.Victory);
            yield return null;
            int goldAfterFirst = new SaveSystem(SavePath).Load().gold;
            GoldManager.Instance.Collect(500); // lixo depois do fim: não deve ser gravado de novo
            Game.SetState(GameState.Menu);
            yield return null;

            Assert.AreEqual(10, goldAfterFirst, "10 coletados, sem bônus");
            Assert.AreEqual(10, new SaveSystem(SavePath).Load().gold);
        }

        [UnityTest]
        public IEnumerator OldSaveWithGoldBonusLevel_DoesNotChangeTheDrops()
        {
            SaveData save = SaveData.CreateNew();
            save.goldBonusLevel = 10; // campo antigo: ignorado na Economia v2
            UseSave(save);

            Click("PlayButton");
            yield return null;
            GoldManager.Instance.Collect(10);

            Assert.AreEqual(10, GoldManager.Instance.RunGold);
        }

        // ---------------------------------------------------------------- Recomeçar da fase 1

        private static void SetField(object target, string name, object value)
        {
            target.GetType()
                .GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(target, value);
        }

        [UnityTest]
        public IEnumerator RestartButton_IsHiddenOnStage1_AndShownAfterwards()
        {
            yield return null;
            Assert.IsFalse(IsVisible("RestartButton"), "Na fase 1 não há o que recomeçar.");

            SaveData save = SaveData.CreateNew();
            save.currentStage = 3;
            UseSave(save);
            yield return null;

            Assert.IsTrue(IsVisible("RestartButton"));
            Assert.AreEqual("RECOMEÇAR DA FASE 1", TextOf("RestartButton/Label"));
        }

        [UnityTest]
        public IEnumerator Restart_AsksForConfirmation_ThenGoesBackToStage1_KeepingGold()
        {
            SaveData save = SaveData.CreateNew();
            save.currentStage = 3;
            save.gold = 77;
            save.firePowerLevel = 2;
            UseSave(save);
            yield return null;

            Click("RestartButton");
            yield return null;

            StringAssert.Contains("CONFIRMAR", TextOf("RestartButton/Label"));
            Assert.AreEqual(3, new SaveSystem(SavePath).Load().currentStage, "O primeiro toque só pede confirmação.");
            Assert.AreEqual("FASE 4", TextOf("MenuPanel/StageLabel"));

            Click("RestartButton");
            yield return null;

            SaveData after = new SaveSystem(SavePath).Load();
            Assert.AreEqual(0, after.currentStage);
            Assert.AreEqual(77, after.gold, "Ouro mantido.");
            Assert.AreEqual(2, after.firePowerLevel, "Melhorias mantidas.");
            Assert.AreEqual("FASE 1", TextOf("MenuPanel/StageLabel"));
            Assert.IsFalse(IsVisible("RestartButton"), "De volta à fase 1 não há mais o que recomeçar.");
            Assert.AreEqual(GameState.Menu, Game.State, "Fica no menu: o jogador aperta JOGAR.");
        }

        [UnityTest]
        public IEnumerator Restart_ThenPlay_StartsStage1()
        {
            SaveData save = SaveData.CreateNew();
            save.currentStage = 5;
            UseSave(save);
            yield return null;
            Click("RestartButton");
            Click("RestartButton");
            yield return null;

            Click("PlayButton");
            yield return null;

            Assert.AreEqual(1, StageDirector.Instance.CurrentStage.stageNumber);
            Assert.AreEqual(GameState.Playing, Game.State);
        }

        [UnityTest]
        public IEnumerator Restart_ConfirmationExpires()
        {
            SaveData save = SaveData.CreateNew();
            save.currentStage = 3;
            UseSave(save);
            yield return null;
            EndOfStageUI ui = Object.FindFirstObjectByType<EndOfStageUI>();
            SetField(ui, "confirmSeconds", 0.2f);

            Click("RestartButton");
            StringAssert.Contains("CONFIRMAR", TextOf("RestartButton/Label"));
            yield return new WaitForSecondsRealtime(0.5f);

            Assert.AreEqual("RECOMEÇAR DA FASE 1", TextOf("RestartButton/Label"));
            Click("RestartButton"); // volta a ser o primeiro toque
            Assert.AreEqual(3, new SaveSystem(SavePath).Load().currentStage);
        }

        [UnityTest]
        public IEnumerator Restart_ConfirmationIsCancelled_WhenThePlayerStartsPlaying()
        {
            SaveData save = SaveData.CreateNew();
            save.currentStage = 3;
            UseSave(save);
            yield return null;
            Click("RestartButton");

            Click("PlayButton");
            yield return null;
            StageFlowController.Instance.ReturnToMenu();
            yield return null;

            Assert.AreEqual("RECOMEÇAR DA FASE 1", TextOf("RestartButton/Label"), "O pedido de confirmação não sobrevive à partida.");
            Assert.AreEqual(3, new SaveSystem(SavePath).Load().currentStage);
        }

        [UnityTest]
        public IEnumerator RestartCommand_IsIgnoredOutsideTheMenu()
        {
            SaveData save = SaveData.CreateNew();
            save.currentStage = 3;
            UseSave(save);
            Click("PlayButton");
            yield return null;
            Assert.AreEqual(GameState.Playing, Game.State);

            StageFlowController.Instance.RestartFromFirstStage();

            Assert.AreEqual(3, PlayerProgress.Instance.CurrentStageIndex, "No meio da fase o progresso não é mexido.");
        }

        // ---------------------------------------------------------------- Tropa escondida e sem controle no menu

        private static int ActiveSoldiers()
        {
            int n = 0;
            foreach (Transform child in SquadManager.Instance.transform)
            {
                if (child.gameObject.activeSelf && child.name.StartsWith("Soldier")) n++;
            }

            return n;
        }

        [UnityTest]
        public IEnumerator Menu_HidesTheSquad_AndBlocksTheControl()
        {
            yield return null;

            Assert.AreEqual(GameState.Menu, Game.State);
            Assert.IsFalse(SquadManager.Instance.PresentationVisible);
            Assert.AreEqual(0, ActiveSoldiers(), "Nenhum soldado à mostra no menu.");
            Assert.IsFalse(IsVisible("CounterLabel"));
            Assert.IsFalse(IsVisible("WeaponLabel"));
            Assert.IsFalse(DragInput.Instance.ControlEnabled, "O arrasto não controla nada no menu.");
        }

        [UnityTest]
        public IEnumerator Playing_ShowsTheSquad_AndAllowsTheControl()
        {
            Click("PlayButton");
            yield return null;

            Assert.IsTrue(SquadManager.Instance.PresentationVisible);
            Assert.AreEqual(SquadManager.Instance.StartCount, ActiveSoldiers());
            Assert.IsTrue(IsVisible("CounterLabel"));
            Assert.IsTrue(IsVisible("WeaponLabel"));
            Assert.IsTrue(DragInput.Instance.ControlEnabled);
        }

        [UnityTest]
        public IEnumerator ResultScreens_KeepTheSquadVisible_ButTakeAwayTheControl()
        {
            Click("PlayButton");
            yield return null;

            Game.SetState(GameState.Victory);
            yield return null;

            Assert.IsTrue(SquadManager.Instance.PresentationVisible, "A tropa continua atrás da tela de vitória.");
            Assert.IsFalse(DragInput.Instance.ControlEnabled);
        }

        [UnityTest]
        public IEnumerator BackToTheMenu_HidesTheSquadAgain()
        {
            Click("PlayButton");
            yield return null;
            Game.SetState(GameState.Victory);
            yield return null;

            Click("MenuButton");
            yield return null;

            Assert.IsFalse(SquadManager.Instance.PresentationVisible);
            Assert.AreEqual(0, ActiveSoldiers());
            Assert.IsFalse(DragInput.Instance.ControlEnabled);
        }

        [UnityTest]
        public IEnumerator RetryAfterDefeat_ShowsTheSquadAgain()
        {
            Click("PlayButton");
            yield return null;
            SquadManager.Instance.TakeDamage(SquadManager.Instance.ActiveCount);
            yield return null;

            Click("RetryButton");
            yield return null;

            Assert.IsTrue(SquadManager.Instance.PresentationVisible);
            Assert.AreEqual(SquadManager.Instance.StartCount, ActiveSoldiers());
            Assert.IsTrue(DragInput.Instance.ControlEnabled);
        }
    }
}
