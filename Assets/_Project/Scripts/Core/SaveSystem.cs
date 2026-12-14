using System;
using System.IO;
using UnityEngine;

namespace Vanguard
{
    public enum SaveLoadStatus
    {
        /// <summary>Ainda não houve Load.</summary>
        None = 0,

        /// <summary>Não existia arquivo: save novo.</summary>
        Missing = 1,

        /// <summary>Arquivo lido sem alterações de formato.</summary>
        Loaded = 2,

        /// <summary>Arquivo de versão antiga, migrado para a versão atual.</summary>
        Migrated = 3,

        /// <summary>Arquivo de uma versão mais nova que o jogo: campos conhecidos lidos, o resto ignorado.</summary>
        FromNewerVersion = 4,

        /// <summary>Arquivo corrompido: preservado como .corrupt e substituído por um save novo.</summary>
        Corrupt = 5,

        /// <summary>Falha de leitura (permissão, arquivo em uso): save novo em memória, arquivo intocado.</summary>
        ReadError = 6
    }

    /// <summary>
    /// Persistência do progresso em <c>save.json</c> (JsonUtility). Tolerante a falhas: Load nunca lança
    /// exceção, e um arquivo corrompido é preservado ao lado do original (.corrupt) em vez de perdido.
    /// A gravação é atômica (arquivo temporário + substituição).
    /// </summary>
    public sealed class SaveSystem
    {
        public const string FILE_NAME = "save.json";
        private const string TEMP_SUFFIX = ".tmp";
        private const string CORRUPT_SUFFIX = ".corrupt";

        private readonly string path;

        public SaveSystem(string filePath)
        {
            path = filePath;
        }

        /// <summary>Save no local padrão do jogo: <c>Application.persistentDataPath/save.json</c>.</summary>
        public static SaveSystem CreateDefault()
        {
            return new SaveSystem(Path.Combine(Application.persistentDataPath, FILE_NAME));
        }

        public string FilePath => path;

        public bool Exists => File.Exists(path);

        public SaveLoadStatus LastLoadStatus { get; private set; }

        /// <summary>Lê o save. Sempre devolve dados utilizáveis e já saneados.</summary>
        public SaveData Load()
        {
            if (!File.Exists(path))
            {
                LastLoadStatus = SaveLoadStatus.Missing;
                return SaveData.CreateNew();
            }

            string json;
            try
            {
                json = File.ReadAllText(path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[SaveSystem] Não foi possível ler '{path}': {e.Message}");
                LastLoadStatus = SaveLoadStatus.ReadError;
                return SaveData.CreateNew();
            }

            SaveData data = Parse(json);
            if (data == null)
            {
                QuarantineCorruptFile();
                LastLoadStatus = SaveLoadStatus.Corrupt;
                return SaveData.CreateNew();
            }

            bool fromNewer = data.version > SaveData.CURRENT_VERSION;
            bool migrated = SaveMigration.Migrate(data);
            data.Sanitize();

            LastLoadStatus = fromNewer ? SaveLoadStatus.FromNewerVersion
                : migrated ? SaveLoadStatus.Migrated
                : SaveLoadStatus.Loaded;
            return data;
        }

        /// <summary>Grava o save de forma atômica. Retorna false se não conseguiu (o arquivo anterior fica intacto).</summary>
        public bool Save(SaveData data)
        {
            if (data == null) return false;

            SaveData copy = data.Clone();
            copy.Sanitize();
            copy.version = SaveData.CURRENT_VERSION;

            string temp = path + TEMP_SUFFIX;
            try
            {
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

                File.WriteAllText(temp, JsonUtility.ToJson(copy, true));

                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[SaveSystem] Falha ao gravar '{path}': {e.Message}");
                TryDelete(temp);
                return false;
            }
        }

        /// <summary>Apaga o save (e restos de gravação). Usado em "novo jogo" e nos testes.</summary>
        public void Delete()
        {
            TryDelete(path);
            TryDelete(path + TEMP_SUFFIX);
        }

        private static SaveData Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;

            try
            {
                // JsonUtility lança ArgumentException em JSON inválido; "null" ou texto vazio devolvem null.
                return JsonUtility.FromJson<SaveData>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private void QuarantineCorruptFile()
        {
            string corrupt = path + CORRUPT_SUFFIX;
            try
            {
                if (File.Exists(corrupt)) File.Delete(corrupt);
                File.Move(path, corrupt);
                Debug.LogWarning($"[SaveSystem] Save corrompido preservado em '{corrupt}'; começando um novo.");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[SaveSystem] Save corrompido e não foi possível preservá-lo: {e.Message}");
            }
        }

        private static void TryDelete(string file)
        {
            try
            {
                if (File.Exists(file)) File.Delete(file);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // melhor esforço
            }
        }
    }
}
