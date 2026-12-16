using System;
using TMPro;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Boss que ocupa a pista inteira (X = -4,5..+4,5) e avança em direção à tropa. Não dá para desviar:
    /// encostar na linha frontal do esquadrão é derrota; zerar a vida é vitória. Vem do pool.
    /// A vida é escalada pelo StageConfigSO via <see cref="Spawn"/>.
    /// </summary>
    public sealed class BossController : MonoBehaviour, IProjectileTarget
    {
        public const float LANE_HALF_WIDTH = 4.5f;

        [Header("Dados")]
        [Tooltip("Vida base, velocidade de avanço e recompensa.")]
        [SerializeField] private BossDataSO data;

        [Header("Componentes")]
        [Tooltip("Trigger que cobre a pista toda (layer Enemies).")]
        [SerializeField] private Collider triggerCollider;

        [Tooltip("Barra de vida numérica (TextMeshPro 3D).")]
        [SerializeField] private TMP_Text healthLabel;

        [Tooltip("Flash branco ao levar tiro. Opcional.")]
        [SerializeField] private HitFlash hitFlash;

        [Header("Eventos publicados")]
        [Tooltip("Disparado ao nascer; o GameManager vai de Playing para BossFight.")]
        [SerializeField] private GameEventSO bossSpawned;

        [Tooltip("Disparado ao zerar a vida; o GameManager vai para Victory.")]
        [SerializeField] private GameEventSO bossDefeated;

        [Tooltip("Vida restante normalizada (0..1), para a barra de vida do HUD.")]
        [SerializeField] private FloatEventSO bossHealthChanged;

        [Tooltip("Ouro pago ao derrotar o boss. Opcional.")]
        [SerializeField] private IntEventSO goldDropped;

        private Transform cachedTransform;
        private float health;
        private float maxHealth = 1f;
        private float goldMultiplier = 1f;
        private const float DAMAGE_POPUP_INTERVAL = 0.4f;

        private float pendingDamage;
        private float nextDamagePopup;
        private bool alive;
        private bool reachedSquad;

        /// <summary>Disparado quando o boss é derrotado por tiros.</summary>
        public event Action<BossController> Defeated;

        public bool IsAlive => alive;

        /// <summary>Verdadeiro se o boss encostou na tropa (derrota); ele para de avançar.</summary>
        public bool HasReachedSquad => reachedSquad;

        public float Health => health;

        public float MaxHealth => maxHealth;

        public BossDataSO Data
        {
            get => data;
            set => data = value;
        }

        public bool BlocksProjectiles => alive;

        public static bool TryGet(GameObject instance, out BossController boss)
        {
            return PooledLookup<BossController>.TryGet(instance, out boss);
        }

        private void Awake()
        {
            cachedTransform = transform;
            PooledLookup<BossController>.Add(gameObject, this);
        }

        private void OnDestroy()
        {
            PooledLookup<BossController>.Remove(gameObject);
        }

        private void OnEnable()
        {
            ProjectileTargets.Register(triggerCollider, this);
        }

        private void OnDisable()
        {
            ProjectileTargets.Unregister(triggerCollider);
            alive = false;
        }

        /// <summary>
        /// Posiciona o boss no centro da pista com a vida escalada pela fase e anuncia o início
        /// da luta (BossSpawned -> GameManager entra em BossFight).
        /// </summary>
        public void Spawn(Vector3 position, float healthMultiplier, float newGoldMultiplier = 1f)
        {
            position.x = 0f; // ocupa a pista toda, centrado
            cachedTransform.position = position;

            maxHealth = Mathf.Max(1f, data.baseHealth * healthMultiplier);
            health = maxHealth;
            goldMultiplier = newGoldMultiplier;
            alive = true;
            reachedSquad = false;
            pendingDamage = 0f;
            nextDamagePopup = 0f;
            if (triggerCollider != null) triggerCollider.enabled = true;

            RefreshHealth();
            if (bossSpawned != null) bossSpawned.Raise();
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Passo de simulação por frame. Zero alocação.</summary>
        public void Tick(float deltaTime)
        {
            if (!alive || reachedSquad) return;

            Vector3 position = cachedTransform.position;
            position.z -= (data.approachSpeed + WorldScroll.Speed) * deltaTime;
            cachedTransform.position = position;
        }

        public void ApplyProjectileDamage(float damage, Vector3 point)
        {
            if (!alive || damage <= 0f) return;

            health -= damage;
            pendingDamage += damage;
            if (health <= 0f)
            {
                health = 0f;
                RefreshHealth();
                Defeat();
                return;
            }

            RefreshHealth();
            if (hitFlash != null) hitFlash.Flash();

            if (Time.time >= nextDamagePopup)
            {
                Vector3 popup = cachedTransform.position;
                popup.z -= 1.0f; // na frente do boss, na direção da tropa
                Feedback.Damage(popup, pendingDamage);
                pendingDamage = 0f;
                nextDamagePopup = Time.time + DAMAGE_POPUP_INTERVAL;
            }
        }

        // Stay (não Enter): o trigger da tropa é só a aproximação; o boss espera o toque real no círculo da formação.
        private void OnTriggerStay(Collider other)
        {
            // A matriz de colisão só deixa a layer Squad chegar aqui. A pista inteira é coberta: sem desvio.
            if (!alive || reachedSquad) return;

            SquadManager squad = SquadManager.Instance;
            if (squad == null) return;
            if (triggerCollider != null && !squad.Touches(triggerCollider.bounds)) return;

            reachedSquad = true;
            squad.TakeDamage(squad.ActiveCount); // zera a tropa -> SquadEliminated -> GameOver
        }

        private void Defeat()
        {
            alive = false;
            if (triggerCollider != null) triggerCollider.enabled = false;

            if (goldDropped != null) goldDropped.Raise(Mathf.RoundToInt(data.goldReward * goldMultiplier));

            Feedback.BossDefeated(cachedTransform.position + new Vector3(0f, 1.2f, 0f));

            Defeated?.Invoke(this);
            if (bossDefeated != null) bossDefeated.Raise();

            PoolManager pool = PoolManager.Instance;
            if (pool != null) pool.Release(gameObject);
            else gameObject.SetActive(false);
        }

        private void RefreshHealth()
        {
            if (healthLabel != null) healthLabel.SetText("{0}", Mathf.CeilToInt(health));
            if (bossHealthChanged != null) bossHealthChanged.Raise(health / maxHealth);
        }
    }
}
