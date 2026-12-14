using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Vanguard.Tests
{
    /// <summary>
    /// Base dos testes de combate: PoolManager, tropa de 10 soldados em (0,0,0) com trigger e Rigidbody
    /// kinematic, limpeza de singletons e da rolagem do mundo.
    /// </summary>
    public abstract class CombatFixture
    {
        protected GameObject PoolHost;
        protected PoolManager Pool;
        protected GameObject SoldierPrefab;
        protected GameObject SquadHost;
        protected SquadManager Squad;
        protected readonly List<Object> Extras = new List<Object>();

        [SetUp]
        public void BaseSetUp()
        {
            WorldScroll.Speed = 0f;

            PoolHost = new GameObject("PoolManagerTest");
            Pool = PoolHost.AddComponent<PoolManager>();

            SoldierPrefab = new GameObject("SoldierTest");
            SoldierPrefab.SetActive(false);

            SquadHost = new GameObject("SquadTest");
            SquadHost.layer = LayerMask.NameToLayer(ProjectLayers.SQUAD);
            Rigidbody body = SquadHost.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            BoxCollider box = SquadHost.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(2f, 1f, 2f);

            SquadHost.SetActive(false);
            Squad = SquadHost.AddComponent<SquadManager>();
            Squad.Configure(SoldierPrefab, null, 10);
            SquadHost.SetActive(true);
        }

        [TearDown]
        public void BaseTearDown()
        {
            WorldScroll.Speed = 0f;
            foreach (Object o in Extras) Object.DestroyImmediate(o);
            Extras.Clear();
            Object.DestroyImmediate(SquadHost);
            Object.DestroyImmediate(PoolHost);
            Object.DestroyImmediate(SoldierPrefab);
        }

        protected static void SetField(object target, string name, object value)
        {
            target.GetType()
                .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(target, value);
        }

        protected T Track<T>(T obj) where T : Object
        {
            Extras.Add(obj);
            return obj;
        }

        /// <summary>Protótipo inativo de inimigo (cubo trigger na layer Enemies) pronto para o pool.</summary>
        protected GameObject CreateEnemyPrefab(EnemyDataSO data, out ContactDamage contact)
        {
            GameObject go = Track(new GameObject("EnemyPrefabTest"));
            go.layer = LayerMask.NameToLayer(ProjectLayers.ENEMIES);
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = Vector3.one;

            go.SetActive(false);
            contact = go.AddComponent<ContactDamage>();
            SetField(contact, "data", data);
            SetField(contact, "triggerCollider", box);

            EnemyBase enemy = go.AddComponent<EnemyBase>();
            SetField(enemy, "data", data);
            SetField(enemy, "contact", contact);
            SetField(enemy, "triggerCollider", box);
            return go;
        }

        protected EnemyDataSO CreateEnemyData(float health = 20f, float speed = 2f, int contactDamage = 3, int gold = 2)
        {
            EnemyDataSO data = ScriptableObject.CreateInstance<EnemyDataSO>();
            data.maxHealth = health;
            data.moveSpeed = speed;
            data.contactDamage = contactDamage;
            data.goldDrop = gold;
            return Track(data);
        }

        protected EnemyBase SpawnEnemy(GameObject prefab, Vector3 position, float healthMult = 1f,
            float speedMult = 1f, float goldMult = 1f)
        {
            GameObject instance = Pool.Get(prefab, position, Quaternion.identity);
            Assert.IsTrue(EnemyBase.TryGet(instance, out EnemyBase enemy), "EnemyBase deve estar no lookup do pool.");
            enemy.Spawn(position, healthMult, speedMult, goldMult);
            return enemy;
        }

        /// <summary>Protótipo inativo de barril (cubo trigger na layer Obstacles).</summary>
        protected GameObject CreateBarrelPrefab(BarrelDataSO data)
        {
            GameObject go = Track(new GameObject("BarrelPrefabTest"));
            go.layer = LayerMask.NameToLayer(ProjectLayers.OBSTACLES);
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = Vector3.one;

            go.SetActive(false);
            ExplosiveBarrel barrel = go.AddComponent<ExplosiveBarrel>();
            barrel.Data = data;
            SetField(barrel, "triggerCollider", box);
            return go;
        }

        protected BarrelDataSO CreateBarrelData(float health = 10f, float radius = 3.5f, float damage = 30f, int squadDamage = 5)
        {
            BarrelDataSO data = ScriptableObject.CreateInstance<BarrelDataSO>();
            data.health = health;
            data.explosionRadius = radius;
            data.explosionDamage = damage;
            data.squadDamage = squadDamage;
            return Track(data);
        }

        /// <summary>Protótipo inativo de portão (trigger na layer Gates).</summary>
        protected GameObject CreateGatePrefab()
        {
            GameObject go = Track(new GameObject("GatePrefabTest"));
            go.layer = LayerMask.NameToLayer(ProjectLayers.GATES);
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(4f, 2f, 1f);

            go.SetActive(false);
            go.AddComponent<LaneMover>();
            MathGate gate = go.AddComponent<MathGate>();
            SetField(gate, "triggerCollider", box);
            return go;
        }

        protected GameObject CreateConcretePrefab()
        {
            GameObject go = Track(new GameObject("ConcretePrefabTest"));
            go.layer = LayerMask.NameToLayer(ProjectLayers.OBSTACLES);
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(3f, 1.5f, 1.5f);

            go.SetActive(false);
            go.AddComponent<LaneMover>();
            CrushObstacle obstacle = go.AddComponent<CrushObstacle>();
            obstacle.Data = Track(ScriptableObject.CreateInstance<ObstacleDataSO>());
            SetField(obstacle, "triggerCollider", box);
            return go;
        }

        protected GameObject CreateCratePrefab()
        {
            GameObject go = Track(new GameObject("CratePrefabTest"));
            go.layer = LayerMask.NameToLayer(ProjectLayers.OBSTACLES);
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(1.6f, 1.2f, 1.6f);

            go.SetActive(false);
            go.AddComponent<LaneMover>();
            WeaponCrate crate = go.AddComponent<WeaponCrate>();
            SetField(crate, "triggerCollider", box);
            return go;
        }

        protected GameObject CreateBossPrefab(BossDataSO data)
        {
            GameObject go = Track(new GameObject("BossPrefabTest"));
            go.layer = LayerMask.NameToLayer(ProjectLayers.ENEMIES);
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(BossController.LANE_HALF_WIDTH * 2f, 2.5f, 2f);

            go.SetActive(false);
            BossController boss = go.AddComponent<BossController>();
            boss.Data = data;
            SetField(boss, "triggerCollider", box);
            return go;
        }
    }
}
