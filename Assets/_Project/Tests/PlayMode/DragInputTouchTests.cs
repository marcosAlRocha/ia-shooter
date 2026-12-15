using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    /// <summary>
    /// Issue 6.9: no aparelho o arraste parou de responder no meio da partida e só voltou reiniciando o app. Os testes antigos só
    /// simulam mouse; estes simulam TOQUES, inclusive o toque "preso" (que nunca recebe o aviso de soltar, como quando o sistema
    /// captura o dedo com o gesto de borda) e a perda de foco. O arraste precisa se recuperar sozinho.
    /// </summary>
    public class DragInputTouchTests : InputTestFixture
    {
        private GameObject host;
        private DragInput drag;
        private Touchscreen touchscreen;

        public override void Setup()
        {
            base.Setup();
            touchscreen = InputSystem.AddDevice<Touchscreen>();
            host = new GameObject("DragInputTouchTest");
            drag = host.AddComponent<DragInput>();
        }

        public override void TearDown()
        {
            Object.DestroyImmediate(host);
            base.TearDown();
        }

        private static float QuarterScreen => Screen.width * 0.25f;

        [UnityTest]
        public IEnumerator Touch_Drag_MovesTheSquad_AndStopsOnRelease()
        {
            if (Screen.width <= 0) Assert.Ignore("Screen.width indisponível neste ambiente.");
            yield return null;

            BeginTouch(1, new Vector2(100f, 100f));
            yield return null;
            MoveTouch(1, new Vector2(100f + QuarterScreen, 100f));
            yield return null;

            Assert.IsTrue(drag.IsDragging);
            Assert.AreEqual(9f * 0.25f, drag.TargetX, 0.05f);

            EndTouch(1, new Vector2(100f + QuarterScreen, 100f));
            yield return null;
            float released = drag.TargetX;
            Assert.IsFalse(drag.IsDragging, "soltar o dedo termina o arrasto");

            // Um segundo dedo, depois do primeiro ter saído, também funciona.
            BeginTouch(2, new Vector2(300f, 100f));
            yield return null;
            MoveTouch(2, new Vector2(300f - QuarterScreen * 0.5f, 100f));
            yield return null;
            Assert.IsTrue(drag.TargetX < released, "o segundo toque arrasta para a esquerda");
        }

        [UnityTest]
        public IEnumerator StuckTouch_DoesNotKillTheDrag_TheNewestFingerWins()
        {
            if (Screen.width <= 0) Assert.Ignore("Screen.width indisponível neste ambiente.");
            yield return null;

            // Toque 1 começa e NUNCA termina (o sistema o capturou e o jogo não foi avisado).
            BeginTouch(1, new Vector2(1200f, 100f));
            yield return null;

            // O jogador põe outro dedo e arrasta: a tropa tem de seguir o dedo NOVO, não o preso.
            BeginTouch(2, new Vector2(200f, 100f));
            yield return null;
            MoveTouch(2, new Vector2(200f + QuarterScreen, 100f));
            yield return null;

            Assert.IsTrue(drag.IsDragging, "o arrasto ficou morto por causa do toque preso");
            Assert.AreEqual(9f * 0.25f, drag.TargetX, 0.1f, "a tropa não seguiu o dedo novo");
        }

        [UnityTest]
        public IEnumerator DeviceReset_LikeLosingFocus_EndsTheDrag_AndTheNextTouchWorks()
        {
            if (Screen.width <= 0) Assert.Ignore("Screen.width indisponível neste ambiente.");
            yield return null;

            BeginTouch(1, new Vector2(100f, 100f));
            yield return null;
            MoveTouch(1, new Vector2(100f + QuarterScreen, 100f));
            yield return null;
            Assert.IsTrue(drag.IsDragging);

            // O Input System zera os dispositivos quando o app perde o foco.
            InputSystem.ResetDevice(touchscreen);
            yield return null;
            Assert.IsFalse(drag.IsDragging, "perder o foco solta o arrasto");

            float before = drag.TargetX;
            BeginTouch(3, new Vector2(400f, 100f));
            yield return null;
            MoveTouch(3, new Vector2(400f + QuarterScreen * 0.5f, 100f));
            yield return null;
            Assert.Greater(drag.TargetX, before, "depois de reiniciar, o toque novo arrasta de novo");
        }

        [UnityTest]
        public IEnumerator Update_DoesNotAllocate_WhileDraggingWithTouches()
        {
            if (Screen.width <= 0) Assert.Ignore("Screen.width indisponível neste ambiente.");
            yield return null;

            BeginTouch(1, new Vector2(100f, 100f));
            BeginTouch(2, new Vector2(300f, 100f));
            yield return null;
            MoveTouch(2, new Vector2(400f, 100f));
            yield return null;

            MethodInfo update = typeof(DragInput).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            var tick = (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), drag, update);
            for (int i = 0; i < 20; i++) tick(); // aquecimento

            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 500; i++) tick();
            long allocated = System.GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0L, allocated, "o Update do arraste não pode alocar (regra de 0 B por frame)");
        }

        [UnityTest]
        public IEnumerator StateDrivenDrag_RecoversWhenTheFingerWasAlreadyDownWhenControlStarts()
        {
            if (Screen.width <= 0) Assert.Ignore("Screen.width indisponível neste ambiente.");

            // Com o jogo no menu (controle desligado) um dedo já está na tela; ao entrar em Playing ele passa a arrastar,
            // sem precisar levantar e tocar de novo. (Antes o "começou a tocar" fora de Playing era perdido.)
            GameObject managerHost = new GameObject("GameManagerForTouchTest");
            GameManager manager = managerHost.AddComponent<GameManager>();
            try
            {
                yield return null;
                Assert.AreEqual(GameState.Menu, manager.State);

                BeginTouch(1, new Vector2(100f, 100f));
                yield return null;
                Assert.IsFalse(drag.IsDragging, "no menu o arraste continua ignorado");

                Assert.IsTrue(manager.SetState(GameState.Playing));
                yield return null;
                MoveTouch(1, new Vector2(100f + QuarterScreen, 100f));
                yield return null;

                Assert.IsTrue(drag.IsDragging);
                Assert.AreEqual(9f * 0.25f, drag.TargetX, 0.1f);
            }
            finally
            {
                Object.DestroyImmediate(managerHost);
            }
        }
    }
}
