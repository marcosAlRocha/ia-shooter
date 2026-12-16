using NUnit.Framework;

namespace Vanguard.Tests
{
    /// <summary>Botão provisório "Reset stats" (Issue 6.15): zera progressão e ouro, mantém opções e tutorial.</summary>
    public class ResetStatsTests
    {
        [Test]
        public void ResetStats_ZeraFaseOuroEMelhorias()
        {
            SaveData data = SaveData.CreateNew();
            data.currentStage = 13;
            data.gold = 2534;
            data.startSquadLevel = 22;
            data.firePowerLevel = 14;
            data.goldBonusLevel = 3;

            data.ResetStats();

            Assert.AreEqual(0, data.currentStage);
            Assert.AreEqual(0, data.gold);
            Assert.AreEqual(0, data.startSquadLevel);
            Assert.AreEqual(0, data.firePowerLevel);
            Assert.AreEqual(0, data.goldBonusLevel);
        }

        [Test]
        public void ResetStats_MantemOpcoesETutorial()
        {
            SaveData data = SaveData.CreateNew();
            data.sfxOff = true;
            data.musicOff = true;
            data.vibrationOff = true;
            data.tutorialDone = true;
            data.gold = 100;

            data.ResetStats();

            Assert.IsTrue(data.sfxOff);
            Assert.IsTrue(data.musicOff);
            Assert.IsTrue(data.vibrationOff);
            Assert.IsTrue(data.tutorialDone);
            Assert.AreEqual(SaveData.CURRENT_VERSION, data.version);
        }
    }
}
