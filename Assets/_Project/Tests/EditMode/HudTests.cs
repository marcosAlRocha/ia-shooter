using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Vanguard.Tests
{
    public class HudTests
    {
        [Test]
        public void Hud_IsVisibleOnlyWhilePlaying()
        {
            Assert.IsTrue(HudRules.IsVisible(GameState.Playing));
            Assert.IsTrue(HudRules.IsVisible(GameState.BossFight));
            Assert.IsFalse(HudRules.IsVisible(GameState.Menu));
            Assert.IsFalse(HudRules.IsVisible(GameState.Victory));
            Assert.IsFalse(HudRules.IsVisible(GameState.GameOver));
        }

        [Test]
        public void BossBar_ReplacesTheProgressBarOnlyInTheBossFight()
        {
            Assert.IsTrue(HudRules.ShowsBossBar(GameState.BossFight));
            Assert.IsFalse(HudRules.ShowsBossBar(GameState.Playing));
        }

        [Test]
        public void Fill_IsClampedToZeroOne()
        {
            Assert.AreEqual(0f, HudRules.ClampFill(-0.4f));
            Assert.AreEqual(1f, HudRules.ClampFill(3f));
            Assert.AreEqual(0.4f, HudRules.ClampFill(0.4f));
        }

        [Test]
        public void Smooth_ApproachesWithoutOvershoot()
        {
            Assert.AreEqual(HudRules.BAR_SPEED * 0.1f, HudRules.Smooth(0f, 1f, 0.1f), 0.0001f);
            Assert.AreEqual(0.5f, HudRules.Smooth(0.49f, 0.5f, 1f), "não passa do alvo");
            Assert.AreEqual(0.2f, HudRules.Smooth(0.9f, 0.2f, 10f), "também desce");
        }

        [Test]
        public void SafeArea_BecomesNormalizedAnchors()
        {
            SafeAreaFitter.ToAnchors(new Rect(0f, 100f, 1080f, 1700f), 1080, 1920, out Vector2 min, out Vector2 max);
            Assert.AreEqual(0f, min.x);
            Assert.AreEqual(100f / 1920f, min.y, 0.0001f);
            Assert.AreEqual(1f, max.x);
            Assert.AreEqual(1800f / 1920f, max.y, 0.0001f);

            SafeAreaFitter.ToAnchors(new Rect(0, 0, 0, 0), 0, 0, out min, out max);
            Assert.AreEqual(Vector2.zero, min);
            Assert.AreEqual(Vector2.one, max);
        }

        [Test]
        public void UiScripts_NeverReferenceGameplayTypes()
        {
            string[] forbidden =
            {
                "SquadManager", "SquadShooter", "StageDirector", "BossController", "EnemyBase", "MathGate",
                "GoldManager", "GameManager", "PoolManager", "PlayerProgress"
            };

            foreach (string file in Directory.GetFiles(Path.GetFullPath("Assets/_Project/Scripts/UI"), "*.cs"))
            {
                string text = File.ReadAllText(file);
                foreach (string type in forbidden)
                {
                    Assert.IsFalse(Regex.IsMatch(text, @"\b" + type + @"\b"), $"{Path.GetFileName(file)} referencia {type}");
                }
            }
        }

        [Test]
        public void HudScript_DoesNotAllocateInUpdate()
        {
            string text = File.ReadAllText(Path.GetFullPath("Assets/_Project/Scripts/UI/HUDController.cs"));
            StringAssert.DoesNotContain("GetComponent", text);
            StringAssert.DoesNotContain("string.Format", text);
            StringAssert.DoesNotContain("ToString(", text);
        }

        [Test]
        public void MainScene_HasTheHudWiredToEventsOnly()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainScene.unity", OpenSceneMode.Single);
            HUDController hud = Object.FindFirstObjectByType<HUDController>(FindObjectsInactive.Include);
            Assert.NotNull(hud, "rode Vanguard/Setup/UI");

            SerializedObject so = new SerializedObject(hud);
            string[] required =
            {
                "hudRoot", "stageLabel", "goldLabel", "progressFill", "progressBar", "bossFill", "bossBar",
                "gameStateChanged", "stageNumberChanged", "goldChanged", "stageProgress", "bossHealthChanged"
            };
            foreach (string name in required) Assert.NotNull(so.FindProperty(name).objectReferenceValue, name);

            Assert.AreEqual("GoldChanged", so.FindProperty("goldChanged").objectReferenceValue.name);
            Assert.AreEqual("StageProgress", so.FindProperty("stageProgress").objectReferenceValue.name);
            Assert.AreEqual("BossHealthChanged", so.FindProperty("bossHealthChanged").objectReferenceValue.name);
            Assert.IsNotNull(hud.GetComponentInParent<SafeAreaFitter>(true), "o HUD respeita a área segura");
        }

        [Test]
        public void MainScene_HudDrawsBehindTheScreens()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainScene.unity", OpenSceneMode.Single);
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            int hudIndex = Object.FindFirstObjectByType<HUDController>(FindObjectsInactive.Include).transform.GetSiblingIndex();
            int menuIndex = canvas.transform.Find("MenuPanel").GetSiblingIndex();
            int defeatIndex = canvas.transform.Find("DefeatPanel").GetSiblingIndex();

            Assert.Less(hudIndex, menuIndex);
            Assert.Less(hudIndex, defeatIndex);
        }
    }
}
