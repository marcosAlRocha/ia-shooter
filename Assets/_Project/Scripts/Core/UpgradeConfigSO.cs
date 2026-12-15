using System;
using UnityEngine;

namespace Vanguard
{
    /// <summary>As três melhorias permanentes compradas com ouro no menu. O valor numérico é o índice enviado nos Event Channels.</summary>
    public enum UpgradeType
    {
        StartSquad = 0,
        FirePower = 1,
        GoldBonus = 2
    }

    /// <summary>Curva de custo de uma melhoria: <c>custo(nível) = custoBase × crescimento^nível</c>.</summary>
    [Serializable]
    public class UpgradeCurve
    {
        [Tooltip("Custo de comprar o nível 1 (a partir do nível 0).")]
        [Min(1)] public int baseCost = 50;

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

        [Tooltip("Bônus de dano por nível de 'Poder de Fogo' (0,05 = +5% por nível).")]
        [Min(0f)] public float firePowerPerLevel = 0.05f;

        [Header("Custo (ouro)")]
        public UpgradeCurve startSquad = new UpgradeCurve { baseCost = 40, costGrowth = 1.30f, maxLevel = 30 };
        public UpgradeCurve firePower = new UpgradeCurve { baseCost = 60, costGrowth = 1.35f, maxLevel = 30 };
        public UpgradeCurve goldBonus = new UpgradeCurve { baseCost = 50, costGrowth = 1.35f, maxLevel = 30 };

        public UpgradeCurve Curve(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.StartSquad: return startSquad;
                case UpgradeType.FirePower: return firePower;
                default: return goldBonus;
            }
        }
    }
}
