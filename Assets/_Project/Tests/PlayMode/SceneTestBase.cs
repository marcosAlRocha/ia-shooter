using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Vanguard.Tests
{
    /// <summary>
    /// Base dos testes que rodam a MainScene real. Carrega a cena de forma aditiva, troca o save por um
    /// arquivo temporário (nunca toca no save do jogador) e descarrega tudo no fim para não vazar singletons.
    /// </summary>
    public abstract class SceneTestBase
    {
        protected const string SCENE = "MainScene";

        private string saveDirectory;

        protected string SavePath { get; private set; }

        protected SaveSystem TempSave { get; private set; }

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "VanguardSceneTests_" + Guid.NewGuid().ToString("N"));
            SavePath = Path.Combine(saveDirectory, SaveSystem.FILE_NAME);
            TempSave = new SaveSystem(SavePath);

            yield return SceneManager.LoadSceneAsync(SCENE, LoadSceneMode.Additive);
            yield return null;
            yield return null;

            UseSave(SaveData.CreateNew());
        }

        [UnityTearDown]
        public IEnumerator UnloadScene()
        {
            Time.timeScale = 1f;

            Scene scene = SceneManager.GetSceneByName(SCENE);
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);

            WorldScroll.Speed = 0f;
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        /// <summary>Grava o save temporário, aponta o jogo para ele e volta ao menu (reanuncia a fase).</summary>
        protected void UseSave(SaveData data)
        {
            Assert.IsTrue(TempSave.Save(data));
            PlayerProgress.Instance.UseSaveSystem(TempSave);

            StageDirector.Instance.Stop();
            StageFlowController.Instance.ReturnToMenu();
        }

        /// <summary>Toca no botão visível com esse nome, como o jogador faria.</summary>
        protected static void Click(string buttonName)
        {
            foreach (Button button in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (button.name == buttonName && button.gameObject.activeInHierarchy && button.interactable)
                {
                    button.onClick.Invoke();
                    return;
                }
            }

            Assert.Fail($"Nenhum botão visível chamado '{buttonName}'.");
        }

        protected static bool IsVisible(string objectName)
        {
            foreach (Transform t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.name == objectName) return t.gameObject.activeInHierarchy;
            }

            Assert.Fail($"Objeto '{objectName}' não existe na cena.");
            return false;
        }

        protected static string TextOf(string path)
        {
            foreach (TMPro.TMP_Text label in UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (GetPath(label.transform).EndsWith(path, StringComparison.Ordinal))
                {
                    label.ForceMeshUpdate(); // SetText com formato só vira texto final depois da atualização
                    return label.GetParsedText();
                }
            }

            Assert.Fail($"Texto '{path}' não existe na cena.");
            return null;
        }

        private static string GetPath(Transform t)
        {
            string path = t.name;
            while (t.parent != null)
            {
                t = t.parent;
                path = t.name + "/" + path;
            }

            return path;
        }
    }
}
