using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    public class ProjectileTests
    {
        private GameObject poolHost;
        private PoolManager pool;
        private GameObject projectilePrefab;
        private readonly List<UnityEngine.Object> extras = new List<UnityEngine.Object>();

        [SetUp]
        public void SetUp()
        {
            poolHost = new GameObject("PoolManagerTest");
            pool = poolHost.AddComponent<PoolManager>();

            projectilePrefab = new GameObject("ProjectileTest");
            projectilePrefab.AddComponent<Projectile>();
            projectilePrefab.SetActive(false);
            pool.Register(projectilePrefab, 4, 400);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object o in extras) UnityEngine.Object.DestroyImmediate(o);
            extras.Clear();
            UnityEngine.Object.DestroyImmediate(poolHost);
            UnityEngine.Object.DestroyImmediate(projectilePrefab);
        }

        private TestTarget Target(string layer, Vector3 position, bool blocks = true, float size = 1.5f)
        {
            TestTarget t = TestTarget.Create(layer, position, blocks, size);
            extras.Add(t.gameObject);
            return t;
        }

        private Projectile Launch(Vector3 origin, float damage, float speed, float range, float splash = 0f)
        {
            GameObject go = pool.Get(projectilePrefab, origin, Quaternion.identity);
            Assert.IsTrue(Projectile.TryGet(go, out Projectile p));
            p.Launch(Vector3.forward, damage, speed, range, splash);
            return p;
        }

        private static void Run(Projectile p, float dt, int maxSteps)
        {
            for (int i = 0; i < maxSteps && p.IsActive; i++) p.Tick(dt);
        }

        [UnityTest]
        public IEnumerator Hit_BlockingTarget_AppliesDamage_AndReturnsToPool()
        {
            TestTarget enemy = Target(ProjectLayers.ENEMIES, new Vector3(0f, 0f, 5f));
            yield return new WaitForFixedUpdate();

            Projectile p = Launch(Vector3.zero, 12f, 30f, 25f);
            Run(p, 0.05f, 40);

            Assert.AreEqual(12f, enemy.damageTaken);
            Assert.AreEqual(1, enemy.hits);
            Assert.IsFalse(p.IsActive);
            Assert.IsFalse(p.gameObject.activeSelf, "Deve voltar ao pool (desativado).");
        }

        [UnityTest]
        public IEnumerator Hit_ClosestTargetFirst_ProjectileStopsThere()
        {
            TestTarget near = Target(ProjectLayers.ENEMIES, new Vector3(0f, 0f, 5f));
            TestTarget far = Target(ProjectLayers.ENEMIES, new Vector3(0f, 0f, 8f));
            yield return new WaitForFixedUpdate();

            Projectile p = Launch(Vector3.zero, 10f, 200f, 25f); // passo grande cobre os dois alvos
            Run(p, 0.1f, 5);

            Assert.AreEqual(1, near.hits);
            Assert.AreEqual(0, far.hits);
        }

        [UnityTest]
        public IEnumerator NonBlockingTarget_IsCrossed_AndNextOneIsHit()
        {
            TestTarget gate = Target(ProjectLayers.GATES, new Vector3(0f, 0f, 5f), blocks: false);
            TestTarget enemy = Target(ProjectLayers.ENEMIES, new Vector3(0f, 0f, 9f));
            yield return new WaitForFixedUpdate();

            Projectile p = Launch(Vector3.zero, 10f, 30f, 25f);
            Run(p, 0.05f, 60);

            Assert.AreEqual(0, gate.hits);
            Assert.AreEqual(1, enemy.hits);
        }

        [UnityTest]
        public IEnumerator FastProjectile_DoesNotTunnelThroughThinTarget()
        {
            TestTarget thin = Target(ProjectLayers.ENEMIES, new Vector3(0f, 0f, 10f), size: 0.1f);
            yield return new WaitForFixedUpdate();

            Projectile p = Launch(Vector3.zero, 5f, 1000f, 25f); // 100 m por frame de 0,1 s
            Run(p, 0.1f, 3);

            Assert.AreEqual(1, thin.hits);
        }

        [UnityTest]
        public IEnumerator UnregisteredCollider_IsIgnored()
        {
            GameObject ghost = new GameObject("Ghost");
            ghost.layer = LayerMask.NameToLayer(ProjectLayers.ENEMIES);
            ghost.transform.position = new Vector3(0f, 0f, 5f);
            ghost.AddComponent<BoxCollider>().isTrigger = true;
            extras.Add(ghost);
            yield return new WaitForFixedUpdate();

            Projectile p = Launch(Vector3.zero, 10f, 30f, 12f);
            Run(p, 0.05f, 100);

            Assert.IsFalse(p.IsActive);
            Assert.AreEqual(12f, p.TraveledDistance, 0.01f, "Atravessa e só some no alcance.");
        }

        [UnityTest]
        public IEnumerator Range_DespawnsAfterMaxDistance()
        {
            yield return null;

            Projectile p = Launch(Vector3.zero, 10f, 30f, 25f);
            Run(p, 0.05f, 200);

            Assert.IsFalse(p.IsActive);
            Assert.AreEqual(25f, p.TraveledDistance, 0.01f);
        }

        [UnityTest]
        public IEnumerator Splash_DamagesEveryoneInRadius_OnlyOnce_AndSkipsOutsiders()
        {
            TestTarget a = Target(ProjectLayers.ENEMIES, new Vector3(0f, 0f, 10f));
            TestTarget b = Target(ProjectLayers.ENEMIES, new Vector3(1.5f, 0f, 10f));
            TestTarget outside = Target(ProjectLayers.ENEMIES, new Vector3(12f, 0f, 10f));
            yield return new WaitForFixedUpdate();

            Projectile rocket = Launch(Vector3.zero, 40f, 30f, 25f, splash: 3f);
            Run(rocket, 0.05f, 60);

            Assert.AreEqual(40f, a.damageTaken);
            Assert.AreEqual(40f, b.damageTaken);
            Assert.AreEqual(1, a.hits);
            Assert.AreEqual(0, outside.hits);
        }

        [UnityTest]
        public IEnumerator Splash_DoesNotAffectSquadLayer()
        {
            TestTarget friendly = Target(ProjectLayers.SQUAD, new Vector3(0.5f, 0f, 10f));
            TestTarget enemy = Target(ProjectLayers.ENEMIES, new Vector3(0f, 0f, 10f));
            yield return new WaitForFixedUpdate();

            Projectile rocket = Launch(Vector3.zero, 40f, 30f, 25f, splash: 3f);
            Run(rocket, 0.05f, 60);

            Assert.AreEqual(1, enemy.hits);
            Assert.AreEqual(0, friendly.hits);
        }

        [UnityTest]
        public IEnumerator Projectiles_300Active_AllocateNothing()
        {
            // Alvo bloqueante longe: força o caminho de RaycastNonAlloc sem encerrar os projéteis.
            Target(ProjectLayers.ENEMIES, new Vector3(0f, 0f, 200f));
            yield return new WaitForFixedUpdate();

            List<Projectile> projectiles = new List<Projectile>(300);
            for (int i = 0; i < 300; i++)
            {
                projectiles.Add(Launch(new Vector3(i * 0.01f, 0f, 0f), 5f, 10f, 100f));
            }

            for (int w = 0; w < 10; w++)
            {
                for (int i = 0; i < projectiles.Count; i++) projectiles[i].Tick(0.016f); // aquecimento
            }

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int w = 0; w < 30; w++)
            {
                for (int i = 0; i < projectiles.Count; i++) projectiles[i].Tick(0.016f);
            }

            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(300, projectiles.FindAll(p => p.IsActive).Count);
            Assert.AreEqual(0L, allocated, "300 projéteis ativos não podem gerar GC Alloc.");
        }
    }
}
