using UnityEngine;

namespace Vanguard
{
    /// <summary>Balanceamento da economia de ouro. Valores em ScriptableObject, não no código.</summary>
    [CreateAssetMenu(menuName = "Vanguard/Gold Config", fileName = "GoldConfig")]
    public class GoldConfigSO : ScriptableObject
    {
        [Tooltip("Bônus de ouro por nível de 'Ganhos de Ouro' (0,1 = +10% por nível).")]
        [Min(0f)] public float bonusPerLevel = 0.1f;

        [Tooltip("Bônus de vitória na fase 1.")]
        [Min(0)] public int victoryBonusBase = 20;

        [Tooltip("Acréscimo do bônus de vitória a cada fase seguinte.")]
        [Min(0)] public int victoryBonusPerStage = 5;
    }
}
