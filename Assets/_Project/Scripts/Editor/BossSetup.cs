using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Menu Vanguard/Setup/Boss: BossDataSO, material e prefab do boss (cobre a pista X = -4,5..+4,5).
    /// Pré-requisito: Vanguard/Setup/Core (eventos). O boss não é colocado na cena: ele nasce pelo
    /// StageDirector (3.4) ou pelo menu Vanguard/Debug/Spawn Boss durante o Play. Idempotente.
    /// </summary>
    public static class BossSetup
    {
        /// <summary>Variante 0 (Brute). As variantes 1 (Tank) e 2 (Colossus) estão em <see cref="BOSS_PREFAB_PATHS"/>.</summary>
        public const string BOSS_PREFAB_PATH = "Assets/_Project/Prefabs/Enemies/Boss.prefab";

        public static readonly string[] BOSS_PREFAB_PATHS =
        {
            BOSS_PREFAB_PATH,
            "Assets/_Project/Prefabs/Enemies/Boss_Tank.prefab",
            "Assets/_Project/Prefabs/Enemies/Boss_Colossus.prefab"
        };

        private static readonly string[] BOSS_MODELS = { "Boss_Brute", "Boss_Tank", "Boss_Colossus" };
        private const string BOSS_DATA_PATH = "Assets/_Project/ScriptableObjects/Enemies/Boss_Default.asset";
        private const string BOSS_MATERIAL_PATH = "Assets/_Project/Materials/Boss.mat";
        private const string EVENTS = "Assets/_Project/ScriptableObjects/Events/";

        private const float WIDTH = BossController.LANE_HALF_WIDTH * 2f;
        private const float HEIGHT = 2.5f;
        private const float DEPTH = 2f;
        private const float LABEL_HEIGHT = 4.4f; // acima da cabeça do Colossus

        [MenuItem("Vanguard/Setup/Boss")]
        public static void Apply()
        {
            BossDataSO data = AssetDatabase.LoadAssetAtPath<BossDataSO>(BOSS_DATA_PATH);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<BossDataSO>();
                AssetDatabase.CreateAsset(data, BOSS_DATA_PATH); // só na criação: ajustes manuais são preservados
            }

            // Migra o padrão antigo (0,8 m/s) para o novo; um valor ajustado à mão é preservado.
            if (Mathf.Approximately(data.approachSpeed, BossDataSO.PREVIOUS_APPROACH_SPEED))
            {
                data.approachSpeed = BossDataSO.DEFAULT_APPROACH_SPEED;
                EditorUtility.SetDirty(data);
            }

            Material material = WeaponSetup.CreateMaterial(BOSS_MATERIAL_PATH, "Universal Render Pipeline/Lit",
                new Color(0.35f, 0.1f, 0.5f));

            for (int i = 0; i < BOSS_PREFAB_PATHS.Length; i++) CreatePrefab(data, material, BOSS_PREFAB_PATHS[i], BOSS_MODELS[i]);
            AssetDatabase.SaveAssets();
            Debug.Log("[Vanguard] Setup do boss concluído (BossDataSO, material, prefab).");
        }

        private static void CreatePrefab(BossDataSO data, Material material, string prefabPath, string modelName)
        {
            GameObject boss = new GameObject(System.IO.Path.GetFileNameWithoutExtension(prefabPath));
            boss.layer = LayerMask.NameToLayer(ProjectLayers.ENEMIES);

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = "Visual";
            visual.layer = boss.layer;
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(boss.transform, false);
            visual.transform.localPosition = new Vector3(0f, HEIGHT * 0.5f, 0f);
            visual.transform.localScale = new Vector3(WIDTH, HEIGHT, DEPTH);
            MeshRenderer renderer = visual.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            BoxCollider box = boss.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, HEIGHT * 0.5f, 0f);
            box.size = new Vector3(WIDTH, HEIGHT, DEPTH);

            GameObject labelObject = new GameObject("HealthLabel");
            labelObject.layer = boss.layer;
            labelObject.transform.SetParent(boss.transform, false);
            labelObject.transform.localPosition = new Vector3(0f, LABEL_HEIGHT, 0f);
            labelObject.transform.localRotation = Quaternion.Euler(50f, 0f, 0f);
            TextMeshPro label = labelObject.AddComponent<TextMeshPro>();
            label.text = "0";
            label.fontSize = 14f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.sizeDelta = new Vector2(8f, 2f);

            BossController controller = boss.AddComponent<BossController>();
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("data").objectReferenceValue = data;
            so.FindProperty("triggerCollider").objectReferenceValue = box;
            so.FindProperty("healthLabel").objectReferenceValue = label;
            so.FindProperty("bossSpawned").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameEventSO>(EVENTS + "BossSpawned.asset");
            so.FindProperty("bossDefeated").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameEventSO>(EVENTS + "BossDefeated.asset");
            so.FindProperty("bossHealthChanged").objectReferenceValue = AssetDatabase.LoadAssetAtPath<FloatEventSO>(EVENTS + "BossHealthChanged.asset");
            so.FindProperty("goldDropped").objectReferenceValue = AssetDatabase.LoadAssetAtPath<IntEventSO>(EVENTS + "GoldDropped.asset");
            so.ApplyModifiedPropertiesWithoutUndo();

            ModelSkins.Apply(boss, modelName, 180f); // o boss encara a tropa
            HitFlash bossFlash = ModelSkins.AddHitFlash(boss);

            SerializedObject flashSo = new SerializedObject(controller);
            flashSo.FindProperty("hitFlash").objectReferenceValue = bossFlash;
            flashSo.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(boss, prefabPath);
            Object.DestroyImmediate(boss);
        }
    }
}
