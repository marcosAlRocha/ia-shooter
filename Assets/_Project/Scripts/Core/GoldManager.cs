using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Ouro da partida. Escuta <c>GoldDropped</c> (inimigos e boss mortos por tiro), coleta automaticamente
    /// aplicando o bônus de "Ganhos de Ouro", soma o bônus de vitória e publica <c>GoldChanged</c>.
    /// O ouro da partida é commitado ao save pelo fluxo de fim de fase (Issue 3.6 / Epic 5).
    /// </summary>
    public sealed class GoldManager : MonoBehaviour
    {
        [Header("Dados")]
        [Tooltip("Bônus por nível e bônus de vitória.")]
        [SerializeField] private GoldConfigSO config;

        [Tooltip("Nível de 'Ganhos de Ouro' (goldBonusLevel do save).")]
        [Min(0)] [SerializeField] private int goldBonusLevel;

        [Header("Eventos escutados")]
        [Tooltip("Ouro base dropado por kill (inimigo ou boss).")]
        [SerializeField] private IntEventSO goldDropped;

        [Tooltip("Vitória: paga o bônus de vitória.")]
        [SerializeField] private GameEventSO victory;

        [Tooltip("Início da fase: zera o ouro da partida.")]
        [SerializeField] private GameEventSO stageStarted;

        [Header("Eventos publicados")]
        [Tooltip("Ouro total da partida após cada mudança (HUD).")]
        [SerializeField] private IntEventSO goldChanged;

        private long runGold;
        private bool victoryBonusPaid;

        public static GoldManager Instance { get; private set; }

        /// <summary>Ouro coletado na partida atual (já com o bônus de nível).</summary>
        public int RunGold => (int)System.Math.Min(runGold, int.MaxValue);

        /// <summary>Bônus de vitória pago nesta partida (0 se ainda não venceu).</summary>
        public int LastVictoryBonus { get; private set; }

        public int GoldBonusLevel
        {
            get => goldBonusLevel;
            set => goldBonusLevel = Mathf.Max(0, value);
        }

        public GoldConfigSO Config
        {
            get => config;
            set => config = value;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnEnable()
        {
            if (goldDropped != null) goldDropped.RegisterListener(OnGoldDropped);
            if (victory != null) victory.RegisterListener(OnVictory);
            if (stageStarted != null) stageStarted.RegisterListener(ResetRun);
        }

        private void OnDisable()
        {
            if (goldDropped != null) goldDropped.UnregisterListener(OnGoldDropped);
            if (victory != null) victory.UnregisterListener(OnVictory);
            if (stageStarted != null) stageStarted.UnregisterListener(ResetRun);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Coleta automática de um drop. Retorna o ouro efetivamente ganho (com bônus).</summary>
        public int Collect(int baseAmount)
        {
            float perLevel = config != null ? config.bonusPerLevel : 0f;
            int gained = GoldRules.ApplyBonus(baseAmount, goldBonusLevel, perLevel);
            if (gained <= 0) return 0;

            runGold += gained;
            if (goldChanged != null) goldChanged.Raise(RunGold);
            return gained;
        }

        /// <summary>Zera o ouro da partida (início de fase).</summary>
        public void ResetRun()
        {
            runGold = 0;
            LastVictoryBonus = 0;
            victoryBonusPaid = false;
            if (goldChanged != null) goldChanged.Raise(0);
        }

        private void OnGoldDropped(int amount)
        {
            Collect(amount);
        }

        private void OnVictory()
        {
            ApplyVictoryBonus();
        }

        /// <summary>
        /// Paga o bônus de vitória (uma única vez por partida) e devolve o valor pago. O fluxo de fim de fase
        /// chama isto antes de ler <see cref="RunGold"/>, sem depender da ordem dos listeners de Victory.
        /// </summary>
        public int ApplyVictoryBonus()
        {
            if (victoryBonusPaid || config == null) return LastVictoryBonus;
            victoryBonusPaid = true;

            StageDirector director = StageDirector.Instance;
            StageConfigSO stage = director != null ? director.CurrentStage : null;
            int number = stage != null ? stage.stageNumber : 1;
            float stageGold = stage != null ? stage.goldMultiplier : 1f;

            int baseBonus = GoldRules.VictoryBonus(number, config.victoryBonusBase, config.victoryBonusPerStage);
            LastVictoryBonus = Collect(Mathf.RoundToInt(baseBonus * stageGold));
            return LastVictoryBonus;
        }
    }
}
