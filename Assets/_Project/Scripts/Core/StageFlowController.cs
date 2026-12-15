using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Fluxo entre fases: menu, jogar, vitória/derrota, reiniciar, próxima fase e volta ao menu.
    /// Recebe comandos da interface por Event Channels, grava o progresso no save e publica o resultado
    /// da fase (<see cref="StageResult"/>). A interface nunca referencia este objeto.
    /// </summary>
    public sealed class StageFlowController : MonoBehaviour
    {
        [Header("Fases")]
        [Tooltip("Catálogo ordenado das fases.")]
        [SerializeField] private StageCatalogSO catalog;

        [Header("Eventos escutados")]
        [SerializeField] private GameEventSO victory;
        [SerializeField] private GameEventSO gameOver;
        [Tooltip("Comando: iniciar a fase atual (a partir do menu).")]
        [SerializeField] private GameEventSO requestPlay;
        [Tooltip("Comando: ir para a fase seguinte.")]
        [SerializeField] private GameEventSO requestNextStage;
        [Tooltip("Comando: repetir a fase.")]
        [SerializeField] private GameEventSO requestRetry;
        [Tooltip("Comando: voltar ao menu.")]
        [SerializeField] private GameEventSO requestMenu;
        [Tooltip("Comando: recomeçar a progressão pela fase 1 (só no menu).")]
        [SerializeField] private GameEventSO requestRestartFromStart;

        [Header("Eventos publicados")]
        [Tooltip("Resultado da fase (vitória ou derrota) para a tela de fim de fase.")]
        [SerializeField] private StageResultEventSO stageResult;

        [Tooltip("Número da fase a jogar (1 = primeira), para o menu.")]
        [SerializeField] private IntEventSO stageNumberChanged;

        private int playedIndex;
        private bool resultPublished;

        public static StageFlowController Instance { get; private set; }

        /// <summary>Índice (0 = fase 1) da fase em andamento ou da última jogada.</summary>
        public int PlayedIndex => playedIndex;

        private void Awake()
        {
            Instance = this;
        }

        private void OnEnable()
        {
            Listen(victory, OnVictory);
            Listen(gameOver, OnGameOver);
            Listen(requestPlay, Play);
            Listen(requestNextStage, NextStage);
            Listen(requestRetry, Retry);
            Listen(requestMenu, ReturnToMenu);
            Listen(requestRestartFromStart, RestartFromFirstStage);
        }

        private void OnDisable()
        {
            Unlisten(victory, OnVictory);
            Unlisten(gameOver, OnGameOver);
            Unlisten(requestPlay, Play);
            Unlisten(requestNextStage, NextStage);
            Unlisten(requestRetry, Retry);
            Unlisten(requestMenu, ReturnToMenu);
            Unlisten(requestRestartFromStart, RestartFromFirstStage);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            SetSquadVisible(false); // a cena abre no menu: sem tropa à mostra
            AnnounceCurrentStage();
        }

        private static void Listen(GameEventSO channel, System.Action handler)
        {
            if (channel != null) channel.RegisterListener(handler);
        }

        private static void Unlisten(GameEventSO channel, System.Action handler)
        {
            if (channel != null) channel.UnregisterListener(handler);
        }

        // ---------------------------------------------------------------- Comandos

        /// <summary>Inicia a fase selecionada no menu (botão JOGAR).</summary>
        public void Play()
        {
            PlayerProgress progress = PlayerProgress.Instance;
            StartStage(progress != null ? progress.SelectedStageIndex : 0);
        }

        /// <summary>Repete a fase que acabou de ser jogada.</summary>
        public void Retry()
        {
            StartStage(playedIndex);
        }

        /// <summary>Vai para a fase seguinte (ou repete a última, se não houver mais).</summary>
        public void NextStage()
        {
            int next = catalog != null && catalog.HasNext(playedIndex) ? playedIndex + 1 : playedIndex;
            StartStage(next);
        }

        /// <summary>Volta ao menu: limpa a pista, devolve a tropa ao tamanho inicial e fica parado.</summary>
        public void ReturnToMenu()
        {
            StageDirector director = StageDirector.Instance;
            if (director != null) director.Stop();

            ResetWorld();

            GameManager manager = GameManager.Instance;
            if (manager != null) manager.SetState(GameState.Menu);

            SetSquadVisible(false);
            AnnounceCurrentStage();
        }

        /// <summary>
        /// Volta a progressão para a fase 1 (ouro e melhorias ficam). Só vale no menu: no meio de uma fase
        /// ou na tela de resultado o comando é ignorado.
        /// </summary>
        public void RestartFromFirstStage()
        {
            GameManager manager = GameManager.Instance;
            if (manager != null && manager.State != GameState.Menu) return;

            PlayerProgress progress = PlayerProgress.Instance;
            if (progress == null) return;

            progress.RestartFromFirstStage();
            playedIndex = 0;
            AnnounceCurrentStage();
        }

        // ---------------------------------------------------------------- Início de fase

        private void StartStage(int index)
        {
            StageDirector director = StageDirector.Instance;
            if (director == null || catalog == null) return;

            int clamped = Mathf.Clamp(index, 0, Mathf.Max(0, catalog.Count - 1));
            playedIndex = clamped;
            resultPublished = false;

            director.Stop();
            ResetWorld();
            SetSquadVisible(true);
            director.BeginStage(catalog.Get(clamped));
        }

        private static void SetSquadVisible(bool visible)
        {
            SquadManager squad = SquadManager.Instance;
            if (squad != null) squad.SetPresentationVisible(visible);
        }

        /// <summary>Limpa a pista e devolve a tropa ao estado inicial, sem criar nem destruir objetos.</summary>
        private void ResetWorld()
        {
            SquadManager squad = SquadManager.Instance;
            PoolManager pool = PoolManager.Instance;

            // Os soldados são liberados pelo SquadManager antes da limpeza geral do pool.
            if (squad != null) squad.ResetSquad();
            if (pool != null) pool.ReleaseAllActive();
            if (squad != null) squad.SetCount(squad.StartCount);

            DragInput drag = DragInput.Instance;
            if (drag != null) drag.ResetPosition();

            SquadShooter shooter = SquadShooter.Instance;
            if (shooter != null) shooter.ResetWeapon();

            WorldScroll.Speed = 0f;
        }

        private void AnnounceCurrentStage()
        {
            PlayerProgress progress = PlayerProgress.Instance;
            int index = progress != null ? progress.SelectedStageIndex : 0;
            if (stageNumberChanged != null) stageNumberChanged.Raise(index + 1);
        }

        // ---------------------------------------------------------------- Fim de fase

        private void OnVictory()
        {
            Finish(true);
        }

        private void OnGameOver()
        {
            Finish(false);
        }

        private void Finish(bool won)
        {
            if (resultPublished) return;
            resultPublished = true;

            StageDirector director = StageDirector.Instance;
            int number = director != null && director.CurrentStage != null ? director.CurrentStage.stageNumber : playedIndex + 1;
            playedIndex = number - 1;

            GoldManager gold = GoldManager.Instance;
            int bonus = won && gold != null ? gold.ApplyVictoryBonus() : 0;
            int runGold = gold != null ? gold.RunGold : 0;

            int catalogCount = catalog != null ? catalog.Count : number;
            int total = 0;
            PlayerProgress progress = PlayerProgress.Instance;
            if (progress != null)
            {
                StageResultRules.Apply(progress.Data, won, playedIndex, runGold, catalogCount);
                progress.SelectStage(StageSelectionRules.AfterResult(playedIndex, won, progress.CurrentStageIndex, catalogCount));
                progress.Save();
                total = progress.Data.gold;
            }

            if (stageResult != null)
            {
                stageResult.Raise(new StageResult
                {
                    victory = won,
                    stageNumber = number,
                    goldEarned = runGold,
                    victoryBonus = bonus,
                    hasNextStage = catalog != null && catalog.HasNext(playedIndex),
                    totalGold = total
                });
            }
        }
    }
}
