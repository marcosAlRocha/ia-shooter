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
        private static readonly Color RED = new Color(0.75f, 0.2f, 0.18f);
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

            CreateHud(canvas.transform);
            CreateTutorialHint(canvas.transform);
            GameObject menu = CreateMenuPanel(canvas.transform, out MainMenuUpgrades.UpgradeRow[] upgradeRows,
                out Button previousStage, out Button nextStage, out TMP_Text menuGold, out TMP_Text menuStageCount);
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
            so.FindProperty("menuStateChanged").objectReferenceValue = Load<MenuStateEventSO>("MenuState");
            so.ApplyModifiedPropertiesWithoutUndo();

            // Ouro, seleção de fase e melhorias do menu.
            MainMenuUpgrades menuUpgrades = menu.AddComponent<MainMenuUpgrades>();
            SerializedObject menuSo = new SerializedObject(menuUpgrades);
            menuSo.FindProperty("goldLabel").objectReferenceValue = menuGold;
            menuSo.FindProperty("stageCountLabel").objectReferenceValue = menuStageCount;
            menuSo.FindProperty("previousStageButton").objectReferenceValue = previousStage;
            menuSo.FindProperty("nextStageButton").objectReferenceValue = nextStage;
            menuSo.FindProperty("menuStateChanged").objectReferenceValue = Load<MenuStateEventSO>("MenuState");
            SerializedProperty rowsProp = menuSo.FindProperty("rows");
            rowsProp.arraySize = upgradeRows.Length;
            for (int i = 0; i < upgradeRows.Length; i++)
            {
                SerializedProperty row = rowsProp.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("type").intValue = upgradeRows[i].type;
                row.FindPropertyRelative("levelLabel").objectReferenceValue = upgradeRows[i].levelLabel;
                row.FindPropertyRelative("effectLabel").objectReferenceValue = upgradeRows[i].effectLabel;
                row.FindPropertyRelative("costLabel").objectReferenceValue = upgradeRows[i].costLabel;
                row.FindPropertyRelative("buyButton").objectReferenceValue = upgradeRows[i].buyButton;
                row.FindPropertyRelative("effectFormat").stringValue = upgradeRows[i].effectFormat;
            }
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            // Opções de som, música e vibração.
            MenuSettingsUI settingsUi = menu.AddComponent<MenuSettingsUI>();
            MenuSettingsUI.SettingRow[] settingRows = CreateSettingsRow(menu.transform);
            SerializedObject settingsSo = new SerializedObject(settingsUi);
            settingsSo.FindProperty("menuStateChanged").objectReferenceValue = Load<MenuStateEventSO>("MenuState");
            SerializedProperty settingProp = settingsSo.FindProperty("rows");
            settingProp.arraySize = settingRows.Length;
            for (int i = 0; i < settingRows.Length; i++)
            {
                SerializedProperty row = settingProp.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("type").intValue = settingRows[i].type;
                row.FindPropertyRelative("label").objectReferenceValue = settingRows[i].label;
                row.FindPropertyRelative("background").objectReferenceValue = settingRows[i].background;
                row.FindPropertyRelative("onText").stringValue = settingRows[i].onText;
                row.FindPropertyRelative("offText").stringValue = settingRows[i].offText;
            }
            settingsSo.ApplyModifiedPropertiesWithoutUndo();

            // Telas fora da gameplay: nenhum texto passa da largura (o título do menu aparecia cortado em telas altas, Issue 6.8).
            // Por último, para valer também para os botões de opções e as linhas de melhoria, criados acima.
            MakeTextsFit(menu);
            MakeTextsFit(victory);
            MakeTextsFit(defeat);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Vanguard] Setup da interface concluído (HUD, tela inicial, vitória e derrota).");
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
            // Expand: o canvas tem pelo menos 1080x1920 em qualquer proporção, então nada é cortado nas laterais em
            // telas altas (20:9) nem em cima e embaixo em telas largas. Com MatchWidthOrHeight 0,5 a largura útil
            // caía abaixo de 1080 em telas altas (Issue 6.5).
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        // ---------------------------------------------------------------- HUD de partida (Issue 5.1)

        private static readonly Color BAR_BACK = new Color(0f, 0f, 0f, 0.55f);
        private static readonly Color PROGRESS_COLOR = new Color(0.2f, 0.75f, 1f);
        private static readonly Color BOSS_COLOR = new Color(1f, 0.25f, 0.2f);
        private static readonly Color GOLD_COLOR = new Color(1f, 0.85f, 0.3f);

        private static void CreateHud(Transform canvas)
        {
            // A raiz acompanha a área segura (notch); o conteúdo fica ancorado ao topo dela.
            GameObject safe = new GameObject("HudSafeArea", typeof(RectTransform));
            safe.transform.SetParent(canvas, false);
            safe.AddComponent<SafeAreaFitter>();

            GameObject hudRoot = new GameObject("Hud", typeof(RectTransform));
            hudRoot.transform.SetParent(safe.transform, false);
            Stretch(hudRoot.GetComponent<RectTransform>());

            TMP_Text stage = CreateTopText(hudRoot.transform, "StageLabel", "FASE 1", 52, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(360f, 80f), Color.white);

            GameObject coin = new GameObject("CoinIcon", typeof(RectTransform));
            coin.transform.SetParent(hudRoot.transform, false);
            RectTransform coinRect = coin.GetComponent<RectTransform>();
            coinRect.anchorMin = coinRect.anchorMax = coinRect.pivot = new Vector2(1f, 1f);
            coinRect.anchoredPosition = new Vector2(-250f, -52f);
            coinRect.sizeDelta = new Vector2(44f, 44f);
            coinRect.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image coinImage = coin.AddComponent<Image>();
            coinImage.color = GOLD_COLOR;
            coinImage.raycastTarget = false;

            TMP_Text gold = CreateTopText(hudRoot.transform, "GoldLabel", "0", 56, TextAlignmentOptions.Right,
                new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(190f, 80f), GOLD_COLOR);

            GameObject progressBar = CreateBar(hudRoot.transform, "ProgressBar", PROGRESS_COLOR, 0f, out RectTransform progressFill);
            // Sob a barra, no canto direito: acima dela a etiqueta colidia com o número de ouro quando ele pulsa (até 2x, visto no aparelho, Issue 6.8).
            CreateTopText(progressBar.transform, "BossTag", "BOSS", 34, TextAlignmentOptions.Right,
                new Vector2(1f, 0f), new Vector2(0f, -20f), new Vector2(140f, 44f), BOSS_COLOR).rectTransform.pivot = new Vector2(1f, 1f);

            GameObject bossBar = CreateBar(hudRoot.transform, "BossBar", BOSS_COLOR, 1f, out RectTransform bossFill);
            bossBar.SetActive(false);

            // O controlador fica no objeto da área segura (sempre ativo): ele liga e desliga o "Hud" filho e não pode se desativar.
            HUDController hud = safe.AddComponent<HUDController>();
            SerializedObject so = new SerializedObject(hud);
            so.FindProperty("hudRoot").objectReferenceValue = hudRoot;
            so.FindProperty("stageLabel").objectReferenceValue = stage;
            so.FindProperty("goldLabel").objectReferenceValue = gold;
            so.FindProperty("progressFill").objectReferenceValue = progressFill;
            so.FindProperty("progressBar").objectReferenceValue = progressBar;
            so.FindProperty("bossFill").objectReferenceValue = bossFill;
            so.FindProperty("bossBar").objectReferenceValue = bossBar;
            so.FindProperty("gameStateChanged").objectReferenceValue = Load<IntEventSO>("GameStateChanged");
            so.FindProperty("stageNumberChanged").objectReferenceValue = Load<IntEventSO>("StageNumberChanged");
            so.FindProperty("goldChanged").objectReferenceValue = Load<IntEventSO>("GoldChanged");
            so.FindProperty("stageProgress").objectReferenceValue = Load<FloatEventSO>("StageProgress");
            so.FindProperty("bossHealthChanged").objectReferenceValue = Load<FloatEventSO>("BossHealthChanged");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static TMP_Text CreateTopText(Transform parent, string name, string text, float fontSize, TextAlignmentOptions alignment,
            Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            TMP_Text label = CreateText(parent, name, text, fontSize, Vector2.zero, size, color);
            label.alignment = alignment;
            RectTransform rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            return label;
        }

        /// <summary>Barra horizontal sob a linha do título: fundo escuro e retângulo de preenchimento (âncora direita = valor).</summary>
        private static GameObject CreateBar(Transform parent, string name, Color fillColor, float initial, out RectTransform fill)
        {
            GameObject bar = new GameObject(name, typeof(RectTransform));
            bar.transform.SetParent(parent, false);
            RectTransform rect = bar.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -150f);
            rect.sizeDelta = new Vector2(840f, 36f);
            Image back = bar.AddComponent<Image>();
            back.color = BAR_BACK;
            back.raycastTarget = false;

            GameObject fillObject = new GameObject("Fill", typeof(RectTransform));
            fillObject.transform.SetParent(bar.transform, false);
            fill = fillObject.GetComponent<RectTransform>();
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(initial, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            Image image = fillObject.AddComponent<Image>();
            image.color = fillColor;
            image.raycastTarget = false;
            return bar;
        }

        // ---------------------------------------------------------------- Painéis

        private static GameObject CreateMenuPanel(Transform canvas, out MainMenuUpgrades.UpgradeRow[] rows,
            out Button previousStage, out Button nextStage, out TMP_Text goldLabel, out TMP_Text stageCount)
        {
            GameObject panel = CreatePanel(canvas, "MenuPanel");
            CreateText(panel.transform, "Title", "PROJECT VANGUARD", 96, new Vector2(0f, 800f), new Vector2(1000f, 140f), Color.white);
            goldLabel = CreateText(panel.transform, "GoldLabel", "OURO 0", 64, new Vector2(0f, 690f), new Vector2(800f, 100f), new Color(1f, 0.85f, 0.3f));

            // Seleção de fase: setas e rótulo central (o texto "FASE n" é do EndOfStageUI).
            previousStage = CreateStepButton(panel.transform, "PreviousStageButton", "<", new Vector2(-340f, 540f), -1);
            nextStage = CreateStepButton(panel.transform, "NextStageButton", ">", new Vector2(340f, 540f), 1);
            CreateText(panel.transform, "StageLabel", "FASE 1", 72, new Vector2(0f, 560f), new Vector2(520f, 110f), Color.white);
            stageCount = CreateText(panel.transform, "StageCount", "1 / 30", 34, new Vector2(0f, 480f), new Vector2(760f, 56f), new Color(0.75f, 0.8f, 0.9f));

            rows = new[]
            {
                CreateUpgradeRow(panel.transform, "TROPA INICIAL", 0, 270f, "{0} soldados no início"),
                CreateUpgradeRow(panel.transform, "PODER DE FOGO", 1, 70f, "+{0}% de dano"),
                CreateUpgradeRow(panel.transform, "GANHOS DE OURO", 2, -130f, "+{0}% de ouro")
            };

            CreateButton(panel.transform, "PlayButton", "JOGAR", new Vector2(0f, -430f), new Vector2(560f, 170f), GREEN, "RequestPlay");

            // Recomeçar da fase 1: botão próprio (com confirmação), tratado pelo EndOfStageUI.
            GameObject restart = CreateButton(panel.transform, "RestartButton", "RECOMEÇAR DA FASE 1",
                new Vector2(0f, -660f), new Vector2(760f, 120f), GRAY, null);
            restart.transform.Find("Label").GetComponent<TMP_Text>().fontSize = 40f;

            // Botão de teste: zera ouro, tropa e poder de fogo (canto superior direito, ao lado do ouro).
            GameObject reset = CreateButton(panel.transform, "ResetStatsButton", "RESET\nSTATS",
                new Vector2(430f, 690f), new Vector2(200f, 100f), RED, "RequestResetStats");
            TMP_Text resetLabel = reset.transform.Find("Label").GetComponent<TMP_Text>();
            resetLabel.fontSize = 30f;
            resetLabel.textWrappingMode = TextWrappingModes.Normal;
            return panel;
        }

        /// <summary>Linha de botões de opção na base do menu: som, música e vibração.</summary>
        private static MenuSettingsUI.SettingRow[] CreateSettingsRow(Transform menu)
        {
            (string name, string on, string off)[] options =
            {
                ("SoundButton", "SOM\nLIGADO", "SOM\nDESLIGADO"),
                ("MusicButton", "MÚSICA\nLIGADA", "MÚSICA\nDESLIGADA"),
                ("VibrationButton", "VIBRAÇÃO\nLIGADA", "VIBRAÇÃO\nDESLIGADA")
            };

            MenuSettingsUI.SettingRow[] rows = new MenuSettingsUI.SettingRow[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                GameObject button = CreateButton(menu, options[i].name, options[i].on,
                    new Vector2(-330f + 330f * i, -820f), new Vector2(300f, 120f), GREEN, null);
                AddIntRelay(button, "RequestToggleSetting", i);

                TMP_Text label = button.transform.Find("Label").GetComponent<TMP_Text>();
                label.fontSize = 30f;
                label.textWrappingMode = TextWrappingModes.Normal;

                rows[i] = new MenuSettingsUI.SettingRow
                {
                    type = i,
                    label = label,
                    background = button.GetComponent<Image>(),
                    onText = options[i].on,
                    offText = options[i].off
                };
            }

            return rows;
        }

        /// <summary>Dica de arraste da fase 1: texto, trilho e uma mão que desliza (ligada pelo canal TutorialHint).</summary>
        private static void CreateTutorialHint(Transform canvas)
        {
            // A raiz fica sempre ativa (escuta o canal); o painel "Hint" é o que liga e desliga.
            GameObject root = new GameObject("TutorialHint", typeof(RectTransform));
            root.transform.SetParent(canvas, false);
            Stretch(root.GetComponent<RectTransform>());

            GameObject hint = new GameObject("Hint", typeof(RectTransform));
            hint.transform.SetParent(root.transform, false);
            Stretch(hint.GetComponent<RectTransform>());

            CreateText(hint.transform, "Text", "ARRASTE PARA MOVER A TROPA", 56, new Vector2(0f, -140f), new Vector2(1000f, 90f), Color.white);

            GameObject rail = new GameObject("Rail", typeof(RectTransform));
            rail.transform.SetParent(hint.transform, false);
            RectTransform railRect = rail.GetComponent<RectTransform>();
            railRect.anchorMin = railRect.anchorMax = new Vector2(0.5f, 0.5f);
            railRect.anchoredPosition = new Vector2(0f, -260f);
            railRect.sizeDelta = new Vector2(620f, 8f);
            Image railImage = rail.AddComponent<Image>();
            railImage.color = new Color(1f, 1f, 1f, 0.45f);
            railImage.raycastTarget = false;

            GameObject hand = new GameObject("Hand", typeof(RectTransform));
            hand.transform.SetParent(hint.transform, false);
            RectTransform handRect = hand.GetComponent<RectTransform>();
            handRect.anchorMin = handRect.anchorMax = new Vector2(0.5f, 0.5f);
            handRect.anchoredPosition = new Vector2(0f, -260f);
            handRect.sizeDelta = new Vector2(120f, 120f);
            Image handImage = hand.AddComponent<Image>();
            handImage.color = new Color(1f, 1f, 1f, 0.85f);
            handImage.raycastTarget = false;

            hint.SetActive(false); // só aparece quando o canal TutorialHint pedir

            TutorialHintUI ui = root.AddComponent<TutorialHintUI>();
            SerializedObject so = new SerializedObject(ui);
            so.FindProperty("hintRoot").objectReferenceValue = hint;
            so.FindProperty("hand").objectReferenceValue = handRect;
            so.FindProperty("tutorialHint").objectReferenceValue = Load<IntEventSO>("TutorialHint");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Button CreateStepButton(Transform parent, string name, string text, Vector2 position, int delta)
        {
            GameObject go = CreateButton(parent, name, text, position, new Vector2(140f, 140f), BLUE, null);
            AddIntRelay(go, "RequestStageStep", delta);
            return go.GetComponent<Button>();
        }

        /// <summary>Linha de melhoria: nome, nível, efeito e botão de compra com o custo.</summary>
        private static MainMenuUpgrades.UpgradeRow CreateUpgradeRow(Transform parent, string title, int type, float y, string effectFormat)
        {
            GameObject row = new GameObject("Upgrade_" + title.Replace(' ', '_'), typeof(RectTransform));
            row.transform.SetParent(parent, false);
            RectTransform rect = row.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(960f, 170f);
            Image back = row.AddComponent<Image>();
            back.color = new Color(1f, 1f, 1f, 0.08f);
            back.raycastTarget = false;

            TMP_Text name = CreateText(row.transform, "Name", title, 44, new Vector2(-250f, 38f), new Vector2(440f, 60f), Color.white);
            name.alignment = TextAlignmentOptions.Left;
            TMP_Text level = CreateText(row.transform, "Level", "Nv 0", 40, new Vector2(110f, 38f), new Vector2(170f, 60f), new Color(1f, 0.85f, 0.3f));
            level.alignment = TextAlignmentOptions.Left;
            TMP_Text effect = CreateText(row.transform, "Effect", "", 36, new Vector2(-250f, -34f), new Vector2(440f, 60f), new Color(0.75f, 0.8f, 0.9f));
            effect.alignment = TextAlignmentOptions.Left;

            GameObject buy = CreateButton(row.transform, "BuyButton", "0", new Vector2(330f, 0f), new Vector2(280f, 130f), GREEN, null);
            AddIntRelay(buy, "RequestBuyUpgrade", type);
            TMP_Text cost = buy.transform.Find("Label").GetComponent<TMP_Text>();
            cost.fontSize = 52f;

            return new MainMenuUpgrades.UpgradeRow
            {
                type = type,
                levelLabel = level,
                effectLabel = effect,
                costLabel = cost,
                buyButton = buy.GetComponent<Button>(),
                effectFormat = effectFormat
            };
        }

        private static void AddIntRelay(GameObject button, string eventName, int value)
        {
            IntEventButton relay = button.AddComponent<IntEventButton>();
            SerializedObject so = new SerializedObject(relay);
            so.FindProperty("channel").objectReferenceValue = Load<IntEventSO>(eventName);
            so.FindProperty("value").intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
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

        /// <summary>
        /// Liga o ajuste automático de tamanho nos textos do painel: o tamanho desenhado vira o máximo e o texto encolhe até caber
        /// na caixa (que cabe na largura mínima de 1080). A caixa não corta o texto (NoWrap), então sem isto um texto largo
        /// passa da tela. O HUD de gameplay fica de fora: ele atualiza o texto o tempo todo.
        /// </summary>
        public static void MakeTextsFit(GameObject panel)
        {
            foreach (TMP_Text label in panel.GetComponentsInChildren<TMP_Text>(true))
            {
                label.enableAutoSizing = true;
                label.fontSizeMax = label.fontSize;
                label.fontSizeMin = Mathf.Max(16f, label.fontSize * 0.45f);
            }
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
