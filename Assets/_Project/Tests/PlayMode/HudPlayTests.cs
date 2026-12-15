using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    public class HudPlayTests
    {
        private GameObject host;
        private HUDController hud;
        private IntEventSO state, stage, gold;
        private FloatEventSO progress, bossHealth;
        private RectTransform progressFill, bossFill;
        private GameObject progressBar, bossBar;
        private TMP_Text stageLabel, goldLabel;

        private static void Set(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        }

        private RectTransform NewRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        [SetUp]
        public void SetUp()
        {
            host = new GameObject("HudTest", typeof(RectTransform));
            host.SetActive(false);
            hud = host.AddComponent<HUDController>();

            state = ScriptableObject.CreateInstance<IntEventSO>();
            stage = ScriptableObject.CreateInstance<IntEventSO>();
            gold = ScriptableObject.CreateInstance<IntEventSO>();
            progress = ScriptableObject.CreateInstance<FloatEventSO>();
            bossHealth = ScriptableObject.CreateInstance<FloatEventSO>();

            progressBar = NewRect("ProgressBar", host.transform).gameObject;
            progressFill = NewRect("Fill", progressBar.transform);
            progressFill.anchorMin = Vector2.zero;
            progressFill.anchorMax = new Vector2(0f, 1f);
            bossBar = NewRect("BossBar", host.transform).gameObject;
            bossFill = NewRect("Fill", bossBar.transform);
            bossFill.anchorMin = Vector2.zero;
            bossFill.anchorMax = new Vector2(1f, 1f);

            stageLabel = new GameObject("Stage").AddComponent<TextMeshProUGUI>();
            goldLabel = new GameObject("Gold").AddComponent<TextMeshProUGUI>();
            stageLabel.transform.SetParent(host.transform, false);
            goldLabel.transform.SetParent(host.transform, false);

            Set(hud, "hudRoot", host);
            Set(hud, "stageLabel", stageLabel);
            Set(hud, "goldLabel", goldLabel);
            Set(hud, "progressFill", progressFill);
            Set(hud, "progressBar", progressBar);
            Set(hud, "bossFill", bossFill);
            Set(hud, "bossBar", bossBar);
            Set(hud, "gameStateChanged", state);
            Set(hud, "stageNumberChanged", stage);
            Set(hud, "goldChanged", gold);
            Set(hud, "stageProgress", progress);
            Set(hud, "bossHealthChanged", bossHealth);

            // O HUD começa escondido (menu) e é o próprio hudRoot que alterna: ativa o objeto do componente, que não pode
            // se desativar a si mesmo, então o teste usa um filho como raiz.
            GameObject root = NewRect("Root", host.transform).gameObject;
            Set(hud, "hudRoot", root);
            host.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(host); // leva os textos junto (são filhos)
            foreach (UnityEngine.Object o in new UnityEngine.Object[] { state, stage, gold, progress, bossHealth })
            {
                if (o != null) UnityEngine.Object.DestroyImmediate(o);
            }
        }

        private void Go(GameState s)
        {
            state.Raise((int)s);
        }

        [UnityTest]
        public IEnumerator Hud_StartsHidden_ShowsWhilePlaying_AndHidesAtTheEnd()
        {
            yield return null;
            Assert.IsFalse(hud.IsVisible);

            Go(GameState.Playing);
            Assert.IsTrue(hud.IsVisible);

            Go(GameState.Victory);
            Assert.IsFalse(hud.IsVisible);

            Go(GameState.Menu);
            Assert.IsFalse(hud.IsVisible);
        }

        [UnityTest]
        public IEnumerator StageAndGold_ShowTheirValues()
        {
            yield return null;

            stage.Raise(7);
            gold.Raise(1234);

            Assert.AreEqual("FASE 7", Parsed(stageLabel));
            Assert.AreEqual("1234", Parsed(goldLabel));
            Assert.AreEqual(1234, hud.GoldShown);
        }

        private static string Parsed(TMP_Text label)
        {
            return label.text; // SetText grava o texto já formatado; sem Canvas o mesh não é gerado
        }

        [UnityTest]
        public IEnumerator Progress_FillsSmoothly_TowardsTheBoss()
        {
            yield return null;
            Go(GameState.Playing);

            progress.Raise(0.5f);
            Assert.AreEqual(0.5f, hud.ProgressTarget);
            Assert.AreEqual(0f, progressFill.anchorMax.x, "ainda não animou");

            hud.Tick(0.05f);
            Assert.Greater(progressFill.anchorMax.x, 0f);
            Assert.Less(progressFill.anchorMax.x, 0.5f);

            for (int i = 0; i < 60; i++) hud.Tick(0.05f);
            Assert.AreEqual(0.5f, progressFill.anchorMax.x, 0.0001f);
        }

        [UnityTest]
        public IEnumerator Progress_ResetsWithoutAnimatingBackwards_OnANewStage()
        {
            yield return null;
            Go(GameState.Playing);
            progress.Raise(0.9f);
            for (int i = 0; i < 60; i++) hud.Tick(0.05f);

            progress.Raise(0f); // fase nova

            Assert.AreEqual(0f, hud.ProgressShown);
            hud.Tick(0.016f);
            Assert.AreEqual(0f, progressFill.anchorMax.x);
        }

        [UnityTest]
        public IEnumerator Progress_IsClamped()
        {
            yield return null;
            Go(GameState.Playing);

            progress.Raise(7f);

            Assert.AreEqual(1f, hud.ProgressTarget);
        }

        [UnityTest]
        public IEnumerator BossFight_SwapsToTheBossHealthBar()
        {
            yield return null;
            Go(GameState.Playing);
            Assert.IsTrue(progressBar.activeSelf);
            Assert.IsFalse(bossBar.activeSelf);

            Go(GameState.BossFight);

            Assert.IsFalse(progressBar.activeSelf);
            Assert.IsTrue(bossBar.activeSelf);
            Assert.AreEqual(1f, bossFill.anchorMax.x, "o boss entra com a vida cheia");

            bossHealth.Raise(0.4f);
            for (int i = 0; i < 60; i++) hud.Tick(0.05f);
            Assert.AreEqual(0.4f, bossFill.anchorMax.x, 0.0001f);
        }

        [UnityTest]
        public IEnumerator NewRun_AfterTheBoss_StartsWithEmptyBars()
        {
            yield return null;
            Go(GameState.Playing);
            progress.Raise(1f);
            for (int i = 0; i < 60; i++) hud.Tick(0.05f);
            Go(GameState.BossFight);
            Go(GameState.Victory);

            Go(GameState.Menu);
            Go(GameState.Playing);

            Assert.AreEqual(0f, hud.ProgressShown);
            Assert.AreEqual(0f, progressFill.anchorMax.x);
            Assert.IsTrue(progressBar.activeSelf);
            Assert.IsFalse(bossBar.activeSelf);
        }

        [UnityTest]
        public IEnumerator Gold_PunchesOnGain_AndSettlesBackToNormalSize()
        {
            yield return null;
            Go(GameState.Playing);

            gold.Raise(10);
            hud.Tick(0.016f);
            Assert.Greater(goldLabel.transform.localScale.x, 1f, "pulso ao ganhar ouro");

            for (int i = 0; i < 120; i++) hud.Tick(0.05f);
            Assert.AreEqual(1f, goldLabel.transform.localScale.x, 0.0001f);

            gold.Raise(0); // zerou na fase nova: sem pulso
            hud.Tick(0.016f);
            Assert.AreEqual(1f, goldLabel.transform.localScale.x, 0.0001f);
        }

        [UnityTest]
        public IEnumerator Hud_StopsListening_WhenDisabled()
        {
            yield return null;
            host.SetActive(false);

            Assert.DoesNotThrow(() => state.Raise((int)GameState.Playing));
            Assert.DoesNotThrow(() => gold.Raise(5));
            host.SetActive(true);
            Assert.IsFalse(hud.IsVisible);
        }

        [UnityTest]
        public IEnumerator Tick_AllocatesNothing()
        {
            yield return null;
            Go(GameState.Playing);
            progress.Raise(1f);
            for (int i = 0; i < 30; i++) hud.Tick(0.016f);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 300; i++)
            {
                progress.Raise(i % 2 == 0 ? 1f : 0.2f);
                gold.Raise(i);
                hud.Tick(0.016f);
            }

            Assert.AreEqual(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
