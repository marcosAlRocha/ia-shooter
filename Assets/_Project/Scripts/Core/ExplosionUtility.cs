using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Explosões em área (foguete e barris) com <see cref="Physics.OverlapSphereNonAlloc"/> e buffers
    /// pré-alocados (CLAUDE.md §3.3). Há um buffer por nível de recursão: um barril que explode
    /// dentro de outra explosão não corrompe a iteração em andamento.
    /// </summary>
    public static class ExplosionUtility
    {
        private const int BUFFER_SIZE = 64;
        private const int MAX_DEPTH = 4;

        private static readonly Collider[][] BUFFERS = CreateBuffers();
        private static int depth;
        private static int explosionMask = -1;

        /// <summary>Layers afetadas por explosões: Enemies, Obstacles (barris/caixotes) e Gates (evolutivos).</summary>
        public static int ExplosionMask
        {
            get
            {
                if (explosionMask < 0)
                {
                    explosionMask = LayerMask.GetMask(ProjectLayers.ENEMIES, ProjectLayers.OBSTACLES, ProjectLayers.GATES);
                }

                return explosionMask;
            }
        }

        /// <summary>Aplica <paramref name="damage"/> a todos os alvos dentro do raio. Retorna quantos foram atingidos.</summary>
        public static int Detonate(Vector3 center, float radius, float damage)
        {
            if (radius <= 0f || depth >= MAX_DEPTH) return 0;

            Collider[] buffer = BUFFERS[depth];
            int count = Physics.OverlapSphereNonAlloc(center, radius, buffer, ExplosionMask, QueryTriggerInteraction.Collide);

            depth++;
            int hit = 0;
            for (int i = 0; i < count; i++)
            {
                if (ProjectileTargets.TryGet(buffer[i], out IProjectileTarget target))
                {
                    target.ApplyProjectileDamage(damage, center);
                    hit++;
                }
            }

            depth--;
            return hit;
        }

        private static Collider[][] CreateBuffers()
        {
            Collider[][] buffers = new Collider[MAX_DEPTH][];
            for (int i = 0; i < MAX_DEPTH; i++) buffers[i] = new Collider[BUFFER_SIZE];
            return buffers;
        }
    }
}
