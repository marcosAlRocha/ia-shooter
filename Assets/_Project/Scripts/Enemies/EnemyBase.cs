using System;
using TMPro;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Inimigo do pool: vida, movimento linear em -Z (velocidade própria + rolagem do mundo) e retorno
    /// ao pool ao morrer, ao tocar a tropa ou ao passar dela. Nunca usa Instantiate/Destroy.
    /// O tipo (comum, blindado) é só um <see cref="EnemyDataSO"/> diferente no prefab.
    /// </summary>
    public sealed class EnemyBase : MonoBehaviour, IProjectileTarget
    {
        [Header("Dados")]
        [Tooltip("Vida, velocidade, dano de contato e ouro deste tipo de inimigo.")]
        [SerializeField] private EnemyDataSO data;

        [Header("Componentes")]
        [Tooltip("Dano de contato com a tropa (mesmo objeto).")]
        [SerializeField] private ContactDamage contact;

        [Tooltip("Trigger do inimigo (layer Enemies).")]
        [SerializeField] private Collider triggerCollider;

        [Tooltip("Texto com a vida restante (TextMeshPro 3D). Opcional.")]
        [SerializeField] private TMP_Text healthLabel;

        [Header("Eventos publicados")]
        [Tooltip("Ouro dropado quando o inimigo morre por tiro. Opcional.")]
        [SerializeField] private IntEventSO goldDropped;

        private Transform cachedTransform;
        private float health;
        private float speedMultiplier = 1f;
        private float goldMultiplier = 1f;
        private bool alive;
        private bool initialized;

        /// <summary>Disparado quando o inimigo morre por tiro (não ao tocar a tropa).</summary>
        public event Action<EnemyBase> Died;

        public bool IsAlive => alive;

        public float Health => health;

        public EnemyDataSO Data => data;

        public bool BlocksProjectiles => alive;

        /// <summary>Obtém o EnemyBase de uma instância do pool (sem GetComponent).</summary>
        public static bool TryGet(GameObject instance, out EnemyBase enemy)
        {
            return PooledLookup<EnemyBase>.TryGet(instance, out enemy);
        }

        private void Awake()
        {
            cachedTransform = transform;
            PooledLookup<EnemyBase>.Add(gameObject, this);
        }

        private void OnDestroy()
        {
            PooledLookup<EnemyBase>.Remove(gameObject);
        }

        private void OnEnable()
        {
            ProjectileTargets.Register(triggerCollider, this);
            if (contact != null) contact.Contacted += OnContacted;
        }

        private void OnDisable()
        {
            ProjectileTargets.Unregister(triggerCollider);
            if (contact != null) contact.Contacted -= OnContacted;
            alive = false;
        }

        private void Start()
        {
            // Instância colocada direto na cena (sem passar pelo pool): inicia com multiplicadores neutros.
            if (!initialized) Spawn(cachedTransform.position, 1f, 1f, 1f);
        }

        /// <summary>
        /// Prepara o inimigo recém-saído do pool. Os multiplicadores vêm do StageConfigSO da fase.
        /// </summary>
        public void Spawn(Vector3 position, float healthMultiplier, float newSpeedMultiplier, float newGoldMultiplier)
        {
            initialized = true;
            cachedTransform.position = position;

            health = data.maxHealth * healthMultiplier;
            speedMultiplier = newSpeedMultiplier;
            goldMultiplier = newGoldMultiplier;
            alive = true;

            if (triggerCollider != null) triggerCollider.enabled = true;
            if (contact != null)
            {
                contact.Data = data;
                contact.ResetContact();
            }

            RefreshLabel();
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Passo de simulação por frame. Zero alocação.</summary>
        public void Tick(float deltaTime)
        {
            if (!alive) return;

            Vector3 position = cachedTransform.position;
            position.z -= (data.moveSpeed * speedMultiplier + WorldScroll.Speed) * deltaTime;
            cachedTransform.position = position;

            if (position.z < WorldScroll.DESPAWN_Z) Despawn(); // passou pela tropa sem encostar
        }

        public void ApplyProjectileDamage(float damage, Vector3 point)
        {
            if (!alive || damage <= 0f) return;

            health -= damage;
            if (health <= 0f)
            {
                health = 0f;
                Kill();
                return;
            }

            RefreshLabel();
        }

        private void Kill()
        {
            alive = false;

            if (goldDropped != null)
            {
                goldDropped.Raise(Mathf.RoundToInt(data.goldDrop * goldMultiplier));
            }

            Died?.Invoke(this);
            Despawn();
        }

        private void OnContacted()
        {
            alive = false;
            Despawn(); // encostou na tropa: o dano já foi aplicado; não dropa ouro
        }

        private void Despawn()
        {
            PoolManager pool = PoolManager.Instance;
            if (pool != null) pool.Release(gameObject);
            else gameObject.SetActive(false);
        }

        private void RefreshLabel()
        {
            if (healthLabel != null) healthLabel.SetText("{0}", Mathf.CeilToInt(health));
        }
    }
}
