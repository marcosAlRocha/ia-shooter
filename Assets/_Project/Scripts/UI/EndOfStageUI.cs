using TMPro;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Telas do fluxo: menu provisório, vitória e derrota. Só escuta Event Channels (estado do jogo,
    /// número da fase e resultado); os botões usam <see cref="EventButton"/>. A tela inicial definitiva
    /// (esquadrão parado e melhorias) é da Issue 5.2.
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

        [Header("Eventos escutados")]
        [SerializeField] private IntEventSO gameStateChanged;
        [SerializeField] private IntEventSO stageNumberChanged;
        [SerializeField] private StageResultEventSO stageResult;

        private void OnEnable()
        {
            if (gameStateChanged != null) gameStateChanged.RegisterListener(OnStateChanged);
            if (stageNumberChanged != null) stageNumberChanged.RegisterListener(OnStageNumber);
            if (stageResult != null) stageResult.RegisterListener(OnStageResult);
            ShowOnly(null);
        }

        private void OnDisable()
        {
            if (gameStateChanged != null) gameStateChanged.UnregisterListener(OnStateChanged);
            if (stageNumberChanged != null) stageNumberChanged.UnregisterListener(OnStageNumber);
            if (stageResult != null) stageResult.UnregisterListener(OnStageResult);
        }

        private void OnStateChanged(int stateValue)
        {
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
        }

        private void OnStageResult(StageResult result)
        {
            if (result.victory)
            {
                Set(victoryTitle, $"FASE {result.stageNumber} CONCLUÍDA!");
                Set(victoryGold, $"Ouro: +{result.goldEarned}");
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
