using System;
using UnityEngine;

namespace Vanguard
{
    public enum StageEventType
    {
        /// <summary>Par de portões lado a lado (esquerdo e direito).</summary>
        GatePair = 0,

        /// <summary>Grupo de inimigos comuns.</summary>
        Enemy = 1,

        /// <summary>Grupo de inimigos blindados.</summary>
        ArmoredEnemy = 2,

        /// <summary>Barril explosivo.</summary>
        Barrel = 3,

        /// <summary>Obstáculo de concreto.</summary>
        Concrete = 4,

        /// <summary>Caixote de arma.</summary>
        WeaponCrate = 5,

        /// <summary>Boss. Deve ser o último evento da fase.</summary>
        Boss = 6
    }

    /// <summary>Parâmetros de um dos portões de um par.</summary>
    [Serializable]
    public struct GateSpec
    {
        [Tooltip("Operação do portão.")]
        public GateOperation operation;

        [Tooltip("Operando. Em Add pode ser negativo (portão vermelho).")]
        public int value;

        [Tooltip("Portão evolutivo: cada tiro soma stepPerHit ao valor.")]
        public bool evolvable;

        [Tooltip("Incremento por tiro no modo evolutivo.")]
        public int stepPerHit;
    }

    /// <summary>
    /// Evento de uma fase. <see cref="time"/> é o instante, em segundos desde o início da fase,
    /// em que o item aparece na linha de spawn (Z = <see cref="StageDirector.SPAWN_Z"/>).
    /// </summary>
    [Serializable]
    public struct StageEvent
    {
        [Tooltip("Segundos desde o início da fase em que o item aparece na linha de spawn.")]
        public float time;

        public StageEventType type;

        [Tooltip("Posição X central (-4,5..+4,5). Ignorado em GatePair e Boss (ocupam a pista).")]
        public float laneX;

        [Tooltip("Quantidade de inimigos do grupo (Enemy/ArmoredEnemy).")]
        [Min(1)] public int count;

        [Tooltip("Distância em X entre inimigos do grupo.")]
        public float spacing;

        [Tooltip("Portão da esquerda (GatePair).")]
        public GateSpec left;

        [Tooltip("Portão da direita (GatePair).")]
        public GateSpec right;

        [Tooltip("Arma concedida (WeaponCrate).")]
        public WeaponDataSO weapon;
    }
}
