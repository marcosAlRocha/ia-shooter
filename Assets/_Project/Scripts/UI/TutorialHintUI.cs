using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Dica de "arraste": mostra um painel com uma mão que desliza de um lado a outro enquanto o canal
    /// <c>TutorialHint</c> estiver em 1. Só escuta Event Channels; fica sempre ativo e liga e desliga o filho.
    /// </summary>
    public sealed class TutorialHintUI : MonoBehaviour
    {
        [Tooltip("Painel da dica (filho ligado e desligado por este script).")]
        [SerializeField] private GameObject hintRoot;

        [Tooltip("Mão que desliza de um lado a outro.")]
        [SerializeField] private RectTransform hand;

        [Tooltip("Distância (pixels de referência) que a mão percorre para cada lado.")]
        [SerializeField] private float swipeDistance = 260f;

        [Tooltip("Velocidade do vai e vem (rad/s).")]
        [SerializeField] private float swipeSpeed = 3f;

        [SerializeField] private IntEventSO tutorialHint;

        private bool visible;
        private float handY;

        private void Awake()
        {
            if (hand != null) handY = hand.anchoredPosition.y;
        }

        private void OnEnable()
        {
            if (tutorialHint != null) tutorialHint.RegisterListener(OnHint);
            Show(false);
        }

        private void OnDisable()
        {
            if (tutorialHint != null) tutorialHint.UnregisterListener(OnHint);
        }

        private void Update()
        {
            if (!visible || hand == null) return;

            // Tempo não escalado: a dica anima mesmo se o jogo estiver pausado.
            float x = Mathf.Sin(Time.unscaledTime * swipeSpeed) * swipeDistance;
            hand.anchoredPosition = new Vector2(x, handY);
        }

        private void OnHint(int value)
        {
            Show(value != 0);
        }

        private void Show(bool value)
        {
            visible = value;
            if (hintRoot != null) hintRoot.SetActive(value);
        }
    }
}
