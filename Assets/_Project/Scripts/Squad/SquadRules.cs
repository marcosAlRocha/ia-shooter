using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Regras puras da tropa (CLAUDE.md §3.4 e §6): teto de 9999 soldados,
    /// teto visual de 100 modelos e multiplicador de dano acima do teto visual.
    /// </summary>
    public static class SquadRules
    {
        public const int VISUAL_CAP = 100;
        public const int MAX_SQUAD = 9999;

        /// <summary>Limita o contador matemático a 0..9999.</summary>
        public static int ClampCount(int count)
        {
            return Mathf.Clamp(count, 0, MAX_SQUAD);
        }

        /// <summary>Quantos modelos devem existir na cena para esse contador.</summary>
        public static int VisualCount(int activeCount)
        {
            return Mathf.Clamp(activeCount, 0, VISUAL_CAP);
        }

        /// <summary>
        /// Multiplicador do dano base dos disparos: 1 até o teto visual;
        /// acima dele, activeCount / visualCap.
        /// </summary>
        public static float DamageMultiplier(int activeCount)
        {
            if (activeCount <= VISUAL_CAP) return 1f;
            return (float)activeCount / VISUAL_CAP;
        }
    }
}
