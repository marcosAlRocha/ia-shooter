using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Vanguard.Tests
{
    /// <summary>Valida os assets gerados por Vanguard/Setup/Boss.</summary>
    public class BossAssetTests
    {
        private const string PREFAB = "Assets/_Project/Prefabs/Enemies/Boss.prefab";
        private const string DATA = "Assets/_Project/ScriptableObjects/Enemies/Boss_Default.asset";

        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.NotNull(asset, $"Asset ausente: {path}. Rode Vanguard/Setup/Boss.");
            return asset;
        }

        [Test]
        public void BossData_IsMuchTougherThanTheArmoredEnemy()
        {
            BossDataSO boss = Load<BossDataSO>(DATA);
            EnemyDataSO armored = Load<EnemyDataSO>("Assets/_Project/ScriptableObjects/Enemies/Enemy_Armored.asset");

            Assert.Greater(boss.baseHealth, armored.maxHealth * 3f);
            Assert.Greater(boss.approachSpeed, 0f);
            Assert.Greater(boss.goldReward, armored.goldDrop);
        }

        [Test]
        public void BossPrefab_CoversTheWholeLane_OnEnemiesLayer_WithoutPhysicsBody()
        {
            GameObject prefab = Load<GameObject>(PREFAB);
            BoxCollider box = prefab.GetComponent<BoxCollider>();

            Assert.AreEqual(LayerMask.NameToLayer(ProjectLayers.ENEMIES), prefab.layer);
            Assert.IsTrue(box.isTrigger);
            Assert.GreaterOrEqual(box.size.x, BossController.LANE_HALF_WIDTH * 2f, "Ocupa X = -4,5..+4,5.");
            Assert.IsNull(prefab.GetComponent<Rigidbody>());
            Assert.NotNull(prefab.GetComponent<BossController>());
        }

        [Test]
        public void BossPrefab_HasAllEventsAndLabelWired()
        {
            SerializedObject so = new SerializedObject(Load<GameObject>(PREFAB).GetComponent<BossController>());

            foreach (string field in new[]
                     { "data", "triggerCollider", "healthLabel", "bossSpawned", "bossDefeated", "bossHealthChanged", "goldDropped" })
            {
                Assert.NotNull(so.FindProperty(field).objectReferenceValue, $"Campo '{field}' sem referência.");
            }
        }

        [Test]
        public void BossMaterial_HasGpuInstancing()
        {
            Assert.IsTrue(Load<Material>("Assets/_Project/Materials/Boss.mat").enableInstancing);
        }

        [Test]
        public void GameManager_IsWiredToBossEvents_InMainScene()
        {
            string sceneText = System.IO.File.ReadAllText(
                System.IO.Path.Combine(Application.dataPath, "_Project/Scenes/MainScene.unity"));

            StringAssert.Contains("bossSpawned: {fileID: 11400000", sceneText);
            StringAssert.Contains("bossDefeated: {fileID: 11400000", sceneText);
        }
    }
}
