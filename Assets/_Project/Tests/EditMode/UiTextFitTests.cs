using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Vanguard.Tests
{
    /// <summary>
    /// Issue 6.8: no aparelho (20:9) o título do menu aparecia cortado nas laterais. A caixa do texto não corta (NoWrap), então
    /// o que vale é a largura do texto RENDERIZADO. Estes testes medem os textos das telas de menu, vitória e derrota, inclusive
    /// com os piores valores que o jogo pode mostrar.
    /// </summary>
    public class UiTextFitTests
    {
        private const float MIN_CANVAS_WIDTH = 1080f;   // CanvasScaler em Expand
        private const float SIDE_PADDING = 24f;         // folga de cada lado da tela

        // Pior caso de cada texto variável (chave: painel/nome). Os demais são medidos com o texto que já têm.
        private static readonly Dictionary<string, string> WORST = new Dictionary<string, string>
        {
            { "MenuPanel/GoldLabel", "OURO 2147483647" },
            { "MenuPanel/StageLabel", "FASE 30" },
            { "MenuPanel/StageCount", "30 / 30  (liberada até a 30)" },
            { "VictoryPanel/Title", "FASE 30 CONCLUÍDA!" },
            { "VictoryPanel/Gold", "Ouro: +2147483647" },
            { "VictoryPanel/Bonus", "Bônus de vitória: +2147483647" },
            { "VictoryPanel/Total", "Total: 2147483647" },
            { "DefeatPanel/Gold", "Ouro coletado: +2147483647" },
            { "DefeatPanel/Total", "Total: 2147483647" },
        };

        private static readonly string[] PANELS = { "MenuPanel", "VictoryPanel", "DefeatPanel" };

        private static IEnumerable<(string key, TMP_Text label)> Labels(Canvas canvas)
        {
            foreach (string panelName in PANELS)
            {
                Transform panel = canvas.transform.Find(panelName);
                Assert.NotNull(panel, panelName + " ausente: rode Vanguard/Setup/UI");

                foreach (TMP_Text label in panel.GetComponentsInChildren<TMP_Text>(true))
                {
                    yield return (panelName + "/" + label.name, label);
                }
            }
        }

        [Test]
        public void EveryTextOutsideGameplay_FitsTheScreenWidth_EvenInTheWorstCase()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainScene.unity", OpenSceneMode.Single);
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();

            int measured = 0;
            List<string> offenders = new List<string>();
            foreach ((string key, TMP_Text label) in Labels(canvas))
            {
                string original = label.text;
                if (WORST.TryGetValue(key, out string worst)) label.text = worst;
                else if (label.name == "Label" && label.transform.parent.name == "RestartButton") label.text = "TOQUE DE NOVO PARA CONFIRMAR";

                label.ForceMeshUpdate(true, true);
                float width = label.GetRenderedValues(false).x;
                // Cabe na tela (o que importa) e na própria caixa, com 3% de folga (o TMP mede a margem das letras).
                float allowed = Mathf.Min(MIN_CANVAS_WIDTH - 2f * SIDE_PADDING, label.rectTransform.rect.width * 1.03f + 4f);
                if (width > allowed) offenders.Add($"{key}: \"{label.text}\" mede {width:F0} e cabe {allowed:F0} (fonte {label.fontSize:F0})");

                label.text = original;
                measured++;
            }

            Assert.Greater(measured, 20, "a varredura precisa cobrir os textos das três telas");
            Assert.IsEmpty(offenders, "textos que passam da largura:\n  " + string.Join("\n  ", offenders));
        }

        [Test]
        public void TextsOutsideGameplay_UseAutoSizing_WithTheDesignedSizeAsTheMaximum()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainScene.unity", OpenSceneMode.Single);
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();

            foreach ((string key, TMP_Text label) in Labels(canvas))
            {
                Assert.IsTrue(label.enableAutoSizing, key + ": sem ajuste automático de tamanho");
                Assert.GreaterOrEqual(label.fontSizeMax, label.fontSizeMin, key);
                Assert.Less(label.fontSizeMin, label.fontSizeMax * 0.6f, key + ": o ajuste precisa poder encolher o bastante");
            }
        }

        // ---------------------------------------------------------------- Layout do HUD em unidades do canvas

        /// <summary>
        /// Retângulo de um elemento do HUD em unidades do canvas, a partir das âncoras, pivôs e tamanhos, com o HUD ocupando a tela
        /// de referência (1080x1920). Independe da tela do teste (em lote ela é paisagem) e do SafeAreaFitter.
        /// </summary>
        private static Rect CanvasRect(RectTransform element, RectTransform hudRoot)
        {
            if (element == hudRoot) return new Rect(0f, 0f, 1080f, 1920f);

            Rect parent = CanvasRect((RectTransform)element.parent, hudRoot);
            Vector2 min = element.anchorMin;
            Vector2 max = element.anchorMax;

            if (min != max)
            {
                // Esticado: a âncora define a caixa e os offsets recuam as bordas.
                float x0 = parent.x + parent.width * min.x + element.offsetMin.x;
                float y0 = parent.y + parent.height * min.y + element.offsetMin.y;
                float x1 = parent.x + parent.width * max.x + element.offsetMax.x;
                float y1 = parent.y + parent.height * max.y + element.offsetMax.y;
                return Rect.MinMaxRect(x0, y0, x1, y1);
            }

            Vector2 anchor = new Vector2(parent.x + parent.width * min.x, parent.y + parent.height * min.y);
            Vector2 position = anchor + element.anchoredPosition;
            Vector2 size = element.sizeDelta;
            return new Rect(position.x - element.pivot.x * size.x, position.y - element.pivot.y * size.y, size.x, size.y);
        }

        [Test]
        public void Hud_BossTag_DoesNotOverlapTheGoldCounter_NotEvenWhenItPulses()
        {
            // Visto no aparelho: a etiqueta BOSS ficava em cima do número de ouro quando ele pulsa (HUDController: escala 1 + punch,
            // até 2x, a partir do canto superior direito: cresce para a esquerda e para baixo). Mede-se o pico, não o repouso.
            const float PUNCH_MAX_SCALE = 2f;

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainScene.unity", OpenSceneMode.Single);
            HUDController hud = Object.FindFirstObjectByType<HUDController>(FindObjectsInactive.Include);
            Assert.NotNull(hud);

            RectTransform hudRoot = null;
            RectTransform boss = null;
            RectTransform gold = null;
            foreach (TMP_Text label in hud.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.name == "BossTag") boss = label.rectTransform;
                if (label.name == "GoldLabel") gold = label.rectTransform;
            }

            Assert.NotNull(boss, "BossTag");
            Assert.NotNull(gold, "GoldLabel");
            hudRoot = (RectTransform)gold.parent;
            Assert.AreEqual("Hud", hudRoot.name);

            Rect resting = CanvasRect(gold, hudRoot);
            Rect peak = Rect.MinMaxRect(resting.xMax - resting.width * PUNCH_MAX_SCALE, resting.yMax - resting.height * PUNCH_MAX_SCALE,
                resting.xMax, resting.yMax);

            Assert.IsFalse(CanvasRect(boss, hudRoot).Overlaps(peak),
                $"a etiqueta BOSS {CanvasRect(boss, hudRoot)} fica sob o contador de ouro no pico do pulso {peak}");

            // O próprio teste: com a geometria antiga (etiqueta acima da barra), a sobreposição TEM de ser detectada.
            Vector2 savedPosition = boss.anchoredPosition;
            Vector2 savedPivot = boss.pivot;
            boss.pivot = new Vector2(1f, 0f);
            boss.anchoredPosition = new Vector2(0f, 8f);
            bool oldLayoutDetected = CanvasRect(boss, hudRoot).Overlaps(peak);
            boss.pivot = savedPivot;
            boss.anchoredPosition = savedPosition;
            Assert.IsTrue(oldLayoutDetected, "o teste não detecta a sobreposição da geometria antiga: não protege nada");
        }

        [Test]
        public void GameplayHud_KeepsFixedSizes_BecauseItUpdatesEveryFrame()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainScene.unity", OpenSceneMode.Single);
            HUDController hud = Object.FindFirstObjectByType<HUDController>(FindObjectsInactive.Include);
            Assert.NotNull(hud);

            foreach (TMP_Text label in hud.GetComponentsInChildren<TMP_Text>(true))
            {
                Assert.IsFalse(label.enableAutoSizing, "HUD " + label.name + ": o ajuste automático recalcula o layout a cada SetText");
            }
        }
    }
}
