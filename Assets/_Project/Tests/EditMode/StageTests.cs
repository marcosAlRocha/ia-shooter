using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Vanguard.EditorTools;

namespace Vanguard.Tests
{
    /// <summary>Geração, validação e linha do tempo das fases (Issue 3.4).</summary>
    public class StageTests
    {
        private DifficultyCurveSO curve;
        private WeaponDataSO[] crateWeapons;
        private readonly List<Object> created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            curve = Make<DifficultyCurveSO>();
            WeaponDataSO shotgun = Make<WeaponDataSO>();
            shotgun.displayName = "Shotgun";
            crateWeapons = new[] { shotgun };
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        private T Make<T>() where T : ScriptableObject
        {
            T instance = ScriptableObject.CreateInstance<T>();
            created.Add(instance);
            return instance;
        }

        private StageConfigSO Generate(int number)
        {
            StageConfigSO stage = Make<StageConfigSO>();
            StageGenerator.Fill(stage, curve, number, crateWeapons);
            return stage;
        }

        private static List<string> Errors(StageConfigSO stage)
        {
            List<string> errors = new List<string>();
            StageValidator.Validate(stage, errors);
            return errors;
        }

        // ---------------------------------------------------------------- Gerador

        [Test]
        public void AllThirtyStages_AreValid()
        {
            for (int n = 1; n <= 30; n++)
            {
                List<string> errors = Errors(Generate(n));
                Assert.IsEmpty(errors, string.Join("\n", errors));
            }
        }

        [Test]
        public void Stage31_ExistsJustByChangingTheStageCount()
        {
            curve.stageCount = 31;

            StageConfigSO stage = Generate(31);

            Assert.AreEqual(31, stage.stageNumber);
            Assert.IsEmpty(Errors(stage));
        }

        [Test]
        public void SameSeed_ProducesIdenticalStages()
        {
            StageConfigSO a = Generate(12);
            StageConfigSO b = Generate(12);

            Assert.AreEqual(a.events.Count, b.events.Count);
            for (int i = 0; i < a.events.Count; i++)
            {
                Assert.AreEqual(a.events[i].time, b.events[i].time);
                Assert.AreEqual(a.events[i].type, b.events[i].type);
                Assert.AreEqual(a.events[i].laneX, b.events[i].laneX);
                Assert.AreEqual(a.events[i].left.value, b.events[i].left.value);
                Assert.AreEqual(a.events[i].right.operation, b.events[i].right.operation);
            }
        }

        [Test]
        public void DifferentSeed_ProducesDifferentStages()
        {
            StageConfigSO a = Generate(12);
            curve.seed += 1;
            StageConfigSO b = Generate(12);

            bool different = a.events.Count != b.events.Count;
            for (int i = 0; !different && i < a.events.Count; i++)
            {
                different = a.events[i].time != b.events[i].time || a.events[i].type != b.events[i].type;
            }

            Assert.IsTrue(different);
        }

        [Test]
        public void Durations_StayBetween60And90_AndGrow()
        {
            float previous = 0f;
            for (int n = 1; n <= 30; n++)
            {
                StageConfigSO stage = Generate(n);
                Assert.That(stage.duration, Is.InRange(60f, 90f));
                Assert.GreaterOrEqual(stage.duration, previous);
                previous = stage.duration;
            }

            Assert.AreEqual(60f, Generate(1).duration);
            Assert.AreEqual(90f, Generate(30).duration);
        }

        [Test]
        public void Difficulty_GrowsAcrossStages()
        {
            StageConfigSO first = Generate(1);
            StageConfigSO middle = Generate(15);
            StageConfigSO last = Generate(30);

            Assert.Less(first.enemyHealthMultiplier, middle.enemyHealthMultiplier);
            Assert.Less(middle.enemyHealthMultiplier, last.enemyHealthMultiplier);
            Assert.Less(first.enemySpeedMultiplier, last.enemySpeedMultiplier);
            Assert.Less(first.goldMultiplier, last.goldMultiplier);
            Assert.Less(first.events.Count, last.events.Count, "Mais eventos nas fases avançadas.");
        }

