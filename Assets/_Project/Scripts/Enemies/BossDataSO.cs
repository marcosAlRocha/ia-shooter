using UnityEngine;

namespace Vanguard
{
    /// <summary>Parâmetros do boss. A vida final é escalada pelo StageConfigSO da fase.</summary>
    [CreateAssetMenu(menuName = "Vanguard/Boss Data", fileName = "BossData")]
    public class BossDataSO : ScriptableObject
    {
        [Tooltip("Nome exibido (HUD).")]
        public string displayName = "Boss";

        [Tooltip("Vida base antes do multiplicador da fase.")]
        [Min(1f)] public float baseHealth = 500f;

        [Tooltip("Velocidade de avanço em direção à tropa (m/s), somada à rolagem do mundo.")]
        [Min(0f)] public float approachSpeed = DEFAULT_APPROACH_SPEED;

        /// <summary>
        /// Velocidade padrão de avanço (m/s). O boss nasce logo acima do que aparece na tela, então aparece já na entrada;
        /// a 1,0 m/s ele leva ~19 s da zona de tiro até a tropa. (Antes 0,8 m/s, com o boss nascendo fora da tela.)
        /// </summary>
        public const float DEFAULT_APPROACH_SPEED = 1.0f;
        public const float PREVIOUS_APPROACH_SPEED = 0.8f;

        [Tooltip("Ouro pago ao derrotar o boss, antes do multiplicador da fase.")]
        [Min(0)] public int goldReward = 50;
    }
}
