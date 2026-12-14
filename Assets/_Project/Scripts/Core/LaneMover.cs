using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Move um item da pista em direção à tropa (-Z) na velocidade da rolagem do mundo
    /// (<see cref="WorldScroll.Speed"/>) e o devolve ao pool ao passar da tropa.
    /// Usado por obstáculos, barris, caixotes e portões.
    /// </summary>
    public sealed class LaneMover : MonoBehaviour
    {
        [Tooltip("Velocidade própria extra (m/s) somada à rolagem do mundo. 0 para itens estáticos na pista.")]
        [SerializeField] private float ownSpeed;

        private Transform cachedTransform;

        public float OwnSpeed
        {
            get => ownSpeed;
            set => ownSpeed = value;
        }

        private void Awake()
        {
            cachedTransform = transform;
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Passo de simulação por frame. Zero alocação.</summary>
        public void Tick(float deltaTime)
        {
            Vector3 position = cachedTransform.position;
            position.z -= (WorldScroll.Speed + ownSpeed) * deltaTime;
            cachedTransform.position = position;

            if (position.z < WorldScroll.DESPAWN_Z) ReturnToPool();
        }

        private void ReturnToPool()
        {
            PoolManager pool = PoolManager.Instance;
            if (pool != null) pool.Release(gameObject);
            else gameObject.SetActive(false);
        }
    }
}
