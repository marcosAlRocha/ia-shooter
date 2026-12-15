using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Menu Vanguard/Setup/Weapons: presets de arma (Rifle, Shotgun, Minigun, RocketLauncher),
    /// prefabs de projétil e de caixote e atirador na tropa. Idempotente.
    /// </summary>
    public static class WeaponSetup
    {
        private const string WEAPONS_FOLDER = "Assets/_Project/ScriptableObjects/Weapons";
        public const string RIFLE_PATH = WEAPONS_FOLDER + "/Rifle.asset";
        public const string SHOTGUN_PATH = WEAPONS_FOLDER + "/Shotgun.asset";
        public const string MINIGUN_PATH = WEAPONS_FOLDER + "/Minigun.asset";
        public const string ROCKET_PATH = WEAPONS_FOLDER + "/RocketLauncher.asset";

        private const string BULLET_PREFAB_PATH = "Assets/_Project/Prefabs/Squad/Projectile.prefab";
        private const string PELLET_PREFAB_PATH = "Assets/_Project/Prefabs/Squad/Pellet.prefab";
        private const string TRACER_PREFAB_PATH = "Assets/_Project/Prefabs/Squad/Tracer.prefab";
        private const string ROCKET_PREFAB_PATH = "Assets/_Project/Prefabs/Squad/Rocket.prefab";
        private const string CRATE_PREFAB_PATH = "Assets/_Project/Prefabs/Gates/WeaponCrate.prefab";
        private const string BULLET_MATERIAL_PATH = "Assets/_Project/Materials/Projectile.mat";
        private const string PELLET_MATERIAL_PATH = "Assets/_Project/Materials/Pellet.mat";
        private const string TRACER_MATERIAL_PATH = "Assets/_Project/Materials/Tracer.mat";
        private const string ROCKET_MATERIAL_PATH = "Assets/_Project/Materials/Rocket.mat";
        private const string CRATE_MATERIAL_PATH = "Assets/_Project/Materials/Crate.mat";

        [MenuItem("Vanguard/Setup/Weapons")]
        public static void Apply()
        {
            // Cada arma tem um projétil de forma e cor próprias (o eixo Z da escala é o sentido do tiro):
            // Rifle: bala amarela alongada | Shotgun: bolinha vermelha | Minigun: traçante ciano fino | Rocket: míssil laranja grande.
            GameObject bullet = CreateProjectilePrefab(BULLET_PREFAB_PATH, BULLET_MATERIAL_PATH,
                new Color(1f, 0.9f, 0.2f), new Vector3(0.12f, 0.12f, 0.45f));
            GameObject pellet = CreateProjectilePrefab(PELLET_PREFAB_PATH, PELLET_MATERIAL_PATH,
                new Color(1f, 0.2f, 0.2f), new Vector3(0.15f, 0.15f, 0.15f));
            GameObject tracer = CreateProjectilePrefab(TRACER_PREFAB_PATH, TRACER_MATERIAL_PATH,
                new Color(0.2f, 0.95f, 1f), new Vector3(0.06f, 0.06f, 0.6f));
            GameObject rocket = CreateProjectilePrefab(ROCKET_PREFAB_PATH, ROCKET_MATERIAL_PATH,
                new Color(1f, 0.5f, 0f), new Vector3(0.34f, 0.34f, 0.8f));

            CreateWeapons(bullet, pellet, tracer, rocket);
            CreateCratePrefab();

            // Recria o prefab Squad (agora com SquadShooter ligado às armas) e a instância na cena.
            SquadSetup.Apply();

            AssetDatabase.SaveAssets();
            Debug.Log("[Vanguard] Setup das armas concluído (presets, projéteis, caixote, atirador).");
        }

        /// <summary>Adiciona e liga o SquadShooter ao objeto raiz do prefab Squad.</summary>
        public static void ConfigureShooter(GameObject squadRoot)
        {
            WeaponDataSO rifle = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(RIFLE_PATH);
            GameObject bullet = AssetDatabase.LoadAssetAtPath<GameObject>(BULLET_PREFAB_PATH);
            if (rifle == null || bullet == null)
            {
                Debug.LogWarning("[Vanguard] Armas ainda não criadas; rode Vanguard/Setup/Weapons.");
                return;
            }

            SquadShooter shooter = squadRoot.AddComponent<SquadShooter>();
            SerializedObject so = new SerializedObject(shooter);
            so.FindProperty("squad").objectReferenceValue = squadRoot.GetComponent<SquadManager>();
            so.FindProperty("weapon").objectReferenceValue = rifle;
            so.FindProperty("defaultProjectilePrefab").objectReferenceValue = bullet;

            Transform weaponLabel = squadRoot.transform.Find("WeaponLabel");
            if (weaponLabel != null) so.FindProperty("weaponLabel").objectReferenceValue = weaponLabel.GetComponent<TMP_Text>();

            string[] paths = { RIFLE_PATH, SHOTGUN_PATH, MINIGUN_PATH, ROCKET_PATH };
            SerializedProperty list = so.FindProperty("availableWeapons");
            list.arraySize = paths.Length;
            for (int i = 0; i < paths.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(paths[i]);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- Armas

        private static void CreateWeapons(GameObject bulletPrefab, GameObject pelletPrefab, GameObject tracerPrefab, GameObject rocketPrefab)
        {
            if (!AssetDatabase.IsValidFolder(WEAPONS_FOLDER))
            {
                AssetDatabase.CreateFolder("Assets/_Project/ScriptableObjects", "Weapons");
            }

            // O dano é de CADA projétil POR SOLDADO: o dano total do volley é damage x projéteis x activeCount.
            // Os valores mantêm o dano por segundo de antes para uma tropa inicial de 10 soldados.

            // Rifle: tiro único, cadência média.
            ConfigureWeapon(RIFLE_PATH, w =>
            {
                w.displayName = "Rifle";
                w.fireRate = 4f; w.damage = 1f; w.projectileCount = 1;
                w.spreadAngle = 0f; w.spreadMode = SpreadMode.Fixed;
                w.projectileSpeed = 32f; w.range = 25f; w.splashRadius = 0f; w.poolSize = 32;
                w.projectilePrefab = bulletPrefab;
            });

            // Shotgun: 5 projéteis em cone de ±15°, alcance curto.
            ConfigureWeapon(SHOTGUN_PATH, w =>
            {
                w.displayName = "Shotgun";
                w.fireRate = 1.5f; w.damage = 0.6f; w.projectileCount = 5;
                w.spreadAngle = 15f; w.spreadMode = SpreadMode.Fixed;
                w.projectileSpeed = 26f; w.range = 12f; w.splashRadius = 0f; w.poolSize = 32;
                w.projectilePrefab = pelletPrefab;
            });

            // Minigun: tiro único, cadência 3x a do rifle, leve dispersão de ±3°.
            ConfigureWeapon(MINIGUN_PATH, w =>
            {
                w.displayName = "Minigun";
                w.fireRate = 12f; w.damage = 0.6f; w.projectileCount = 1;
                w.spreadAngle = 3f; w.spreadMode = SpreadMode.Random;
                w.projectileSpeed = 34f; w.range = 25f; w.splashRadius = 0f; w.poolSize = 64;
                w.projectilePrefab = tracerPrefab;
            });

            // RocketLauncher: cadência lenta, dano em área.
            ConfigureWeapon(ROCKET_PATH, w =>
            {
                w.displayName = "Rocket Launcher";
                w.fireRate = 0.8f; w.damage = 4f; w.projectileCount = 1;
                w.spreadAngle = 0f; w.spreadMode = SpreadMode.Fixed;
                w.projectileSpeed = 18f; w.range = 25f; w.splashRadius = 3f; w.poolSize = 8;
                w.projectilePrefab = rocketPrefab;
            });
        }

        private static void ConfigureWeapon(string path, System.Action<WeaponDataSO> configure)
        {
            WeaponDataSO weapon = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(path);
            if (weapon == null)
            {
                weapon = ScriptableObject.CreateInstance<WeaponDataSO>();
                AssetDatabase.CreateAsset(weapon, path);
            }

            configure(weapon);
            EditorUtility.SetDirty(weapon);
        }

        // ---------------------------------------------------------------- Prefabs

        internal static Material CreateMaterial(string path, string shaderName, Color color)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shaderName));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            material.enableInstancing = true; // CLAUDE.md §3.6
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject CreateProjectilePrefab(string prefabPath, string materialPath, Color color, Vector3 size)
        {
            Material material = CreateMaterial(materialPath, "Universal Render Pipeline/Unlit", color);

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = System.IO.Path.GetFileNameWithoutExtension(prefabPath);
            go.layer = LayerMask.NameToLayer(ProjectLayers.PROJECTILES);
            go.transform.localScale = size;

            // Sem Rigidbody nem Collider (CLAUDE.md §3.3): o impacto é por raycast.
            Object.DestroyImmediate(go.GetComponent<SphereCollider>());

            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            go.AddComponent<Projectile>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void CreateCratePrefab()
        {
            Material material = CreateMaterial(CRATE_MATERIAL_PATH, "Universal Render Pipeline/Lit", new Color(0.55f, 0.36f, 0.16f));

            GameObject crate = new GameObject("WeaponCrate");
            crate.layer = LayerMask.NameToLayer(ProjectLayers.OBSTACLES);
            crate.tag = ProjectSetup.TAG_CRATE;

            BoxCollider box = crate.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 0.6f, 0f);
            box.size = new Vector3(1.6f, 1.2f, 1.6f);

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = "Visual";
            visual.layer = crate.layer;
            Object.DestroyImmediate(visual.GetComponent<BoxCollider>());
            visual.transform.SetParent(crate.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            visual.transform.localScale = new Vector3(1.4f, 1f, 1.4f);
            MeshRenderer renderer = visual.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            ModelSkins.Apply(crate, "WeaponCrate", 180f); // a placa vermelha fica virada para a câmera
            HitFlash crateFlash = ModelSkins.AddHitFlash(crate);

            GameObject labelObject = new GameObject("HealthLabel");
            labelObject.layer = crate.layer;
            labelObject.transform.SetParent(crate.transform, false);
            labelObject.transform.localPosition = new Vector3(0f, 1.5f, -0.2f);
            labelObject.transform.localRotation = Quaternion.Euler(50f, 0f, 0f);
            TextMeshPro label = labelObject.AddComponent<TextMeshPro>();
            label.text = "30";
            label.fontSize = 6f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.sizeDelta = new Vector2(3f, 1f);

            crate.AddComponent<LaneMover>(); // acompanha a rolagem do mundo e volta ao pool

            WeaponCrate weaponCrate = crate.AddComponent<WeaponCrate>();
            SerializedObject so = new SerializedObject(weaponCrate);
            so.FindProperty("weapon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(SHOTGUN_PATH);
            so.FindProperty("triggerCollider").objectReferenceValue = box;
            so.FindProperty("label").objectReferenceValue = label;
            so.FindProperty("hitFlash").objectReferenceValue = crateFlash;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(crate, CRATE_PREFAB_PATH);
            Object.DestroyImmediate(crate);
        }
    }
}
