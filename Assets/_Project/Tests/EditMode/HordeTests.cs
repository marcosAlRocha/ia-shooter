using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Vanguard.Tests
{
    /// <summary>
    /// Horda (Issue 6.7): o jogo tinha "poucos inimigos". Estes testes medem a densidade de inimigos das 30 fases geradas, comparam
    /// com o gerador sem ondas (o comportamento anterior) e garantem que o pico de inimigos vivos cabe nos pools.
    /// </summary>
    public class HordeTests
    {
        private const string CURVE_PATH = "Assets/_Project/ScriptableObjects/Stages/DifficultyCurve.asset";
        private const string ENEMY_PATH = "Assets/_Project/ScriptableObjects/Enemies/Enemy_Common.asset";

        // Pré-aquecimento do pool de inimigos comuns no StageDirector (RegisterPools): a mesma constante, para nunca divergirem.
        private const int ENEMY_POOL_PREWARM = StageDirector.ENEMY_POOL_PREWARM;

        private DifficultyCurveSO curve;
        private DifficultyCurveSO baseline;
        private EnemyDataSO common;
        private WeaponDataSO[] weapons;

        [SetUp]
        public void SetUp()
        {
            curve = AssetDatabase.LoadAssetAtPath<DifficultyCurveSO>(CURVE_PATH);
            Assert.NotNull(curve, "rode Vanguard/Setup/Stages");
            common = AssetDatabase.LoadAssetAtPath<EnemyDataSO>(ENEMY_PATH);
            Assert.NotNull(common);

            // O mesmo gerador, sem ondas: um intervalo enorme deixa só a primeira (equivale ao comportamento anterior).
            baseline = Object.Instantiate(curve);
            baseline.hordeInterval = AnimationCurve.Constant(0f, 1f, 9999f);

            weapons = new[]
            {
                AssetDatabase.LoadAssetAtPath<WeaponDataSO>("Assets/_Project/ScriptableObjects/Weapons/Shotgun.asset"),
                AssetDatabase.LoadAssetAtPath<WeaponDataSO>("Assets/_Project/ScriptableObjects/Weapons/Minigun.asset"),
                AssetDatabase.LoadAssetAtPath<WeaponDataSO>("Assets/_Project/ScriptableObjects/Weapons/RocketLauncher.asset")
            };
        }

        [TearDown]
        public void TearDown()
        {
            if (baseline != null) Object.DestroyImmediate(baseline);
        }

        private StageConfigSO Generate(DifficultyCurveSO source, int number)
        {
            StageConfigSO stage = ScriptableObject.CreateInstance<StageConfigSO>();
            StageGenerator.Fill(stage, source, number, weapons);
            return stage;
        }

        private static int EnemyCount(StageConfigSO stage)
        {
            int total = 0;
            foreach (StageEvent e in stage.events)
            {
                if (e.type == StageEventType.Enemy || e.type == StageEventType.ArmoredEnemy) total += Mathf.Max(1, e.count);
            }

            return total;
        }

        /// <summary>Pico de inimigos comuns vivos ao mesmo tempo no pior caso (ninguém morre até chegar à tropa).</summary>
        private int WorstCaseAlive(StageConfigSO stage)
        {
            List<(float spawn, float arrive, int count)> groups = new List<(float, float, int)>();
            foreach (StageEvent e in stage.events)
            {
                if (e.type != StageEventType.Enemy) continue;

                float scroll = stage.baseScrollSpeed * (e.time >= stage.act2Start ? stage.act2SpeedMultiplier : 1f);
                float speed = scroll + common.moveSpeed * stage.enemySpeedMultiplier;
                groups.Add((e.time, e.time + StageDirector.SPAWN_Z / speed, Mathf.Max(1, e.count)));
            }

            int peak = 0;
            foreach (var probe in groups)
            {
                int alive = 0;
                foreach (var g in groups)
                {
                    if (g.spawn <= probe.spawn && g.arrive > probe.spawn) alive += g.count;
                }

                peak = Mathf.Max(peak, alive);
            }

            return peak;
        }

        [Test]
        public void Horde_HasMuchMoreEnemiesThanTheOldStream_OnEveryStage()
        {
            float totalNew = 0f;
            float totalOld = 0f;
            System.Text.StringBuilder table = new System.Text.StringBuilder("fase | antes | agora | por segundo | pico vivo (pior caso)\n");

            for (int n = 1; n <= curve.stageCount; n++)
            {
                StageConfigSO stage = Generate(curve, n);
                StageConfigSO old = Generate(baseline, n);
                int now = EnemyCount(stage);
                int before = EnemyCount(old);
                float seconds = Mathf.Max(1f, stage.BossTime - 3f);
                totalNew += now;
                totalOld += before;

                if (n == 1 || n % 5 == 0 || n == curve.stageCount)
                {
                    table.AppendLine($"{n,4} | {before,5} | {now,5} | {now / seconds,11:F2} | {WorstCaseAlive(stage)}");
                }

                Assert.GreaterOrEqual(now, before * 1.8f, $"Fase {n}: a horda deve ter bem mais inimigos ({before} -> {now})");
            }

            TestContext.WriteLine(table.ToString());
            Assert.GreaterOrEqual(totalNew / totalOld, 3f, "no conjunto das 30 fases, pelo menos 3x mais inimigos que antes");
        }

        [Test]
        public void EarlyStage_IsAHordeButStillFair()
        {
            StageConfigSO first = Generate(curve, 1);
            float perSecond = EnemyCount(first) / (first.BossTime - 3f);

            Assert.GreaterOrEqual(perSecond, 0.8f, "a fase 1 já precisa ser mais cheia (antes eram ~0,4 inimigos por segundo)");
            Assert.LessOrEqual(perSecond, 3.5f, "mas a fase 1 não pode afogar uma tropa de 10 soldados");
        }

        [Test]
        public void Density_GrowsAcrossTheCampaign()
        {
            float early = EnemyCount(Generate(curve, 1)) / (Generate(curve, 1).BossTime - 3f);
            float late = EnemyCount(Generate(curve, curve.stageCount)) / (Generate(curve, curve.stageCount).BossTime - 3f);

            Assert.Greater(late, early * 1.4f, $"a horda cresce com as fases ({early:F2} -> {late:F2} por segundo)");
        }

        [Test]
        public void WorstCaseAlive_FitsThePrewarmedPool_OnEveryStage()
        {
            for (int n = 1; n <= curve.stageCount; n++)
            {
                int peak = WorstCaseAlive(Generate(curve, n));
                Assert.LessOrEqual(peak, ENEMY_POOL_PREWARM, $"Fase {n}: {peak} inimigos vivos no pior caso passam do pool pré-aquecido ({ENEMY_POOL_PREWARM}); haveria Instantiate em combate");
            }
        }

        [Test]
        public void EveryWaveRow_FitsTheLane_AndKeepsClearOfGatesAndObstacles()
        {
            for (int n = 1; n <= curve.stageCount; n++)
            {
                StageConfigSO stage = Generate(curve, n);
                HashSet<(float, int, float)> regular = new HashSet<(float, int, float)>();
                foreach (StageEvent e in Generate(baseline, n).events)
                {
                    if (e.type == StageEventType.Enemy) regular.Add((e.time, e.count, e.laneX));
                }

                int waveRows = 0;
                foreach (StageEvent e in stage.events)
                {
                    if (e.type != StageEventType.Enemy && e.type != StageEventType.ArmoredEnemy) continue;

                    Assert.LessOrEqual(e.count, StageGenerator.HORDE_MAX_PER_ROW, $"Fase {n} @ {e.time:F1}s: fileira larga demais");
                    if (e.type != StageEventType.Enemy || regular.Contains((e.time, e.count, e.laneX))) continue;

                    // Linha nova da horda: precisa ficar a pelo menos 0,8 s de portões, obstáculos e caixotes.
                    waveRows++;

                    // Nenhuma outra fileira de inimigos perto no tempo: senão dois inimigos ficam no mesmo lugar (visto no aparelho).
                    int nearEnemyRows = 0;
                    foreach (StageEvent other in stage.events)
                    {
                        bool otherEnemy = other.type == StageEventType.Enemy || other.type == StageEventType.ArmoredEnemy;
                        if (otherEnemy && Mathf.Abs(other.time - e.time) < StageGenerator.HORDE_ENEMY_CLEARANCE - 0.11f) nearEnemyRows++;
                    }

                    Assert.AreEqual(1, nearEnemyRows, $"Fase {n}: fileira @ {e.time:F1}s coincide com outra fileira de inimigos (sobreposição)");
                    foreach (StageEvent other in stage.events)
                    {
                        bool blocking = other.type == StageEventType.GatePair || other.type == StageEventType.Concrete
                                        || other.type == StageEventType.Barrel || other.type == StageEventType.WeaponCrate;
                        if (!blocking) continue;

                        Assert.GreaterOrEqual(Mathf.Abs(other.time - e.time), StageGenerator.HORDE_GATE_CLEARANCE - 0.11f,
                            $"Fase {n}: onda @ {e.time:F1}s colada em {other.type} @ {other.time:F1}s");
                    }
                }

                Assert.Greater(waveRows, 5, $"Fase {n}: a horda precisa ter várias fileiras");
            }
        }

        [Test]
        public void WaveGenerator_Terminates_AndIsDeterministic()
        {
            StageConfigSO a = Generate(curve, 17);
            StageConfigSO b = Generate(curve, 17);

            Assert.AreEqual(a.events.Count, b.events.Count);
            for (int i = 0; i < a.events.Count; i++)
            {
                Assert.AreEqual(a.events[i].time, b.events[i].time);
                Assert.AreEqual(a.events[i].count, b.events[i].count);
                Assert.AreEqual(a.events[i].laneX, b.events[i].laneX);
            }
        }

        [Test]
        public void Horde_DoesNotChangeTheGatesObstaclesOrCrates()
        {
            // As ondas usam um gerador de números próprio: portões, obstáculos e caixotes ficam idênticos aos do fluxo sem ondas.
            for (int n = 1; n <= curve.stageCount; n++)
            {
                List<StageEvent> with = NonEnemy(Generate(curve, n));
                List<StageEvent> without = NonEnemy(Generate(baseline, n));

                Assert.AreEqual(without.Count, with.Count, $"Fase {n}");
                for (int i = 0; i < with.Count; i++)
                {
                    Assert.AreEqual(without[i].type, with[i].type, $"Fase {n} evento {i}");
                    Assert.AreEqual(without[i].time, with[i].time, 1e-4f, $"Fase {n} evento {i}");
                    Assert.AreEqual(without[i].laneX, with[i].laneX, 1e-4f, $"Fase {n} evento {i}");
                }
            }
        }

        private static List<StageEvent> NonEnemy(StageConfigSO stage)
        {
            List<StageEvent> list = new List<StageEvent>();
            foreach (StageEvent e in stage.events)
            {
                if (e.type != StageEventType.Enemy && e.type != StageEventType.ArmoredEnemy) list.Add(e);
            }

            return list;
        }
    }
}
