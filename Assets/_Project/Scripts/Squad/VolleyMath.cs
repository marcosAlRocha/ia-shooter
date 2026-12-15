using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Matemática pura do disparo da tropa. Todos os soldados atiram e o poder de fogo total cresce
    /// linearmente com o contador: <c>dano total do volley = weapon.damage × projéteis por soldado × activeCount</c>.
    /// Para caber no orçamento de projéteis do celular (CLAUDE.md §3), o volley usa no máximo
    /// <see cref="MAX_PER_VOLLEY"/> projéteis (e menos em armas muito rápidas) e o dano total é repartido
    /// entre eles. Os soldados atiram em rodízio, então todos aparecem atirando.
    /// </summary>
    public static class VolleyMath
    {
        /// <summary>Teto de projéteis por volley.</summary>
        public const int MAX_PER_VOLLEY = 60;

        /// <summary>Teto de projéteis simultâneos no ar (o pool nunca cria instância em combate).</summary>
        public const int MAX_ACTIVE = 280;

        /// <summary>Quanto tempo um projétil dessa arma fica no ar (s).</summary>
        public static float Lifetime(WeaponDataSO weapon)
        {
            return weapon.range / Mathf.Max(0.1f, weapon.projectileSpeed);
        }

        /// <summary>
        /// Quantos volleys de uma arma podem estar no ar ao mesmo tempo no pior instante: rate x tempo de vida,
        /// arredondado para cima, mais um (o volley novo sai antes de o mais antigo sumir).
        /// </summary>
        public static int VolleysInFlight(WeaponDataSO weapon)
        {
            return Mathf.Max(1, Mathf.CeilToInt(weapon.fireRate * Lifetime(weapon))) + 1;
        }

        /// <summary>Máximo de projéteis por volley para a arma, respeitando o orçamento de projéteis no ar.</summary>
        public static int MaxPerVolley(WeaponDataSO weapon)
        {
            int byActiveBudget = MAX_ACTIVE / VolleysInFlight(weapon);
            return Mathf.Clamp(byActiveBudget, 1, MAX_PER_VOLLEY);
        }

        /// <summary>Projéteis que saem neste volley: um (ou mais, se a arma tem vários) por soldado visível, até o teto.</summary>
        public static int ProjectilesPerVolley(WeaponDataSO weapon, int visibleSoldiers)
        {
            int desired = Mathf.Max(1, visibleSoldiers) * Mathf.Max(1, weapon.projectileCount);
            return Mathf.Min(desired, MaxPerVolley(weapon));
        }

        /// <summary>Dano total do volley: cresce linearmente com o contador (e acima de 100 soldados vale activeCount/100 por projétil).</summary>
        public static float TotalVolleyDamage(WeaponDataSO weapon, int activeCount)
        {
            return weapon.damage * Mathf.Max(1, weapon.projectileCount) * Mathf.Max(0, activeCount);
        }

        /// <summary>Dano de cada projétil do volley: o dano total repartido entre os projéteis disparados.</summary>
        public static float DamagePerProjectile(WeaponDataSO weapon, int activeCount, int visibleSoldiers)
        {
            int projectiles = ProjectilesPerVolley(weapon, visibleSoldiers);
            return TotalVolleyDamage(weapon, activeCount) / projectiles;
        }

        /// <summary>Projéteis pré-criados para a arma: o suficiente para todos os volleys no ar, sem Instantiate em combate.</summary>
        public static int PoolSize(WeaponDataSO weapon)
        {
            int needed = MaxPerVolley(weapon) * VolleysInFlight(weapon) + 8;
            return Mathf.Min(MAX_ACTIVE + 20, Mathf.Max(weapon.poolSize, needed));
        }
    }
}
