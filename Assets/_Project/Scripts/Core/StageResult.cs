using UnityEngine;

namespace Vanguard
{
    /// <summary>Resumo do fim de uma fase, publicado para a interface (sem referência direta a gameplay).</summary>
    public struct StageResult
    {
        public bool victory;

        /// <summary>Número da fase jogada (1 = primeira).</summary>
        public int stageNumber;

        /// <summary>Ouro coletado na partida, já com o bônus de nível (inclui o bônus de vitória, se houve).</summary>
        public int goldEarned;

        /// <summary>Parte de <see cref="goldEarned"/> que veio do bônus de vitória.</summary>
        public int victoryBonus;

        /// <summary>Existe uma fase seguinte no catálogo.</summary>
        public bool hasNextStage;

        /// <summary>Ouro total guardado no save depois desta fase.</summary>
        public int totalGold;
    }

    /// <summary>Regras puras de progressão ao fim de uma fase.</summary>
    public static class StageResultRules
    {
        /// <summary>
        /// Guarda o ouro da partida (mesmo na derrota) e, só na vitória, avança <c>currentStage</c> para a
        /// fase seguinte quando ela existe e ainda não foi liberada. Rejogar uma fase antiga não regride.
        /// Retorna true se a fase seguinte foi liberada agora.
        /// </summary>
        public static bool Apply(SaveData data, bool victory, int playedIndex, int runGold, int catalogCount)
        {
            data.AddGold(runGold);

            if (!victory) return false;

            int next = playedIndex + 1;
            if (next >= catalogCount || next <= data.currentStage) return false;

            data.currentStage = next;
            return true;
        }
    }
}
