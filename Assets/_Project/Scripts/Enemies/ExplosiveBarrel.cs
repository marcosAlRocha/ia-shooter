using System;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Barril explosivo (layer Obstacles + tag Barrel). Explode ao zerar a vida por tiros, por explosão
    /// vizinha (reação em cadeia) ou por contato com a tropa. Usa <see cref="ExplosionUtility"/>
    /// (OverlapSphereNonAlloc). Explode uma única vez e volta ao pool.
    /// </summary>
    public sealed class ExplosiveBarrel : MonoBehaviour, IProjectileTarget
    {
        [Tooltip("Vida, raio e dano da explosão.")]
        [SerializeField] private BarrelDataSO data;

        [Tooltip("Trigger do barril (layer Obstacles).")]
        [SerializeField] private Collider triggerCollider;

        [Tooltip("Flash branco ao levar tiro. Opcional.")]
        [SerializeField] private HitFlash hitFlash;

        private Transform cachedTransform;
        private float health;
        private bool exploded;

        /// <summary>Disparado após a explosão (efeitos visuais/sonoros ouvem aqui).</summary>
        public event Action<ExplosiveBarrel> Exploded;

        public bool HasExploded => exploded;

        public float Health => health;

        public BarrelDataSO Data
        {
            get => data;
            set => data = value;
        }

        public bool BlocksProjectiles => !exploded;

        private void Awake()
        {
            PooledLookup<ExplosiveBarrel>.Add(gameObject, this);
            cachedTransform = transform;
            ResetBarrel();
        }

        private void OnDestroy()
        {
            PooledLookup<ExplosiveBarrel>.Remove(gameObject);
        }

        private void OnEnable()
        {
            ProjectileTargets.Register(triggerCollider, this);
        }

        private void OnDisable()
        {
            ProjectileTargets.Unregister(triggerCollider);
        }

        /// <summary>Restaura vida e collider para reaproveitar a instância do pool.</summary>
        public void ResetBarrel()
        {
            exploded = false;
            health = data != null ? data.health : 1f;
            if (triggerCollider != null) triggerCollider.enabled = true;
        }

        public void ApplyProjectileDamage(float damage, Vector3 point)
        {
            if (exploded || damage <= 0f) return;

            health -= damage;
            if (health <= 0f) Explode();
            else if (hitFlash != null) hitFlash.Flash();
        }

        // Stay (não Enter): o trigger da tropa é só a aproximação; o barril espera o toque real no círculo da formação.
        private void OnTriggerStay(Collider other)
        {
            // A matriz de colisão só deixa a layer Squad chegar aqui.
            if (exploded) return;

            SquadManager squad = SquadManager.Instance;
            if (squad != null && triggerCollider != null && !squad.Touches(triggerCollider.bounds)) return;

            Explode(true);
        }

        private void Explode(bool byContact = false)
        {
            // Marca antes de detonar: a própria explosão (e a de vizinhos) não pode reentrar neste barril.
            exploded = true;
            if (triggerCollider != null) triggerCollider.enabled = false;

            Vector3 center = cachedTransform.position;
            ExplosionUtility.Detonate(center, data.explosionRadius, data.explosionDamage);
            Feedback.Explosion(center + new Vector3(0f, 0.6f, 0f), data.explosionRadius);
            HurtSquadIfInRange(center, byContact);

            Exploded?.Invoke(this);

            PoolManager pool = PoolManager.Instance;
            if (pool != null) pool.Release(gameObject);
            else gameObject.SetActive(false);
        }

        private void HurtSquadIfInRange(Vector3 center, bool byContact)
        {
            SquadManager squad = SquadManager.Instance;
            if (squad == null) return;

            float radius = data.explosionRadius;
            if (byContact || (squad.transform.position - center).sqrMagnitude <= radius * radius)
            {
                squad.TakeDamage(data.squadDamage);
            }
        }
    }
}
