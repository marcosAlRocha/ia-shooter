using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vanguard
{
    /// <summary>
    /// Parte da tela inicial com ouro total, seleção de fase (1 até a liberada) e as três melhorias
    /// permanentes. Só escuta o <see cref="MenuState"/> por Event Channel; os botões usam
    /// <see cref="IntEventButton"/>. Nunca referencia tipos de gameplay.
    /// </summary>
    public sealed class MainMenuUpgrades : MonoBehaviour
    {
        /// <summary>Uma linha de melhoria na tela.</summary>
        [Serializable]
        public sealed class UpgradeRow
        {
            [Tooltip("Valor do enum UpgradeType que esta linha representa (0 Tropa, 1 Fogo, 2 Ouro).")]
            public int type;

            public TMP_Text levelLabel;
            public TMP_Text effectLabel;
            public TMP_Text costLabel;
            public Button buyButton;

            [Tooltip("Formato do efeito com o valor atual ({0}), por exemplo '{0} soldados no início'.")]
            public string effectFormat = "{0}";
        }

        [Header("Ouro e fase")]
        [SerializeField] private TMP_Text goldLabel;
        [SerializeField] private TMP_Text stageCountLabel;
        [SerializeField] private Button previousStageButton;
        [SerializeField] private Button nextStageButton;

        [Header("Melhorias")]
        [SerializeField] private UpgradeRow[] rows;

        [Header("Eventos escutados")]
        [SerializeField] private MenuStateEventSO menuStateChanged;

        private const string MAX_TEXT = "MÁX";

        private void OnEnable()
        {
            if (menuStateChanged != null) menuStateChanged.RegisterListener(OnState);
        }

        private void OnDisable()
        {
            if (menuStateChanged != null) menuStateChanged.UnregisterListener(OnState);
        }

        private void OnState(MenuState state)
        {
            if (goldLabel != null) goldLabel.SetText("OURO {0}", state.gold);
            if (stageCountLabel != null) stageCountLabel.SetText("{0} / {1}  (liberada até a {2})", state.selectedStage, state.stageCount, state.unlockedStage);

            // Só se anda entre a fase 1 e a maior fase liberada.
            if (previousStageButton != null) previousStageButton.interactable = state.selectedStage > 1;
            if (nextStageButton != null) nextStageButton.interactable = state.selectedStage < state.unlockedStage;

            if (rows == null) return;
            for (int i = 0; i < rows.Length; i++) ShowRow(rows[i], state.Get(rows[i].type));
        }

        private static void ShowRow(UpgradeRow row, UpgradeInfo info)
        {
            if (row == null) return;

            if (row.levelLabel != null) row.levelLabel.SetText("Nv {0}", info.level);
            if (row.effectLabel != null) row.effectLabel.SetText(row.effectFormat, info.effect);

            if (row.costLabel != null)
            {
                if (info.maxed) row.costLabel.SetText(MAX_TEXT);
                else row.costLabel.SetText("{0}", info.cost);
            }

            if (row.buyButton != null) row.buyButton.interactable = !info.maxed && info.affordable;
        }
    }
}
