using System;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Obstáculo de concreto: se a tropa não desviar, esmaga uma fração dela (uma única vez).
    /// </summary>
    public sealed class CrushObstacle : MonoBehaviour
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

        private void OnTriggerEnter(Collider other)
        {
            Apply(SquadManager.Instance);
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
