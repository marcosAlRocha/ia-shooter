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

        private SaveSystem saveSystem;

        public static PlayerProgress Instance { get; private set; }

        public SaveData Data { get; private set; } = SaveData.CreateNew();

        /// <summary>Índice da fase a jogar (0 = fase 1).</summary>
        public int CurrentStageIndex => Data.currentStage;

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
            return Save();
        }

        /// <summary>Aplica ao jogo os níveis de melhoria guardados no save.</summary>
        public void ApplyUpgrades()
        {
            GoldManager gold = GoldManager.Instance;
            if (gold != null) gold.GoldBonusLevel = Data.goldBonusLevel;
        }
    }
}
