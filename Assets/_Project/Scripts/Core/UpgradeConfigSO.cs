using System;
using UnityEngine;

namespace Vanguard
{
    /// <summary>As três melhorias permanentes compradas com ouro no menu. O valor numérico é o índice enviado nos Event Channels.</summary>
    public enum UpgradeType
    {
        StartSquad = 0,
        FirePower = 1
    }

    /// <summary>Uma faixa de preço FIXO: os níveis abaixo de <c>untilLevel</c> (ainda não comprados) custam <c>cost</c> cada.</summary>
    [Serializable]
    public struct CostTier
    {
        [Tooltip("Faixa vale enquanto o nível atual for menor que este valor (nível 0 compra o 1º).")]
        [Min(1)] public int untilLevel;

        [Tooltip("Ouro por nível nesta faixa (preço fixo).")]
        [Min(1)] public int cost;
    }

    /// <summary>
    /// Curva de custo de uma melhoria. Com <see cref="tiers"/> o preço é FIXO por faixa (Economia v2: números que o jogador
    /// entende e que a loja de ouro pode vender); sem faixas vale o custo exponencial <c>custoBase × crescimento^nível</c>.
    /// </summary>
    [Serializable]
    public class UpgradeCurve
    {
        [Tooltip("Custo de comprar o nível 1 (a partir do nível 0).")]
        [Min(1)] public int baseCost = 50;

        [Tooltip("Faixas de preço fixo, em ordem. Depois da última, vale o preço dela. Vazio = usa baseCost × costGrowth^nível.")]
        public CostTier[] tiers;

        [Tooltip("Fator multiplicativo do custo a cada nível (1 = custo constante).")]
        [Min(1f)] public float costGrowth = 1.3f;

        [Tooltip("Nível máximo da melhoria.")]
        [Range(1, SaveData.MAX_LEVEL)] public int maxLevel = 30;
    }

    /// <summary>Balanceamento das melhorias permanentes (custo crescente e efeito por nível). Valores em SO, não no código.</summary>
    [CreateAssetMenu(menuName = "Vanguard/Upgrade Config", fileName = "UpgradeConfig")]
    public class UpgradeConfigSO : ScriptableObject
    {
        [Header("Efeito por nível")]
        [Tooltip("Soldados extras no início de cada fase por nível de 'Tropa Inicial'.")]
        [Min(0)] public int squadPerLevel = 1;

        [Tooltip("Crescimento COMPOSTO do dano por nível de 'Poder de Fogo': 0,04 = x1,04 por nível (x1,37 no nível 8, x1,80 no 15, x3,24 no 30).")]
        [Min(0f)] public float firePowerPerLevel = 0.04f;

        [Header("Custo (ouro)")]
        public UpgradeCurve startSquad = new UpgradeCurve
        {
            baseCost = 75, costGrowth = 1f, maxLevel = 30,
            tiers = new[] { new CostTier { untilLevel = 8, cost = 75 }, new CostTier { untilLevel = 18, cost = 1000 }, new CostTier { untilLevel = 30, cost = 6000 } }
        };

        public UpgradeCurve firePower = new UpgradeCurve
        {
            baseCost = 150, costGrowth = 1f, maxLevel = 30,
            tiers = new[] { new CostTier { untilLevel = 8, cost = 150 }, new CostTier { untilLevel = 15, cost = 1500 }, new CostTier { untilLevel = 30, cost = 9000 } }
        };

        public UpgradeCurve Curve(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.StartSquad: return startSquad;
                default: return firePower;
            }
        }
    }
}
