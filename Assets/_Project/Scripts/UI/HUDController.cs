using TMPro;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// HUD de partida: número da fase, ouro da partida e barra de progresso até o boss (que vira a vida do boss durante a
    /// luta). Só escuta Event Channels; nunca referencia scripts de gameplay (CLAUDE.md §4.A). As barras são
    /// <see cref="RectTransform"/>s cuja âncora direita é o valor (sem sprite), e o texto usa <c>SetText</c> com formato
    /// (sem alocar string).
    /// </summary>
    public sealed class HUDController : MonoBehaviour
    {
        [Header("Elementos")]
        [Tooltip("Raiz do HUD (escondida no menu e nas telas de resultado).")]
        [SerializeField] private GameObject hudRoot;

        [SerializeField] private TMP_Text stageLabel;
        [SerializeField] private TMP_Text goldLabel;

        [Tooltip("Retângulo que cresce da esquerda até o boss.")]
        [SerializeField] private RectTransform progressFill;

        [Tooltip("Barra de progresso inteira (some quando o boss aparece).")]
        [SerializeField] private GameObject progressBar;

        [Tooltip("Retângulo da vida do boss.")]
        [SerializeField] private RectTransform bossFill;

        [Tooltip("Barra de vida do boss inteira (só aparece na luta).")]
        [SerializeField] private GameObject bossBar;

        [Header("Eventos escutados")]
        [SerializeField] private IntEventSO gameStateChanged;
        [SerializeField] private IntEventSO stageNumberChanged;
        [SerializeField] private IntEventSO goldChanged;
        [SerializeField] private FloatEventSO stageProgress;
        [SerializeField] private FloatEventSO bossHealthChanged;

        [Header("Ouro")]
        [Tooltip("Escala extra do contador de ouro quando ele sobe (volta a 1 sozinha).")]
        [SerializeField] private float goldPunch = 0.25f;

        [SerializeField] private float punchRecovery = 5f;

        private float progressTarget;
        private float progressShown;
        private float bossTarget = 1f;
        private float bossShown = 1f;
        private float punch;
        private int lastGold;
        private Transform goldTransform;

        /// <summary>Preenchimento mostrado agora (0..1), para os testes.</summary>
        public float ProgressShown => progressShown;

        public float ProgressTarget => progressTarget;
        public float BossShown => bossShown;
        public float BossTarget => bossTarget;
        public int GoldShown => lastGold;
        public bool IsVisible => hudRoot != null && hudRoot.activeSelf;

        private void Awake()
        {
            if (goldLabel != null) goldTransform = goldLabel.transform;
        }

        private void OnEnable()
        {
            if (gameStateChanged != null) gameStateChanged.RegisterListener(OnStateChanged);
            if (stageNumberChanged != null) stageNumberChanged.RegisterListener(OnStageNumber);
            if (goldChanged != null) goldChanged.RegisterListener(OnGoldChanged);
            if (stageProgress != null) stageProgress.RegisterListener(OnProgress);
            if (bossHealthChanged != null) bossHealthChanged.RegisterListener(OnBossHealth);
            ResetBars();
            SetVisible(false, false);
        }

        private void OnDisable()
        {
            if (gameStateChanged != null) gameStateChanged.UnregisterListener(OnStateChanged);
            if (stageNumberChanged != null) stageNumberChanged.UnregisterListener(OnStageNumber);
            if (goldChanged != null) goldChanged.UnregisterListener(OnGoldChanged);
            if (stageProgress != null) stageProgress.UnregisterListener(OnProgress);
            if (bossHealthChanged != null) bossHealthChanged.UnregisterListener(OnBossHealth);
        }

        private void Update()
        {
            Tick(Time.unscaledDeltaTime);
        }

        /// <summary>Avança as animações do HUD (barras e pulso do ouro). Público para os testes.</summary>
        public void Tick(float deltaTime)
        {
            if (!IsVisible) return;

            if (progressShown != progressTarget)
            {
                progressShown = HudRules.Smooth(progressShown, progressTarget, deltaTime);
                SetFill(progressFill, progressShown);
            }

            if (bossShown != bossTarget)
            {
                bossShown = HudRules.Smooth(bossShown, bossTarget, deltaTime);
                SetFill(bossFill, bossShown);
            }

            if (punch > 0f)
            {
                punch = Mathf.Max(0f, punch - punchRecovery * deltaTime * goldPunch);
                if (goldTransform != null) goldTransform.localScale = Vector3.one * (1f + punch);
            }
        }

        private void ResetBars()
        {
            progressTarget = progressShown = 0f;
            bossTarget = bossShown = 1f;
            SetFill(progressFill, 0f);
            SetFill(bossFill, 1f);
        }

        private static void SetFill(RectTransform fill, float value)
        {
            if (fill == null) return;

            Vector2 max = fill.anchorMax;
            max.x = HudRules.ClampFill(value);
            fill.anchorMax = max;
        }

        private void SetVisible(bool visible, bool bossFight)
        {
            if (hudRoot != null) hudRoot.SetActive(visible);
            if (progressBar != null) progressBar.SetActive(visible && !bossFight);
            if (bossBar != null) bossBar.SetActive(visible && bossFight);
        }

        private void OnStateChanged(int stateValue)
        {
            GameState state = (GameState)stateValue;
            bool visible = HudRules.IsVisible(state);
            bool bossFight = HudRules.ShowsBossBar(state);

            // Fase nova (menu -> jogando): barras zeradas e sem salto visível.
            if (state == GameState.Menu || state == GameState.Playing && progressTarget >= 1f) ResetBars();
            if (bossFight)
            {
                bossTarget = bossShown = 1f;
                SetFill(bossFill, 1f);
            }

            SetVisible(visible, bossFight);
        }

        private void OnStageNumber(int number)
        {
            if (stageLabel != null) stageLabel.SetText("FASE {0}", number);
        }

        private void OnGoldChanged(int value)
        {
            if (goldLabel != null) goldLabel.SetText("{0}", value);
            if (value > lastGold) punch = 1f;
            lastGold = value;
        }

        private void OnProgress(float value)
        {
            progressTarget = HudRules.ClampFill(value);
            if (progressTarget < progressShown)
            {
                // Fase nova: não anima de volta.
                progressShown = progressTarget;
                SetFill(progressFill, progressShown);
            }
        }

        private void OnBossHealth(float fraction)
        {
            bossTarget = HudRules.ClampFill(fraction);
        }
    }
}
