using UnityEngine;

namespace Vanguard
{
    public enum GameState
    {
        Menu = 0,
        Playing = 1,
        BossFight = 2,
        Victory = 3,
        GameOver = 4
    }

    /// <summary>Regras puras de transição de estado (testáveis em EditMode).</summary>
    public static class GameStateRules
    {
        public static bool CanTransition(GameState from, GameState to)
        {
            if (from == to) return false;

            switch (from)
            {
                case GameState.Menu:
                    return to == GameState.Playing;
                case GameState.Playing:
                    return to == GameState.BossFight || to == GameState.Victory ||
                           to == GameState.GameOver || to == GameState.Menu;
                case GameState.BossFight:
                    return to == GameState.Victory || to == GameState.GameOver || to == GameState.Menu;
                case GameState.Victory:
                case GameState.GameOver:
                    return to == GameState.Menu || to == GameState.Playing;
                default:
                    return false;
            }
        }
    }

    /// <summary>
    /// Máquina de estados do jogo. Publica mudanças por Event Channels;
    /// nenhum script de UI precisa referenciá-lo diretamente.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        private const int TARGET_FRAME_RATE = 60;

        [Header("Eventos publicados")]
        [Tooltip("Disparado a cada mudança de estado, com o GameState convertido para int.")]
        [SerializeField] private IntEventSO gameStateChanged;

        [Tooltip("Disparado ao entrar em GameOver.")]
        [SerializeField] private GameEventSO gameOver;

        [Tooltip("Disparado ao entrar em Victory.")]
        [SerializeField] private GameEventSO victory;

        [Header("Eventos escutados")]
        [Tooltip("Quando a tropa chega a 0 soldados, o jogo vai para GameOver.")]
        [SerializeField] private GameEventSO squadEliminated;

        [Tooltip("Quando o boss nasce, o jogo vai de Playing para BossFight.")]
        [SerializeField] private GameEventSO bossSpawned;

        [Tooltip("Quando o boss é derrotado, o jogo vai para Victory.")]
        [SerializeField] private GameEventSO bossDefeated;

        [Header("Estado inicial")]
        [Tooltip("Estado ao iniciar a cena.")]
        [SerializeField] private GameState initialState = GameState.Menu;

        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; } = GameState.Menu;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            State = initialState; // no Awake: o StageDirector pode mudar o estado antes do Start

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TARGET_FRAME_RATE;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        private void OnEnable()
        {
            if (squadEliminated != null) squadEliminated.RegisterListener(OnSquadEliminated);
            if (bossSpawned != null) bossSpawned.RegisterListener(OnBossSpawned);
            if (bossDefeated != null) bossDefeated.RegisterListener(OnBossDefeated);
        }

        private void OnDisable()
        {
            if (squadEliminated != null) squadEliminated.UnregisterListener(OnSquadEliminated);
            if (bossSpawned != null) bossSpawned.UnregisterListener(OnBossSpawned);
            if (bossDefeated != null) bossDefeated.UnregisterListener(OnBossDefeated);
        }

        private void OnBossSpawned()
        {
            SetState(GameState.BossFight); // só vale a partir de Playing (regras de transição)
        }

        private void OnBossDefeated()
        {
            SetState(GameState.Victory);
        }

        private void OnSquadEliminated()
        {
            SetState(GameState.GameOver); // ignorado fora de Playing/BossFight pelas regras de transição
        }

        private void Start()
        {
            gameStateChanged?.Raise((int)State);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Tenta mudar de estado; retorna false se a transição for inválida.</summary>
        public bool SetState(GameState next)
        {
            if (!GameStateRules.CanTransition(State, next)) return false;

            State = next;
            gameStateChanged?.Raise((int)State);

            if (next == GameState.GameOver) gameOver?.Raise();
            else if (next == GameState.Victory) victory?.Raise();

            return true;
        }
    }
}