        [Test]
        public void Milestones_10_20_30_HaveBiggerBosses()
        {
            foreach (int n in new[] { 10, 20, 30 })
            {
                StageConfigSO milestone = Generate(n);
                StageConfigSO previous = Generate(n - 1);

                Assert.IsTrue(milestone.isMilestone, $"Fase {n} é fase-marco.");
                Assert.GreaterOrEqual(milestone.bossHealthMultiplier, previous.bossHealthMultiplier * 2f, $"Fase {n}");
            }

            Assert.IsFalse(Generate(9).isMilestone);
            Assert.IsFalse(Generate(11).isMilestone);
        }

        [Test]
        public void ActStructure_FollowsTheDesign()
        {
            for (int n = 1; n <= 30; n++)
            {
                StageConfigSO stage = Generate(n);

                foreach (StageEvent e in stage.events)
                {
                    if (e.time < stage.act2Start)
                    {
                        Assert.AreNotEqual(StageEventType.Concrete, e.type, $"Fase {n}: Ato 1 sem concreto");
                        Assert.AreNotEqual(StageEventType.Barrel, e.type, $"Fase {n}: Ato 1 sem barril");
                        Assert.IsFalse(e.left.evolvable || e.right.evolvable, $"Fase {n}: Ato 1 sem portão evolutivo");
                    }
                }

                Assert.AreEqual(1.2f, stage.act2SpeedMultiplier, "+20% no Ato 2");
                Assert.AreEqual(StageEventType.Boss, stage.events[stage.events.Count - 1].type);
            }
        }

        [Test]
        public void Act2_ContainsTheNewMechanics_InEveryStage()
        {
            for (int n = 1; n <= 30; n++)
            {
                StageConfigSO stage = Generate(n);
                bool found = false;

                foreach (StageEvent e in stage.events)
                {
                    if (e.time < stage.act2Start || e.time >= stage.act3Start) continue;
                    if (e.type == StageEventType.Concrete || e.type == StageEventType.Barrel
                        || e.left.evolvable || e.right.evolvable)
                    {
                        found = true;
                    }
                }

                Assert.IsTrue(found, $"Fase {n}: o Ato 2 deve ter portão evolutivo, concreto ou barril.");
            }
        }

        [Test]
        public void FinalMultiplierGate_ComesRightBeforeTheBoss()
        {
            for (int n = 1; n <= 30; n++)
            {
                StageConfigSO stage = Generate(n);
                StageEvent boss = stage.events[stage.events.Count - 1];
                StageEvent beforeBoss = stage.events[stage.events.Count - 2];

                Assert.AreEqual(StageEventType.GatePair, beforeBoss.type, $"Fase {n}");
                Assert.AreEqual(GateOperation.Multiply, beforeBoss.left.operation);
                Assert.AreEqual(GateOperation.Multiply, beforeBoss.right.operation);
                Assert.GreaterOrEqual(beforeBoss.time, stage.act3Start);
                Assert.Less(beforeBoss.time, boss.time);
            }
        }

        [Test]
        public void FinalGate_HasTimeToReachTheSquad_BeforeTheWorldStops()
        {
            for (int n = 1; n <= 30; n++)
            {
                StageConfigSO stage = Generate(n);
                StageEvent gate = stage.events[stage.events.Count - 2];
                float arrival = gate.time + StageTimeline.TravelTime(stage, StageDirector.SPAWN_Z);

                Assert.LessOrEqual(arrival, stage.BossTime, $"Fase {n}: o portão final chega antes de o mundo parar para o boss.");
            }
        }

        [Test]
        public void ArmoredEnemies_AppearOnlyFromStage3()
        {
            foreach (StageEvent e in Generate(1).events) Assert.AreNotEqual(StageEventType.ArmoredEnemy, e.type);
            foreach (StageEvent e in Generate(2).events) Assert.AreNotEqual(StageEventType.ArmoredEnemy, e.type);

            bool anyLater = false;
            for (int n = 3; n <= 30; n++)
            {
                foreach (StageEvent e in Generate(n).events) anyLater |= e.type == StageEventType.ArmoredEnemy;
            }

            Assert.IsTrue(anyLater);
        }

