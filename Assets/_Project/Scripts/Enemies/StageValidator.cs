using System.Collections.Generic;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Valida uma fase: duração de 60 a 90 s, boss presente e por último, portões possíveis,
    /// portão multiplicador final e eventos dentro da pista. Lógica pura (testável em EditMode).
    /// </summary>
    public static class StageValidator
    {
        public const float MIN_DURATION = 60f;
        public const float MAX_DURATION = 90f;
        public const float LANE_LIMIT = BossController.LANE_HALF_WIDTH;

        /// <summary>Retorna true se a fase é válida; senão preenche <paramref name="errors"/>.</summary>
        public static bool Validate(StageConfigSO stage, List<string> errors)
        {
            int before = errors.Count;
            string name = $"Fase {stage.stageNumber}";

            if (stage.duration < MIN_DURATION || stage.duration > MAX_DURATION)
            {
                errors.Add($"{name}: duração {stage.duration}s fora de {MIN_DURATION}-{MAX_DURATION}s.");
            }

            if (!(stage.act2Start > 0f && stage.act2Start < stage.act3Start && stage.act3Start < stage.duration))
            {
                errors.Add($"{name}: atos fora de ordem (0 < Ato2 < Ato3 < duração).");
            }

            if (stage.baseScrollSpeed <= 0f || stage.act2SpeedMultiplier <= 0f || stage.enemyHealthMultiplier <= 0f
                || stage.enemySpeedMultiplier <= 0f || stage.goldMultiplier <= 0f || stage.bossHealthMultiplier <= 0f)
            {
                errors.Add($"{name}: velocidade e multiplicadores devem ser positivos.");
            }

            if (stage.bossVariant < 0 || stage.bossVariant > 2) errors.Add($"{name}: variante de boss {stage.bossVariant} inválida (0 a 2).");

            ValidateEvents(stage, name, errors);
            return errors.Count == before;
        }

        private static void ValidateEvents(StageConfigSO stage, string name, List<string> errors)
        {
            List<StageEvent> events = stage.events;
            if (events.Count == 0)
            {
                errors.Add($"{name}: sem eventos.");
                return;
            }

            int bossCount = 0;
            float previous = 0f;
            bool finalGate = false;
            float bossTime = stage.BossTime;

            for (int i = 0; i < events.Count; i++)
            {
                StageEvent e = events[i];
                string at = $"{name} evento {i} ({e.type} @ {e.time:0.0}s)";

                if (e.time < 0f || e.time < previous) errors.Add($"{at}: fora de ordem ou tempo negativo.");
                previous = e.time;

                switch (e.type)
                {
                    case StageEventType.Boss:
                        bossCount++;
                        if (i != events.Count - 1) errors.Add($"{at}: o boss deve ser o último evento.");
                        break;

                    case StageEventType.GatePair:
                        ValidateGatePair(e, at, errors);
                        if (e.time >= stage.act3Start && IsFinalMultiplier(e)) finalGate = true;
                        if (e.time < stage.act2Start && (e.left.evolvable || e.right.evolvable))
                        {
                            errors.Add($"{at}: o Ato 1 só tem portões simples (sem evolutivos).");
                        }

                        break;

                    case StageEventType.Enemy:
                    case StageEventType.ArmoredEnemy:
                        if (e.count < 1) errors.Add($"{at}: grupo sem inimigos.");
                        ValidateLane(e, at, errors);
                        break;

                    case StageEventType.Concrete:
                    case StageEventType.Barrel:
                        if (e.time < stage.act2Start) errors.Add($"{at}: obstáculos e barris só a partir do Ato 2.");
                        ValidateLane(e, at, errors);
                        break;

                    case StageEventType.WeaponCrate:
                        if (e.weapon == null) errors.Add($"{at}: caixote sem arma.");
                        ValidateLane(e, at, errors);
                        break;
                }
            }

            if (bossCount != 1) errors.Add($"{name}: deve haver exatamente 1 boss (há {bossCount}).");

            if (bossTime >= 0f)
            {
                if (bossTime > stage.duration - 5f || bossTime < stage.duration - 20f)
                {
                    errors.Add($"{name}: boss em {bossTime:0.0}s fora da janela [duração-20s, duração-5s].");
                }

                if (!finalGate) errors.Add($"{name}: falta o portão multiplicador final no Ato 3, antes do boss.");
            }
        }

        private static void ValidateLane(StageEvent e, string at, List<string> errors)
        {
            float half = e.type == StageEventType.Enemy || e.type == StageEventType.ArmoredEnemy
                ? (Mathf.Max(1, e.count) - 1) * 0.5f * e.spacing
                : 0f;

            if (Mathf.Abs(e.laneX) + half > LANE_LIMIT)
            {
                errors.Add($"{at}: fora da pista (X = {e.laneX:0.0}, metade do grupo = {half:0.0}).");
            }
        }

        private static void ValidateGatePair(StageEvent e, string at, List<string> errors)
        {
            ValidateGate(e.left, $"{at} esquerdo", errors);
            ValidateGate(e.right, $"{at} direito", errors);

            if (!IsUsable(e.left) && !IsUsable(e.right))
            {
                errors.Add($"{at}: portão impossível (nenhum lado é favorável nem pode se tornar).");
            }
        }

        private static void ValidateGate(GateSpec g, string at, List<string> errors)
        {
            if ((g.operation == GateOperation.Multiply || g.operation == GateOperation.Divide) && g.value < 2)
            {
                errors.Add($"{at}: multiplicador/divisor deve ser >= 2.");
            }

            if ((g.operation == GateOperation.Add || g.operation == GateOperation.Subtract) && g.value == 0)
            {
                errors.Add($"{at}: valor 0 não faz nada.");
            }

            if (Mathf.Abs(g.value) > SquadRules.MAX_SQUAD) errors.Add($"{at}: valor acima de {SquadRules.MAX_SQUAD}.");
            if (g.evolvable && g.stepPerHit == 0) errors.Add($"{at}: portão evolutivo sem incremento.");
        }

        /// <summary>Favorável, ou evolutivo cujo incremento o leva a ficar favorável.</summary>
        public static bool IsUsable(GateSpec g)
        {
            if (GateMath.IsFavorable(g.operation, g.value)) return true;
            return g.evolvable && StepImproves(g);
        }

        private static bool StepImproves(GateSpec g)
        {
            switch (g.operation)
            {
                case GateOperation.Add:
                case GateOperation.Multiply:
                    return g.stepPerHit > 0;
                default:
                    return g.stepPerHit < 0; // Subtract/Divide melhoram reduzindo o valor
            }
        }

        private static bool IsFinalMultiplier(StageEvent e)
        {
            return IsFavorableMultiplier(e.left) || IsFavorableMultiplier(e.right);
        }

        private static bool IsFavorableMultiplier(GateSpec g)
        {
            return g.operation == GateOperation.Multiply && g.value >= 2;
        }
    }
}
