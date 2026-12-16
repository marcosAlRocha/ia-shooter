using UnityEngine;

namespace Vanguard
{
    /// <summary>Regras puras das melhorias permanentes: custo, compra e efeito de cada nível (sem MonoBehaviour).</summary>
    public static class UpgradeRules
    {
        public const int COUNT = 2;

        public static int GetLevel(SaveData data, UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.StartSquad: return data.startSquadLevel;
                default: return data.firePowerLevel;
            }
        }

        private static void SetLevel(SaveData data, UpgradeType type, int level)
        {
            switch (type)
            {
                case UpgradeType.StartSquad: data.startSquadLevel = level; break;
                default: data.firePowerLevel = level; break;
            }
        }

        /// <summary>Nível máximo efetivo (a curva nunca passa do teto do save).</summary>
        public static int MaxLevel(UpgradeCurve curve)
        {
            return Mathf.Clamp(curve.maxLevel, 1, SaveData.MAX_LEVEL);
        }

        public static bool IsMaxed(UpgradeCurve curve, int level)
        {
            return level >= MaxLevel(curve);
        }

        /// <summary>Custo de subir de <paramref name="level"/> para o próximo nível. Nunca é menor que 1 e satura em int.MaxValue.</summary>
        public static int Cost(UpgradeCurve curve, int level)
        {
            int safeLevel = System.Math.Max(0, level);
            if (curve.tiers != null && curve.tiers.Length > 0)
            {
                for (int i = 0; i < curve.tiers.Length; i++)
                {
                    if (safeLevel < curve.tiers[i].untilLevel) return System.Math.Max(1, curve.tiers[i].cost);
                }

                return System.Math.Max(1, curve.tiers[curve.tiers.Length - 1].cost);
            }

            double cost = System.Math.Max(1, curve.baseCost) * System.Math.Pow(System.Math.Max(1f, curve.costGrowth), System.Math.Max(0, level));
            return (int)System.Math.Min(int.MaxValue, System.Math.Max(1.0, System.Math.Round(cost)));
        }

        public static bool CanBuy(UpgradeCurve curve, int level, int gold)
        {
            return !IsMaxed(curve, level) && gold >= Cost(curve, level);
        }

        /// <summary>Compra um nível: debita o ouro e sobe o nível no save. Retorna false (sem alterar nada) se no máximo ou sem ouro.</summary>
        public static bool TryBuy(SaveData data, UpgradeConfigSO config, UpgradeType type)
        {
            if (data == null || config == null) return false;

            UpgradeCurve curve = config.Curve(type);
            int level = GetLevel(data, type);
            if (!CanBuy(curve, level, data.gold)) return false;

            data.gold -= Cost(curve, level);
            SetLevel(data, type, level + 1);
            return true;
        }

        /// <summary>Soldados extras no início da fase.</summary>
        public static int StartSquadBonus(int level, int perLevel)
        {
            return Mathf.Max(0, level) * Mathf.Max(0, perLevel);
        }

        /// <summary>
        /// Multiplicador de dano do Poder de Fogo, COMPOSTO: <c>(1 + taxa) ^ nível</c> (Issue 6.14: com +5% linear o ganho por
        /// compra caía a +2% nos níveis caros; o composto mantém o ganho por nível). Com a taxa 0,04: x1,37 no nível 8,
        /// x1,80 no 15 e x3,24 no 30.
        /// </summary>
        public static float FirePowerMultiplier(int level, float perLevel)
        {
            return Mathf.Pow(1f + Mathf.Max(0f, perLevel), Mathf.Max(0, level));
        }

        /// <summary>Bônus percentual inteiro do Poder de Fogo (para exibir), por exemplo nível 8 × 0,04 = +37.</summary>
        public static int FirePowerPercent(int level, float perLevel)
        {
            return Mathf.RoundToInt((FirePowerMultiplier(level, perLevel) - 1f) * 100f);
        }
    }
}
