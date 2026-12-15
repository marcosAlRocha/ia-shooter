using UnityEngine;
using Random = System.Random;

namespace Vanguard
{
    /// <summary>
    /// Gera uma fase a partir da <see cref="DifficultyCurveSO"/>. Determinístico: a mesma semente e o mesmo
    /// número de fase produzem sempre a mesma lista de eventos. Lógica pura, sem depender do Editor.
    /// </summary>
    public static class StageGenerator
    {
        private const float FIRST_EVENT_TIME = 2f;
        private const float BOSS_FIGHT_ALLOWANCE = 10f;
        private const float FINAL_GATE_MARGIN = 1.5f;
        private const float LEFT_GATE_X = -2.25f;
        private const float RIGHT_GATE_X = 2.25f;
        private const float LANE_RANGE = 3.4f;
        private const float GROUP_SPACING = 1.2f;

        // Horda: corrente de ondas de inimigos à parte, com gerador de números próprio (não muda portões, obstáculos nem caixotes).
        private const float HORDE_FIRST_TIME = 3f;
        private const float HORDE_ROW_GAP = 0.55f;
        public const float HORDE_GATE_CLEARANCE = 0.35f;  // portões e obstáculos têm ~1,5 m de profundidade (~0,2 s)
        private const float HORDE_MAX_SHIFT = 1.2f;         // quanto uma fileira pode ser adiada à procura de um horário livre

        // Duas fileiras de inimigos mais perto que isto no tempo (~3 m com a rolagem das fases) se sobrepõem na tela:
        // visto no aparelho como dois inimigos no mesmo lugar ("2299" nos rótulos de vida).
        public const float HORDE_ENEMY_CLEARANCE = 0.4f;
        public const int HORDE_MAX_PER_ROW = 7;

        /// <summary>Preenche <paramref name="stage"/> (sem tocar em nome nem em manualOverride).</summary>
        public static void Fill(StageConfigSO stage, DifficultyCurveSO curve, int stageNumber, WeaponDataSO[] crateWeapons)
        {
            float t01 = curve.Normalize(stageNumber);
            Random rng = new Random(curve.seed * 7919 + stageNumber * 104729);

            stage.stageNumber = stageNumber;
            stage.isMilestone = curve.IsMilestone(stageNumber);
            stage.duration = Mathf.Clamp(Mathf.Round(Mathf.Lerp(curve.firstDuration, curve.lastDuration, t01)),
                StageValidator.MIN_DURATION, StageValidator.MAX_DURATION);
            stage.baseScrollSpeed = curve.baseScrollSpeed;
            stage.act2SpeedMultiplier = 1.2f;
            stage.enemyHealthMultiplier = Round2(curve.enemyHealth.Evaluate(t01));
            stage.enemySpeedMultiplier = Round2(curve.enemySpeed.Evaluate(t01));
            stage.goldMultiplier = Round2(curve.gold.Evaluate(t01));

            float bossTime = stage.duration - BOSS_FIGHT_ALLOWANCE;
            float finalGateTime = bossTime - StageTimeline.TravelTime(stage, StageDirector.SPAWN_Z) - FINAL_GATE_MARGIN;
            stage.act2Start = Mathf.Round(stage.duration * 0.28f);
            stage.act3Start = Mathf.Min(Mathf.Round(stage.duration * 0.72f), Mathf.Floor(finalGateTime));

            stage.events.Clear();
            float interval = curve.baseEventInterval / Mathf.Max(0.1f, curve.density.Evaluate(t01));
            float gateScale = Mathf.Max(0.5f, curve.gateValue.Evaluate(t01));
            bool crateGiven = false;

            // Atos 1 e 2: até pouco antes do portão final.
            float time = FIRST_EVENT_TIME;
            float lastRegularTime = finalGateTime - 2f;
            while (time < lastRegularTime)
            {
                bool act2 = time >= stage.act2Start;
                bool act3 = time >= stage.act3Start;
                AddRegularEvent(stage, rng, time, act2, act3, stageNumber, gateScale, crateWeapons, ref crateGiven);
                time += interval * (0.8f + 0.4f * (float)rng.NextDouble());
            }

            // Ato 3: portão multiplicador final, depois só o boss.
            AddFinalGate(stage, rng, finalGateTime, stageNumber);
            AddHordeWaves(stage, curve, t01, stageNumber, HORDE_FIRST_TIME, finalGateTime - 1f);
            stage.SortEvents();

            // A vida do boss vem da tropa que o jogador consegue ter nesta fase: toda fase é vencível por construção.
            float killSeconds = curve.bossKillSeconds.Evaluate(t01) * (stage.isMilestone ? curve.milestoneBossFactor : 1f);
            float squad = StageBalance.ExpectedSquad(stage, curve.startSquad, curve.squadSurvival.Evaluate(t01));
            float bossHealth = StageBalance.BossHealth(squad, curve.soldierDps, killSeconds);
            stage.bossHealthMultiplier = Round2(Mathf.Max(0.1f, bossHealth / curve.bossReferenceHealth));

            // Brute nas primeiras fases, Tank no meio, Colossus nas fases-marco.
            stage.bossVariant = stage.isMilestone ? 2 : (t01 < 0.4f ? 0 : 1);

            stage.events.Add(new StageEvent { time = Round1(bossTime), type = StageEventType.Boss });
            stage.SortEvents();
        }

