using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Modelo de balanceamento das fases (lógica pura). O poder de fogo da tropa cresce linearmente com o
    /// contador, então a vida do boss é derivada do tamanho de tropa que um jogador consegue ter naquela fase.
    /// </summary>
    public static class StageBalance
    {
        /// <summary>
        /// Tropa no melhor caso ao chegar no boss: começa em <paramref name="startSquad"/> e escolhe o melhor
        /// lado de cada par de portões (sem perder soldados para inimigos).
        /// </summary>
        public static int OptimisticSquad(StageConfigSO stage, int startSquad)
        {
            int count = Mathf.Max(1, startSquad);

            for (int i = 0; i < stage.events.Count; i++)
            {
                StageEvent e = stage.events[i];
                if (e.type == StageEventType.Boss) break;
                if (e.type != StageEventType.GatePair) continue;

                int a = GateMath.Apply(e.left.operation, e.left.value, count);
                int b = GateMath.Apply(e.right.operation, e.right.value, count);
                count = Mathf.Max(a, b);
            }

            return count;
        }

        /// <summary>Tropa esperada no boss: o melhor caso reduzido pela fração que sobrevive aos inimigos.</summary>
        public static float ExpectedSquad(StageConfigSO stage, int startSquad, float survival)
        {
            return Mathf.Max(1f, OptimisticSquad(stage, startSquad) * Mathf.Clamp01(survival));
        }

        /// <summary>Vida do boss que a tropa esperada derruba em <paramref name="killSeconds"/>.</summary>
        public static float BossHealth(float squad, float soldierDps, float killSeconds)
        {
            return Mathf.Max(1f, squad * soldierDps * killSeconds);
        }

        /// <summary>Quanto tempo uma tropa de <paramref name="squad"/> soldados leva para derrubar o boss.</summary>
        public static float KillSeconds(float bossHealth, float squad, float soldierDps)
        {
            return bossHealth / Mathf.Max(0.0001f, squad * soldierDps);
        }
    }
}
