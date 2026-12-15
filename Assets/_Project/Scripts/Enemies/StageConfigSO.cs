using System.Collections.Generic;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Configuração de uma fase. Adicionar ou ajustar uma fase é só editar/gerar este asset:
    /// o <see cref="StageDirector"/> apenas interpreta os dados (CLAUDE.md §5.3).
    /// </summary>
    [CreateAssetMenu(menuName = "Vanguard/Stage Config", fileName = "Stage")]
    public class StageConfigSO : ScriptableObject
    {
        [Header("Identificação")]
        [Min(1)] public int stageNumber = 1;

        [Tooltip("Fase-marco (10, 20, 30): boss maior.")]
        public bool isMilestone;

        [Tooltip("Marque para o gerador (Vanguard/Stages/Generate) NÃO sobrescrever esta fase.")]
        public bool manualOverride;

        [Header("Tempo")]
        [Tooltip("Duração alvo da fase em segundos (60 a 90), incluindo a luta contra o boss.")]
        public float duration = 90f;

        [Tooltip("Início do Ato 2 (velocidade +20%, portões evolutivos, obstáculos e barris), em segundos.")]
        public float act2Start = 25f;

        [Tooltip("Início do Ato 3 (portão multiplicador final e boss), em segundos.")]
        public float act3Start = 65f;

        [Header("Velocidade")]
        [Tooltip("Velocidade de rolagem do mundo no Ato 1 (m/s).")]
        [Min(0.1f)] public float baseScrollSpeed = 4f;

        [Tooltip("Multiplicador da rolagem nos Atos 2 e 3.")]
        [Min(0.1f)] public float act2SpeedMultiplier = 1.2f;

        [Header("Multiplicadores de dificuldade")]
        [Min(0.1f)] public float enemyHealthMultiplier = 1f;
        [Min(0.1f)] public float enemySpeedMultiplier = 1f;
        [Min(0.1f)] public float goldMultiplier = 1f;

        [Tooltip("Multiplicador da vida base do boss (BossDataSO.baseHealth).")]
        [Min(0.1f)] public float bossHealthMultiplier = 1f;

        [Tooltip("Modelo do boss: 0 = Brute, 1 = Tank, 2 = Colossus (fases-marco).")]
        [Range(0, 2)] public int bossVariant;

        [Header("Eventos (ordenados por tempo)")]
        public List<StageEvent> events = new List<StageEvent>();

        /// <summary>Instante em que o boss aparece (último evento Boss), ou -1 se não houver.</summary>
        public float BossTime
        {
            get
            {
                for (int i = events.Count - 1; i >= 0; i--)
                {
                    if (events[i].type == StageEventType.Boss) return events[i].time;
                }

                return -1f;
            }
        }

        /// <summary>Ordena os eventos por tempo (estável). Chamar ao editar/gerar a lista.</summary>
        public void SortEvents()
        {
            // Inserção estável: a lista é curta (dezenas de itens) e preserva a ordem de empates.
            for (int i = 1; i < events.Count; i++)
            {
                StageEvent key = events[i];
                int j = i - 1;
                while (j >= 0 && events[j].time > key.time)
                {
                    events[j + 1] = events[j];
                    j--;
                }

                events[j + 1] = key;
            }
        }

        private void OnValidate()
        {
            SortEvents();
        }
    }
}
