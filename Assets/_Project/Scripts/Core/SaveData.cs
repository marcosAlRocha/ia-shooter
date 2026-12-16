using System;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Conteúdo do save.json (CLAUDE.md §5.4). Serializado com <see cref="JsonUtility"/>.
    /// <c>currentStage</c> é o índice no <see cref="StageCatalogSO"/> (0 = fase 1).
    /// </summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>Versão atual do formato do arquivo.</summary>
        public const int CURRENT_VERSION = 1;

        /// <summary>Teto dos níveis de melhoria (protege contra valores absurdos de um arquivo editado).</summary>
        public const int MAX_LEVEL = 999;

        // Sem inicializador: um arquivo antigo sem o campo deve ler como versão 0 e ser migrado.
        public int version;

        public int currentStage;
        public int gold;
        public int startSquadLevel;
        public int firePowerLevel;
        public int goldBonusLevel;

        // Opções e tutorial (Issue 5.4). Guardamos o "desligado" e o "feito": um arquivo antigo sem estes campos
        // lê como tudo ligado e tutorial pendente, sem precisar de migração.
        public bool sfxOff;
        public bool musicOff;
        public bool vibrationOff;
        public bool tutorialDone;

        /// <summary>Save de um jogador novo, já na versão atual.</summary>
        public static SaveData CreateNew()
        {
            return new SaveData { version = CURRENT_VERSION };
        }

        /// <summary>Volta a progressão de fases para a fase 1. Ouro e melhorias permanentes são mantidos.</summary>
        public void ResetStageProgress()
        {
            currentStage = 0;
        }

        /// <summary>Zera fase, ouro e melhorias. Opções de som/vibração e o tutorial visto são mantidos.</summary>
        public void ResetStats()
        {
            currentStage = 0;
            gold = 0;
            startSquadLevel = 0;
            firePowerLevel = 0;
            goldBonusLevel = 0;
        }

        public SaveData Clone()
        {
            return (SaveData)MemberwiseClone();
        }

        /// <summary>Corrige valores inválidos (negativos ou acima dos tetos), sem lançar exceção.</summary>
        public void Sanitize()
        {
            currentStage = Mathf.Max(0, currentStage);
            gold = Mathf.Max(0, gold);
            startSquadLevel = Mathf.Clamp(startSquadLevel, 0, MAX_LEVEL);
            firePowerLevel = Mathf.Clamp(firePowerLevel, 0, MAX_LEVEL);
            goldBonusLevel = Mathf.Clamp(goldBonusLevel, 0, MAX_LEVEL);
        }

        /// <summary>Soma ouro com saturação em <see cref="int.MaxValue"/> (e ignora valores não positivos).</summary>
        public void AddGold(int amount)
        {
            if (amount <= 0) return;
            gold = (int)Math.Min((long)gold + amount, int.MaxValue);
        }
    }

    /// <summary>Migrações entre versões do formato. Cada passo leva a versão N para N+1.</summary>
    public static class SaveMigration
    {
        /// <summary>Leva o save até <see cref="SaveData.CURRENT_VERSION"/>. Retorna true se algo foi migrado.</summary>
        public static bool Migrate(SaveData data)
        {
            bool migrated = false;

            while (data.version < SaveData.CURRENT_VERSION)
            {
                switch (data.version)
                {
                    case 0:
                        // v0 -> v1: arquivo sem campo de versão; os campos de dados já são os mesmos.
                        data.version = 1;
                        break;

                    default:
                        data.version = SaveData.CURRENT_VERSION;
                        break;
                }

                migrated = true;
            }

            return migrated;
        }
    }
}
