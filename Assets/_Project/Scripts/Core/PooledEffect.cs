using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Efeito de partículas do pool. Toca uma vez e, quando o sistema de partículas termina
    /// (<c>stopAction = Callback</c>), volta sozinho ao pool: não há timer nem Update.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class PooledEffect : MonoBehaviour
    {
        [SerializeField] private ParticleSystem system;

        private Transform cachedTransform;
        private bool playing;

        public bool IsPlaying => playing;

        public ParticleSystem System => system;

        public static bool TryGet(GameObject instance, out PooledEffect effect)
        {
            return PooledLookup<PooledEffect>.TryGet(instance, out effect);
        }

        private void Awake()
        {
            cachedTransform = transform;
            if (system == null) system = GetComponent<ParticleSystem>();
            PooledLookup<PooledEffect>.Add(gameObject, this);
        }

        private void OnDestroy()
        {
            PooledLookup<PooledEffect>.Remove(gameObject);
        }

        /// <summary>Posiciona, escala e toca o efeito.</summary>
        public void Play(Vector3 position, float scale)
        {
            cachedTransform.position = position;
            cachedTransform.localScale = Vector3.one * scale;
            playing = true;
            system.Clear(true);
            system.Play(true);
        }

        // Chamado pelo Unity quando as partículas acabam (main.stopAction = Callback).
        private void OnParticleSystemStopped()
        {
            if (!playing) return;

            playing = false;
            VfxManager vfx = VfxManager.Instance;
            if (vfx != null) vfx.Release(this);
            else gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            if (!playing) return;

            playing = false; // desativado à força (troca de cena): a contagem do manager é refeita no Start
            VfxManager vfx = VfxManager.Instance;
            if (vfx != null) vfx.NotifyEffectEnded();
        }
    }
}
