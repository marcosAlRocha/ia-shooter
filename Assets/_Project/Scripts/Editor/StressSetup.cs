using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Menu Vanguard/Setup/Stress: gera a cena de stress (Issue 6.1) copiando a MainScene e acrescentando o
    /// <see cref="StressTestRunner"/> (100 soldados, Minigun, 50 inimigos) e o texto de estatísticas. Idempotente:
    /// recria a cena a cada execução, então rode de novo depois de mudar a MainScene. Pré-requisito: todos os
    /// outros Setups (a cópia leva o que a MainScene tem).
    /// </summary>
    public static class StressSetup
    {
        public const string MAIN_SCENE_PATH = "Assets/_Project/Scenes/MainScene.unity";
        public const string STRESS_SCENE_PATH = "Assets/_Project/Scenes/StressScene.unity";
        private const string MINIGUN_PATH = "Assets/_Project/ScriptableObjects/Weapons/Minigun.asset";
        private const string STRESS_ROOT = "--- Stress ---";

        [MenuItem("Vanguard/Setup/Stress")]
        public static void Apply()
        {
            WeaponDataSO minigun = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(MINIGUN_PATH);
            if (minigun == null)
            {
                Debug.LogError("[Vanguard] Minigun.asset ausente: rode Vanguard/Setup/Weapons antes.");
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MAIN_SCENE_PATH) == null)
            {
                Debug.LogError("[Vanguard] MainScene ausente: rode Vanguard/Setup/Project antes.");
                return;
            }

            // Recria a cópia: a cena de stress nunca tem estado próprio além do runner.
            AssetDatabase.DeleteAsset(STRESS_SCENE_PATH);
            if (!AssetDatabase.CopyAsset(MAIN_SCENE_PATH, STRESS_SCENE_PATH))
            {
                Debug.LogError("[Vanguard] Não foi possível copiar a MainScene para a cena de stress.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(STRESS_SCENE_PATH, OpenSceneMode.Single);

            GameObject root = new GameObject(STRESS_ROOT);
            StressTestRunner runner = new GameObject("StressTestRunner").AddComponent<StressTestRunner>();
            runner.transform.SetParent(root.transform, false);

            TMP_Text stats = CreateStatsLabel();

            SerializedObject so = new SerializedObject(runner);
            so.FindProperty("weapon").objectReferenceValue = minigun;
            so.FindProperty("statsLabel").objectReferenceValue = stats;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Vanguard] Cena de stress gerada (100 soldados, Minigun, 50 inimigos): Assets/_Project/Scenes/StressScene.unity");
        }

        /// <summary>Texto de FPS, GC e objetos ativos no canto da tela (útil para conferir em aparelho).</summary>
        private static TMP_Text CreateStatsLabel()
        {
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            Transform parent = canvas != null ? canvas.transform : null;

            GameObject go = new GameObject("StressStats", typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(40f, -230f);
            rect.sizeDelta = new Vector2(700f, 130f);

            TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
            label.fontSize = 40f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.TopLeft;
            label.color = new Color(0.4f, 1f, 0.5f);
            label.raycastTarget = false;
            label.text = "FPS --";
            return label;
        }
    }
}
