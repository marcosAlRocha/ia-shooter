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
    }
}
