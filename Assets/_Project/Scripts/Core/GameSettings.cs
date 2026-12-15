namespace Vanguard
{
    /// <summary>As opções que o jogador liga e desliga no menu. O valor numérico é o índice enviado nos Event Channels.</summary>
    public enum SettingType
    {
        Sfx = 0,
        Music = 1,
        Vibration = 2
    }

    /// <summary>
    /// Regras das opções de som, música e vibração: lê e alterna no save e aplica às opções de execução
    /// (<see cref="SoundSettings"/> e <see cref="FeedbackSettings"/>). No save guardamos o "desligado", assim um
    /// arquivo antigo, sem esses campos, continua com tudo ligado (o padrão).
    /// </summary>
    public static class GameSettings
    {
        public const int COUNT = 3;

        public static bool IsOn(SaveData data, SettingType type)
        {
            switch (type)
            {
                case SettingType.Sfx: return !data.sfxOff;
                case SettingType.Music: return !data.musicOff;
                default: return !data.vibrationOff;
            }
        }

        /// <summary>Liga ou desliga a opção no save. Retorna o novo estado (true = ligada).</summary>
        public static bool Toggle(SaveData data, SettingType type)
        {
            switch (type)
            {
                case SettingType.Sfx: data.sfxOff = !data.sfxOff; break;
                case SettingType.Music: data.musicOff = !data.musicOff; break;
                default: data.vibrationOff = !data.vibrationOff; break;
            }

            return IsOn(data, type);
        }

        /// <summary>Copia as opções do save para as opções de execução. Não toca no áudio em andamento: chame <c>AudioManager.RefreshSettings</c> depois.</summary>
        public static void Apply(SaveData data)
        {
            SoundSettings.Sfx = !data.sfxOff;
            SoundSettings.Music = !data.musicOff;
            FeedbackSettings.Haptics = !data.vibrationOff;
        }
    }

    /// <summary>Regras da dica de arraste da fase 1.</summary>
    public static class TutorialRules
    {
        /// <summary>A dica aparece só na fase 1 (índice 0) e até o jogador arrastar pela primeira vez.</summary>
        public static bool ShouldShow(SaveData data, int stageIndex)
        {
            return data != null && !data.tutorialDone && stageIndex == 0;
        }
    }
}
