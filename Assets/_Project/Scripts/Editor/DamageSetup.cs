using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Menu Vanguard/Setup/Damage: cria os ScriptableObjects de balanceamento (inimigo comum e
    /// obstáculo de concreto), um material por tipo e hazards de demonstração em "--- Demo ---".
    /// Idempotente. Os prefabs definitivos de inimigos entram no Epic 3.
    /// </summary>
    public static class DamageSetup
    {
        private const string DATA_FOLDER = "Assets/_Project/ScriptableObjects/Enemies";
        private const string ENEMY_DATA_PATH = DATA_FOLDER + "/Enemy_Common.asset";
        private const string OBSTACLE_DATA_PATH = DATA_FOLDER + "/Obstacle_Concrete.asset";
        private const string ENEMY_MATERIAL_PATH = "Assets/_Project/Materials/Enemy_Placeholder.mat";
        private const string CONCRETE_MATERIAL_PATH = "Assets/_Project/Materials/Concrete_Placeholder.mat";
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainScene.unity";
        private const string DEMO_ROOT = "--- Demo ---";

        [MenuItem("Vanguard/Setup/Damage")]
        public static void Apply()
        {
            if (!AssetDatabase.IsValidFolder(DATA_FOLDER))
            {
                AssetDatabase.CreateFolder("Assets/_Project/ScriptableObjects", "Enemies");
            }

            EnemyDataSO enemyData = LoadOrCreate<EnemyDataSO>(ENEMY_DATA_PATH);
            ObstacleDataSO obstacleData = LoadOrCreate<ObstacleDataSO>(OBSTACLE_DATA_PATH);
            Material enemyMaterial = CreateMaterial(ENEMY_MATERIAL_PATH, new Color(0.85f, 0.15f, 0.15f));
            Material concreteMaterial = CreateMaterial(CONCRETE_MATERIAL_PATH, new Color(0.55f, 0.55f, 0.58f));

            PlaceDemoHazards(enemyData, obstacleData, enemyMaterial, concreteMaterial);

            AssetDatabase.SaveAssets();
            Debug.Log("[Vanguard] Setup de dano concluído (EnemyDataSO, ObstacleDataSO, hazards de demonstração).");
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static Material CreateMaterial(string path, Color color)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.1f);
            material.enableInstancing = true; // CLAUDE.md §3.6
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void PlaceDemoHazards(EnemyDataSO enemyData, ObstacleDataSO obstacleData,
            Material enemyMaterial, Material concreteMaterial)
        {
            Scene scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);

            if (Object.FindFirstObjectByType<ContactDamage>() == null)
            {
                GameObject root = FindOrCreateRoot(scene, DEMO_ROOT);

                GameObject enemy = CreateHazard("Demo_Enemy", PrimitiveType.Cube, ProjectLayers.ENEMIES,
                    new Vector3(-2f, 0.5f, 24f), new Vector3(1.2f, 1f, 1.2f), enemyMaterial, root.transform);
                ContactDamage contact = enemy.AddComponent<ContactDamage>();
                Wire(contact, "data", enemyData, "triggerCollider", enemy.GetComponent<Collider>());

                GameObject obstacle = CreateHazard("Demo_Concrete", PrimitiveType.Cube, ProjectLayers.OBSTACLES,
                    new Vector3(2f, 0.75f, 32f), new Vector3(3f, 1.5f, 1.5f), concreteMaterial, root.transform);
                CrushObstacle crush = obstacle.AddComponent<CrushObstacle>();
                Wire(crush, "data", obstacleData, "triggerCollider", obstacle.GetComponent<Collider>());
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static GameObject CreateHazard(string name, PrimitiveType type, string layerName,
            Vector3 position, Vector3 scale, Material material, Transform parent)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.layer = LayerMask.NameToLayer(layerName);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = scale;

            Collider collider = go.GetComponent<Collider>();
            collider.isTrigger = true;

            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        private static void Wire(Component component, string dataField, Object data, string colliderField, Object collider)
        {
            SerializedObject so = new SerializedObject(component);
            so.FindProperty(dataField).objectReferenceValue = data;
            so.FindProperty(colliderField).objectReferenceValue = collider;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject FindOrCreateRoot(Scene scene, string name)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == name) return go;
            }

            return new GameObject(name);
        }
    }
}
