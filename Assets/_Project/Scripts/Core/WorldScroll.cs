using System.Collections.Generic;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Velocidade de rolagem do mundo (treadmill): tudo na pista vem em direção à tropa a esta
    /// velocidade (m/s) ao longo de -Z. O StageDirector controla o valor (Ato 2 = +20%).
    /// </summary>
    public static class WorldScroll
    {
        /// <summary>Velocidade atual em m/s. 0 = mundo parado.</summary>
        public static float Speed { get; set; }

        /// <summary>Z abaixo do qual itens da pista já passaram da tropa e voltam ao pool.</summary>
        public const float DESPAWN_Z = -8f;
    }

    /// <summary>
    /// Mapa GameObject -> componente para objetos do pool. Permite obter o componente de uma instância
    /// sem GetComponent durante o combate (CLAUDE.md §3.5). O componente se registra no Awake.
    /// </summary>
    public static class PooledLookup<T> where T : Component
    {
        private static readonly Dictionary<GameObject, T> MAP = new Dictionary<GameObject, T>(256);

        public static void Add(GameObject owner, T component)
        {
            MAP[owner] = component;
        }

        public static void Remove(GameObject owner)
        {
            MAP.Remove(owner);
        }

        public static bool TryGet(GameObject owner, out T component)
        {
            return MAP.TryGetValue(owner, out component);
        }
    }
}
