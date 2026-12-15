using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Gerencia pools de prefabs (soldados, inimigos, projéteis, textos de dano, partículas).
    /// Em combate use apenas <see cref="Get"/> e <see cref="Release"/>.
    /// </summary>
    public sealed class PoolManager : MonoBehaviour
    {
        [Serializable]
        public struct PoolConfig
        {
            [Tooltip("Prefab que será reaproveitado.")]
            public GameObject prefab;

            [Tooltip("Instâncias criadas antecipadamente no Awake (fora de combate).")]
            [Min(0)] public int prewarm;

            [Tooltip("Máximo de instâncias inativas guardadas; o excedente devolvido é destruído.")]
            [Min(1)] public int maxSize;
        }

        [Tooltip("Pools criados no Awake. Registre aqui todo prefab usado em combate.")]
        [SerializeField] private List<PoolConfig> pools = new List<PoolConfig>();

        private readonly Dictionary<GameObject, GameObjectPool> poolsByPrefab = new Dictionary<GameObject, GameObjectPool>();
        private readonly Dictionary<GameObject, GameObjectPool> poolsByInstance = new Dictionary<GameObject, GameObjectPool>();

        public static PoolManager Instance { get; private set; }

        /// <summary>Instâncias criadas em todos os pools (ativas + inativas). Se crescer durante o combate, houve Instantiate.</summary>
        public int TotalInstances
        {
            get
            {
                int total = 0;
                foreach (KeyValuePair<GameObject, GameObjectPool> entry in poolsByPrefab) total += entry.Value.CountAll;
                return total;
            }
        }

        /// <summary>Instâncias ativas (em uso) em todos os pools. Sem alocação.</summary>
        public int TotalActive
        {
            get
            {
                int total = 0;
                foreach (KeyValuePair<GameObject, GameObjectPool> entry in poolsByPrefab) total += entry.Value.CountActive;
                return total;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            for (int i = 0; i < pools.Count; i++)
            {
                PoolConfig config = pools[i];
                if (config.prefab != null) Register(config.prefab, config.prewarm, Mathf.Max(1, config.maxSize));
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Registra (ou retorna) o pool de um prefab. Chamar fora de combate.</summary>
        public GameObjectPool Register(GameObject prefab, int prewarm, int maxSize)
        {
            if (poolsByPrefab.TryGetValue(prefab, out GameObjectPool existing)) return existing;

            GameObject root = new GameObject($"Pool_{prefab.name}");
            root.transform.SetParent(transform, false);

            GameObjectPool pool = new GameObjectPool(prefab, root.transform, Mathf.Max(prewarm, 1), maxSize);
            poolsByPrefab.Add(prefab, pool);
            if (prewarm > 0) pool.Prewarm(prewarm);
            return pool;
        }

        public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (!poolsByPrefab.TryGetValue(prefab, out GameObjectPool pool))
            {
                Debug.LogWarning($"[PoolManager] Prefab '{prefab.name}' não registrado; criando pool sob demanda (evite em combate).");
                pool = Register(prefab, 0, 64);
            }

            GameObject instance = pool.Get(position, rotation);
            poolsByInstance[instance] = pool;
            return instance;
        }

        public T Get<T>(GameObject prefab, Vector3 position, Quaternion rotation) where T : Component
        {
            GameObject instance = Get(prefab, position, rotation);
            return instance.GetComponent<T>();
        }

        /// <summary>
        /// Devolve ao pool tudo o que está ativo (reinício de fase). Os soldados da tropa devem ser liberados
        /// antes pelo próprio SquadManager. Retorna quantas instâncias foram devolvidas. Sem alocação.
        /// </summary>
        public int ReleaseAllActive()
        {
            int released = 0;
            foreach (KeyValuePair<GameObject, GameObjectPool> entry in poolsByInstance)
            {
                GameObject instance = entry.Key;
                if (instance != null && instance.activeSelf && entry.Value.Release(instance)) released++;
            }

            return released;
        }

        /// <summary>Devolve a instância ao pool de origem. Sem pool de origem, apenas desativa.</summary>
        public void Release(GameObject instance)
        {
            if (instance == null) return;

            if (poolsByInstance.TryGetValue(instance, out GameObjectPool pool) && pool.Release(instance))
            {
                return;
            }

            instance.SetActive(false);
        }
    }
}
