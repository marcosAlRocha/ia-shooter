using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Menu Vanguard/Setup/Enemies: dados (comum, blindado, concreto, barril), materiais, prefabs
    /// em Prefabs/Enemies e instâncias de demonstração em "--- Demo ---". Idempotente.
    /// Pré-requisitos: Vanguard/Setup/Core (evento GoldDropped) e Vanguard/Setup/Damage (SOs base).
    /// </summary>
    public static class EnemySetup
    {
        private const string DATA_FOLDER = "Assets/_Project/ScriptableObjects/Enemies";
        private const string COMMON_DATA_PATH = DATA_FOLDER + "/Enemy_Common.asset";
        private const string ARMORED_DATA_PATH = DATA_FOLDER + "/Enemy_Armored.asset";
        private const string CONCRETE_DATA_PATH = DATA_FOLDER + "/Obstacle_Concrete.asset";
        private const string BARREL_DATA_PATH = DATA_FOLDER + "/Barrel_Explosive.asset";
        private const string GOLD_EVENT_PATH = "Assets/_Project/ScriptableObjects/Events/GoldDropped.asset";

        public const string COMMON_PREFAB_PATH = "Assets/_Project/Prefabs/Enemies/Enemy_Common.prefab";
        public const string ARMORED_PREFAB_PATH = "Assets/_Project/Prefabs/Enemies/Enemy_Armored.prefab";
        public const string CONCRETE_PREFAB_PATH = "Assets/_Project/Prefabs/Enemies/ConcreteObstacle.prefab";
        public const string BARREL_PREFAB_PATH = "Assets/_Project/Prefabs/Enemies/ExplosiveBarrel.prefab";

        private const string SCENE_PATH = "Assets/_Project/Scenes/MainScene.unity";
        private const string DEMO_ROOT = "--- Demo ---";

        [MenuItem("Vanguard/Setup/Enemies")]
        public static void Apply()
        {
            EnemyDataSO common = LoadOrCreate<EnemyDataSO>(COMMON_DATA_PATH, null);
            EnemyDataSO armored = LoadOrCreate<EnemyDataSO>(ARMORED_DATA_PATH, d =>
            {
                // Blindado: muita vida, lento, dano de contato alto e ouro maior. Exige foco de fogo.
                d.maxHealth = 100f; d.moveSpeed = 1.2f; d.contactDamage = 8; d.goldDrop = 5;
            });
            ObstacleDataSO concrete = AssetDatabase.LoadAssetAtPath<ObstacleDataSO>(CONCRETE_DATA_PATH);
            BarrelDataSO barrel = LoadOrCreate<BarrelDataSO>(BARREL_DATA_PATH, null);
            if (common != null) EditorUtility.SetDirty(common);

            Material commonMaterial = WeaponSetup.CreateMaterial("Assets/_Project/Materials/Enemy_Placeholder.mat",
                "Universal Render Pipeline/Lit", new Color(0.85f, 0.15f, 0.15f));
            Material armoredMaterial = WeaponSetup.CreateMaterial("Assets/_Project/Materials/Enemy_Armored.mat",
                "Universal Render Pipeline/Lit", new Color(0.35f, 0.07f, 0.12f));
            Material concreteMaterial = WeaponSetup.CreateMaterial("Assets/_Project/Materials/Concrete_Placeholder.mat",
                "Universal Render Pipeline/Lit", new Color(0.55f, 0.55f, 0.58f));
            Material barrelMaterial = WeaponSetup.CreateMaterial("Assets/_Project/Materials/Barrel.mat",
                "Universal Render Pipeline/Lit", new Color(1f, 0.42f, 0.05f));

            CreateEnemyPrefab(COMMON_PREFAB_PATH, common, commonMaterial, 0.9f);
            CreateEnemyPrefab(ARMORED_PREFAB_PATH, armored, armoredMaterial, 1.5f);
            CreateConcretePrefab(concrete, concreteMaterial);
            CreateBarrelPrefab(barrel, barrelMaterial);

            PlaceDemoEnemies();

            AssetDatabase.SaveAssets();
            Debug.Log("[Vanguard] Setup dos inimigos concluído (dados, prefabs e demonstração).");
        }

        // ---------------------------------------------------------------- Dados

        private static T LoadOrCreate<T>(string path, System.Action<T> initialize) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            initialize?.Invoke(asset); // só na criação: ajustes manuais do designer nunca são sobrescritos
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // ---------------------------------------------------------------- Prefabs

        private static GameObject CreateBody(string name, PrimitiveType type, string layer, Material material,
            Vector3 size, float baseHeight)
        {
            GameObject root = new GameObject(name);
            root.layer = LayerMask.NameToLayer(layer);

            GameObject visual = GameObject.CreatePrimitive(type);
            visual.name = "Visual";
            visual.layer = root.layer;
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, baseHeight + size.y * 0.5f, 0f);
            visual.transform.localScale = size;

            MeshRenderer renderer = visual.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            BoxCollider box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, baseHeight + size.y * 0.5f, 0f);
            box.size = size;
            return root;
        }

        private static TextMeshPro AddLabel(GameObject root, float height, float fontSize)
        {
            GameObject labelObject = new GameObject("HealthLabel");
            labelObject.layer = root.layer;
            labelObject.transform.SetParent(root.transform, false);
            labelObject.transform.localPosition = new Vector3(0f, height, 0f);
            labelObject.transform.localRotation = Quaternion.Euler(50f, 0f, 0f);

            TextMeshPro label = labelObject.AddComponent<TextMeshPro>();
            label.text = "0";
            label.fontSize = fontSize;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.sizeDelta = new Vector2(3f, 1f);
            return label;
        }

        private static void CreateEnemyPrefab(string path, EnemyDataSO data, Material material, float size)
        {
            GameObject enemy = CreateBody(System.IO.Path.GetFileNameWithoutExtension(path), PrimitiveType.Cube,
                ProjectLayers.ENEMIES, material, new Vector3(size, size, size), 0f);
            BoxCollider box = enemy.GetComponent<BoxCollider>();
            TextMeshPro label = AddLabel(enemy, size + 0.6f, 6f);

            ContactDamage contact = enemy.AddComponent<ContactDamage>();
            SerializedObject contactSo = new SerializedObject(contact);
            contactSo.FindProperty("data").objectReferenceValue = data;
            contactSo.FindProperty("triggerCollider").objectReferenceValue = box;
            contactSo.ApplyModifiedPropertiesWithoutUndo();

            EnemyBase enemyBase = enemy.AddComponent<EnemyBase>();
            SerializedObject so = new SerializedObject(enemyBase);
            so.FindProperty("data").objectReferenceValue = data;
            so.FindProperty("contact").objectReferenceValue = contact;
            so.FindProperty("triggerCollider").objectReferenceValue = box;
            so.FindProperty("healthLabel").objectReferenceValue = label;
            so.FindProperty("goldDropped").objectReferenceValue = AssetDatabase.LoadAssetAtPath<IntEventSO>(GOLD_EVENT_PATH);
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(enemy, path);
            Object.DestroyImmediate(enemy);
        }

        private static void CreateConcretePrefab(ObstacleDataSO data, Material material)
        {
            GameObject obstacle = CreateBody("ConcreteObstacle", PrimitiveType.Cube, ProjectLayers.OBSTACLES,
                material, new Vector3(3f, 1.5f, 1.5f), 0f);
            BoxCollider box = obstacle.GetComponent<BoxCollider>();

            CrushObstacle crush = obstacle.AddComponent<CrushObstacle>();
            SerializedObject so = new SerializedObject(crush);
            so.FindProperty("data").objectReferenceValue = data;
            so.FindProperty("triggerCollider").objectReferenceValue = box;
            so.ApplyModifiedPropertiesWithoutUndo();

            obstacle.AddComponent<LaneMover>(); // estático na pista: só acompanha a rolagem do mundo

            PrefabUtility.SaveAsPrefabAsset(obstacle, CONCRETE_PREFAB_PATH);
            Object.DestroyImmediate(obstacle);
        }

        private static void CreateBarrelPrefab(BarrelDataSO data, Material material)
        {
            GameObject barrel = CreateBody("ExplosiveBarrel", PrimitiveType.Cylinder, ProjectLayers.OBSTACLES,
                material, new Vector3(0.9f, 0.8f, 0.9f), 0f);
            barrel.tag = ProjectSetup.TAG_BARREL;
            BoxCollider box = barrel.GetComponent<BoxCollider>();
            // O cilindro primitivo tem altura 2*scale.y (1,6 m aqui); sobe o visual e o trigger para apoiar no chão.
            barrel.transform.Find("Visual").localPosition = new Vector3(0f, 0.8f, 0f);
            box.center = new Vector3(0f, 0.8f, 0f);
            box.size = new Vector3(0.9f, 1.6f, 0.9f);

            ExplosiveBarrel explosive = barrel.AddComponent<ExplosiveBarrel>();
            SerializedObject so = new SerializedObject(explosive);
            so.FindProperty("data").objectReferenceValue = data;
            so.FindProperty("triggerCollider").objectReferenceValue = box;
            so.ApplyModifiedPropertiesWithoutUndo();

            barrel.AddComponent<LaneMover>();

            PrefabUtility.SaveAsPrefabAsset(barrel, BARREL_PREFAB_PATH);
            Object.DestroyImmediate(barrel);
        }

        // ---------------------------------------------------------------- Demonstração

        private static void PlaceDemoEnemies()
        {
            Scene scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);

            if (Object.FindFirstObjectByType<EnemyBase>() == null)
            {
                GameObject root = null;
                foreach (GameObject go in scene.GetRootGameObjects())
                {
                    if (go.name == DEMO_ROOT) { root = go; break; }
                }

                if (root == null) root = new GameObject(DEMO_ROOT);

                SpawnDemo(COMMON_PREFAB_PATH, "Demo_EnemyCommon", new Vector3(-1.5f, 0f, 30f), scene, root.transform);
                SpawnDemo(ARMORED_PREFAB_PATH, "Demo_EnemyArmored", new Vector3(2f, 0f, 38f), scene, root.transform);
                SpawnDemo(BARREL_PREFAB_PATH, "Demo_Barrel", new Vector3(-3f, 0f, 22f), scene, root.transform);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void SpawnDemo(string prefabPath, string name, Vector3 position, Scene scene, Transform parent)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = name;
            instance.transform.SetParent(parent, false);
            instance.transform.position = position;
        }
    }
}
