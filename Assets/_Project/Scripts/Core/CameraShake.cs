using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Tremor leve de câmera por "trauma" (0..1): a amplitude cresce com o quadrado do trauma, que decai sozinho.
    /// Só mexe em X e Y da posição local; o Z fica com o CameraFollowZ. Zero alocação.
    /// </summary>
    public sealed class CameraShake : MonoBehaviour
    {
        [Tooltip("Deslocamento máximo da câmera (m) com trauma = 1. Leve de propósito.")]
        [SerializeField] private float maxOffset = 0.3f;

        [Tooltip("Quanto do trauma some por segundo.")]
        [SerializeField] private float decayPerSecond = 2.4f;

        [Tooltip("Velocidade da oscilação.")]
        [SerializeField] private float frequency = 26f;

        private Transform cachedTransform;
        private float trauma;
        private float noiseTime;
        private Vector2 appliedOffset;
        private Vector2 restXY;

        public static CameraShake Instance { get; private set; }

        public float Trauma => trauma;

        public Vector2 AppliedOffset => appliedOffset;

        private void Awake()
        {
            Instance = this;
            cachedTransform = transform;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Soma trauma (limitado a 1). Ignorado se o tremor estiver desligado nas opções.</summary>
        public void AddTrauma(float amount)
        {
            if (!FeedbackSettings.ScreenShake || amount <= 0f) return;

            if (trauma <= 0f && appliedOffset == Vector2.zero)
            {
                Vector3 position = cachedTransform.localPosition;
                restXY = new Vector2(position.x, position.y); // posição de repouso antes de começar a tremer
            }

            trauma = Mathf.Min(1f, trauma + amount);
        }

        private void LateUpdate()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Passo por frame. Zero alocação.</summary>
        public void Tick(float deltaTime)
        {
            if (trauma <= 0f)
            {
                if (appliedOffset != Vector2.zero) Settle();
                return;
            }

            trauma = Mathf.Max(0f, trauma - decayPerSecond * deltaTime);
            noiseTime += deltaTime * frequency;

            float strength = trauma * trauma;
            float x = (Mathf.PerlinNoise(noiseTime, 0.17f) * 2f - 1f) * maxOffset * strength;
            float y = (Mathf.PerlinNoise(0.31f, noiseTime) * 2f - 1f) * maxOffset * strength;
            appliedOffset = new Vector2(x, y);

            Vector3 position = cachedTransform.localPosition;
            position.x = restXY.x + x;
            position.y = restXY.y + y;
            cachedTransform.localPosition = position;

            if (trauma <= 0f) Settle();
        }

        /// <summary>Volta exatamente à posição de repouso (sem resíduo de ponto flutuante).</summary>
        private void Settle()
        {
            Vector3 position = cachedTransform.localPosition;
            position.x = restXY.x;
            position.y = restXY.y;
            cachedTransform.localPosition = position;
            appliedOffset = Vector2.zero;
        }
    }
}
