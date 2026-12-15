namespace Vanguard
{
    /// <summary>
    /// Fachada de efeitos sonoros para o gameplay e a interface. Segura sem <see cref="AudioManager"/> na cena
    /// (testes) e sem alocação.
    /// </summary>
    public static class Sfx
    {
        /// <summary>Toca o som; retorna se ele realmente começou (opção, intervalo mínimo e limite de vozes podem barrar).</summary>
        public static bool Play(SoundId id, float volume = 1f, float pitchOffset = 0f)
        {
            AudioManager manager = AudioManager.Instance;
            return manager != null && manager.Play(id, volume, pitchOffset);
        }
    }
}
