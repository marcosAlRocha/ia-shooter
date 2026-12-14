using NUnit.Framework;

namespace Vanguard.Tests
{
    public class GameStateRulesTests
    {
        [TestCase(GameState.Menu, GameState.Playing, true)]
        [TestCase(GameState.Playing, GameState.BossFight, true)]
        [TestCase(GameState.Playing, GameState.GameOver, true)]
        [TestCase(GameState.BossFight, GameState.Victory, true)]
        [TestCase(GameState.BossFight, GameState.GameOver, true)]
        [TestCase(GameState.Victory, GameState.Menu, true)]
        [TestCase(GameState.GameOver, GameState.Playing, true)]
        [TestCase(GameState.Menu, GameState.BossFight, false)]
        [TestCase(GameState.Menu, GameState.GameOver, false)]
        [TestCase(GameState.Victory, GameState.GameOver, false)]
        [TestCase(GameState.GameOver, GameState.Victory, false)]
        [TestCase(GameState.Playing, GameState.Playing, false)]
        public void CanTransition_FollowsRules(GameState from, GameState to, bool expected)
        {
            Assert.AreEqual(expected, GameStateRules.CanTransition(from, to));
        }
    }
}
