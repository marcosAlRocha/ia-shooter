using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Lógica da tela inicial: recebe da interface, por Event Channels, os pedidos de trocar a fase selecionada
    /// e de comprar melhorias, e publica o <see cref="MenuState"/> que a tela mostra. A interface nunca
    /// referencia este objeto (CLAUDE.md §4.A).
    /// </summary>
    public sealed class MenuFlowController : MonoBehaviour
    {
        [Tooltip("Catálogo de fases (total exibido e limite da seleção).")]
        [SerializeField] private StageCatalogSO catalog;

        [Tooltip("Custos e efeitos das melhorias.")]
        [SerializeField] private UpgradeConfigSO upgrades;

        [Header("Eventos escutados")]
        [Tooltip("Comando: andar na seleção de fase (-1 anterior, +1 próxima).")]
        [SerializeField] private IntEventSO requestStageStep;

        [Tooltip("Comando: comprar um nível da melhoria (valor = UpgradeType).")]
        [SerializeField] private IntEventSO requestBuyUpgrade;

        [Tooltip("Comando: ligar ou desligar uma opção (valor = SettingType).")]
        [SerializeField] private IntEventSO requestToggleSetting;

        [Tooltip("Comando: zerar ouro, tropa, poder de fogo e fase (botão de teste).")]
        [SerializeField] private GameEventSO requestResetStats;

        [Tooltip("Fase selecionada mudou (início, recomeço, volta ao menu): atualiza a tela.")]
        [SerializeField] private IntEventSO stageNumberChanged;

        [Header("Eventos publicados")]
        [SerializeField] private MenuStateEventSO menuStateChanged;

        private void OnEnable()
        {
            if (requestStageStep != null) requestStageStep.RegisterListener(OnStageStep);
            if (requestBuyUpgrade != null) requestBuyUpgrade.RegisterListener(OnBuyUpgrade);
            if (requestToggleSetting != null) requestToggleSetting.RegisterListener(OnToggleSetting);
            if (requestResetStats != null) requestResetStats.RegisterListener(OnResetStats);
            if (stageNumberChanged != null) stageNumberChanged.RegisterListener(OnStageNumber);
        }

        private void OnDisable()
        {
            if (requestStageStep != null) requestStageStep.UnregisterListener(OnStageStep);
            if (requestBuyUpgrade != null) requestBuyUpgrade.UnregisterListener(OnBuyUpgrade);
            if (requestToggleSetting != null) requestToggleSetting.UnregisterListener(OnToggleSetting);
            if (requestResetStats != null) requestResetStats.UnregisterListener(OnResetStats);
            if (stageNumberChanged != null) stageNumberChanged.UnregisterListener(OnStageNumber);
        }

        private void Start()
        {
            Publish();
        }

        private void OnStageStep(int delta)
        {
            if (!InMenu()) return;

            PlayerProgress progress = PlayerProgress.Instance;
            if (progress == null) return;

            progress.StepSelectedStage(delta);

            // Atualiza o número da fase (HUD e menu); o retorno deste evento republica o estado.
            if (stageNumberChanged != null) stageNumberChanged.Raise(progress.SelectedStageIndex + 1);
            else Publish();
        }

        private void OnBuyUpgrade(int type)
        {
            if (!InMenu()) return;
            if (type < 0 || type >= UpgradeRules.COUNT) return;

            PlayerProgress progress = PlayerProgress.Instance;
            if (progress == null) return;

            progress.TryBuyUpgrade((UpgradeType)type);
            Publish();
        }

        private void OnToggleSetting(int type)
        {
            if (!InMenu()) return;
            if (type < 0 || type >= GameSettings.COUNT) return;

            PlayerProgress progress = PlayerProgress.Instance;
            if (progress == null) return;

            progress.ToggleSetting((SettingType)type);
            Publish();
        }

        private void OnResetStats()
        {
            if (!InMenu()) return;

            PlayerProgress progress = PlayerProgress.Instance;
            if (progress == null) return;

            progress.ResetStats();

            // Atualiza o número da fase; o retorno deste evento republica o estado.
            if (stageNumberChanged != null) stageNumberChanged.Raise(1);
            else Publish();
        }

        private void OnStageNumber(int number)
        {
            Publish();
        }

        private static bool InMenu()
        {
            GameManager manager = GameManager.Instance;
            return manager == null || manager.State == GameState.Menu;
        }

        /// <summary>Monta o estado atual da tela inicial e o publica.</summary>
        public void Publish()
        {
            if (menuStateChanged == null) return;

            PlayerProgress progress = PlayerProgress.Instance;
            if (progress == null) return;

            // Tamanho base da tropa (sem a melhoria) e bônus de ouro por nível vêm dos dados do jogo.
            SquadManager squad = SquadManager.Instance;
            int squadBase = squad != null ? squad.StartCount - squad.StartBonus : 0;
            GoldManager gold = GoldManager.Instance;
            float goldPerLevel = gold != null && gold.Config != null ? gold.Config.bonusPerLevel : 0f;

            menuStateChanged.Raise(Build(progress.Data, progress.SelectedStageIndex, catalog != null ? catalog.Count : 1,
                upgrades, squadBase, goldPerLevel));
        }

        /// <summary>Estado da tela inicial a partir do save (puro, para testes).</summary>
        public static MenuState Build(SaveData data, int selectedIndex, int stageCount, UpgradeConfigSO config,
            int squadBase, float goldBonusPerLevel)
        {
            MenuState state = new MenuState
            {
                selectedStage = selectedIndex + 1,
                unlockedStage = data.currentStage + 1,
                stageCount = Mathf.Max(1, stageCount),
                gold = data.gold,
                sfxOn = GameSettings.IsOn(data, SettingType.Sfx),
                musicOn = GameSettings.IsOn(data, SettingType.Music),
                vibrationOn = GameSettings.IsOn(data, SettingType.Vibration)
            };

            if (config == null) return state;

            state.startSquad = Info(data, config, UpgradeType.StartSquad,
                squadBase + UpgradeRules.StartSquadBonus(data.startSquadLevel, config.squadPerLevel));
            state.firePower = Info(data, config, UpgradeType.FirePower,
                UpgradeRules.Percent(data.firePowerLevel, config.firePowerPerLevel));
            state.goldBonus = Info(data, config, UpgradeType.GoldBonus,
                UpgradeRules.Percent(data.goldBonusLevel, goldBonusPerLevel));
            return state;
        }

        private static UpgradeInfo Info(SaveData data, UpgradeConfigSO config, UpgradeType type, int effect)
        {
            UpgradeCurve curve = config.Curve(type);
            int level = UpgradeRules.GetLevel(data, type);
            bool maxed = UpgradeRules.IsMaxed(curve, level);
            return new UpgradeInfo
            {
                level = level,
                maxed = maxed,
                cost = maxed ? 0 : UpgradeRules.Cost(curve, level),
                affordable = UpgradeRules.CanBuy(curve, level, data.gold),
                effect = effect
            };
        }
    }
}
