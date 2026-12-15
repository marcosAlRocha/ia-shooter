using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Limite do combate: nada pode ser atingido antes de aparecer na tela. O <see cref="CameraAspectFitter"/> informa até
    /// que z um alvo do tamanho do boss já está visível (o topo dele cruza a borda de cima da tela), e o alcance dos tiros e
    /// o ponto em que o boss nasce se ajustam a isso. Sem câmera (testes isolados) não há limite.
    /// </summary>
    public static class CombatBounds
    {
        /// <summary>Altura do alvo usada para decidir se ele já aparece: o collider do boss (BossSetup, 2,5 m).</summary>
        public const float TARGET_HEIGHT = 2.5f;

        /// <summary>Alcance mínimo de um tiro, mesmo com a câmera muito perto.</summary>
        public const float MIN_RANGE = 3f;

        /// <summary>Quanto acima do limite de acerto o centro do boss nasce (a frente dele fica ~3 m fora da zona de tiro).</summary>
        public const float BOSS_SPAWN_ABOVE_HIT_Z = 4f;

        /// <summary>Z máximo em que um tiro pode acertar. Infinito = sem limite.</summary>
        public static float MaxHitZ { get; private set; } = float.PositiveInfinity;

        public static bool HasLimit => !float.IsInfinity(MaxHitZ);

        public static void SetMaxHitZ(float z)
        {
            MaxHitZ = z;
        }

        public static void Reset()
        {
            MaxHitZ = float.PositiveInfinity;
        }

        /// <summary>Alcance efetivo de um tiro que sai em <paramref name="originZ"/>: o da arma, sem passar do que aparece na tela.</summary>
        public static float ClampRange(float weaponRange, float originZ)
        {
            if (!HasLimit) return weaponRange;
            return Mathf.Min(weaponRange, Mathf.Max(MIN_RANGE, MaxHitZ - originZ));
        }

        /// <summary>Z onde o boss nasce: logo acima do limite de acerto (aparece já na entrada), nunca mais longe que <paramref name="farthestZ"/>.</summary>
        public static float BossSpawnZ(float farthestZ)
        {
            if (!HasLimit) return farthestZ;
            return Mathf.Min(farthestZ, MaxHitZ + BOSS_SPAWN_ABOVE_HIT_Z);
        }
    }
}