        // ---------------------------------------------------------------- Horda

        /// <summary>
        /// Ondas de inimigos de 1 ou mais fileiras (alguns segundos entre ondas, 0,55 s entre fileiras). Não encosta nos portões,
        /// obstáculos, caixotes nem em outras fileiras de inimigos: uma fileira que cairia perto é adiada um pouco ou descartada.
        /// </summary>
        private static void AddHordeWaves(StageConfigSO stage, DifficultyCurveSO curve, float t01, int stageNumber, float first, float last)
        {
            Random rng = new Random(curve.seed * 31 + stageNumber * 7919 + 17);
            float interval = Mathf.Max(0.8f, curve.hordeInterval.Evaluate(t01));
            float groupSize = curve.hordeGroupSize.Evaluate(t01);
            float rowsValue = Mathf.Max(1f, curve.hordeRows.Evaluate(t01));

            float time = first;
            while (time < last)
            {
                int perRow = Mathf.Clamp(Mathf.RoundToInt(groupSize + (float)(rng.NextDouble() * 2.0 - 1.0)), 1, HORDE_MAX_PER_ROW);
                int rows = Mathf.Max(1, Mathf.FloorToInt(rowsValue + (float)rng.NextDouble()));

                for (int row = 0; row < rows; row++)
                {
                    // Sem horário livre perto, a fileira é descartada (empurrar sempre para depois a jogava para além do fim
                    // nas fases altas, onde portões e obstáculos já ocupam boa parte da linha do tempo).
                    if (!TryFindFreeTime(stage, time + row * HORDE_ROW_GAP, out float at) || at >= last) continue;
                    AddEnemies(stage, rng, Round1(at), false, perRow);
                }

                time += interval * (0.85f + 0.3f * (float)rng.NextDouble());
            }
        }

