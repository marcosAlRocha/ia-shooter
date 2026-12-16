using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Contato preciso entre a tropa e o que causa dano (inimigos, concreto, barril, boss). Puro e sem alocação.
    /// O trigger da tropa é uma caixa quadrada, maior que a formação (Espiral de Fermat, redonda): serve só para
    /// detectar a aproximação. O dano exige que o alvo toque o CÍRCULO da formação no plano XZ (Issue 6.16).
    /// </summary>
    public static class SquadContact
    {
        /// <summary>Raio do corpo do soldado mais externo (m): o alvo precisa tocar este soldado, não um canto vazio.</summary>
        public const float SOLDIER_RADIUS = 0.2f;

        /// <summary>Folga do trigger grosseiro além do círculo de contato (m): a caixa sempre contém o círculo.</summary>
        public const float TRIGGER_MARGIN = 0.15f;

        /// <summary>Raio de contato da formação: raio da espiral dos soldados visíveis + o corpo do soldado.</summary>
        public static float ContactRadius(int visibleSoldiers, float spacing)
        {
            return FermatSpiral.Radius(Mathf.Max(1, visibleSoldiers), spacing) + SOLDIER_RADIUS;
        }

        /// <summary>Meia-largura do trigger grosseiro da tropa (X e Z).</summary>
        public static float TriggerHalfSize(int visibleSoldiers, float spacing)
        {
            return ContactRadius(visibleSoldiers, spacing) + TRIGGER_MARGIN;
        }

        /// <summary>
        /// Verdadeiro se o círculo (centro da tropa, raio de contato) toca a caixa do alvo no plano XZ.
        /// Usa a distância ao ponto mais próximo da caixa; a altura (Y) é ignorada.
        /// </summary>
        public static bool Touches(Vector3 squadCenter, float contactRadius, Bounds target)
        {
            Vector3 center = target.center;
            Vector3 extents = target.extents;

            float dx = Mathf.Max(Mathf.Abs(squadCenter.x - center.x) - extents.x, 0f);
            float dz = Mathf.Max(Mathf.Abs(squadCenter.z - center.z) - extents.z, 0f);
            return dx * dx + dz * dz <= contactRadius * contactRadius;
        }
    }
}
