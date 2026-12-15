using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Vanguard
{
    /// <summary>
    /// Lê o arraste horizontal de toque (aparelho) ou de mouse (Editor) e expõe a posição X alvo da tropa, limitada à pista.
    /// Sem inércia e sem alocação por frame.
    /// <para>
    /// O arraste é dirigido pelo ESTADO atual dos dispositivos a cada frame, não por eventos de "começou" e "soltou". A versão
    /// anterior dependia desses eventos e podia ficar morta (reportado no aparelho, Issue 6.9): um toque capturado pelo sistema
    /// (gesto de borda) que nunca avisa que soltou deixava o estado preso, e o dedo seguinte era ignorado até reiniciar o app.
    /// Agora vale o toque MAIS RECENTE que ainda está em andamento (um toque preso é superado por um dedo novo), a posição é lida
    /// no mesmo frame em que é usada (sem salto no primeiro frame) e perder o foco solta o arrasto.
    /// </para>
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

        private const int NO_POINTER = int.MinValue;
        private const int MOUSE_POINTER = -1;

        private readonly HorizontalDragProcessor processor = new HorizontalDragProcessor();
        private int trackedPointer = NO_POINTER;
        private double trackedStartTime = double.NaN;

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
        }

        /// <summary>Recentraliza a tropa (reinício de fase).</summary>
        public void ResetPosition()
        {
            TargetX = Mathf.Clamp(startX, -laneLimitX, laneLimitX);
        }

        private void OnDisable()
        {
            Release();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            // Ao voltar de outro app o sistema pode ter ficado com o dedo: recomeça do zero, sem herdar estado.
            if (!hasFocus) Release();
        }

        private void Update()
        {
            bool pressed = TryReadPointer(out int pointer, out double startTime, out float x);

            if (!ControlEnabled || !pressed)
            {
                // Fora da partida ou sem dedo na tela: solta, sem guardar nada do toque anterior.
                Release();
                return;
            }

            // Dedo novo (ou outro toque que passou a valer): recomeça a partir da posição ATUAL, sem salto.
            if (!processor.IsDragging || pointer != trackedPointer || startTime != trackedStartTime)
            {
                processor.Begin(x);
                trackedPointer = pointer;
                trackedStartTime = startTime;
                if (dragStarted != null) dragStarted.Raise();
                return;
            }

            float worldPerPixel = worldUnitsPerScreenWidth / Mathf.Max(1, Screen.width);
            float delta = processor.Move(x, worldPerPixel);
            TargetX = Mathf.Clamp(TargetX + delta, -laneLimitX, laneLimitX);
        }

        private void Release()
        {
            processor.End();
            trackedPointer = NO_POINTER;
            trackedStartTime = double.NaN;
        }

        /// <summary>
        /// Lê o toque em andamento mais recente (o que começou por último) ou, sem toque, o mouse com o botão esquerdo pressionado.
        /// Percorre os dez toques por índice: nenhuma alocação.
        /// </summary>
        private static bool TryReadPointer(out int pointer, out double startTime, out float x)
        {
            pointer = NO_POINTER;
            startTime = 0.0;
            x = 0f;

            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                var touches = touchscreen.touches;
                bool found = false;
                for (int i = 0; i < touches.Count; i++)
                {
                    TouchControl touch = touches[i];
                    if (!touch.isInProgress) continue;

                    double started = touch.startTime.ReadValue();
                    int id = touch.touchId.ReadValue();
                    // Mais recente vence; no empate, o de maior id. Um toque preso (que nunca terminou) perde para um dedo novo.
                    if (found && (started < startTime || (started == startTime && id <= pointer))) continue;

                    found = true;
                    pointer = id;
                    startTime = started;
                    x = touch.position.x.ReadValue();
                }

                if (found) return true;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.isPressed)
            {
                pointer = MOUSE_POINTER;
                startTime = 0.0;
                x = mouse.position.x.ReadValue();
                return true;
            }

            return false;
        }
    }
}