        /// <summary>
        /// Procura um horário livre a partir de <paramref name="desired"/>, adiando no máximo <see cref="HORDE_MAX_SHIFT"/>.
        /// Livre = longe de portões, obstáculos e caixotes (<see cref="HORDE_GATE_CLEARANCE"/>) e de outras fileiras de inimigos
        /// (<see cref="HORDE_ENEMY_CLEARANCE"/>, senão dois inimigos ficam no mesmo lugar). O tempo só avança, então termina sempre
        /// (uma versão anterior repetia "enquanto mexer" e travou por arredondamento de float).
        /// </summary>
        private static bool TryFindFreeTime(StageConfigSO stage, float desired, out float found)
        {
            float time = desired;
            for (int pass = 0; pass <= stage.events.Count; pass++)
            {
                bool moved = false;
                for (int i = 0; i < stage.events.Count; i++)
                {
                    StageEvent e = stage.events[i];
                    bool enemy = e.type == StageEventType.Enemy || e.type == StageEventType.ArmoredEnemy;
                    bool blocking = e.type == StageEventType.GatePair || e.type == StageEventType.Concrete
                                    || e.type == StageEventType.Barrel || e.type == StageEventType.WeaponCrate;
                    float clearance = enemy ? HORDE_ENEMY_CLEARANCE : HORDE_GATE_CLEARANCE;
                    if (!(blocking || enemy) || Mathf.Abs(e.time - time) >= clearance) continue;

                    float candidate = e.time + clearance;
                    if (candidate > time + 1e-3f)
                    {
                        time = candidate;
                        moved = true;
                    }
                }

                if (!moved)
                {
                    found = time;
                    return time - desired <= HORDE_MAX_SHIFT;
                }

                if (time - desired > HORDE_MAX_SHIFT) break;
            }

            found = desired;
            return false;
        }

        // ---------------------------------------------------------------- Eventos

        private static void AddRegularEvent(StageConfigSO stage, Random rng, float time, bool act2, bool act3,
            int stageNumber, float gateScale, WeaponDataSO[] crateWeapons, ref bool crateGiven)
        {
            double roll = rng.NextDouble();
            float t = Round1(time);

            if (!act2)
            {
                // Ato 1: portões simples e inimigos lentos.
                if (roll < 0.62) AddEnemies(stage, rng, t, false, 1 + rng.Next(0, 3));
                else AddSimpleGatePair(stage, rng, t, gateScale);
                return;
            }

            bool canCrate = !crateGiven && crateWeapons != null && crateWeapons.Length > 0;
            double armoredChance = stageNumber >= 3 ? 0.12 : 0.0;

            if (roll < 0.28) AddEnemies(stage, rng, t, false, 2 + rng.Next(0, 3));
            else if (roll < 0.28 + armoredChance) AddEnemies(stage, rng, t, true, 1);
            else if (roll < 0.52) AddEvolvableGatePair(stage, rng, t, gateScale);
            else if (roll < 0.66) AddSimpleGatePair(stage, rng, t, gateScale);
            else if (roll < 0.78) AddConcrete(stage, rng, t);
            else if (roll < 0.92) AddBarrel(stage, rng, t);
            else if (canCrate && !act3)
            {
                AddCrate(stage, rng, t, crateWeapons);
                crateGiven = true;
            }
            else AddEnemies(stage, rng, t, false, 2 + rng.Next(0, 3));
        }

        private static void AddEnemies(StageConfigSO stage, Random rng, float time, bool armored, int count)
        {
            float limit = StageValidator.LANE_LIMIT - 0.3f - (count - 1) * 0.5f * GROUP_SPACING;
            limit = Mathf.Max(0f, limit);
            stage.events.Add(new StageEvent
            {
                time = time,
                type = armored ? StageEventType.ArmoredEnemy : StageEventType.Enemy,
                laneX = Round1(RandomRange(rng, -limit, limit)),
                count = count,
                spacing = GROUP_SPACING
            });
        }

        private static void AddConcrete(StageConfigSO stage, Random rng, float time)
        {
            stage.events.Add(new StageEvent
            {
                time = time,
                type = StageEventType.Concrete,
                laneX = Round1(RandomRange(rng, -3f, 3f)),
                count = 1
            });
        }

        private static void AddBarrel(StageConfigSO stage, Random rng, float time)
        {
            stage.events.Add(new StageEvent
            {
                time = time,
                type = StageEventType.Barrel,
                laneX = Round1(RandomRange(rng, -LANE_RANGE, LANE_RANGE)),
                count = 1
            });
        }