        // ---------------------------------------------------------------- Validador

        [Test]
        public void Validator_RejectsDurationOutsideRange()
        {
            StageConfigSO stage = Generate(5);
            stage.duration = 45f;

            Assert.IsNotEmpty(Errors(stage));
            stage.duration = 120f;
            Assert.IsNotEmpty(Errors(stage));
        }

        [Test]
        public void Validator_RequiresExactlyOneBoss_AsTheLastEvent()
        {
            StageConfigSO none = Generate(5);
            none.events.RemoveAt(none.events.Count - 1);
            Assert.IsNotEmpty(Errors(none));

            StageConfigSO twice = Generate(5);
            StageEvent boss = twice.events[twice.events.Count - 1];
            twice.events.Add(boss);
            Assert.IsNotEmpty(Errors(twice));
        }

        [Test]
        public void Validator_RejectsImpossibleGate()
        {
            StageConfigSO stage = Generate(5);
            int index = stage.events.FindIndex(e => e.type == StageEventType.GatePair);
            StageEvent e = stage.events[index];
            e.left = new GateSpec { operation = GateOperation.Subtract, value = 5 };
            e.right = new GateSpec { operation = GateOperation.Divide, value = 2 };
            stage.events[index] = e;

            Assert.That(Errors(stage), Has.Some.Contain("impossível"));
        }

        [Test]
        public void Validator_AcceptsRedEvolvableGate_ThatCanTurnBlue()
        {
            GateSpec good = new GateSpec { operation = GateOperation.Add, value = -9, evolvable = true, stepPerHit = 3 };
            GateSpec stuck = new GateSpec { operation = GateOperation.Add, value = -9, evolvable = true, stepPerHit = -3 };

            Assert.IsTrue(StageValidator.IsUsable(good));
            Assert.IsFalse(StageValidator.IsUsable(stuck), "Evolutivo que só piora não conta.");
        }

        [Test]
        public void Validator_RejectsBadOperands()
        {
            StageConfigSO stage = Generate(5);
            int index = stage.events.FindIndex(e => e.type == StageEventType.GatePair);
            StageEvent e = stage.events[index];
            e.left = new GateSpec { operation = GateOperation.Divide, value = 1 };
            e.right = new GateSpec { operation = GateOperation.Multiply, value = 2 };
            stage.events[index] = e;

            Assert.That(Errors(stage), Has.Some.Contain(">= 2"));
        }

        [Test]
        public void Validator_RejectsEventsOutsideTheLane()
        {
            StageConfigSO stage = Generate(5);
            int index = stage.events.FindIndex(e => e.type == StageEventType.Enemy);
            StageEvent e = stage.events[index];
            e.laneX = 4.4f;
            e.count = 4;
            e.spacing = 1.5f;
            stage.events[index] = e;

            Assert.That(Errors(stage), Has.Some.Contain("fora da pista"));
        }

        [Test]
        public void Validator_RejectsMissingFinalGate()
        {
            StageConfigSO stage = Generate(5);
            stage.events.RemoveAt(stage.events.Count - 2);

            Assert.That(Errors(stage), Has.Some.Contain("multiplicador final"));
        }

        [Test]
        public void Validator_RejectsEvolvableGateInAct1_AndObstaclesBeforeAct2()
        {
            StageConfigSO stage = Generate(5);
            stage.events.Insert(0, new StageEvent
            {
                time = 0.5f,
                type = StageEventType.GatePair,
                left = new GateSpec { operation = GateOperation.Add, value = -5, evolvable = true, stepPerHit = 2 },
                right = new GateSpec { operation = GateOperation.Add, value = 5 },
                count = 1
            });
            stage.events.Insert(1, new StageEvent { time = 0.6f, type = StageEventType.Barrel, count = 1 });

            List<string> errors = Errors(stage);
            Assert.That(errors, Has.Some.Contain("Ato 1"));
            Assert.That(errors, Has.Some.Contain("a partir do Ato 2"));
        }

