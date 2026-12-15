using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Progresso do jogador em memória, carregado do save.json no Awake e gravado ao fim de cada fase.
    /// As melhorias permanentes (Epic 5.2) também entram por aqui.
    /// </summary>
    public sealed class PlayerProgress : MonoBehaviour
    {
        [Tooltip("Catálogo de fases, para limitar currentStage ao tamanho real.")]
        [SerializeField] private StageCatalogSO catalog;

        [Tooltip("Custos e efeitos das melhorias permanentes.")]
        [SerializeField] private UpgradeConfigSO upgrades;

        private SaveSystem saveSystem;
        private int selectedStageIndex;

        public static PlayerProgress Instance { get; private set; }

        public SaveData Data { get; private set; } = SaveData.CreateNew();

        /// <summary>Índice da maior fase liberada (0 = fase 1).</summary>
        public int CurrentStageIndex => Data.currentStage;

        /// <summary>Índice da fase escolhida no menu para jogar (sempre entre a fase 1 e a liberada).</summary>
        public int SelectedStageIndex => selectedStageIndex;

        public UpgradeConfigSO Upgrades
        {
            get => upgrades;
            set => upgrades = value;
        }

        private void Awake()
        {
            Instance = this;
            UseSaveSystem(SaveSystem.CreateDefault());
        }

        private void Start()
        {
            ApplyUpgrades();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Troca o armazenamento (testes) e recarrega o progresso dele.</summary>
        public void UseSaveSystem(SaveSystem system)
        {
            saveSystem = system;
            Data = saveSystem.Load();
            if (catalog != null && catalog.Count > 0) Data.currentStage = Mathf.Min(Data.currentStage, catalog.Count - 1);
            selectedStageIndex = Data.currentStage;
            ApplyUpgrades();
        }

        public bool Save()
        {
            return saveSystem.Save(Data);
        }

        /// <summary>Recomeça pela fase 1 (ouro e melhorias permanentes ficam) e grava.</summary>
        public bool RestartFromFirstStage()
        {
            Data.ResetStageProgress();
            selectedStageIndex = 0;
            return Save();
        }

        /// <summary>Escolhe a fase a jogar, limitada à fase liberada.</summary>
        public void SelectStage(int index)
        {
            selectedStageIndex = StageSelectionRules.Step(index, 0, Data.currentStage);
        }

        /// <summary>Anda <paramref name="delta"/> fases na seleção do menu (nunca passa da fase liberada).</summary>
        public void StepSelectedStage(int delta)
        {
            selectedStageIndex = StageSelectionRules.Step(selectedStageIndex, delta, Data.currentStage);
        }

        /// <summary>Compra um nível da melhoria (debita o ouro), aplica ao jogo e grava. Retorna false se não deu.</summary>
        public bool TryBuyUpgrade(UpgradeType type)
        {
            if (!UpgradeRules.TryBuy(Data, upgrades, type)) return false;

            ApplyUpgrades();
            Save();
            return true;
        }

        /// <summary>Aplica ao jogo os níveis de melhoria guardados no save.</summary>
        public void ApplyUpgrades()
        {
            GoldManager gold = GoldManager.Instance;
            if (gold != null) gold.GoldBonusLevel = Data.goldBonusLevel;
            if (upgrades == null) return;

            SquadManager squad = SquadManager.Instance;
            if (squad != null) squad.StartBonus = UpgradeRules.StartSquadBonus(Data.startSquadLevel, upgrades.squadPerLevel);

            SquadShooter shooter = SquadShooter.Instance;
            if (shooter != null) shooter.FirePowerMultiplier = UpgradeRules.FirePowerMultiplier(Data.firePowerLevel, upgrades.firePowerPerLevel);
        }
    }
}
