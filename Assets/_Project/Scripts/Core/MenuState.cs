using UnityEngine;

namespace Vanguard
{
    /// <summary>Estado de uma melhoria para a tela inicial.</summary>
    public struct UpgradeInfo
    {
        public int level;

        /// <summary>Custo do próximo nível (0 quando já está no máximo).</summary>
        public int cost;

        public bool maxed;
        public bool affordable;

        /// <summary>Valor exibido do efeito atual: soldados no início (Tropa) ou bônus em % (Fogo e Ouro).</summary>
        public int effect;
    }

    /// <summary>Tudo que a tela inicial precisa mostrar, publicado por Event Channel (a UI não referencia gameplay).</summary>
    public struct MenuState
    {
        /// <summary>Fase selecionada para jogar (1 = primeira).</summary>
        public int selectedStage;

        /// <summary>Maior fase liberada (1 = só a primeira).</summary>
        public int unlockedStage;

        /// <summary>Total de fases do catálogo.</summary>
        public int stageCount;

        public int gold;
        public UpgradeInfo startSquad;
        public UpgradeInfo firePower;
        public UpgradeInfo goldBonus;

        // Opções (true = ligada).
        public bool sfxOn;
        public bool musicOn;
        public bool vibrationOn;

        public UpgradeInfo Get(int type)
        {
            switch (type)
            {
                case (int)UpgradeType.StartSquad: return startSquad;
                case (int)UpgradeType.FirePower: return firePower;
                default: return goldBonus;
            }
        }
    }

    /// <summary>Regras puras da seleção de fase no menu (só até a fase liberada).</summary>
    public static class StageSelectionRules
    {
        /// <summary>Move a seleção por <paramref name="delta"/> fases, sempre entre a fase 1 e a fase liberada (índices 0-based).</summary>
        public static int Step(int selected, int delta, int unlockedIndex)
        {
            return Mathf.Clamp(selected + delta, 0, Mathf.Max(0, unlockedIndex));
        }

        /// <summary>
        /// Fase selecionada ao voltar ao menu depois de uma partida: na vitória sugere a seguinte (se existir e já
        /// estiver liberada); na derrota ou na última fase, mantém a que foi jogada.
        /// </summary>
        public static int AfterResult(int playedIndex, bool victory, int unlockedIndex, int catalogCount)
        {
            int target = victory && playedIndex + 1 < catalogCount ? playedIndex + 1 : playedIndex;
            return Mathf.Clamp(target, 0, Mathf.Max(0, unlockedIndex));
        }
    }
}
