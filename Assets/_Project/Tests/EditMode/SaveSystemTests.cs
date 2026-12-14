using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Vanguard.Tests
{
    public class SaveSystemTests
    {
        private string directory;
        private string file;
        private SaveSystem system;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "VanguardSaveTests_" + Guid.NewGuid().ToString("N"));
            file = Path.Combine(directory, SaveSystem.FILE_NAME);
            system = new SaveSystem(file);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        private void WriteRaw(string text)
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(file, text);
        }

        // ---------------------------------------------------------------- Básico

        [Test]
        public void Load_WithoutFile_ReturnsNewGame()
        {
            SaveData data = system.Load();

            Assert.AreEqual(SaveLoadStatus.Missing, system.LastLoadStatus);
            Assert.AreEqual(SaveData.CURRENT_VERSION, data.version);
            Assert.AreEqual(0, data.currentStage);
            Assert.AreEqual(0, data.gold);
            Assert.AreEqual(0, data.startSquadLevel);
            Assert.AreEqual(0, data.firePowerLevel);
            Assert.AreEqual(0, data.goldBonusLevel);
            Assert.IsFalse(system.Exists);
        }

        [Test]
        public void SaveThenLoad_RoundTripsEveryField()
        {
            SaveData original = SaveData.CreateNew();
            original.currentStage = 7;
            original.gold = 1234;
            original.startSquadLevel = 3;
            original.firePowerLevel = 4;
            original.goldBonusLevel = 5;

            Assert.IsTrue(system.Save(original));
            SaveData loaded = system.Load();

            Assert.AreEqual(SaveLoadStatus.Loaded, system.LastLoadStatus);
            Assert.AreEqual(7, loaded.currentStage);
            Assert.AreEqual(1234, loaded.gold);
            Assert.AreEqual(3, loaded.startSquadLevel);
            Assert.AreEqual(4, loaded.firePowerLevel);
            Assert.AreEqual(5, loaded.goldBonusLevel);
        }

        [Test]
        public void SavedFile_IsJsonWithTheDocumentedFields()
        {
            system.Save(SaveData.CreateNew());

            string json = File.ReadAllText(file);

            foreach (string field in new[] { "version", "currentStage", "gold", "startSquadLevel", "firePowerLevel", "goldBonusLevel" })
            {
                StringAssert.Contains($"\"{field}\"", json);
            }
        }

        [Test]
        public void Save_CreatesMissingDirectory_AndLeavesNoTempFile()
        {
            Assert.IsFalse(Directory.Exists(directory));

            Assert.IsTrue(system.Save(SaveData.CreateNew()));

            Assert.IsTrue(File.Exists(file));
            Assert.IsFalse(File.Exists(file + ".tmp"));
        }

        [Test]
        public void Save_Twice_ReplacesTheFile_WithTheLatestData()
        {
            SaveData data = SaveData.CreateNew();
            data.gold = 10;
            system.Save(data);
            data.gold = 99;

            Assert.IsTrue(system.Save(data));

            Assert.AreEqual(99, system.Load().gold);
            Assert.IsFalse(File.Exists(file + ".tmp"));
        }

        [Test]
        public void Save_DoesNotMutateTheCallersObject()
        {
            SaveData data = new SaveData { version = 0, gold = -50 };

            system.Save(data);

            Assert.AreEqual(-50, data.gold, "Quem chama mantém o objeto; o save grava uma cópia saneada.");
            Assert.AreEqual(0, system.Load().gold);
        }

        [Test]
        public void Save_Null_ReturnsFalse()
        {
            Assert.IsFalse(system.Save(null));
            Assert.IsFalse(system.Exists);
        }

        [Test]
        public void Delete_RemovesTheSave()
        {
            system.Save(SaveData.CreateNew());

            system.Delete();

            Assert.IsFalse(system.Exists);
            system.Delete(); // idempotente
        }

        [Test]
        public void DefaultSystem_UsesPersistentDataPath()
        {
            SaveSystem def = SaveSystem.CreateDefault();

            Assert.AreEqual(Path.Combine(Application.persistentDataPath, "save.json"), def.FilePath);
        }

        // ---------------------------------------------------------------- Versionamento

        [Test]
        public void FileWithoutVersion_IsMigratedToCurrent_KeepingData()
        {
            WriteRaw("{\"currentStage\":4,\"gold\":300,\"startSquadLevel\":2,\"firePowerLevel\":1,\"goldBonusLevel\":6}");

            SaveData data = system.Load();

            Assert.AreEqual(SaveLoadStatus.Migrated, system.LastLoadStatus);
            Assert.AreEqual(SaveData.CURRENT_VERSION, data.version);
            Assert.AreEqual(4, data.currentStage);
            Assert.AreEqual(300, data.gold);
            Assert.AreEqual(6, data.goldBonusLevel);
        }

        [Test]
        public void FileFromNewerVersion_LoadsKnownFields_WithoutThrowing()
        {
            WriteRaw("{\"version\":99,\"currentStage\":9,\"gold\":50,\"someFutureField\":123}");

            SaveData data = null;
            Assert.DoesNotThrow(() => data = system.Load());

            Assert.AreEqual(SaveLoadStatus.FromNewerVersion, system.LastLoadStatus);
            Assert.AreEqual(9, data.currentStage);
            Assert.AreEqual(50, data.gold);
        }

        [Test]
        public void Saving_AlwaysWritesTheCurrentVersion()
        {
            system.Save(new SaveData { version = 99, gold = 5 });

            StringAssert.Contains($"\"version\": {SaveData.CURRENT_VERSION}", File.ReadAllText(file));
        }

        [Test]
        public void Migration_IsNoOp_ForCurrentVersion()
        {
            SaveData data = SaveData.CreateNew();

            Assert.IsFalse(SaveMigration.Migrate(data));
            Assert.AreEqual(SaveData.CURRENT_VERSION, data.version);
        }

        // ---------------------------------------------------------------- Arquivo corrompido

        [TestCase("this is not json at all")]
        [TestCase("{\"currentStage\": 3, \"gold\": ")]
        [TestCase("")]
        [TestCase("   \n  ")]
        [TestCase("{{{{")]
        [TestCase("null")]
        public void CorruptFile_FallsBackToNewGame_AndIsPreserved(string content)
        {
            WriteRaw(content);

            SaveData data = null;
            Assert.DoesNotThrow(() => data = system.Load());

            Assert.AreEqual(SaveLoadStatus.Corrupt, system.LastLoadStatus);
            Assert.AreEqual(SaveData.CURRENT_VERSION, data.version);
            Assert.AreEqual(0, data.gold);
            Assert.IsFalse(File.Exists(file), "O arquivo ruim sai do caminho do save.");
            Assert.IsTrue(File.Exists(file + ".corrupt"), "Mas é preservado para análise.");
            Assert.AreEqual(content, File.ReadAllText(file + ".corrupt"));
        }

        [Test]
        public void AfterACorruptLoad_SavingWorks_AndLoadsCleanly()
        {
            WriteRaw("garbage");
            system.Load();

            SaveData data = SaveData.CreateNew();
            data.currentStage = 2;
            Assert.IsTrue(system.Save(data));

            Assert.AreEqual(2, system.Load().currentStage);
            Assert.AreEqual(SaveLoadStatus.Loaded, system.LastLoadStatus);
        }

        [Test]
        public void SecondCorruptFile_ReplacesThePreviousQuarantine()
        {
            WriteRaw("first garbage");
            system.Load();
            WriteRaw("second garbage");

            system.Load();

            Assert.AreEqual("second garbage", File.ReadAllText(file + ".corrupt"));
        }

        [Test]
        public void ArrayInsteadOfObject_DoesNotThrow()
        {
            WriteRaw("[1,2,3]");

            Assert.DoesNotThrow(() => system.Load());
        }

        // ---------------------------------------------------------------- Valores inválidos

        [Test]
        public void InvalidValues_AreClampedOnLoad()
        {
            WriteRaw("{\"version\":1,\"currentStage\":-5,\"gold\":-100,\"startSquadLevel\":99999,\"firePowerLevel\":-1,\"goldBonusLevel\":5000}");

            SaveData data = system.Load();

            Assert.AreEqual(0, data.currentStage);
            Assert.AreEqual(0, data.gold);
            Assert.AreEqual(SaveData.MAX_LEVEL, data.startSquadLevel);
            Assert.AreEqual(0, data.firePowerLevel);
            Assert.AreEqual(SaveData.MAX_LEVEL, data.goldBonusLevel);
        }

        [Test]
        public void AddGold_Saturates_AndIgnoresNonPositive()
        {
            SaveData data = SaveData.CreateNew();
            data.gold = int.MaxValue - 5;

            data.AddGold(100);
            Assert.AreEqual(int.MaxValue, data.gold);

            data.gold = 10;
            data.AddGold(0);
            data.AddGold(-7);
            Assert.AreEqual(10, data.gold);

            data.AddGold(15);
            Assert.AreEqual(25, data.gold);
        }

        [Test]
        public void ReadError_DoesNotThrow_AndDoesNotTouchTheFile()
        {
            WriteRaw("{\"gold\":42,\"version\":1}");

            using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                SaveData data = null;
                Assert.DoesNotThrow(() => data = system.Load());

                Assert.AreEqual(SaveLoadStatus.ReadError, system.LastLoadStatus);
                Assert.AreEqual(0, data.gold);
            }

            Assert.AreEqual(42, system.Load().gold, "Depois de liberado, o save original continua lá.");
        }

        [Test]
        public void FailedWrite_LeavesThePreviousSaveIntact()
        {
            SaveData good = SaveData.CreateNew();
            good.gold = 77;
            system.Save(good);

            bool ok;
            using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                SaveData other = SaveData.CreateNew();
                other.gold = 1;
                ok = system.Save(other);
            }

            Assert.IsFalse(ok);
            Assert.IsFalse(File.Exists(file + ".tmp"), "Sem resto de gravação.");
            Assert.AreEqual(77, system.Load().gold);
        }
    }
}
