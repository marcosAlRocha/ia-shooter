using UnityEngine;

namespace Vanguard
{
    /// <summary>Parâmetros de um tipo de inimigo. Valores de balanceamento ficam aqui, não no código.</summary>
    [CreateAssetMenu(menuName = "Vanguard/Enemy Data", fileName = "EnemyData")]
    public class EnemyDataSO : ScriptableObject
    {
        [Tooltip("Soldados perdidos quando o inimigo encosta na tropa.")]
        [Min(0)] public int contactDamage = 3;

        [Tooltip("Vida do inimigo (usada pelo combate, Epic 3).")]
        [Min(1f)] public float maxHealth = 10f;

        [Tooltip("Velocidade de avanço em direção à tropa (m/s).")]
        [Min(0f)] public float moveSpeed = 2f;
    }
}