        private static void AddCrate(StageConfigSO stage, Random rng, float time, WeaponDataSO[] weapons)
        {
            stage.events.Add(new StageEvent
            {
                time = time,
                type = StageEventType.WeaponCrate,
                laneX = Round1(RandomRange(rng, -3f, 3f)),
                count = 1,
                weapon = weapons[rng.Next(0, weapons.Length)]
            });
        }

        // ---------------------------------------------------------------- Portões

        private static int Scaled(Random rng, float min, float max, float scale)
        {
            return Mathf.Max(1, Mathf.RoundToInt(RandomRange(rng, min, max) * scale));
        }

        /// <summary>Par simples: pelo menos um lado é sempre favorável.</summary>
        private static void AddSimpleGatePair(StageConfigSO stage, Random rng, float time, float scale)
        {
            int x = Scaled(rng, 5f, 12f, scale);
            GateSpec good;
            GateSpec other;

            switch (rng.Next(0, 4))
            {
                case 0: // +x contra -y
                    good = Gate(GateOperation.Add, x);
                    other = Gate(GateOperation.Subtract, Mathf.Max(1, Mathf.RoundToInt(x * (0.8f + 0.4f * (float)rng.NextDouble()))));
                    break;
                case 1: // x2 contra +x
                    good = Gate(GateOperation.Multiply, 2);
                    other = Gate(GateOperation.Add, x);
                    break;
                case 2: // +x contra +y
                    good = Gate(GateOperation.Add, x);
                    other = Gate(GateOperation.Add, Mathf.Max(1, x + rng.Next(-3, 4)));
                    break;
                default: // x2 contra ÷2
                    good = Gate(GateOperation.Multiply, 2);
                    other = Gate(GateOperation.Divide, 2);
                    break;
            }

            AddGatePair(stage, rng, time, good, other);
        }

        /// <summary>Par com um portão evolutivo vermelho (que os tiros tornam azul) contra um simples.</summary>
        private static void AddEvolvableGatePair(StageConfigSO stage, Random rng, float time, float scale)
        {
            int x = Scaled(rng, 6f, 14f, scale);
            GateSpec evolving = Gate(GateOperation.Add, -x);
            evolving.evolvable = true;
            evolving.stepPerHit = Mathf.Max(1, Mathf.CeilToInt(x / 3f));

            GateSpec safe = Gate(GateOperation.Add, Mathf.Max(1, x / 2));
            AddGatePair(stage, rng, time, evolving, safe);
        }

        private static void AddFinalGate(StageConfigSO stage, Random rng, float time, int stageNumber)
        {
            int big = 2 + Mathf.Min(2, (stageNumber - 1) / 10); // x2 (1-10), x3 (11-20), x4 (21+)
            AddGatePair(stage, rng, Round1(time), Gate(GateOperation.Multiply, big), Gate(GateOperation.Multiply, 2));
        }

        private static void AddGatePair(StageConfigSO stage, Random rng, float time, GateSpec a, GateSpec b)
        {
            bool swap = rng.NextDouble() < 0.5;
            stage.events.Add(new StageEvent
            {
                time = time,
                type = StageEventType.GatePair,
                laneX = 0f,
                count = 1,
                left = swap ? b : a,
                right = swap ? a : b
            });
        }

        private static GateSpec Gate(GateOperation operation, int value)
        {
            return new GateSpec { operation = operation, value = value, evolvable = false, stepPerHit = 0 };
        }

        // ---------------------------------------------------------------- Util

        public static float LeftGateX => LEFT_GATE_X;

        public static float RightGateX => RIGHT_GATE_X;

        private static float RandomRange(Random rng, float min, float max)
        {
            return min + (max - min) * (float)rng.NextDouble();
        }

        private static float Round1(float v)
        {
            return Mathf.Round(v * 10f) / 10f;
        }

        private static float Round2(float v)
        {
            return Mathf.Round(v * 100f) / 100f;
        }
    }
}
