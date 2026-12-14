using NUnit.Framework;

namespace Vanguard.Tests
{
    public class SquadRulesTests
    {
        [TestCase(-5, 0)]
        [TestCase(0, 0)]
        [TestCase(1, 1)]
        [TestCase(9999, 9999)]
        [TestCase(10000, 9999)]
        [TestCase(int.MaxValue, 9999)]
        public void ClampCount_LimitsTo0And9999(int input, int expected)
        {
            Assert.AreEqual(expected, SquadRules.ClampCount(input));
        }

        [TestCase(0, 0)]
        [TestCase(1, 1)]
        [TestCase(99, 99)]
        [TestCase(100, 100)]
        [TestCase(101, 100)]
        [TestCase(9999, 100)]
        public void VisualCount_NeverExceedsVisualCap(int active, int expected)
        {
            Assert.AreEqual(expected, SquadRules.VisualCount(active));
        }

        [TestCase(1, 1f)]
        [TestCase(100, 1f)]
        [TestCase(101, 1.01f)]
        [TestCase(250, 2.5f)]
        [TestCase(9999, 99.99f)]
        public void DamageMultiplier_ScalesAboveVisualCap(int active, float expected)
        {
            Assert.AreEqual(expected, SquadRules.DamageMultiplier(active), 1e-4f);
        }

        [Test]
        public void Constants_MatchClosedGameRules()
        {
            Assert.AreEqual(100, SquadRules.VISUAL_CAP);
            Assert.AreEqual(9999, SquadRules.MAX_SQUAD);
        }
    }
}
