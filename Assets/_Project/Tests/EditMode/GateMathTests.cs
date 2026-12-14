using NUnit.Framework;

namespace Vanguard.Tests
{
    public class GateMathTests
    {
        // ---- Add
        [TestCase(10, 5, 15)]
        [TestCase(10, 0, 10)]
        [TestCase(10, -4, 6)]
        [TestCase(10, -50, 0)]
        [TestCase(9990, 100, 9999)]
        public void Add(int count, int value, int expected)
        {
            Assert.AreEqual(expected, GateMath.Apply(GateOperation.Add, value, count));
        }

        // ---- Subtract (piso em 0)
        [TestCase(10, 3, 7)]
        [TestCase(10, 10, 0)]
        [TestCase(10, 25, 0)]
        [TestCase(10, -5, 15)]
        [TestCase(0, 5, 0)]
        public void Subtract(int count, int value, int expected)
        {
            Assert.AreEqual(expected, GateMath.Apply(GateOperation.Subtract, value, count));
        }

        // ---- Multiply (teto 9999)
        [TestCase(10, 2, 20)]
        [TestCase(10, 1, 10)]
        [TestCase(10, 0, 0)]
        [TestCase(5000, 3, 9999)]
        [TestCase(9999, 9999, 9999)]
        [TestCase(int.MaxValue, 2, 9999)]
        [TestCase(10, -2, 0)]
        public void Multiply(int count, int value, int expected)
        {
            Assert.AreEqual(expected, GateMath.Apply(GateOperation.Multiply, value, count));
        }

        // ---- Divide (floor, mínimo 1 se count > 0)
        [TestCase(10, 2, 5)]
        [TestCase(10, 3, 3)]
        [TestCase(7, 2, 3)]
        [TestCase(1, 2, 1)]
        [TestCase(3, 10, 1)]
        [TestCase(0, 3, 0)]
        [TestCase(10, 1, 10)]
        public void Divide(int count, int value, int expected)
        {
            Assert.AreEqual(expected, GateMath.Apply(GateOperation.Divide, value, count));
        }

        [TestCase(10, 0)]
        [TestCase(10, -3)]
        public void Divide_ByNonPositive_HasNoEffect(int count, int value)
        {
            Assert.AreEqual(count, GateMath.Apply(GateOperation.Divide, value, count));
        }

        // ---- Favorabilidade (cor)
        [TestCase(GateOperation.Add, -1, false)]
        [TestCase(GateOperation.Add, 0, true)]
        [TestCase(GateOperation.Add, 10, true)]
        [TestCase(GateOperation.Multiply, 0, false)]
        [TestCase(GateOperation.Multiply, 2, true)]
        [TestCase(GateOperation.Subtract, 5, false)]
        [TestCase(GateOperation.Subtract, 0, true)]
        [TestCase(GateOperation.Subtract, -5, true)]
        [TestCase(GateOperation.Divide, 2, false)]
        [TestCase(GateOperation.Divide, 1, true)]
        public void IsFavorable(GateOperation op, int value, bool expected)
        {
            Assert.AreEqual(expected, GateMath.IsFavorable(op, value));
        }

        [Test]
        public void Evolvable_CrossingZero_FlipsFromUnfavorableToFavorable()
        {
            int value = -10;
            const int step = 5;
            Assert.IsFalse(GateMath.IsFavorable(GateOperation.Add, value));

            value += step; // -5
            Assert.IsFalse(GateMath.IsFavorable(GateOperation.Add, value));

            value += step; // 0 -> cruza de < 0 para >= 0
            Assert.IsTrue(GateMath.IsFavorable(GateOperation.Add, value));
        }

        // ---- Texto
        [TestCase(GateOperation.Add, 10, "+{0}", 10)]
        [TestCase(GateOperation.Add, -10, "{0}", -10)]
        [TestCase(GateOperation.Subtract, 4, "-{0}", 4)]
        [TestCase(GateOperation.Subtract, -4, "+{0}", 4)]
        [TestCase(GateOperation.Multiply, 3, "x{0}", 3)]
        public void LabelFormat(GateOperation op, int value, string expectedFormat, int expectedNumber)
        {
            string format = GateMath.GetLabelFormat(op, value, out int number);

            Assert.AreEqual(expectedFormat, format);
            Assert.AreEqual(expectedNumber, number);
        }

        [Test]
        public void LabelFormat_Divide_UsesDivisionSign()
        {
            string format = GateMath.GetLabelFormat(GateOperation.Divide, 2, out int number);

            Assert.AreEqual("÷{0}", format);
            Assert.AreEqual(2, number);
        }
    }
}
