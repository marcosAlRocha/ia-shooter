using System.Collections.Generic;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Projétil do pool. Move-se por Translate e detecta impacto com RaycastNonAlloc entre a posição
    /// anterior e a atual (sem Rigidbody nem Collider). Explosão por OverlapSphereNonAlloc.
    /// Zero alocação por frame.
    /// </summary>
    public sealed class Projectile : MonoBehaviour
    {
        private const int HIT_BUFFER_SIZE = 8;

        // GetComponent é proibido no combate: o SquadShooter resolve o Projectile de um GameObject por aqui.
        private static readonly Dictionary<GameObject, Projectile> BY_OBJECT = new Dictionary<GameObject, Projectile>(512);
        private static readonly RaycastHit[] HITS = new RaycastHit[HIT_BUFFER_SIZE];
        private static int hitMask = -1;

        private Transform cachedTransform;
        private Vector3 direction = Vector3.forward;
        private float speed;
        private float damage;
        private float range;
        private float splashRadius;
        private float traveled;
        private bool active;

        public bool IsActive => active;

        public float TraveledDistance => traveled;

        public Vector3 Direction => direction;

        public float Damage => damage;

        /// <summary>Obtém o Projectile de um GameObject do pool (sem GetComponent).</summary>
        public static bool TryGet(GameObject instance, out Projectile projectile)
        {
            return BY_OBJECT.TryGetValue(instance, out projectile);
        }

        private void Awake()
        {
            cachedTransform = transform;
            BY_OBJECT[gameObject] = this;

            if (hitMask < 0)
            {
                hitMask = LayerMask.GetMask(ProjectLayers.ENEMIES, ProjectLayers.GATES, ProjectLayers.OBSTACLES);
            }
        }

        private void OnDestroy()
        {
            BY_OBJECT.Remove(gameObject);
        }

        private void OnDisable()
        {
            active = false;
        }

        /// <summary>Dispara o projétil. Chamado logo depois de pegar a instância do pool.</summary>
        public void Launch(Vector3 moveDirection, float projectileDamage, float projectileSpeed, float maxRange, float splash)
        {
            direction = moveDirection.normalized;
            damage = projectileDamage;
            speed = projectileSpeed;
            range = maxRange;
            splashRadius = splash;
            traveled = 0f;
            active = true;
            cachedTransform.rotation = Quaternion.LookRotation(direction);
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Passo de simulação. Zero alocação.</summary>
        public void Tick(float deltaTime)
        {
            if (!active) return;

            float step = Mathf.Min(speed * deltaTime, range - traveled);
            Vector3 origin = cachedTransform.position;

            if (step > 0f)
            {
                int count = Physics.RaycastNonAlloc(origin, direction, HITS, step, hitMask, QueryTriggerInteraction.Collide);
                if (count > 0 && ResolveHits(count))
                {
                    Despawn();
                    return;
                }

                cachedTransform.Translate(direction * step, Space.World);
                traveled += step;
            }

            if (traveled >= range) Despawn();
        }

        /// <summary>Processa os impactos do mais próximo ao mais distante. Retorna true se algum bloqueou.</summary>
        private bool ResolveHits(int count)
        {
            SortByDistance(count);

            for (int i = 0; i < count; i++)
            {
                if (!ProjectileTargets.TryGet(HITS[i].collider, out IProjectileTarget target)) continue;
                if (!target.BlocksProjectiles) continue; // atravessa (ex.: portão não evolutivo)

                if (splashRadius > 0f)
                {
                    ExplosionUtility.Detonate(HITS[i].point, splashRadius, damage);
                    Feedback.Explosion(HITS[i].point, splashRadius);
                }
                else
                {
                    target.ApplyProjectileDamage(damage, HITS[i].point);
                    Feedback.Impact(HITS[i].point);
                }

                return true;
            }

            return false;
        }

        // Insertion sort no buffer estático (no máximo 8 elementos, sem alocar).
        private static void SortByDistance(int count)
        {
            for (int i = 1; i < count; i++)
            {
                RaycastHit key = HITS[i];
                int j = i - 1;
                while (j >= 0 && HITS[j].distance > key.distance)
                {
                    HITS[j + 1] = HITS[j];
                    j--;
                }

                HITS[j + 1] = key;
            }
        }

        private void Despawn()
        {
            active = false;
            PoolManager pool = PoolManager.Instance;
            if (pool != null) pool.Release(gameObject);
            else gameObject.SetActive(false);
        }
    }
}
