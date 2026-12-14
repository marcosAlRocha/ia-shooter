using UnityEngine;

namespace Vanguard
{
    /// <summary>Parâmetros de um obstáculo estático (concreto) que esmaga parte da tropa.</summary>
    [CreateAssetMenu(menuName = "Vanguard/Obstacle Data", fileName = "ObstacleData")]
    public class ObstacleDataSO : ScriptableObject
    {
        [Tooltip("Fração da tropa esmagada no contato (0..1), arredondada para cima.")]
        [Range(0f, 1f)] public float crushFraction = 0.3f;
    }
}
