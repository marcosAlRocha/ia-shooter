using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Ajusta a distância da câmera à proporção da tela (<see cref="CameraFraming"/>): garante a pista inteira visível
    /// em qualquer aparelho, de 9:16 a 20:9 e além. Guarda a posição de desenho do prefab e recalcula quando a
    /// proporção muda. Sem alocação por frame.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraAspectFitter : MonoBehaviour
    {
        [Tooltip("Folga lateral (m) além da pista de -4,5 a +4,5.")]
        [Min(0f)] [SerializeField] private float sideMargin = CameraFraming.SIDE_MARGIN;

        [Tooltip("Z do chão que serve de referência (a linha da tropa).")]
        [SerializeField] private float focusGroundZ;

        private Camera cam;
        private Transform cachedTransform;
        private Vector3 designPosition;
        private float pitch;
        private float lastAspect = -1f;

        /// <summary>Última proporção aplicada.</summary>
        public float AppliedAspect => lastAspect;

        /// <summary>Posição de desenho (a do prefab, no aspecto de referência).</summary>
        public Vector3 DesignPosition => designPosition;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            cachedTransform = transform;
            designPosition = cachedTransform.position;
            pitch = cachedTransform.eulerAngles.x;
            Apply();
        }

        private void OnDestroy()
        {
            CombatBounds.Reset();
        }

        private void Update()
        {
            // Rotação do aparelho, janela redimensionada ou troca de resolução: só recalcula se a proporção mudou.
            if (!Mathf.Approximately(cam.aspect, lastAspect)) Apply();
        }

        /// <summary>Aplica o enquadramento para a proporção atual da câmera.</summary>
        public void Apply()
        {
            Apply(cam.aspect);
        }

        /// <summary>Aplica o enquadramento para uma proporção dada (testes).</summary>
        public void Apply(float aspect)
        {
            lastAspect = aspect;

            // Mantém o X e o eixo de visão: só a distância muda. O tremor da câmera atua em X e Y depois disto.
            Vector3 fitted = CameraFraming.Fit(designPosition, pitch, cam.fieldOfView, aspect, focusGroundZ, CameraFraming.LANE_HALF_WIDTH, sideMargin,
                CameraFraming.MIN_VISIBLE_FAR_Z);
            cachedTransform.position = fitted;

            // O que aparece na tela define até onde dá para acertar: um alvo do tamanho do boss só é visível quando o topo dele
            // cruza a borda de cima. O limite nunca passa do alcance máximo das armas (25 m).
            float visibleZ = CameraFraming.VisibleZForHeight(fitted, pitch, cam.fieldOfView, CombatBounds.TARGET_HEIGHT);
            CombatBounds.SetMaxHitZ(Mathf.Min(CameraFraming.MIN_VISIBLE_FAR_Z, visibleZ));
        }
    }
}
