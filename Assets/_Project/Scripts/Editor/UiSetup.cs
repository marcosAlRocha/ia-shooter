using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Menu Vanguard/Setup/UI: monta o Canvas (retrato 1080x1920) com o menu provisório e as telas de vitória
    /// e derrota, o EventSystem do Input System e liga tudo a Event Channels. Reconstrói a raiz
    /// "--- UI ---" a cada execução. Pré-requisito: Vanguard/Setup/Stages (eventos e fluxo).
    /// </summary>
    public static class UiSetup
    {
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainScene.unity";
        private const string EVENTS = "Assets/_Project/ScriptableObjects/Events/";
        private const string UI_ROOT = "--- UI ---";

        private static readonly Color DIM = new Color(0.03f, 0.05f, 0.1f, 0.78f);
        private static readonly Color GREEN = new Color(0.12f, 0.62f, 0.3f);
        private static readonly Color BLUE = new Color(0f, 0.55f, 0.85f);
        private static readonly Color GRAY = new Color(0.35f, 0.38f, 0.45f);

        [MenuItem("Vanguard/Setup/UI")]
        public static void Apply()
        {
            Scene scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);

            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == UI_ROOT) Object.DestroyImmediate(go);
            }

            GameObject root = new GameObject(UI_ROOT);
            CreateEventSystem(root.transform);
            Canvas canvas = CreateCanvas(root.transform);

            GameObject menu = CreateMenuPanel(canvas.transform);
            GameObject victory = CreateVictoryPanel(canvas.transform, out GameObject nextButton, out TMP_Text[] victoryTexts);
            GameObject defeat = CreateDefeatPanel(canvas.transform, out TMP_Text[] defeatTexts);
            TMP_Text menuStage = menu.transform.Find("StageLabel").GetComponent<TMP_Text>();

            EndOfStageUI ui = canvas.gameObject.AddComponent<EndOfStageUI>();
            SerializedObject so = new SerializedObject(ui);
            so.FindProperty("menuPanel").objectReferenceValue = menu;
            so.FindProperty("victoryPanel").objectReferenceValue = victory;
            so.FindProperty("defeatPanel").objectReferenceValue = defeat;
            so.FindProperty("menuStageLabel").objectReferenceValue = menuStage;
            so.FindProperty("victoryTitle").objectReferenceValue = victoryTexts[0];
            so.FindProperty("victoryGold").objectReferenceValue = victoryTexts[1];
            so.FindProperty("victoryBonus").objectReferenceValue = victoryTexts[2];
            so.FindProperty("victoryTotal").objectReferenceValue = victoryTexts[3];
            so.FindProperty("defeatTitle").objectReferenceValue = defeatTexts[0];
            so.FindProperty("defeatGold").objectReferenceValue = defeatTexts[1];
            so.FindProperty("defeatTotal").objectReferenceValue = defeatTexts[2];
            so.FindProperty("nextStageButton").objectReferenceValue = nextButton;
            GameObject restartButton = menu.transform.Find("RestartButton").gameObject;
            so.FindProperty("restartButton").objectReferenceValue = restartButton.GetComponent<Button>();
            so.FindProperty("restartLabel").objectReferenceValue = restartButton.transform.Find("Label").GetComponent<TMP_Text>();
            so.FindProperty("requestRestartFromStart").objectReferenceValue = Load<GameEventSO>("RequestRestartFromStart");
            so.FindProperty("gameStateChanged").objectReferenceValue = Load<IntEventSO>("GameStateChanged");
            so.FindProperty("stageNumberChanged").objectReferenceValue = Load<IntEventSO>("StageNumberChanged");
            so.FindProperty("stageResult").objectReferenceValue = Load<StageResultEventSO>("StageResult");
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Vanguard] Setup da interface concluído (menu provisório, vitória e derrota).");
        }

        private static T Load<T>(string name) where T : Object
        {
            return AssetDatabase.LoadAssetAtPath<T>($"{EVENTS}{name}.asset");
        }

        // ---------------------------------------------------------------- Raiz

        private static void CreateEventSystem(Transform parent)
        {
            GameObject go = new GameObject("EventSystem");
            go.transform.SetParent(parent, false);
            go.AddComponent<EventSystem>();
            InputSystemUIInputModule module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        private static Canvas CreateCanvas(Transform parent)
        {
            GameObject go = new GameObject("Canvas", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        // ---------------------------------------------------------------- Painéis

        private static GameObject CreateMenuPanel(Transform canvas)
        {
            GameObject panel = CreatePanel(canvas, "MenuPanel");
            CreateText(panel.transform, "Title", "PROJECT VANGUARD", 96, new Vector2(0f, 520f), new Vector2(1000f, 160f), Color.white);
            CreateText(panel.transform, "StageLabel", "FASE 1", 72, new Vector2(0f, 280f), new Vector2(800f, 120f), new Color(1f, 0.85f, 0.3f));
            CreateButton(panel.transform, "PlayButton", "JOGAR", new Vector2(0f, -80f), new Vector2(560f, 170f), GREEN, "RequestPlay");

            // Recomeçar da fase 1: botão próprio (com confirmação), tratado pelo EndOfStageUI.
            GameObject restart = CreateButton(panel.transform, "RestartButton", "RECOMEÇAR DA FASE 1",
                new Vector2(0f, -330f), new Vector2(760f, 120f), GRAY, null);
            restart.transform.Find("Label").GetComponent<TMP_Text>().fontSize = 40f;
            return panel;
        }

        private static GameObject CreateVictoryPanel(Transform canvas, out GameObject nextButton, out TMP_Text[] texts)
        {
            GameObject panel = CreatePanel(canvas, "VictoryPanel");
            texts = new[]
            {
                CreateText(panel.transform, "Title", "FASE CONCLUÍDA!", 88, new Vector2(0f, 480f), new Vector2(1000f, 150f), new Color(0.3f, 0.9f, 0.45f)),
                CreateText(panel.transform, "Gold", "Ouro: +0", 56, new Vector2(0f, 290f), new Vector2(900f, 90f), new Color(1f, 0.85f, 0.3f)),
                CreateText(panel.transform, "Bonus", "Bônus de vitória: +0", 48, new Vector2(0f, 200f), new Vector2(900f, 80f), Color.white),
                CreateText(panel.transform, "Total", "Total: 0", 48, new Vector2(0f, 110f), new Vector2(900f, 80f), Color.white)
            };

            nextButton = CreateButton(panel.transform, "NextButton", "PRÓXIMA FASE", new Vector2(0f, -120f), new Vector2(680f, 160f), GREEN, "RequestNextStage");
            CreateButton(panel.transform, "RetryButton", "REPETIR", new Vector2(0f, -310f), new Vector2(680f, 150f), BLUE, "RequestRetry");
            CreateButton(panel.transform, "MenuButton", "MENU", new Vector2(0f, -490f), new Vector2(680f, 150f), GRAY, "RequestMenu");
            return panel;
        }

        private static GameObject CreateDefeatPanel(Transform canvas, out TMP_Text[] texts)
        {
            GameObject panel = CreatePanel(canvas, "DefeatPanel");
            texts = new[]
            {
                CreateText(panel.transform, "Title", "DERROTA", 96, new Vector2(0f, 420f), new Vector2(1000f, 160f), new Color(1f, 0.3f, 0.25f)),
                CreateText(panel.transform, "Gold", "Ouro coletado: +0", 56, new Vector2(0f, 230f), new Vector2(900f, 90f), new Color(1f, 0.85f, 0.3f)),
                CreateText(panel.transform, "Total", "Total: 0", 48, new Vector2(0f, 130f), new Vector2(900f, 80f), Color.white)
            };

            CreateButton(panel.transform, "RetryButton", "TENTAR DE NOVO", new Vector2(0f, -100f), new Vector2(680f, 160f), GREEN, "RequestRetry");
            CreateButton(panel.transform, "MenuButton", "MENU", new Vector2(0f, -290f), new Vector2(680f, 150f), GRAY, "RequestMenu");
            return panel;
        }

        // ---------------------------------------------------------------- Peças

        private static GameObject CreatePanel(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image image = go.AddComponent<Image>();
            image.color = DIM;
            return go;
        }

        private static TMP_Text CreateText(Transform parent, string name, string text, float fontSize,
            Vector2 position, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = fontSize;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            return label;
        }

        private static GameObject CreateButton(Transform parent, string name, string text, Vector2 position,
            Vector2 size, Color color, string eventName)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image image = go.AddComponent<Image>();
            image.color = color;
            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;

            if (eventName != null)
            {
                EventButton relay = go.AddComponent<EventButton>();
                SerializedObject so = new SerializedObject(relay);
                so.FindProperty("channel").objectReferenceValue = Load<GameEventSO>(eventName);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            CreateText(go.transform, "Label", text, 56, Vector2.zero, size, Color.white);
            return go;
        }
    }
}
