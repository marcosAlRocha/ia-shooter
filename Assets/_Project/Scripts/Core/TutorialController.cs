using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Dica de "arraste" da fase 1. No início da fase 1, enquanto o jogador ainda não arrastou, publica
    /// <c>TutorialHint = 1</c>; no primeiro arrasto (ou ao sair da partida) publica 0. O primeiro arrasto marca
    /// o tutorial como feito no save, então a dica não volta. A interface só escuta o canal.
    /// </summary>
    public sealed class TutorialController : MonoBehaviour
    {
        [Header("Eventos escutados")]
        [Tooltip("Início de uma fase.")]
        [SerializeField] private GameEventSO stageStarted;

        [Tooltip("O jogador começou a arrastar durante a partida.")]
        [SerializeField] private GameEventSO dragStarted;

        [Tooltip("Estado do jogo: a dica some ao sair da partida.")]
        [SerializeField] private IntEventSO gameStateChanged;

        [Header("Eventos publicados")]
        [Tooltip("1 = mostrar a dica de arraste, 0 = esconder.")]
        [SerializeField] private IntEventSO tutorialHint;

        private bool showing;

        public bool Showing => showing;

        private void OnEnable()
        {
            if (stageStarted != null) stageStarted.RegisterListener(OnStageStarted);
            if (dragStarted != null) dragStarted.RegisterListener(OnDragStarted);
            if (gameStateChanged != null) gameStateChanged.RegisterListener(OnStateChanged);
        }

        private void OnDisable()
        {
            if (stageStarted != null) stageStarted.UnregisterListener(OnStageStarted);
            if (dragStarted != null) dragStarted.UnregisterListener(OnDragStarted);
            if (gameStateChanged != null) gameStateChanged.UnregisterListener(OnStateChanged);
        }

        private void OnStageStarted()
        {
            PlayerProgress progress = PlayerProgress.Instance;
            StageFlowController flow = StageFlowController.Instance;
            if (progress == null || flow == null) return;

            SetShowing(TutorialRules.ShouldShow(progress.Data, flow.PlayedIndex));
        }

        private void OnDragStarted()
        {
            if (!showing) return;

            PlayerProgress progress = PlayerProgress.Instance;
            if (progress != null) progress.CompleteTutorial();
            SetShowing(false);
        }

        private void OnStateChanged(int stateValue)
        {
            GameState state = (GameState)stateValue;
            if (state != GameState.Playing && state != GameState.BossFight) SetShowing(false);
        }

        private void SetShowing(bool value)
        {
            if (showing == value) return;

            showing = value;
            if (tutorialHint != null) tutorialHint.Raise(value ? 1 : 0);
        }
    }
}
