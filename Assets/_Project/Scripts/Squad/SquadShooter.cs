using System.Collections.Generic;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Disparo automático da tropa, sempre para frente (+Z), sem mira. A cadência depende só da arma.
    /// **Todos os soldados atiram** e o poder de fogo cresce linearmente com o contador
    /// (<see cref="VolleyMath"/>): cada volley sai dos soldados visíveis, em rodízio, e o dano total
    /// (weapon.damage × activeCount) é repartido entre os projéteis, que têm um teto por celular.
    /// </summary>
    public sealed class SquadShooter : MonoBehaviour
    {
        private const int MAX_SHOTS_PER_FRAME = 8;
        private const int MAX_POOLED_PROJECTILES = 300;

        [Header("Referências")]
        [Tooltip("Tropa que atira. Vazio = busca no mesmo GameObject.")]
        [SerializeField] private SquadManager squad;

        [Header("Armas")]
        [Tooltip("Arma ativa ao iniciar.")]
        [SerializeField] private WeaponDataSO weapon;

        [Tooltip("Nome da arma atual, flutuando sob o contador da tropa (opcional).")]
        [SerializeField] private TMPro.TMP_Text weaponLabel;

        [Tooltip("Projétil usado por armas sem prefab próprio.")]
        [SerializeField] private GameObject defaultProjectilePrefab;

        [Tooltip("Armas que podem ser equipadas na fase. Os pools de projéteis são criados no Start.")]
        [SerializeField] private List<WeaponDataSO> availableWeapons = new List<WeaponDataSO>();

        private PoolManager poolManager;
        private WeaponDataSO initialWeapon;
        private float cooldown;
        private int muzzleIndex;

        public static SquadShooter Instance { get; private set; }

        public WeaponDataSO Weapon => weapon;

        /// <summary>Projéteis disparados desde que o atirador iniciou (diagnóstico e testes).</summary>
        public int ShotsFired { get; private set; }

        /// <summary>Volleys (rajadas de toda a tropa) disparados desde que o atirador iniciou.</summary>
        public int VolleysFired { get; private set; }

        /// <summary>Dano de cada projétil do próximo volley, com a tropa atual.</summary>
        public float CurrentProjectileDamage =>
            weapon == null || squad == null ? 0f : VolleyMath.DamagePerProjectile(weapon, squad.ActiveCount, squad.VisibleCount) * FirePowerMultiplier;

        /// <summary>Multiplicador de dano da melhoria permanente 'Poder de Fogo' (1 = sem bônus).</summary>
        public float FirePowerMultiplier
        {
            get => firePowerMultiplier;
            set => firePowerMultiplier = Mathf.Max(0f, value);
        }

        private float firePowerMultiplier = 1f;

        private void Awake()
        {
            Instance = this;
            if (squad == null) squad = GetComponent<SquadManager>();
        }

        private void Start()
        {
            poolManager = PoolManager.Instance;
            if (poolManager == null)
            {
                Debug.LogError("[SquadShooter] PoolManager ausente na cena.");
                enabled = false;
                return;
            }

            initialWeapon = weapon;
            RegisterAllPools();
            RefreshWeaponLabel();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Injeta dependências antes do Start (testes e montagem por código).</summary>
        public void Configure(SquadManager squadManager, WeaponDataSO startWeapon, GameObject projectilePrefab)
        {
            squad = squadManager;
            weapon = startWeapon;
            defaultProjectilePrefab = projectilePrefab;
        }

        /// <summary>Troca a arma da tropa (caixote de arma). Registra o pool se ainda não existir.</summary>
        public void SetWeapon(WeaponDataSO newWeapon)
        {
            if (newWeapon == null) return;

            weapon = newWeapon;
            cooldown = 0f;
            if (poolManager != null) RegisterPool(newWeapon);
            RefreshWeaponLabel();
        }

        /// <summary>Volta à arma inicial (a arma de um caixote vale só até o fim da fase).</summary>
        public void ResetWeapon()
        {
            if (initialWeapon != null) weapon = initialWeapon;
            cooldown = 0f;
            RefreshWeaponLabel();
        }

        private void RefreshWeaponLabel()
        {
            if (weaponLabel != null && weapon != null) weaponLabel.text = weapon.displayName;
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Passo de simulação por frame. Zero alocação.</summary>
        public void Tick(float deltaTime)
        {
            if (weapon == null || squad == null || poolManager == null) return;

            if (!CanFire())
            {
                cooldown = 0f; // o primeiro tiro sai imediatamente quando o combate começa
                return;
            }

            cooldown -= deltaTime;

            int safety = 0;
            while (cooldown <= 0f && safety++ < MAX_SHOTS_PER_FRAME)
            {
                Fire();
                cooldown += weapon.FireInterval;
            }

            if (cooldown < 0f) cooldown = 0f;
        }

        private bool CanFire()
        {
            if (squad.ActiveCount <= 0) return false;

            GameManager manager = GameManager.Instance;
            if (manager == null) return true;
            return manager.State == GameState.Playing || manager.State == GameState.BossFight;
        }

        private void Fire()
        {
            GameObject prefab = PrefabFor(weapon);
            int pellets = Mathf.Max(1, weapon.projectileCount);
            int total = VolleyMath.ProjectilesPerVolley(weapon, squad.VisibleCount);
            float damage = VolleyMath.DamagePerProjectile(weapon, squad.ActiveCount, squad.VisibleCount) * firePowerMultiplier;

            squad.TriggerRecoil();
            VolleysFired++;
            Sfx.Play(SoundRules.ShotFor(weapon)); // um som por volley, não por projétil

            for (int i = 0; i < total; i++)
            {
                // Padrão de dispersão da arma repetido ao longo dos soldados (shotgun: cone de 5 em 5).
                float angle = weapon.GetAngle(i % pellets, pellets) * Mathf.Deg2Rad;
                Vector3 direction = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                Vector3 origin = squad.GetMuzzlePosition(muzzleIndex++);

                GameObject instance = poolManager.Get(prefab, origin, Quaternion.identity);
                if (Projectile.TryGet(instance, out Projectile projectile))
                {
                    projectile.Launch(direction, damage, weapon.projectileSpeed, CombatBounds.ClampRange(weapon.range, origin.z), weapon.splashRadius);
                    ShotsFired++;
                }
                else
                {
                    poolManager.Release(instance);
                }
            }

            if (muzzleIndex > 100000) muzzleIndex = 0;
        }

        private GameObject PrefabFor(WeaponDataSO data)
        {
            return data.projectilePrefab != null ? data.projectilePrefab : defaultProjectilePrefab;
        }

        /// <summary>
        /// Cria os pools de todas as armas antes do combate. Armas que compartilham o prefab usam o maior
        /// tamanho entre elas, porque o pool de um prefab só é dimensionado no primeiro registro.
        /// </summary>
        private void RegisterAllPools()
        {
            RegisterPool(weapon);
            for (int i = 0; i < availableWeapons.Count; i++) RegisterPool(availableWeapons[i]);
        }

        private void RegisterPool(WeaponDataSO data)
        {
            if (data == null) return;

            GameObject prefab = PrefabFor(data);
            if (prefab == null) return;

            int size = VolleyMath.PoolSize(data);
            if (weapon != null && PrefabFor(weapon) == prefab) size = Mathf.Max(size, VolleyMath.PoolSize(weapon));
            for (int i = 0; i < availableWeapons.Count; i++)
            {
                WeaponDataSO other = availableWeapons[i];
                if (other != null && PrefabFor(other) == prefab) size = Mathf.Max(size, VolleyMath.PoolSize(other));
            }

            poolManager.Register(prefab, size, MAX_POOLED_PROJECTILES);
        }
    }
}
