using TMPro;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Número flutuante de dano, ouro ou perda de soldados (TextMeshPro 3D, do pool). Sobe, cresce no início
    /// e desaparece; ao fim volta ao pool. <c>SetText(formato, int)</c> não aloca string.
    /// </summary>
    public sealed class FloatingText : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;

        [Tooltip("Tempo de vida em segundos.")]
        [SerializeField] private float lifetime = 0.75f;

        [Tooltip("Velocidade de subida (m/s).")]
        [SerializeField] private float riseSpeed = 2.4f;

        private Transform cachedTransform;
        private Vector3 startPosition;
        private Color baseColor;
        private float baseScale;
        private float age;
        private bool active;

        public bool IsActive => active;

        public float Lifetime => lifetime;

        public static bool TryGet(GameObject instance, out FloatingText text)
        {
            return PooledLookup<FloatingText>.TryGet(instance, out text);
        }

        private void Awake()
        {
            cachedTransform = transform;
            PooledLookup<FloatingText>.Add(gameObject, this);
        }

        private void OnDestroy()
        {
            PooledLookup<FloatingText>.Remove(gameObject);
        }

        private void OnDisable()
        {
            if (!active) return;

            active = false; // desativado à força no meio da animação
            NotifyEnded();
        }

        /// <summary>Mostra <paramref name="value"/> em <paramref name="position"/> usando o formato TMP (ex.: "{0}", "+{0}", "-{0}").</summary>
        public void Show(int value, string format, Color color, Vector3 position, float scale)
        {
            startPosition = position;
            baseColor = color;
            baseScale = scale;
            age = 0f;
            active = true;

            cachedTransform.position = position;
            cachedTransform.localScale = Vector3.one * scale;
            label.color = color;
            label.SetText(format, value);
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Passo por frame. Zero alocação.</summary>
        public void Tick(float deltaTime)
        {
            if (!active) return;

            age += deltaTime;
            float t = age / lifetime;
            if (t >= 1f)
            {
                Release();
                return;
            }

            cachedTransform.position = startPosition + new Vector3(0f, riseSpeed * age, 0.35f * age);
            cachedTransform.localScale = Vector3.one * (baseScale * (1f + 0.35f * (1f - t) * (1f - t)));

            Color color = baseColor;
            color.a = 1f - t * t;
            label.color = color;
        }

        private static void NotifyEnded()
        {
            VfxManager vfx = VfxManager.Instance;
            if (vfx != null) vfx.NotifyTextEnded();
        }

        private void Release()
        {
            active = false;
            NotifyEnded();
            PoolManager pool = PoolManager.Instance;
            if (pool != null) pool.Release(gameObject);
            else gameObject.SetActive(false);
        }
    }
}
