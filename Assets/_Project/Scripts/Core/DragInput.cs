using UnityEngine;
using UnityEngine.InputSystem;

namespace Vanguard
{
    /// <summary>
    /// Lê drag horizontal de mouse (Editor) ou toque (aparelho) pelo binding genérico Pointer
    /// e expõe a posição X alvo da tropa, limitada à pista. Sem inércia e sem alocação por frame.
    /// </summary>
    public sealed class DragInput : MonoBehaviour
    {
        [Tooltip("Limite lateral da pista (X = -limite..+limite).")]
        [SerializeField] private float laneLimitX = 4.5f;

        [Tooltip("Unidades de mundo percorridas ao arrastar a largura inteira da tela. Maior = mais sensível.")]
        [SerializeField] private float worldUnitsPerScreenWidth = 9f;

        [Tooltip("Posição X inicial da tropa.")]
        [SerializeField] private float startX;

        [Tooltip("Disparado quando o jogador começa a arrastar durante a partida (a dica de arraste usa).")]
        [SerializeField] private GameEventSO dragStarted;

        private readonly HorizontalDragProcessor processor = new HorizontalDragProcessor();
        private InputAction pressAction;
        private InputAction positionAction;

        public static DragInput Instance { get; private set; }

        /// <summary>Posição X alvo da tropa, já limitada à pista.</summary>
        public float TargetX { get; private set; }

        public bool IsDragging => processor.IsDragging;

        /// <summary>
        /// O arrasto só controla a tropa durante a partida (Playing e BossFight). No menu e nas telas de
        /// vitória e derrota ele é ignorado. Sem GameManager (testes isolados) o controle fica liberado.
        /// </summary>
        public bool ControlEnabled
        {
            get
            {
                GameManager manager = GameManager.Instance;
                return manager == null || manager.State == GameState.Playing || manager.State == GameState.BossFight;
            }
        }

        public float LaneLimitX => laneLimitX;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            TargetX = Mathf.Clamp(startX, -laneLimitX, laneLimitX);

            pressAction = new InputAction("Press", InputActionType.Button, "<Pointer>/press");
            positionAction = new InputAction("Position", InputActionType.Value, "<Pointer>/position");
            pressAction.started += OnPressStarted;
            pressAction.canceled += OnPressCanceled;
        }

        /// <summary>Recentraliza a tropa (reinício de fase).</summary>
        public void ResetPosition()
        {
            TargetX = Mathf.Clamp(startX, -laneLimitX, laneLimitX);
        }

        private void OnEnable()
        {
            if (pressAction == null) return;
            pressAction.Enable();
            positionAction.Enable();
        }

        private void OnDisable()
        {
            if (pressAction == null) return;
            pressAction.Disable();
            positionAction.Disable();
            processor.End();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (pressAction == null) return;

            pressAction.started -= OnPressStarted;
            pressAction.canceled -= OnPressCanceled;
            pressAction.Dispose();
            positionAction.Dispose();
        }

        private void Update()
        {
            if (!processor.IsDragging) return;

            if (!ControlEnabled)
            {
                processor.End(); // o estado mudou no meio do arrasto (ex.: fim de fase): solta
                return;
            }

            float worldPerPixel = worldUnitsPerScreenWidth / Mathf.Max(1, Screen.width);
            float delta = processor.Move(positionAction.ReadValue<Vector2>().x, worldPerPixel);
            TargetX = Mathf.Clamp(TargetX + delta, -laneLimitX, laneLimitX);
        }

        private void OnPressStarted(InputAction.CallbackContext context)
        {
            if (!ControlEnabled) return;

            processor.Begin(positionAction.ReadValue<Vector2>().x);
            if (dragStarted != null) dragStarted.Raise();
        }

        private void OnPressCanceled(InputAction.CallbackContext context)
        {
            processor.End();
        }
    }
}
