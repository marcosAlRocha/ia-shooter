namespace Vanguard
{
    /// <summary>Efeitos sonoros do jogo. A trilha é um clipe à parte (loop do AudioManager).</summary>
    public enum SoundId
    {
        ShotRifle = 0,
        ShotShotgun = 1,
        ShotMinigun = 2,
        ShotRocket = 3,
        Hit = 4,
        Explosion = 5,
        EnemyDeath = 6,
        BossDeath = 7,
        GateGood = 8,
        GateBad = 9,
        CrateBreak = 10,
        Gold = 11,
        SquadHurt = 12,
        Victory = 13,
        Defeat = 14,
        UiClick = 15
    }

    public static class SoundIds
    {
        /// <summary>Quantidade de valores de <see cref="SoundId"/>.</summary>
        public const int COUNT = 16;
    }
}
