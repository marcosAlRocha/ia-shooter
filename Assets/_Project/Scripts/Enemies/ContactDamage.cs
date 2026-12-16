using System;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Inimigo que, ao encostar na tropa, tira <see cref="EnemyDataSO.contactDamage"/> soldados.
    /// Dispara uma única vez por vida; <see cref="ResetContact"/> reaproveita a instância no pool.
    /// </summary>
    public sealed class ContactDamage : MonoBehaviour
    {
        [Tooltip("Dados do inimigo (dano de contato).")]
        [SerializeField] private EnemyDataSO data;

        [Tooltip("Trigger do inimigo (layer Enemies). Desligado após o contato.")]
        [SerializeField] private Collider triggerCollider;

        private bool consumed;

        /// <summary>Disparado depois que o dano é aplicado (o dono do inimigo se devolve ao pool).</summary>
        public event Action Contacted;

        public bool IsConsumed => consumed;

        public EnemyDataSO Data
        {
            get => data;
            set => data = value;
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

            squad.TakeDamage(data.contactDamage);
            Contacted?.Invoke();
            return true;
        }

        public void ResetContact()
        {
            consumed = false;
            if (triggerCollider != null) triggerCollider.enabled = true;
        }
    }
}
