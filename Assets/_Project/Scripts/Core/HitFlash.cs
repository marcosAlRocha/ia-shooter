using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Flash branco de acerto: troca o material do visual por um material claro por uma fração de segundo.
    /// Sem alocação (materiais compartilhados, arrays criados no Awake).
    /// </summary>
    public sealed class HitFlash : MonoBehaviour
    {
        [Tooltip("Raiz do visual (o filho Visual). Os textos 3D do prefab ficam de fora do flash.")]
        [SerializeField] private Transform visualRoot;

        [Tooltip("Material claro usado durante o flash.")]
        [SerializeField] private Material flashMaterial;

        [Tooltip("Duração do flash em segundos.")]
        [SerializeField] private float duration = 0.07f;

        private MeshRenderer[] renderers;
        private Material[] originals;
        private float remaining;
        private bool flashing;

        public bool IsFlashing => flashing;

        private void Awake()
        {
            Transform root = visualRoot != null ? visualRoot : transform;
            renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            originals = new Material[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) originals[i] = renderers[i].sharedMaterial;
        }

        private void OnDisable()
        {
            Restore(); // devolvido ao pool no meio do flash: volta ao material normal
        }

        /// <summary>Inicia (ou prolonga) o flash.</summary>
        public void Flash()
        {
            if (flashMaterial == null || renderers == null || !FeedbackSettings.Vfx) return;

            remaining = duration;
            if (flashing) return;

            flashing = true;
            for (int i = 0; i < renderers.Length; i++) renderers[i].sharedMaterial = flashMaterial;
        }

        private void Update()
        {
            if (!flashing) return;

            remaining -= Time.deltaTime;
            if (remaining <= 0f) Restore();
        }

        private void Restore()
        {
            if (!flashing) return;

            flashing = false;
            remaining = 0f;
            for (int i = 0; i < renderers.Length; i++) renderers[i].sharedMaterial = originals[i];
        }
    }
}
