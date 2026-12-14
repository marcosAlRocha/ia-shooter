namespace Vanguard
{
    public enum StageAct
    {
        Act1 = 1,
        Act2 = 2,
        Act3 = 3
    }

    /// <summary>Regras puras da curva de uma fase (CLAUDE.md §5.3): atos e velocidade de rolagem.</summary>
    public static class StageTimeline
    {
        /// <summary>Ato 1 até act2Start, Ato 2 até act3Start, Ato 3 depois.</summary>
        public static StageAct ActAt(StageConfigSO stage, float elapsed)
        {
            if (elapsed < stage.act2Start) return StageAct.Act1;
            if (elapsed < stage.act3Start) return StageAct.Act2;
            return StageAct.Act3;
        }

        /// <summary>Velocidade de rolagem do mundo (m/s) no instante dado: +20% a partir do Ato 2.</summary>
        public static float ScrollSpeedAt(StageConfigSO stage, float elapsed)
        {
            return ActAt(stage, elapsed) == StageAct.Act1
                ? stage.baseScrollSpeed
                : stage.baseScrollSpeed * stage.act2SpeedMultiplier;
        }

        /// <summary>Tempo que um item leva da linha de spawn até a tropa, com a rolagem do Ato 2/3.</summary>
        public static float TravelTime(StageConfigSO stage, float spawnZ)
        {
            float speed = stage.baseScrollSpeed * stage.act2SpeedMultiplier;
            return speed <= 0f ? 0f : spawnZ / speed;
        }
    }
}
