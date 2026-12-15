using System;
using TMPro;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Caixote de arma destrutível. Ao ser destruído por tiros, equipa a arma na tropa até o fim da fase.
    /// Layer Obstacles + tag Crate (CLAUDE.md §4.C).
    /// </summary>
    public sealed class WeaponCrate : MonoBehaviour, IProjectileTarget
    {
        [Tooltip("Arma concedida à tropa quando o caixote é destruído.")]
        [SerializeField] private WeaponDataSO weapon;

        [Tooltip("Vida do caixote.")]
        [SerializeField] private float maxHealth = 30f;

        [Tooltip("Trigger do caixote (layer Obstacles).")]
        [SerializeField] private Collider triggerCollider;

        [Tooltip("Texto com a vida restante (TextMeshPro 3D).")]
        [SerializeField] private TMP_Text label;

        [Tooltip("Flash branco ao levar tiro. Opcional.")]
        [SerializeField] private HitFlash hitFlash;

        private float health;
        private bool broken;

        public event Action<WeaponCrate> Broken;

        public bool IsBroken => broken;

        public float Health => health;

        public WeaponDataSO Weapon
        {
            get => weapon;
            set => weapon = value;
        }

        public bool BlocksProjectiles => !broken;

        private void Awake()
        {
            PooledLookup<WeaponCrate>.Add(gameObject, this);
            health = maxHealth;
            RefreshLabel();
        }

        private void OnDestroy()
        {
            PooledLookup<WeaponCrate>.Remove(gameObject);
        }

        private void OnEnable()
        {
            ProjectileTargets.Register(triggerCollider, this);
        }

        private void OnDisable()
        {
            ProjectileTargets.Unregister(triggerCollider);
        }

        public void ApplyProjectileDamage(float damage, Vector3 point)
        {
            if (broken || damage <= 0f) return;

            health -= damage;
            if (health <= 0f)
            {
                health = 0f;
                Break();
            }
            else if (hitFlash != null)
            {
                hitFlash.Flash();
            }

            RefreshLabel();
        }

        /// <summary>Restaura o caixote para reaproveitar a instância no pool.</summary>
        public void ResetCrate()
        {
            broken = false;
            health = maxHealth;
            if (triggerCollider != null) triggerCollider.enabled = true;
            RefreshLabel();
        }

        private void Break()
        {
            broken = true;
            if (triggerCollider != null) triggerCollider.enabled = false;

            SquadShooter shooter = SquadShooter.Instance;
            if (shooter != null && weapon != null) shooter.SetWeapon(weapon);

            Feedback.CrateBroken(transform.position + new Vector3(0f, 0.6f, 0f));

            Broken?.Invoke(this);

            PoolManager pool = PoolManager.Instance;
            if (pool != null) pool.Release(gameObject);
            else gameObject.SetActive(false);
        }

        private void RefreshLabel()
        {
            if (label != null) label.SetText("{0}", Mathf.CeilToInt(health));
        }
    }
}
