using System.Collections.Generic;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Alvo de projétil/explosão (inimigo, barril, caixote, portão evolutivo, concreto).
    /// </summary>
    public interface IProjectileTarget
    {
        /// <summary>Se verdadeiro, o projétil para neste alvo; se falso, atravessa (ex.: portão não evolutivo).</summary>
        bool BlocksProjectiles { get; }

        /// <summary>Aplica dano. Chamado no máximo uma vez por projétil/explosão.</summary>
        void ApplyProjectileDamage(float damage, Vector3 point);
    }

    /// <summary>
    /// Registro Collider -> alvo. Permite resolver o alvo de um raycast/overlap sem GetComponent
    /// durante o combate (CLAUDE.md §3.5). Alvos se registram em OnEnable e saem em OnDisable.
    /// </summary>
    public static class ProjectileTargets
    {
        private static readonly Dictionary<Collider, IProjectileTarget> TARGETS =
            new Dictionary<Collider, IProjectileTarget>(512);

        public static int Count => TARGETS.Count;

        public static void Register(Collider collider, IProjectileTarget target)
        {
            if (collider != null && target != null) TARGETS[collider] = target;
        }

        public static void Unregister(Collider collider)
        {
            if (collider != null) TARGETS.Remove(collider);
        }

        public static bool TryGet(Collider collider, out IProjectileTarget target)
        {
            return TARGETS.TryGetValue(collider, out target);
        }
    }
}
