namespace Vanguard
{
    /// <summary>
    /// Opções de feedback do jogador. Todas ligadas por padrão; a tela de configurações (Issue 5.4) persiste
    /// e altera estes valores. Cada sistema de feedback consulta aqui antes de agir.
    /// </summary>
    public static class FeedbackSettings
    {
        /// <summary>Partículas (impacto, explosão, morte, portões) e flash de acerto.</summary>
        public static bool Vfx { get; set; } = true;

        /// <summary>Tremor leve de câmera.</summary>
        public static bool ScreenShake { get; set; } = true;

        /// <summary>Vibração do aparelho (haptics).</summary>
        public static bool Haptics { get; set; } = true;

        /// <summary>Números flutuantes de dano e ouro.</summary>
        public static bool DamageNumbers { get; set; } = true;

        /// <summary>Volta tudo ao padrão (testes e "restaurar configurações").</summary>
        public static void ResetDefaults()
        {
            Vfx = true;
            ScreenShake = true;
            Haptics = true;
            DamageNumbers = true;
        }
    }
}
