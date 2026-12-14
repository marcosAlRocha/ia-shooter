using UnityEngine;

namespace Vanguard.Tests
{
    /// <summary>Alvo de projétil para testes: contabiliza dano e registra o collider.</summary>
    public sealed class TestTarget : MonoBehaviour, IProjectileTarget
    {
        public bool blocks = true;
        public float damageTaken;
        public int hits;
        private Collider cachedCollider;

        public bool BlocksProjectiles => blocks;

        public void ApplyProjectileDamage(float damage, Vector3 point)
        {
            damageTaken += damage;
            hits++;
        }

        private void OnEnable()
        {
            cachedCollider = GetComponent<Collider>();
            ProjectileTargets.Register(cachedCollider, this);
        }

        private void OnDisable()
        {
            ProjectileTargets.Unregister(cachedCollider);
        }

        public static TestTarget Create(string layer, Vector3 position, bool blocksProjectiles = true, float size = 1.5f)
        {
            GameObject go = new GameObject($"Target_{position}");
            go.layer = LayerMask.NameToLayer(layer);
            go.transform.position = position;
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(size, size, size);
            TestTarget target = go.AddComponent<TestTarget>();
            target.blocks = blocksProjectiles;
            return target;
        }
    }
}
