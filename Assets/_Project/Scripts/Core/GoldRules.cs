using UnityEngine;

namespace Vanguard
{
    /// <summary>Regras puras do ouro: bônus por nível de melhoria e bônus de vitória.</summary>
    public static class GoldRules
    {
        /// <summary>
        /// Aplica o bônus de "Ganhos de Ouro": <c>amount × (1 + nível × bônusPorNível)</c>, arredondado.
        /// O resultado nunca é menor que o valor base (e é 0 para valores não positivos).
        /// </summary>
        public static int ApplyBonus(int amount, int bonusLevel, float bonusPerLevel)
        {
            if (amount <= 0) return 0;

            float multiplier = 1f + Mathf.Max(0, bonusLevel) * Mathf.Max(0f, bonusPerLevel);
            return Mathf.Max(amount, Mathf.RoundToInt(amount * multiplier));
        }

        /// <summary>Bônus base de vitória: cresce linearmente com o número da fase (fase 1 = só o valor base).</summary>
        public static int VictoryBonus(int stageNumber, int baseBonus, int bonusPerStage)
        {
            int stagesAfterFirst = Mathf.Max(0, stageNumber - 1);
            return Mathf.Max(0, baseBonus + bonusPerStage * stagesAfterFirst);
        }
    }
}
