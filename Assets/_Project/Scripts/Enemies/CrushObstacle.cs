using System;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Obstáculo de concreto: se a tropa não desviar, esmaga uma fração dela (uma única vez).
    /// </summary>
    public sealed class CrushObstacle : MonoBehaviour, IProjectileTarget
    {
        [Tooltip("Dados do obstáculo (fração esmagada).")]
        [SerializeField] private ObstacleDataSO data;

        [Tooltip("Trigger do obstáculo (layer Obstacles). Desligado após o contato.")]
        [SerializeField] private Collider triggerCollider;

        private bool consumed;

        public event Action Crushed;

        public bool IsConsumed => consumed;

        public ObstacleDataSO Data
        {
            get => data;
            set => data = value;
        }

        private void Awake()
        {
            PooledLookup<CrushObstacle>.Add(gameObject, this);
        }

        private void OnDestroy()
        {
            PooledLookup<CrushObstacle>.Remove(gameObject);
        }

        /// <summary>O concreto absorve projéteis sem sofrer dano.</summary>
        public bool BlocksProjectiles => true;

        public void ApplyProjectileDamage(float damage, Vector3 point)
        {
        }

        private void OnEnable()
        {
            ProjectileTargets.Register(triggerCollider, this);
        }

        private void OnDisable()
        {
            ProjectileTargets.Unregister(triggerCollider);
        }

        // Stay (não Enter): o trigger da tropa é só a aproximação; o dano espera o toque real no círculo da formação.
        private void OnTriggerStay(Collider other)
        {
            if (consumed) return;

            SquadManager squad = SquadManager.Instance;
            if (squad == null) return;
            if (triggerCollider != null && !squad.Touches(triggerCollider.bounds)) return;

            Apply(squad);
        }

        public bool Apply(SquadManager squad)
        {
            if (consumed || data == null || squad == null) return false;

            consumed = true;
            if (triggerCollider != null) triggerCollider.enabled = false;

            squad.Crush(data.crushFraction);
            Crushed?.Invoke();
            return true;
        }

        public void ResetObstacle()
        {
            consumed = false;
            if (triggerCollider != null) triggerCollider.enabled = true;
        }
    }
}
