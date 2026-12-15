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
        [Min(1f)] public float milestoneBossFactor = 1.4f;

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

        [Tooltip("Fração da tropa do melhor caso que sobrevive até o boss (0..1).")]
        public AnimationCurve squadSurvival = AnimationCurve.Linear(0f, 0.7f, 1f, 0.45f);

        [Tooltip("Segundos que a tropa esperada leva para derrubar o boss. O boss só fica ao alcance (25 m) por ~31 s, " +
                 "então mantenha o máximo (com o fator das fases-marco) abaixo disso.")]
        public AnimationCurve bossKillSeconds = AnimationCurve.Linear(0f, 8f, 1f, 18f);

        [Header("Ritmo base")]
        [Tooltip("Segundos entre eventos na primeira fase (dividido pela densidade).")]
        [Min(0.2f)] public float baseEventInterval = 2.6f;

        [Tooltip("Velocidade de rolagem base do mundo (m/s).")]
        [Min(0.1f)] public float baseScrollSpeed = 4f;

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
