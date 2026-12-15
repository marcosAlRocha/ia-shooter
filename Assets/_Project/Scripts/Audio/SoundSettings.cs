namespace Vanguard
{
    /// <summary>
    /// Opções de áudio do jogador. Ligadas por padrão; a tela de configurações (Issue 5.4) persiste e altera estes valores
    /// e chama <see cref="AudioManager.RefreshSettings"/> para a trilha reagir na hora.
    /// </summary>
    public static class SoundSettings
    {
        /// <summary>Efeitos sonoros.</summary>
        public static bool Sfx { get; set; } = true;

        /// <summary>Trilha musical.</summary>
        public static bool Music { get; set; } = true;

        public static void ResetDefaults()
        {
            Sfx = true;
            Music = true;
        }
    }
}
