using UnityEngine;

namespace Vanguard
{
    public enum SpreadMode
    {
        /// <summary>Projéteis distribuídos igualmente de -spread a +spread (ex.: shotgun).</summary>
        Fixed = 0,

        /// <summary>Cada projétil sai com ângulo aleatório em [-spread, +spread] (ex.: minigun).</summary>
        Random = 1
    }

    /// <summary>Preset de arma. Todo o balanceamento fica aqui (CLAUDE.md §5.2).</summary>
    [CreateAssetMenu(menuName = "Vanguard/Weapon Data", fileName = "WeaponData")]
    public class WeaponDataSO : ScriptableObject
    {
        [Header("Identidade")]
        [Tooltip("Nome exibido (HUD e caixote).")]
        public string displayName = "Rifle";

        [Header("Disparo")]
        [Tooltip("Disparos por segundo. Não depende do tamanho da tropa.")]
        [Min(0.01f)] public float fireRate = 4f;

        [Tooltip("Dano de cada projétil de UM soldado. Todos os soldados atiram, então o dano total do volley é " +
                 "damage x projéteis por soldado x activeCount (repartido entre os projéteis do volley).")]
        [Min(0f)] public float damage = 10f;

        [Tooltip("Projéteis por disparo.")]
        [Min(1)] public int projectileCount = 1;

        [Tooltip("Meio-ângulo do cone em graus (a dispersão vai de -valor a +valor).")]
        [Range(0f, 45f)] public float spreadAngle;

        [Tooltip("Fixed: distribui igualmente no cone. Random: sorteia o ângulo de cada projétil.")]
        public SpreadMode spreadMode = SpreadMode.Fixed;

        [Header("Projétil")]
        [Tooltip("Velocidade do projétil (m/s).")]
        [Min(0.1f)] public float projectileSpeed = 30f;

        [Tooltip("Alcance máximo em metros; o projétil some ao percorrer essa distância.")]
        [Min(0.5f)] public float range = 25f;

        [Tooltip("Raio da explosão ao impactar (0 = sem dano em área). Usa OverlapSphereNonAlloc.")]
        [Min(0f)] public float splashRadius;

        [Tooltip("Prefab do projétil. Vazio = usa o projétil padrão do SquadShooter.")]
        public GameObject projectilePrefab;

        [Tooltip("Projéteis pré-criados no pool desta arma.")]
        [Min(1)] public int poolSize = 32;

        /// <summary>Intervalo entre disparos em segundos.</summary>
        public float FireInterval => 1f / fireRate;

        /// <summary>
        /// Ângulo (graus, em torno de Y) do projétil <paramref name="index"/> de <paramref name="count"/>.
        /// Modo Fixed é determinístico; Random sorteia dentro do cone.
        /// </summary>
        public float GetAngle(int index, int count)
        {
            if (spreadAngle <= 0f) return 0f;

            if (spreadMode == SpreadMode.Random)
            {
                return Random.Range(-spreadAngle, spreadAngle);
            }

            if (count <= 1) return 0f;
            return Mathf.Lerp(-spreadAngle, spreadAngle, index / (float)(count - 1));
        }
    }
}
