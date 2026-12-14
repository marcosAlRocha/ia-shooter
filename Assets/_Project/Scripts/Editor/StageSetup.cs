using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Menus Vanguard/Stages/Generate (gera as fases a partir da curva) e Vanguard/Setup/Stages
    /// (gera as fases e instala o StageDirector na MainScene). Ambos idempotentes: fases marcadas com
    /// <c>manualOverride</c> nunca são sobrescritas. Pré-requisitos: Core, Gates, Weapons, Enemies e Boss.
    /// </summary>
    public static class StageSetup
    {
        private const string STAGES_FOLDER = "Assets/_Project/ScriptableObjects/Stages";
        private const string CURVE_PATH = STAGES_FOLDER + "/DifficultyCurve.asset";
        private const string CATALOG_PATH = STAGES_FOLDER + "/StageCatalog.asset";
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainScene.unity";
        private const string EVENTS = "Assets/_Project/ScriptableObjects/Events/";
        private const string WEAPONS = "Assets/_Project/ScriptableObjects/Weapons/";
        private const string MANAGERS_ROOT = "--- Managers ---";
        private const string DEMO_ROOT = "--- Demo ---";

        [MenuItem("Vanguard/Stages/Generate")]
        public static void Generate()
        {
            DifficultyCurveSO curve = LoadOrCreate<DifficultyCurveSO>(CURVE_PATH);
            StageCatalogSO catalog = LoadOrCreate<StageCatalogSO>(CATALOG_PATH);

            WeaponDataSO[] crateWeapons =
            {
                AssetDatabase.LoadAssetAtPath<WeaponDataSO>(WEAPONS + "Shotgun.asset"),
                AssetDatabase.LoadAssetAtPath<WeaponDataSO>(WEAPONS + "Minigun.asset"),
                AssetDatabase.LoadAssetAtPath<WeaponDataSO>(WEAPONS + "RocketLauncher.asset")
            };

            List<StageConfigSO> ordered = new List<StageConfigSO>(curve.stageCount);
            (int generated, int kept) = GenerateInto(STAGES_FOLDER, curve, crateWeapons, ordered);

            catalog.stages = ordered;
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();

            List<string> errors = new List<string>();
            foreach (StageConfigSO stage in ordered) StageValidator.Validate(stage, errors);

            Debug.Log($"[Vanguard] Fases: {generated} geradas, {kept} mantidas (manualOverride), catálogo com {ordered.Count}.");
            foreach (string error in errors) Debug.LogError($"[Vanguard] {error}");
        }

        [MenuItem("Vanguard/Setup/Stages")]
        public static void Apply()
        {
            Generate();
            InstallDirector();
            AssetDatabase.SaveAssets();
            Debug.Log("[Vanguard] Setup das fases concluído (catálogo e StageDirector na cena).");
        }

        /// <summary>
        /// Gera/atualiza Stage_NN.asset em <paramref name="folder"/> e devolve a lista ordenada.
        /// Fases com <c>manualOverride</c> são mantidas intactas.
        /// </summary>
        public static (int generated, int kept) GenerateInto(string folder, DifficultyCurveSO curve,
            WeaponDataSO[] crateWeapons, List<StageConfigSO> ordered)
        {
            int generated = 0, kept = 0;

            for (int n = 1; n <= curve.stageCount; n++)
            {
                string path = $"{folder}/Stage_{n:00}.asset";
                StageConfigSO stage = AssetDatabase.LoadAssetAtPath<StageConfigSO>(path);

                if (stage != null && stage.manualOverride)
                {
                    kept++;
                }
                else
                {
                    if (stage == null)
                    {
                        stage = ScriptableObject.CreateInstance<StageConfigSO>();
                        AssetDatabase.CreateAsset(stage, path);
                    }

                    StageGenerator.Fill(stage, curve, n, crateWeapons);
                    EditorUtility.SetDirty(stage);
                    generated++;
                }

                ordered.Add(stage);
            }

            return (generated, kept);
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static T Asset<T>(string path) where T : Object
        {
            return AssetDatabase.LoadAssetAtPath<T>(path);
        }

        private static void InstallDirector()
        {
            Scene scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);

            GameObject managers = null;
            GameObject demo = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == MANAGERS_ROOT) managers = go;
                else if (go.name == DEMO_ROOT) demo = go;
            }

            // O StageDirector substitui os objetos de demonstração.
            if (demo != null) Object.DestroyImmediate(demo);
            if (managers == null) managers = new GameObject(MANAGERS_ROOT);

            StageDirector director = Object.FindFirstObjectByType<StageDirector>();
            if (director == null)
            {
                GameObject go = new GameObject("StageDirector");
                go.transform.SetParent(managers.transform, false);
                director = go.AddComponent<StageDirector>();
            }

            SerializedObject so = new SerializedObject(director);
            so.FindProperty("catalog").objectReferenceValue = Asset<StageCatalogSO>(CATALOG_PATH);
            so.FindProperty("startStageIndex").intValue = 0;
            so.FindProperty("autoStart").boolValue = true;
            so.FindProperty("gatePrefab").objectReferenceValue = Asset<GameObject>("Assets/_Project/Prefabs/Gates/MathGate.prefab");
            so.FindProperty("enemyPrefab").objectReferenceValue = Asset<GameObject>(EnemySetup.COMMON_PREFAB_PATH);
            so.FindProperty("armoredPrefab").objectReferenceValue = Asset<GameObject>(EnemySetup.ARMORED_PREFAB_PATH);
            so.FindProperty("barrelPrefab").objectReferenceValue = Asset<GameObject>(EnemySetup.BARREL_PREFAB_PATH);
            so.FindProperty("concretePrefab").objectReferenceValue = Asset<GameObject>(EnemySetup.CONCRETE_PREFAB_PATH);
            so.FindProperty("cratePrefab").objectReferenceValue = Asset<GameObject>("Assets/_Project/Prefabs/Gates/WeaponCrate.prefab");
            so.FindProperty("bossPrefab").objectReferenceValue = Asset<GameObject>(BossSetup.BOSS_PREFAB_PATH);
            so.FindProperty("stageStarted").objectReferenceValue = Asset<GameEventSO>(EVENTS + "StageStarted.asset");
            so.FindProperty("stageProgress").objectReferenceValue = Asset<FloatEventSO>(EVENTS + "StageProgress.asset");
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
