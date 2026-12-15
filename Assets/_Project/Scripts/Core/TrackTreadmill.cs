using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Esteira infinita da pista (treadmill). Os segmentos são idênticos e andam em -Z na velocidade de
    /// <see cref="WorldScroll.Speed"/>; o que sai pela frente da tropa volta para o fim da fila. A posição de cada
    /// segmento é calculada a partir de um deslocamento que dá a volta a cada comprimento de segmento
    /// (<see cref="Mathf.Repeat"/>), então o erro de ponto flutuante nunca se acumula, por mais longa que seja a fase.
    /// Os segmentos são criados no Editor (não há Instantiate em runtime).
    /// </summary>
    public sealed class TrackTreadmill : MonoBehaviour
    {
        [Tooltip("Segmentos de pista idênticos, em ordem de Z crescente.")]
        [SerializeField] private Transform[] segments;

        [Tooltip("Comprimento de cada segmento em Z (m). Deve coincidir com o modelo TrackSegment (12 m).")]
        [SerializeField] private float segmentLength = 12f;

        [Tooltip("Z do centro do primeiro segmento quando o deslocamento é zero.")]
        [SerializeField] private float firstCenterZ = -6f;

        private float offset;

        public float SegmentLength => segmentLength;

        public int SegmentCount => segments != null ? segments.Length : 0;

        /// <summary>Deslocamento atual dentro de um segmento (0..segmentLength).</summary>
        public float Offset => offset;

        /// <summary>Z do centro do segmento <paramref name="index"/> com o deslocamento atual.</summary>
        public float CenterZ(int index)
        {
            return firstCenterZ + index * segmentLength - offset;
        }

        private void Awake()
        {
            Place();
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Passo por frame. Zero alocação. Com o mundo parado (menu) a pista fica quieta.</summary>
        public void Tick(float deltaTime)
        {
            float speed = WorldScroll.Speed;
            if (speed <= 0f || segments == null) return;

            offset = Mathf.Repeat(offset + speed * deltaTime, segmentLength);
            Place();
        }

        /// <summary>Volta a pista à posição inicial.</summary>
        public void ResetTrack()
        {
            offset = 0f;
            Place();
        }

        private void Place()
        {
            if (segments == null) return;

            for (int i = 0; i < segments.Length; i++)
            {
                Transform segment = segments[i];
                if (segment == null) continue;

                Vector3 position = segment.position;
                position.z = CenterZ(i);
                segment.position = position;
            }
        }
    }
}
