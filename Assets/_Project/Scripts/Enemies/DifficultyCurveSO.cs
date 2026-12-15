using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Curvas de dificuldade por número da fase. O eixo X de cada curva vai de 0 (primeira fase)
    /// a 1 (última). Gerar a fase 31 exige só mudar <see cref="stageCount"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Vanguard/Difficulty Curve", fileName = "DifficultyCurve")]
    public class DifficultyCurveSO : ScriptableObject
    {
        [Header("Escopo")]
        [Tooltip("Quantidade de fases geradas.")]
        [Min(1)] public int stageCount = 30;

        [Tooltip("Semente do gerador: mesma semente, mesmas fases.")]
        public int seed = 1337;

        [Tooltip("A cada N fases há uma fase-marco com boss maior (10, 20, 30...).")]
        [Min(1)] public int milestoneEvery = 10;

        [Tooltip("Nas fases-marco a luta contra o boss dura este fator a mais (boss com mais vida).")]
        [Min(1f)] public float milestoneBossFactor = 1.3f;

        [Header("Duração")]
        [Tooltip("Duração da primeira fase (s).")]
        public float firstDuration = 60f;

        [Tooltip("Duração da última fase (s).")]
        public float lastDuration = 90f;

        [Header("Curvas (X: 0 = fase 1, 1 = última fase)")]
        [Tooltip("Multiplicador da vida dos inimigos.")]
        public AnimationCurve enemyHealth = AnimationCurve.Linear(0f, 1f, 1f, 6f);

        [Tooltip("Multiplicador da velocidade dos inimigos.")]
        public AnimationCurve enemySpeed = AnimationCurve.Linear(0f, 1f, 1f, 1.5f);

        [Tooltip("Densidade de eventos (1 = base). Maior = eventos mais frequentes.")]
        public AnimationCurve density = AnimationCurve.Linear(0f, 1f, 1f, 2.2f);

        [Tooltip("Multiplicador de ouro.")]
        public AnimationCurve gold = AnimationCurve.Linear(0f, 1f, 1f, 3f);

        [Tooltip("Escala dos valores dos portões (soma e subtração).")]
        public AnimationCurve gateValue = AnimationCurve.Linear(0f, 1f, 1f, 4f);

        [Header("Balanceamento do boss (derivado da tropa esperada)")]
        [Tooltip("Soldados no início da fase.")]
        [Min(1)] public int startSquad = 10;

        [Tooltip("Dano por segundo de UM soldado com a arma inicial (Rifle: dano x cadência). Deve acompanhar o preset.")]
        [Min(0.1f)] public float soldierDps = 4f;

        [Tooltip("Vida base do boss usada para converter vida alvo em multiplicador. Deve ser igual ao BossDataSO.baseHealth.")]
        [Min(1f)] public float bossReferenceHealth = 500f;

        [Tooltip("Fração da tropa do melhor caso que o jogador realisticamente tem ao chegar no boss (0..1). " +
                 "Quanto menor, mais fácil o boss. O melhor caso soma o melhor portão de cada par, então cresce muito rápido.")]
        public AnimationCurve squadSurvival = DefaultSquadSurvival();

        [Tooltip("Segundos que a tropa esperada leva para derrubar o boss. O boss fica ao alcance (do ponto em que aparece na tela " +
                 "até encostar na tropa) por ~19 s, então mantenha o máximo (com o fator das fases-marco) abaixo disso.")]
        public AnimationCurve bossKillSeconds = AnimationCurve.Linear(0f, 8f, 1f, 11.5f);

        [Header("Horda (corrente de ondas de inimigos, independente dos portões)")]
        [Tooltip("Segundos entre uma onda e a seguinte (menor = mais inimigos).")]
        public AnimationCurve hordeInterval = AnimationCurve.Linear(0f, 2.5f, 1f, 1.8f);

        [Tooltip("Inimigos por fileira de uma onda (no máximo 7 por fileira, que é o que cabe na pista).")]
        public AnimationCurve hordeGroupSize = AnimationCurve.Linear(0f, 5f, 1f, 7f);

        [Tooltip("Fileiras por onda (a parte fracionária vira probabilidade: 1,8 dá 1 ou 2 fileiras).")]
        public AnimationCurve hordeRows = DefaultHordeRows();

        [Tooltip("Versão dos valores de balanceamento deste asset. Se for menor que a do código, o Setup/Stages " +
                 "restaura os padrões novos (ApplyBalanceDefaults). Ajustes manuais valem até a próxima versão.")]
        public int balanceVersion;

        [Header("Ritmo base")]
        [Tooltip("Segundos entre eventos na primeira fase (dividido pela densidade).")]
        [Min(0.2f)] public float baseEventInterval = 2.6f;

        [Tooltip("Velocidade de rolagem base do mundo (m/s).")]
        [Min(0.1f)] public float baseScrollSpeed = 4f;

        /// <summary>Versão atual dos padrões de balanceamento (v2: tropa esperada realista, ~20% do melhor caso na fase 10).</summary>
        public const int CURRENT_BALANCE_VERSION = 5;

        /// <summary>Restaura os padrões de balanceamento do boss (não mexe em semente, duração nem curvas de inimigos).</summary>
        public void ApplyBalanceDefaults()
        {
            startSquad = 10;
            soldierDps = 4f;
            bossReferenceHealth = 500f;
            milestoneBossFactor = 1.3f;
            squadSurvival = DefaultSquadSurvival();
            bossKillSeconds = AnimationCurve.Linear(0f, 8f, 1f, 11.5f);
            hordeInterval = AnimationCurve.Linear(0f, 2.5f, 1f, 1.8f);
            hordeGroupSize = AnimationCurve.Linear(0f, 5f, 1f, 7f);
            hordeRows = DefaultHordeRows();
            balanceVersion = CURRENT_BALANCE_VERSION;
        }

        /// <summary>
        /// Fileiras por onda: 1,6 na fase 1 (a tropa ainda é de 10 soldados), 3,2 por volta da fase 12 (onde o jogador já tem
        /// melhorias: o ritmo pedido no teste em aparelho, ~3x o anterior) e 4,5 na última. Segmentos retos entre as chaves.
        /// </summary>
        private static AnimationCurve DefaultHordeRows()
        {
            return PiecewiseLinear(new Vector2(0f, 1.6f), new Vector2(0.38f, 3.2f), new Vector2(1f, 4.5f));
        }

        /// <summary>Curva de segmentos retos entre os pontos (tangentes iguais à inclinação de cada segmento).</summary>
        public static AnimationCurve PiecewiseLinear(params Vector2[] points)
        {
            Keyframe[] keys = new Keyframe[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                float inSlope = i > 0 ? (points[i].y - points[i - 1].y) / (points[i].x - points[i - 1].x) : 0f;
                float outSlope = i < points.Length - 1 ? (points[i + 1].y - points[i].y) / (points[i + 1].x - points[i].x) : 0f;
                if (i == 0) inSlope = outSlope;
                if (i == points.Length - 1) outSlope = inSlope;
                keys[i] = new Keyframe(points[i].x, points[i].y, inSlope, outSlope);
            }

            return new AnimationCurve(keys);
        }

        // 35% do melhor caso na fase 1, 20% na fase 10 e 10% na 30 (segmentos retos entre as chaves).
        private static AnimationCurve DefaultSquadSurvival()
        {
            float firstSlope = (0.2f - 0.35f) / 0.31f;
            float secondSlope = (0.1f - 0.2f) / 0.69f;
            return new AnimationCurve(
                new Keyframe(0f, 0.35f, 0f, firstSlope),
                new Keyframe(0.31f, 0.2f, firstSlope, secondSlope),
                new Keyframe(1f, 0.1f, secondSlope, 0f));
        }

        /// <summary>Posição normalizada (0..1) da fase na curva.</summary>
        public float Normalize(int stageNumber)
        {
            if (stageCount <= 1) return 0f;
            return Mathf.Clamp01((stageNumber - 1) / (float)(stageCount - 1));
        }

        public bool IsMilestone(int stageNumber)
        {
            return stageNumber % milestoneEvery == 0;
        }
    }
}
