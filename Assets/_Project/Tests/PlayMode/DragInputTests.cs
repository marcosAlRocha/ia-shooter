using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    public class DragInputTests : InputTestFixture
    {
        private GameObject host;
        private DragInput drag;
        private Mouse mouse;

        public override void Setup()
        {
            base.Setup();
            mouse = InputSystem.AddDevice<Mouse>();
            host = new GameObject("DragInputTest");
            drag = host.AddComponent<DragInput>();
        }

        public override void TearDown()
        {
            // Imediato: o singleton DragInput.Instance precisa ser liberado antes do próximo teste.
            Object.DestroyImmediate(host);
            if (gameManagerHost != null) Object.DestroyImmediate(gameManagerHost);
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator Drag_RightMovesTargetX_AndStopsOnRelease()
        {
            if (Screen.width <= 0) Assert.Ignore("Screen.width indisponível neste ambiente.");

            yield return null; // acomoda o primeiro frame do fixture
            Set(mouse.position, new Vector2(100f, 100f));
            yield return null;
            Press(mouse.leftButton);
            yield return null;

            Set(mouse.position, new Vector2(100f + Screen.width * 0.25f, 100f));
            yield return null;

            Assert.IsTrue(drag.IsDragging);
            Assert.AreEqual(9f * 0.25f, drag.TargetX, 0.05f);

            Release(mouse.leftButton);
            yield return null;
            float xAtRelease = drag.TargetX;

            Set(mouse.position, new Vector2(100f + Screen.width * 0.5f, 100f));
            yield return null;

            Assert.IsFalse(drag.IsDragging);
            Assert.AreEqual(xAtRelease, drag.TargetX, 1e-5f);
        }

        [UnityTest]
        public IEnumerator Drag_IsClampedToLane()
        {
            if (Screen.width <= 0) Assert.Ignore("Screen.width indisponível neste ambiente.");

            yield return null;
            Set(mouse.position, new Vector2(0f, 100f));
            yield return null;
            Press(mouse.leftButton);
            yield return null;

            Set(mouse.position, new Vector2(Screen.width * 3f, 100f));
            yield return null;

            Assert.AreEqual(drag.LaneLimitX, drag.TargetX, 1e-4f);
        }

        // ---------------------------------------------------------------- Só controla durante a partida

        private GameObject gameManagerHost;

        private GameManager CreateGameManager()
        {
            gameManagerHost = new GameObject("GameManagerTest");
            GameManager manager = gameManagerHost.AddComponent<GameManager>();
            return manager;
        }

        private IEnumerator DragRight()
        {
            Set(mouse.position, new Vector2(100f, 100f));
            yield return null;
            Press(mouse.leftButton);
            yield return null;
            Set(mouse.position, new Vector2(100f + Screen.width * 0.25f, 100f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Drag_IsIgnored_WhileInTheMenu()
        {
            if (Screen.width <= 0) Assert.Ignore("Screen.width indisponível neste ambiente.");
            CreateGameManager();
            yield return null;
            Assert.AreEqual(GameState.Menu, GameManager.Instance.State);

            yield return DragRight();

            Assert.IsFalse(drag.ControlEnabled);
            Assert.IsFalse(drag.IsDragging, "O toque no menu não inicia arrasto.");
            Assert.AreEqual(0f, drag.TargetX, "A tropa não se mexe no menu.");
            Object.DestroyImmediate(gameManagerHost);
        }

        [UnityTest]
        public IEnumerator Drag_Works_OnceThePlayerIsPlaying()
        {
            if (Screen.width <= 0) Assert.Ignore("Screen.width indisponível neste ambiente.");
            GameManager manager = CreateGameManager();
            yield return null;
            Assert.IsTrue(manager.SetState(GameState.Playing));

            yield return DragRight();

            Assert.IsTrue(drag.ControlEnabled);
            Assert.IsTrue(drag.IsDragging);
            Assert.AreEqual(9f * 0.25f, drag.TargetX, 0.05f);
            Object.DestroyImmediate(gameManagerHost);
        }

        [UnityTest]
        public IEnumerator Drag_IsReleased_WhenTheGameEndsMidDrag()
        {
            if (Screen.width <= 0) Assert.Ignore("Screen.width indisponível neste ambiente.");
            GameManager manager = CreateGameManager();
            yield return null;
            manager.SetState(GameState.Playing);
            yield return DragRight();
            float xAtEnd = drag.TargetX;

            manager.SetState(GameState.Victory);
            Set(mouse.position, new Vector2(100f + Screen.width * 0.5f, 100f));
            yield return null;

            Assert.IsFalse(drag.ControlEnabled);
            Assert.IsFalse(drag.IsDragging, "O arrasto é solto quando a partida acaba.");
            Assert.AreEqual(xAtEnd, drag.TargetX, 1e-5f);
            Object.DestroyImmediate(gameManagerHost);
        }

        [UnityTest]
        public IEnumerator Control_IsOnlyEnabled_InPlayingAndBossFight()
        {
            GameManager manager = CreateGameManager();
            yield return null;

            Assert.IsFalse(drag.ControlEnabled, "Menu");
            manager.SetState(GameState.Playing);
            Assert.IsTrue(drag.ControlEnabled, "Playing");
            manager.SetState(GameState.BossFight);
            Assert.IsTrue(drag.ControlEnabled, "BossFight");
            manager.SetState(GameState.GameOver);
            Assert.IsFalse(drag.ControlEnabled, "GameOver");
            manager.SetState(GameState.Menu);
            Assert.IsFalse(drag.ControlEnabled, "Menu de novo");
            Object.DestroyImmediate(gameManagerHost);
        }
    }
}