        [Test]
        public void Validator_RejectsCrateWithoutWeapon_AndUnsortedEvents()
        {
            StageConfigSO stage = Generate(5);
            stage.events.Insert(0, new StageEvent { time = 1f, type = StageEventType.WeaponCrate, count = 1 });
            stage.events.Insert(0, new StageEvent { time = 9f, type = StageEventType.Enemy, count = 1 });

            List<string> errors = Errors(stage);
            Assert.That(errors, Has.Some.Contain("sem arma"));
            Assert.That(errors, Has.Some.Contain("fora de ordem"));
        }

        // ---------------------------------------------------------------- Linha do tempo

        [Test]
        public void Timeline_ActsAndScrollSpeed()
        {
            StageConfigSO stage = Make<StageConfigSO>();
            stage.act2Start = 25f;
            stage.act3Start = 65f;
            stage.baseScrollSpeed = 5f;
            stage.act2SpeedMultiplier = 1.2f;

            Assert.AreEqual(StageAct.Act1, StageTimeline.ActAt(stage, 0f));
            Assert.AreEqual(StageAct.Act1, StageTimeline.ActAt(stage, 24.9f));
            Assert.AreEqual(StageAct.Act2, StageTimeline.ActAt(stage, 25f));
            Assert.AreEqual(StageAct.Act2, StageTimeline.ActAt(stage, 64.9f));
            Assert.AreEqual(StageAct.Act3, StageTimeline.ActAt(stage, 65f));

            Assert.AreEqual(5f, StageTimeline.ScrollSpeedAt(stage, 10f));
            Assert.AreEqual(6f, StageTimeline.ScrollSpeedAt(stage, 30f), 1e-5f);
            Assert.AreEqual(40f / 6f, StageTimeline.TravelTime(stage, 40f), 1e-4f);
        }

        // ---------------------------------------------------------------- Catálogo

        [Test]
        public void Catalog_GetClampsIndexAndReportsNext()
        {
            StageCatalogSO catalog = Make<StageCatalogSO>();
            catalog.stages.Add(Generate(1));
            catalog.stages.Add(Generate(2));

            Assert.AreEqual(1, catalog.Get(-5).stageNumber);
            Assert.AreEqual(2, catalog.Get(99).stageNumber);
            Assert.IsTrue(catalog.HasNext(0));
            Assert.IsFalse(catalog.HasNext(1));
        }

        // ---------------------------------------------------------------- Gerador do Editor e manualOverride

        [Test]
        public void EditorGenerator_NeverOverwritesManualStages_AndIsRerunnable()
        {
            const string folder = "Assets/_Project/Tests/EditMode/TmpStages";
            if (AssetDatabase.IsValidFolder(folder)) AssetDatabase.DeleteAsset(folder);
            AssetDatabase.CreateFolder("Assets/_Project/Tests/EditMode", "TmpStages");

            try
            {
                curve.stageCount = 5;

                List<StageConfigSO> first = new List<StageConfigSO>();
                (int generated, int kept) = StageSetup.GenerateInto(folder, curve, crateWeapons, first);
                Assert.AreEqual(5, generated);
                Assert.AreEqual(0, kept);

                // O designer ajusta a fase 3 à mão e a marca.
                StageConfigSO manual = first[2];
                manual.manualOverride = true;
                manual.enemyHealthMultiplier = 123f;
                EditorUtility.SetDirty(manual);
                AssetDatabase.SaveAssets();

                curve.seed += 99; // regenerar com outra semente muda as demais fases
                List<StageConfigSO> second = new List<StageConfigSO>();
                (generated, kept) = StageSetup.GenerateInto(folder, curve, crateWeapons, second);

                Assert.AreEqual(4, generated);
                Assert.AreEqual(1, kept);
                Assert.AreEqual(123f, second[2].enemyHealthMultiplier, "A fase manual foi preservada.");
                Assert.AreSame(first[0], second[0], "Mesmo asset: o GUID não muda ao regenerar.");
            }
            finally
            {
                AssetDatabase.DeleteAsset(folder);
            }
        }
    }
}
