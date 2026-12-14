using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Câmera que acompanha apenas o eixo Z de um alvo. Sem alvo, fica fixa
    /// (modo treadmill, em que o cenário se move e a tropa não).
    /// </summary>
    public sealed class CameraFollowZ : MonoBehaviour
    {
        [Tooltip("Alvo a seguir no eixo Z. Deixe vazio para câmera fixa (treadmill).")]
        [SerializeField] private Transform target;

        [Tooltip("Distância fixa em Z entre a câmera e o alvo.")]
        [SerializeField] private float offsetZ = -13.5f;

        private Transform cachedTransform;

        public Transform Target
        {
            get => target;
            set => target = value;
        }

        private void Awake()
        {
            cachedTransform = transform;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 position = cachedTransform.position;
            position.z = target.position.z + offsetZ;
            cachedTransform.position = position;
        }
    }
}
