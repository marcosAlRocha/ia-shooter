using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Vanguard.Tests
{
    public class SettingsAndTutorialTests
    {
        private string path;

        [SetUp]
        public void SetUp()
        {
            path = Path.Combine(Path.GetTempPath(), "vanguard_settings_" + System.Guid.NewGuid() + ".json");
            SoundSettings.ResetDefaults();
            FeedbackSettings.ResetDefaults();
        }

        [TearDown]
        public void TearDown()
        {
            if (File.Exists(path)) File.Delete(path);
            SoundSettings.ResetDefaults();
            FeedbackSettings.ResetDefaults();
        }

        // ---------------------------------------------------------------- Opções

        [Test]
        public void NewSave_HasEverythingOn_AndTutorialPending()
        {
            SaveData data = SaveData.CreateNew();

            foreach (SettingType type in new[] { SettingType.Sfx, SettingType.Music, SettingType.Vibration })
            {
                Assert.IsTrue(GameSettings.IsOn(data, type), type.ToString());
            }

            Assert.IsFalse(data.tutorialDone);
        }

        [Test]
        public void Toggle_FlipsOnlyThatSetting_AndReturnsNewState()
        {
            SaveData data = SaveData.CreateNew();

            Assert.IsFalse(GameSettings.Toggle(data, SettingType.Music));
            Assert.IsFalse(GameSettings.IsOn(data, SettingType.Music));
            Assert.IsTrue(GameSettings.IsOn(data, SettingType.Sfx));
            Assert.IsTrue(GameSettings.IsOn(data, SettingType.Vibration));

            Assert.IsTrue(GameSettings.Toggle(data, SettingType.Music));
            Assert.IsTrue(GameSettings.IsOn(data, SettingType.Music));
        }

        [Test]
        public void Apply_CopiesTheSaveToRuntimeSettings()
        {
            SaveData data = SaveData.CreateNew();
            data.sfxOff = true;
            data.vibrationOff = true;

            GameSettings.Apply(data);

            Assert.IsFalse(SoundSettings.Sfx);
            Assert.IsTrue(SoundSettings.Music);
            Assert.IsFalse(FeedbackSettings.Haptics);
        }

        [Test]
        public void Apply_TurnsThingsBackOn()
        {
            SoundSettings.Sfx = false;
            SoundSettings.Music = false;
            FeedbackSettings.Haptics = false;

            GameSettings.Apply(SaveData.CreateNew());

            Assert.IsTrue(SoundSettings.Sfx);
            Assert.IsTrue(SoundSettings.Music);
            Assert.IsTrue(FeedbackSettings.Haptics);
        }

        [Test]
        public void HapticsOff_StopsPulses()
        {
            Haptics.ResetRateLimit();
            SaveData data = SaveData.CreateNew();
            data.vibrationOff = true;
            GameSettings.Apply(data);

            Assert.IsFalse(Haptics.Pulse(HapticStrength.Light));
        }

        // ---------------------------------------------------------------- Save

        [Test]
        public void OldSaveWithoutTheNewFields_LoadsWithEverythingOn()
        {
            File.WriteAllText(path, "{\"version\":1,\"currentStage\":3,\"gold\":120,\"startSquadLevel\":2,\"firePowerLevel\":1,\"goldBonusLevel\":0}");

            SaveData data = new SaveSystem(path).Load();

            Assert.AreEqual(3, data.currentStage);
            Assert.AreEqual(120, data.gold);
            Assert.IsTrue(GameSettings.IsOn(data, SettingType.Sfx));
            Assert.IsTrue(GameSettings.IsOn(data, SettingType.Music));
            Assert.IsTrue(GameSettings.IsOn(data, SettingType.Vibration));
            Assert.IsFalse(data.tutorialDone);
        }

        [Test]
        public void SettingsAndTutorial_SurviveSaveRoundTrip()
        {
            SaveSystem system = new SaveSystem(path);
            SaveData data = SaveData.CreateNew();
            GameSettings.Toggle(data, SettingType.Sfx);
            GameSettings.Toggle(data, SettingType.Vibration);
            data.tutorialDone = true;
            Assert.IsTrue(system.Save(data));

            SaveData loaded = system.Load();

            Assert.IsFalse(GameSettings.IsOn(loaded, SettingType.Sfx));
            Assert.IsTrue(GameSettings.IsOn(loaded, SettingType.Music));
            Assert.IsFalse(GameSettings.IsOn(loaded, SettingType.Vibration));
            Assert.IsTrue(loaded.tutorialDone);
        }

        [Test]
        public void ResetStageProgress_KeepsSettingsAndTutorial()
        {
            SaveData data = SaveData.CreateNew();
            data.currentStage = 8;
            data.musicOff = true;
            data.tutorialDone = true;

            data.ResetStageProgress();

            Assert.AreEqual(0, data.currentStage);
            Assert.IsTrue(data.musicOff);
            Assert.IsTrue(data.tutorialDone);
        }

        // ---------------------------------------------------------------- Tutorial

        [Test]
        public void Tutorial_ShowsOnlyOnStageOne_UntilDone()
        {
            SaveData data = SaveData.CreateNew();

            Assert.IsTrue(TutorialRules.ShouldShow(data, 0));
            Assert.IsFalse(TutorialRules.ShouldShow(data, 1));
            Assert.IsFalse(TutorialRules.ShouldShow(data, 29));

            data.tutorialDone = true;
            Assert.IsFalse(TutorialRules.ShouldShow(data, 0));
        }

        [Test]
        public void Tutorial_NullSave_DoesNotShow()
        {
            Assert.IsFalse(TutorialRules.ShouldShow(null, 0));
        }

        // ---------------------------------------------------------------- Estado do menu

        [Test]
        public void MenuState_ReportsTheSettings()
        {
            UpgradeConfigSO config = ScriptableObject.CreateInstance<UpgradeConfigSO>();
            try
            {
                SaveData data = SaveData.CreateNew();
                GameSettings.Toggle(data, SettingType.Music);

                MenuState state = MenuFlowController.Build(data, 0, 30, config, 10, 0.1f);

                Assert.IsTrue(state.sfxOn);
                Assert.IsFalse(state.musicOn);
                Assert.IsTrue(state.vibrationOn);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void MenuState_ReportsTheSettings_EvenWithoutUpgradeConfig()
        {
            SaveData data = SaveData.CreateNew();
            data.vibrationOff = true;

            MenuState state = MenuFlowController.Build(data, 0, 30, null, 10, 0.1f);

            Assert.IsFalse(state.vibrationOn);
            Assert.IsTrue(state.sfxOn);
        }

        // ---------------------------------------------------------------- Cena

        [Test]
        public void MainScene_TutorialAndSettingsAreWired()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainScene.unity", OpenSceneMode.Single);

            TutorialController tutorial = Object.FindFirstObjectByType<TutorialController>();
            Assert.NotNull(tutorial, "rode Vanguard/Setup/Stages");
            AssertFields(tutorial, "TutorialController", "stageStarted", "dragStarted", "gameStateChanged", "tutorialHint");

            DragInput drag = Object.FindFirstObjectByType<DragInput>();
            AssertFields(drag, "DragInput", "dragStarted");
            Assert.AreEqual("PlayerDragged", new SerializedObject(drag).FindProperty("dragStarted").objectReferenceValue.name);

            MenuFlowController flow = Object.FindFirstObjectByType<MenuFlowController>();
            AssertFields(flow, "MenuFlowController", "requestToggleSetting");

            TutorialHintUI hint = Object.FindFirstObjectByType<TutorialHintUI>(FindObjectsInactive.Include);
            Assert.NotNull(hint, "rode Vanguard/Setup/UI");
            AssertFields(hint, "TutorialHintUI", "hintRoot", "hand", "tutorialHint");
            Assert.IsFalse(hint.transform.Find("Hint").gameObject.activeSelf, "a dica começa escondida");
            Assert.IsTrue(hint.gameObject.activeSelf, "a raiz da dica fica sempre ativa para escutar o canal");

            MenuSettingsUI settings = Object.FindFirstObjectByType<MenuSettingsUI>(FindObjectsInactive.Include);
            Assert.NotNull(settings, "rode Vanguard/Setup/UI");
            AssertFields(settings, "MenuSettingsUI", "menuStateChanged");

            SerializedProperty rows = new SerializedObject(settings).FindProperty("rows");
            Assert.AreEqual(GameSettings.COUNT, rows.arraySize);
            for (int i = 0; i < rows.arraySize; i++)
            {
                SerializedProperty row = rows.GetArrayElementAtIndex(i);
                Assert.AreEqual(i, row.FindPropertyRelative("type").intValue, "uma linha por SettingType, em ordem");

                var label = (Component)row.FindPropertyRelative("label").objectReferenceValue;
                var background = (Component)row.FindPropertyRelative("background").objectReferenceValue;
                Assert.NotNull(label, $"linha {i}: label");
                Assert.NotNull(background, $"linha {i}: background");

                SerializedObject relay = new SerializedObject(background.GetComponent<IntEventButton>());
                Assert.AreEqual("RequestToggleSetting", relay.FindProperty("channel").objectReferenceValue.name);
                Assert.AreEqual(i, relay.FindProperty("value").intValue);
            }
        }

        [Test]
        public void MainScene_HintDrawsBehindTheScreens()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainScene.unity", OpenSceneMode.Single);
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            int hintIndex = Object.FindFirstObjectByType<TutorialHintUI>(FindObjectsInactive.Include).transform.GetSiblingIndex();

            Assert.Less(hintIndex, canvas.transform.Find("MenuPanel").GetSiblingIndex());
            Assert.Less(hintIndex, canvas.transform.Find("VictoryPanel").GetSiblingIndex());
            Assert.Less(hintIndex, canvas.transform.Find("DefeatPanel").GetSiblingIndex());
        }

        private static void AssertFields(Object target, string label, params string[] fields)
        {
            SerializedObject so = new SerializedObject(target);
            foreach (string field in fields) Assert.NotNull(so.FindProperty(field).objectReferenceValue, $"{label}.{field}");
        }

        // ---------------------------------------------------------------- Código

        [Test]
        public void NewUiScripts_DoNotReferenceGameplayOrAllocateInUpdate()
        {
            string[] forbidden = { "SquadManager", "StageDirector", "GoldManager", "GameManager", "PlayerProgress", "StageFlowController", "TutorialController", "AudioManager", "SoundSettings", "FeedbackSettings" };
            foreach (string name in new[] { "TutorialHintUI.cs", "MenuSettingsUI.cs" })
            {
                string text = File.ReadAllText(Path.GetFullPath("Assets/_Project/Scripts/UI/" + name));
                foreach (string type in forbidden) Assert.IsFalse(Regex.IsMatch(text, @"\b" + type + @"\b"), $"{name} referencia {type}");
                StringAssert.DoesNotContain("GetComponent", text, name);
            }

            string hint = File.ReadAllText(Path.GetFullPath("Assets/_Project/Scripts/UI/TutorialHintUI.cs"));
            int start = hint.IndexOf("private void Update()", System.StringComparison.Ordinal);
            int end = hint.IndexOf("private void OnHint", System.StringComparison.Ordinal);
            string update = hint.Substring(start, end - start);
            StringAssert.DoesNotContain("new ", update.Replace("new Vector2", ""), "Update não deve alocar");
        }
    }
}
