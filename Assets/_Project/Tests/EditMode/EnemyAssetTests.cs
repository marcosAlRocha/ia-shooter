using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Vanguard.Tests
{
    /// <summary>Valida os assets gerados por Vanguard/Setup/Enemies e as regras de pool dos scripts.</summary>
    public class EnemyAssetTests
    {
        private const string DATA = "Assets/_Project/ScriptableObjects/Enemies/";
        private const string PREFABS = "Assets/_Project/Prefabs/Enemies/";

        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.NotNull(asset, $"Asset ausente: {path}. Rode Vanguard/Setup/Enemies.");
            return asset;
        }

        [Test]
        public void Armored_HasMuchMoreHealth_IsSlower_HitsHarder_AndPaysMore()
        {
            EnemyDataSO common = Load<EnemyDataSO>(DATA + "Enemy_Common.asset");
            EnemyDataSO armored = Load<EnemyDataSO>(DATA + "Enemy_Armored.asset");

            Assert.GreaterOrEqual(armored.maxHealth, common.maxHealth * 5f, "Exige foco de fogo.");
            Assert.Less(armored.moveSpeed, common.moveSpeed);
            Assert.Greater(armored.contactDamage, common.contactDamage);
            Assert.Greater(armored.goldDrop, common.goldDrop);
        }

        [TestCase("Enemy_Common.prefab")]
        [TestCase("Enemy_Armored.prefab")]
        public void EnemyPrefabs_AreWiredAndPhysicsFree(string file)
        {
            GameObject prefab = Load<GameObject>(PREFABS + file);

            Assert.AreEqual(LayerMask.NameToLayer(ProjectLayers.ENEMIES), prefab.layer);
            Assert.NotNull(prefab.GetComponent<EnemyBase>());
            Assert.NotNull(prefab.GetComponent<ContactDamage>());
            Assert.IsNull(prefab.GetComponent<Rigidbody>(), "Sem física individual.");
            Assert.IsTrue(prefab.GetComponent<Collider>().isTrigger);

            SerializedObject so = new SerializedObject(prefab.GetComponent<EnemyBase>());
            Assert.NotNull(so.FindProperty("data").objectReferenceValue);
            Assert.NotNull(so.FindProperty("contact").objectReferenceValue);
            Assert.NotNull(so.FindProperty("triggerCollider").objectReferenceValue);
            Assert.NotNull(so.FindProperty("goldDropped").objectReferenceValue, "Evento GoldDropped ligado.");
        }

        [Test]
        public void ConcretePrefab_IsStaticObstacle_ThatCrushes()
        {
            GameObject prefab = Load<GameObject>(PREFABS + "ConcreteObstacle.prefab");

            Assert.AreEqual(LayerMask.NameToLayer(ProjectLayers.OBSTACLES), prefab.layer);
            Assert.NotNull(prefab.GetComponent<CrushObstacle>());
            Assert.NotNull(prefab.GetComponent<LaneMover>());
            Assert.IsNull(prefab.GetComponent<EnemyBase>(), "Concreto não se move por conta própria.");
            Assert.AreEqual(0f, prefab.GetComponent<LaneMover>().OwnSpeed);
        }

        [Test]
        public void BarrelPrefab_HasBarrelTag_AndExplosiveBehaviour()
        {
            GameObject prefab = Load<GameObject>(PREFABS + "ExplosiveBarrel.prefab");

            Assert.AreEqual(LayerMask.NameToLayer(ProjectLayers.OBSTACLES), prefab.layer);
            Assert.AreEqual("Barrel", prefab.tag);
            Assert.NotNull(prefab.GetComponent<ExplosiveBarrel>());
            Assert.NotNull(prefab.GetComponent<LaneMover>());
        }

        [Test]
        public void BarrelData_HasExplosionParameters()
        {
            BarrelDataSO data = Load<BarrelDataSO>(DATA + "Barrel_Explosive.asset");

            Assert.Greater(data.explosionRadius, 0f);
            Assert.Greater(data.explosionDamage, 0f);
            Assert.Greater(data.health, 0f);
        }

        [TestCase("Enemy_Placeholder")]
        [TestCase("Enemy_Armored")]
        [TestCase("Concrete_Placeholder")]
        [TestCase("Barrel")]
        public void Materials_HaveGpuInstancing(string name)
        {
            Material material = Load<Material>($"Assets/_Project/Materials/{name}.mat");

            Assert.IsTrue(material.enableInstancing);
        }

        // ---- Nascem e morrem só via pool
        [TestCase("Enemies")]
        [TestCase("Gates")]
        [TestCase("Squad")]
        public void GameplayScripts_NeverCallInstantiateOrDestroy(string folder)
        {
            string root = Path.Combine(Application.dataPath, "_Project", "Scripts", folder);
            Regex forbidden = new Regex(@"\b(Instantiate|Destroy|DestroyImmediate)\s*\(");

            foreach (string file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
            {
                string code = File.ReadAllText(file);
                Assert.IsFalse(forbidden.IsMatch(code), $"{Path.GetFileName(file)} chama Instantiate/Destroy fora do pool.");
            }
        }
    }
}
