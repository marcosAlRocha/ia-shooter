using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Menu Vanguard/Setup/Core: cria os assets de Event Channels e instala
    /// GameManager e PoolManager na MainScene (com referências ligadas). Idempotente.
    /// </summary>
    public static class CoreSetup
    {
        private const string EVENTS_FOLDER = "Assets/_Project/ScriptableObjects/Events";
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainScene.unity";
        private const string MANAGERS_ROOT = "--- Managers ---";
        private const string ECONOMY_FOLDER = "Assets/_Project/ScriptableObjects/Economy";
        private const string GOLD_CONFIG_PATH = ECONOMY_FOLDER + "/GoldConfig.asset";
        private const string UPGRADE_CONFIG_PATH = ECONOMY_FOLDER + "/UpgradeConfig.asset";

        // Nome do asset -> tipo do canal.
        private static readonly (string name, System.Type type)[] EVENTS =
        {
            ("GameStateChanged", typeof(IntEventSO)),
            ("GameOver", typeof(GameEventSO)),
            ("Victory", typeof(GameEventSO)),
            ("StageStarted", typeof(GameEventSO)),
            ("BossSpawned", typeof(GameEventSO)),
            ("BossDefeated", typeof(GameEventSO)),
            ("SquadCountChanged", typeof(IntEventSO)),
            ("SquadDamaged", typeof(IntEventSO)),
            ("SquadEliminated", typeof(GameEventSO)),
            ("GoldChanged", typeof(IntEventSO)),
            ("GoldDropped", typeof(IntEventSO)),
            ("StageResult", typeof(StageResultEventSO)),
            ("StageNumberChanged", typeof(IntEventSO)),
            ("RequestPlay", typeof(GameEventSO)),
            ("RequestNextStage", typeof(GameEventSO)),
            ("RequestRetry", typeof(GameEventSO)),
            ("RequestMenu", typeof(GameEventSO)),
            ("RequestRestartFromStart", typeof(GameEventSO)),
            ("RequestStageStep", typeof(IntEventSO)),
            ("RequestBuyUpgrade", typeof(IntEventSO)),
            ("MenuState", typeof(MenuStateEventSO)),
            ("RequestToggleSetting", typeof(IntEventSO)),
            ("RequestResetStats", typeof(GameEventSO)),
            ("PlayerDragged", typeof(GameEventSO)),
            ("TutorialHint", typeof(IntEventSO)),
            ("StageProgress", typeof(FloatEventSO)),
            ("BossHealthChanged", typeof(FloatEventSO)),
        };

        [MenuItem("Vanguard/Setup/Core")]
        public static void Apply()
        {
            EnsureEvents();
            EnsureGoldConfig();
            EnsureUpgradeConfig();
            InstallManagers();
            AssetDatabase.SaveAssets();
            Debug.Log("[Vanguard] Setup do Core concluído (eventos + GameManager + PoolManager).");
        }

        private static void EnsureEvents()
        {
            if (!AssetDatabase.IsValidFolder(EVENTS_FOLDER))
            {
                Debug.LogError($"[Vanguard] Pasta ausente: {EVENTS_FOLDER}");
                return;
            }

            foreach ((string name, System.Type type) in EVENTS)
            {
                string path = $"{EVENTS_FOLDER}/{name}.asset";
                if (AssetDatabase.LoadAssetAtPath(path, type) != null) continue;

                ScriptableObject asset = ScriptableObject.CreateInstance(type);
                AssetDatabase.CreateAsset(asset, path);
            }
        }

        private static void EnsureGoldConfig()
        {
            if (!AssetDatabase.IsValidFolder(ECONOMY_FOLDER))
            {
                AssetDatabase.CreateFolder("Assets/_Project/ScriptableObjects", "Economy");
            }

            if (AssetDatabase.LoadAssetAtPath<GoldConfigSO>(GOLD_CONFIG_PATH) != null) return;

            // Só na criação: ajustes manuais do designer nunca são sobrescritos.
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<GoldConfigSO>(), GOLD_CONFIG_PATH);
        }

        private static void EnsureUpgradeConfig()
        {
            if (!AssetDatabase.IsValidFolder(ECONOMY_FOLDER))
            {
                AssetDatabase.CreateFolder("Assets/_Project/ScriptableObjects", "Economy");
            }

            if (AssetDatabase.LoadAssetAtPath<UpgradeConfigSO>(UPGRADE_CONFIG_PATH) != null) return;

            // Só na criação: ajustes manuais de custo e efeito nunca são sobrescritos.
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<UpgradeConfigSO>(), UPGRADE_CONFIG_PATH);
        }

        private static T LoadEvent<T>(string name) where T : ScriptableObject
        {
            return AssetDatabase.LoadAssetAtPath<T>($"{EVENTS_FOLDER}/{name}.asset");
        }

        private static void InstallManagers()
        {
            Scene scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);

            GameObject root = FindRoot(scene, MANAGERS_ROOT);
            if (root == null) root = new GameObject(MANAGERS_ROOT);

            GameManager gameManager = Object.FindFirstObjectByType<GameManager>();
            if (gameManager == null)
            {
                GameObject go = new GameObject("GameManager");
                go.transform.SetParent(root.transform, false);
                gameManager = go.AddComponent<GameManager>();
            }

            SerializedObject so = new SerializedObject(gameManager);
            so.FindProperty("gameStateChanged").objectReferenceValue = LoadEvent<IntEventSO>("GameStateChanged");
            so.FindProperty("gameOver").objectReferenceValue = LoadEvent<GameEventSO>("GameOver");
            so.FindProperty("victory").objectReferenceValue = LoadEvent<GameEventSO>("Victory");
            so.FindProperty("squadEliminated").objectReferenceValue = LoadEvent<GameEventSO>("SquadEliminated");
            so.FindProperty("bossSpawned").objectReferenceValue = LoadEvent<GameEventSO>("BossSpawned");
            so.FindProperty("bossDefeated").objectReferenceValue = LoadEvent<GameEventSO>("BossDefeated");

            // A cena começa em Menu; o StageDirector entra em Playing ao iniciar a fase
            // (provisório até o menu do Epic 5 chamar BeginStage).
            so.FindProperty("initialState").enumValueIndex = (int)GameState.Menu;
            so.ApplyModifiedProperties();

            if (Object.FindFirstObjectByType<PoolManager>() == null)
            {
                GameObject go = new GameObject("PoolManager");
                go.transform.SetParent(root.transform, false);
                go.AddComponent<PoolManager>();
            }

            GoldManager gold = Object.FindFirstObjectByType<GoldManager>();
            if (gold == null)
            {
                GameObject go = new GameObject("GoldManager");
                go.transform.SetParent(root.transform, false);
                gold = go.AddComponent<GoldManager>();
            }

            SerializedObject goldSo = new SerializedObject(gold);
            goldSo.FindProperty("config").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GoldConfigSO>(GOLD_CONFIG_PATH);
            goldSo.FindProperty("goldDropped").objectReferenceValue = LoadEvent<IntEventSO>("GoldDropped");
            goldSo.FindProperty("goldChanged").objectReferenceValue = LoadEvent<IntEventSO>("GoldChanged");
            goldSo.FindProperty("victory").objectReferenceValue = LoadEvent<GameEventSO>("Victory");
            goldSo.FindProperty("stageStarted").objectReferenceValue = LoadEvent<GameEventSO>("StageStarted");
            goldSo.ApplyModifiedPropertiesWithoutUndo();

            DragInput drag = Object.FindFirstObjectByType<DragInput>();
            if (drag == null)
            {
                GameObject go = new GameObject("DragInput");
                go.transform.SetParent(root.transform, false);
                drag = go.AddComponent<DragInput>();
            }

            SerializedObject dragSo = new SerializedObject(drag);
            dragSo.FindProperty("dragStarted").objectReferenceValue = LoadEvent<GameEventSO>("PlayerDragged");
            dragSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == name) return go;
            }

            return null;
        }
    }
}
