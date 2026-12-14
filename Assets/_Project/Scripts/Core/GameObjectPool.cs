using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Vanguard
{
    /// <summary>
    /// Pool de GameObjects baseado em <see cref="ObjectPool{T}"/>.
    /// Único ponto do projeto autorizado a chamar Instantiate/Destroy
    /// (criação no prewarm / sob demanda e descarte do excedente de maxSize).
    /// </summary>
    public sealed class GameObjectPool
    {
        private readonly GameObject prefab;
        private readonly Transform parent;
        private readonly ObjectPool<GameObject> pool;
        private readonly HashSet<GameObject> created = new HashSet<GameObject>();

        public GameObjectPool(GameObject prefab, Transform parent, int defaultCapacity, int maxSize)
        {
            this.prefab = prefab;
            this.parent = parent;
            pool = new ObjectPool<GameObject>(
                CreateInstance,
                OnTake,
                OnReturn,
                DestroyInstance,
                collectionCheck: true,
                defaultCapacity: Mathf.Max(1, defaultCapacity),
                maxSize: Mathf.Max(1, maxSize));
        }

        public GameObject Prefab => prefab;

        /// <summary>Instâncias inativas guardadas no pool.</summary>
        public int CountInactive => pool.CountInactive;

        /// <summary>Instâncias atualmente em uso.</summary>
        public int CountActive => pool.CountActive;

        /// <summary>Total criado e ainda vivo (ativas + inativas).</summary>
        public int CountAll => pool.CountAll;

        /// <summary>Cria <paramref name="count"/> instâncias antecipadamente (permitido fora de combate).</summary>
        public void Prewarm(int count)
        {
            GameObject[] buffer = new GameObject[count];
            for (int i = 0; i < count; i++) buffer[i] = pool.Get();
            for (int i = 0; i < count; i++) pool.Release(buffer[i]);
        }

        public GameObject Get(Vector3 position, Quaternion rotation)
        {
            GameObject instance = pool.Get();
            instance.transform.SetPositionAndRotation(position, rotation);
            return instance;
        }

        /// <summary>Devolve ao pool. Retorna false se a instância não pertence a este pool.</summary>
        public bool Release(GameObject instance)
        {
            if (instance == null || !created.Contains(instance)) return false;
            pool.Release(instance);
            return true;
        }

        public bool Owns(GameObject instance)
        {
            return instance != null && created.Contains(instance);
        }

        public void Clear()
        {
            pool.Clear();
        }

        private GameObject CreateInstance()
        {
            GameObject instance = Object.Instantiate(prefab, parent);
            instance.SetActive(false);
            created.Add(instance);
            return instance;
        }

        private static void OnTake(GameObject instance)
        {
            instance.SetActive(true);
        }

        private static void OnReturn(GameObject instance)
        {
            instance.SetActive(false);
        }

        private void DestroyInstance(GameObject instance)
        {
            created.Remove(instance);
            if (instance == null) return;

            if (Application.isPlaying) Object.Destroy(instance);
            else Object.DestroyImmediate(instance);
        }
    }
}
