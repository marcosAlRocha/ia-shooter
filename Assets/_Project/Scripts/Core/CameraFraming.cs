using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Matemática pura do enquadramento da câmera de jogo (inclinada para a pista, sem rolagem lateral).
    /// O FOV vertical e o pitch são fixos; o que muda com a proporção da tela é a distância da câmera:
    /// em telas mais altas que o desenho (9:16) a câmera recua ao longo do próprio eixo de visão até a pista
    /// inteira caber na largura. Assim a perspectiva não se deforma e nada fica cortado nas laterais.
    /// </summary>
    public static class CameraFraming
    {
        /// <summary>Metade da largura da pista (X = -4,5..+4,5), que a câmera precisa mostrar inteira.</summary>
        public const float LANE_HALF_WIDTH = 4.5f;

        /// <summary>Folga lateral além da pista (m), para a tropa e o boss não encostarem na borda da tela.</summary>
        public const float SIDE_MARGIN = 0.4f;

        /// <summary>
        /// Até onde o chão visível precisa chegar (z, m): o alcance máximo das armas (25 m). Assim nada pode ser
        /// atingido fora da tela, nem o boss ao nascer.
        /// </summary>
        public const float MIN_VISIBLE_FAR_Z = 25f;

        /// <summary>Profundidade (ao longo do eixo de visão) de um ponto do chão em (0, 0, z) em relação à câmera.</summary>
        public static float DepthOfGroundPoint(Vector3 cameraPosition, float pitchDegrees, float groundZ)
        {
            float pitch = pitchDegrees * Mathf.Deg2Rad;
            return (groundZ - cameraPosition.z) * Mathf.Cos(pitch) + cameraPosition.y * Mathf.Sin(pitch);
        }

        /// <summary>Metade da largura do chão visível a essa profundidade.</summary>
        public static float HalfWidthAtDepth(float depth, float verticalFovDegrees, float aspect)
        {
            return depth * Mathf.Tan(verticalFovDegrees * 0.5f * Mathf.Deg2Rad) * aspect;
        }

        /// <summary>Profundidade em que a metade da largura visível é exatamente <paramref name="halfWidth"/>.</summary>
        public static float DepthForHalfWidth(float halfWidth, float verticalFovDegrees, float aspect)
        {
            float denominator = Mathf.Tan(verticalFovDegrees * 0.5f * Mathf.Deg2Rad) * Mathf.Max(0.01f, aspect);
            return halfWidth / denominator;
        }

        /// <summary>
        /// Posição da câmera para a proporção dada: a posição de desenho, recuada ao longo do eixo de visão só o
        /// necessário para (1) a pista (mais a folga) caber na largura da tela e (2) o chão visível chegar a
        /// <paramref name="minFarGroundZ"/>. Nunca se aproxima além da posição de desenho.
        /// </summary>
        public static Vector3 Fit(Vector3 designPosition, float pitchDegrees, float verticalFovDegrees, float aspect,
            float focusGroundZ = 0f, float laneHalfWidth = LANE_HALF_WIDTH, float margin = SIDE_MARGIN, float minFarGroundZ = MIN_VISIBLE_FAR_Z)
        {
            float current = DepthOfGroundPoint(designPosition, pitchDegrees, focusGroundZ);
            float required = DepthForHalfWidth(laneHalfWidth + margin, verticalFovDegrees, aspect);
            float back = Mathf.Max(0f, required - current);

            // Recuar b ao longo do eixo move a borda de cima do chão visível em b × (sen p / tan a - cos p), com a = pitch - FOV/2.
            float pitch = pitchDegrees * Mathf.Deg2Rad;
            float topAngle = (pitchDegrees - verticalFovDegrees * 0.5f) * Mathf.Deg2Rad;
            if (topAngle > 0f)
            {
                float farPerUnit = Mathf.Sin(pitch) / Mathf.Tan(topAngle) - Mathf.Cos(pitch);
                float farNow = FarGroundZ(designPosition, pitchDegrees, verticalFovDegrees);
                if (farPerUnit > 0f && farNow < minFarGroundZ) back = Mathf.Max(back, (minFarGroundZ - farNow) / farPerUnit);
            }

            // O eixo de visão aponta para (0, -sen p, cos p): recuar é ir no sentido oposto.
            return new Vector3(designPosition.x, designPosition.y + Mathf.Sin(pitch) * back, designPosition.z - Mathf.Cos(pitch) * back);
        }

        /// <summary>Z do chão onde o raio de cima (borda superior da tela) toca o plano Y = 0. Infinito se o raio não desce.</summary>
        public static float FarGroundZ(Vector3 cameraPosition, float pitchDegrees, float verticalFovDegrees)
        {
            return VisibleZForHeight(cameraPosition, pitchDegrees, verticalFovDegrees, 0f);
        }

        /// <summary>
        /// Z em que um ponto à altura <paramref name="height"/> acima do chão está exatamente na borda de cima da tela:
        /// um alvo alto só aparece quando o TOPO dele cruza essa borda, bem antes do que o chão atrás dele (por isso o boss
        /// aparecia tarde). Infinito se o raio de cima não desce.
        /// </summary>
        public static float VisibleZForHeight(Vector3 cameraPosition, float pitchDegrees, float verticalFovDegrees, float height)
        {
            float angle = (pitchDegrees - verticalFovDegrees * 0.5f) * Mathf.Deg2Rad;
            return angle <= 0f ? float.PositiveInfinity : cameraPosition.z + (cameraPosition.y - height) / Mathf.Tan(angle);
        }

        /// <summary>Z do chão na borda inferior da tela.</summary>
        public static float NearGroundZ(Vector3 cameraPosition, float pitchDegrees, float verticalFovDegrees)
        {
            float angle = (pitchDegrees + verticalFovDegrees * 0.5f) * Mathf.Deg2Rad;
            return cameraPosition.z + cameraPosition.y / Mathf.Tan(angle);
        }
    }
}
