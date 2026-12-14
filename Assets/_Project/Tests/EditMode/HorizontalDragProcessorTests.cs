using NUnit.Framework;

namespace Vanguard.Tests
{
    public class HorizontalDragProcessorTests
    {
        [Test]
        public void Move_WithoutBegin_ReturnsZero()
        {
            HorizontalDragProcessor p = new HorizontalDragProcessor();

            Assert.AreEqual(0f, p.Move(500f, 0.01f));
        }

        [Test]
        public void Move_ReturnsDeltaScaledByWorldPerPixel()
        {
            HorizontalDragProcessor p = new HorizontalDragProcessor();
            p.Begin(100f);

            Assert.AreEqual(1f, p.Move(200f, 0.01f), 1e-5f);
            Assert.AreEqual(-0.5f, p.Move(150f, 0.01f), 1e-5f);
        }

        [Test]
        public void Move_IsRelativeToLastPosition_NotToStart()
        {
            HorizontalDragProcessor p = new HorizontalDragProcessor();
            p.Begin(0f);
            p.Move(100f, 1f);

            Assert.AreEqual(0f, p.Move(100f, 1f));
        }

        [Test]
        public void End_StopsMovement_NoInertia()
        {
            HorizontalDragProcessor p = new HorizontalDragProcessor();
            p.Begin(0f);
            p.Move(100f, 1f);
            p.End();

            Assert.IsFalse(p.IsDragging);
            Assert.AreEqual(0f, p.Move(300f, 1f));
        }

        [Test]
        public void Begin_ResetsReference_NoJumpFromPreviousDrag()
        {
            HorizontalDragProcessor p = new HorizontalDragProcessor();
            p.Begin(0f);
            p.Move(100f, 1f);
            p.End();

            p.Begin(900f);

            Assert.AreEqual(0f, p.Move(900f, 1f));
        }
    }
}
