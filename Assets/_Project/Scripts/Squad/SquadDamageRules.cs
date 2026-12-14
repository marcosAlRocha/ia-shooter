using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Regras puras de perda de soldados (Issue 2.3). Todas devolvem a perda efetiva,
    /// nunca maior que o contador atual (piso em 0).
    /// </summary>
    public static class SquadDamageRules
    {
        private const float CEIL_TOLERANCE = 1e-3f;

        /// <summary>Contato com inimigo: perde até <paramref name="damage"/> soldados.</summary>
        public static int ContactLoss(int activeCount, int damage)
        {
            if (activeCount <= 0 || damage <= 0) return 0;
            return Mathf.Min(damage, activeCount);
        }

        /// <summary>
        /// Obstáculo de concreto: esmaga uma fração da tropa, arredondada para cima
        /// (qualquer fração &gt; 0 mata pelo menos 1 soldado). A fração é limitada a 0..1.
        /// </summary>
        public static int CrushLoss(int activeCount, float fraction)
        {
            if (activeCount <= 0 || fraction <= 0f) return 0;

            // A tolerância evita que erro de ponto flutuante (100 * 0.3f = 30.000002) arredonde para cima
            // um valor que é exatamente inteiro.
            float clamped = Mathf.Clamp01(fraction);
            int loss = Mathf.CeilToInt(activeCount * clamped - CEIL_TOLERANCE);
            return Mathf.Clamp(loss, 1, activeCount);
        }
    }
}
