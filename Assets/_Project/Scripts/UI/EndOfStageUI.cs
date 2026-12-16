using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vanguard
{
    /// <summary>
    /// Telas do fluxo: menu provisório, vitória e derrota. Só escuta Event Channels (estado do jogo,
    /// número da fase e resultado); os botões usam <see cref="EventButton"/>. Ouro, seleção de fase e
    /// melhorias do menu ficam no <see cref="MainMenuUpgrades"/>.
    /// </summary>
    public sealed class EndOfStageUI : MonoBehaviour
    {
        [Header("Painéis")]
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private GameObject defeatPanel;

        [Header("Textos")]
        [SerializeField] private TMP_Text menuStageLabel;
        [SerializeField] private TMP_Text victoryTitle;
        [SerializeField] private TMP_Text victoryGold;
        [SerializeField] private TMP_Text victoryBonus;
        [SerializeField] private TMP_Text victoryTotal;
        [SerializeField] private TMP_Text defeatTitle;
        [SerializeField] private TMP_Text defeatGold;
        [SerializeField] private TMP_Text defeatTotal;

        [Tooltip("Botão PRÓXIMA FASE da vitória (some na última fase).")]
        [SerializeField] private GameObject nextStageButton;

        [Header("Recomeçar da fase 1")]
        [Tooltip("Botão do menu que recomeça a progressão pela fase 1 (só aparece depois da fase 1).")]
        [SerializeField] private Button restartButton;

        [Tooltip("Texto do botão de recomeçar (muda para pedir confirmação).")]
        [SerializeField] private TMP_Text restartLabel;

        [Tooltip("Comando disparado quando o jogador confirma o recomeço.")]
        [SerializeField] private GameEventSO requestRestartFromStart;

        [Tooltip("Segundos que o pedido de confirmação fica aberto.")]
        [SerializeField] private float confirmSeconds = 4f;

        [Header("Eventos escutados")]
        [SerializeField] private IntEventSO gameStateChanged;
        [SerializeField] private IntEventSO stageNumberChanged;
        [SerializeField] private StageResultEventSO stageResult;

        [Tooltip("Estado da tela inicial: define se o botão de recomeçar aparece (só depois da fase 1 liberada).")]
        [SerializeField] private MenuStateEventSO menuStateChanged;

        private const string RESTART_TEXT = "RECOMEÇAR DA FASE 1";
        private const string CONFIRM_TEXT = "TOQUE DE NOVO PARA CONFIRMAR";

        private bool confirmPending;
        private float confirmDeadline;

        private void OnEnable()
        {
            if (restartButton != null) restartButton.onClick.AddListener(OnRestartClicked);
            if (gameStateChanged != null) gameStateChanged.RegisterListener(OnStateChanged);
            if (stageNumberChanged != null) stageNumberChanged.RegisterListener(OnStageNumber);
            if (stageResult != null) stageResult.RegisterListener(OnStageResult);
            if (menuStateChanged != null) menuStateChanged.RegisterListener(OnMenuState);
            ShowOnly(null);
        }

        private void OnDisable()
        {
            if (restartButton != null) restartButton.onClick.RemoveListener(OnRestartClicked);
            if (gameStateChanged != null) gameStateChanged.UnregisterListener(OnStateChanged);
            if (stageNumberChanged != null) stageNumberChanged.UnregisterListener(OnStageNumber);
            if (stageResult != null) stageResult.UnregisterListener(OnStageResult);
            if (menuStateChanged != null) menuStateChanged.UnregisterListener(OnMenuState);
        }

        private void Update()
        {
            if (confirmPending && Time.unscaledTime >= confirmDeadline) CancelConfirm();
        }

        private void OnRestartClicked()
        {
            if (!confirmPending)
            {
                // Primeiro toque: pede confirmação, para não perder o progresso sem querer.
                confirmPending = true;
                confirmDeadline = Time.unscaledTime + confirmSeconds;
                Set(restartLabel, CONFIRM_TEXT);
                return;
            }

            CancelConfirm();
            if (requestRestartFromStart != null) requestRestartFromStart.Raise();
        }

        private void CancelConfirm()
        {
            confirmPending = false;
            Set(restartLabel, RESTART_TEXT);
        }

        private void OnStateChanged(int stateValue)
        {
            CancelConfirm();
            GameState state = (GameState)stateValue;
            switch (state)
            {
                case GameState.Menu:
                    ShowOnly(menuPanel);
                    break;

                case GameState.Playing:
                case GameState.BossFight:
                    ShowOnly(null);
                    break;

                // Victory e GameOver: o painel certo aparece quando o resultado chega (StageResult).
            }
        }

        private void OnStageNumber(int number)
        {
            if (menuStageLabel != null) menuStageLabel.SetText("FASE {0}", number);
            CancelConfirm();
        }

        private void OnMenuState(MenuState state)
        {
            // Só faz sentido recomeçar se já se passou da fase 1 (a liberada, não a selecionada).
            if (restartButton != null) restartButton.gameObject.SetActive(state.unlockedStage > 1);
        }

        private void OnStageResult(StageResult result)
        {
            if (result.victory)
            {
                Set(victoryTitle, $"FASE {result.stageNumber} CONCLUÍDA!");
                Set(victoryGold, $"Ouro: +{result.goldEarned}");
                if (victoryBonus != null) victoryBonus.gameObject.SetActive(result.victoryBonus > 0); // sem bônus na Economia v2
                Set(victoryBonus, $"Bônus de vitória: +{result.victoryBonus}");
                Set(victoryTotal, $"Total: {result.totalGold}");
                if (nextStageButton != null) nextStageButton.SetActive(result.hasNextStage);
                ShowOnly(victoryPanel);
            }
            else
            {
                Set(defeatTitle, "DERROTA");
                Set(defeatGold, $"Ouro coletado: +{result.goldEarned}");
                Set(defeatTotal, $"Total: {result.totalGold}");
                ShowOnly(defeatPanel);
            }
        }

        private void ShowOnly(GameObject panel)
        {
            if (menuPanel != null) menuPanel.SetActive(panel == menuPanel);
            if (victoryPanel != null) victoryPanel.SetActive(panel == victoryPanel);
            if (defeatPanel != null) defeatPanel.SetActive(panel == defeatPanel);
        }

        private static void Set(TMP_Text label, string text)
        {
            if (label != null) label.text = text;
        }
    }
}
