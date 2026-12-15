using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Vanguard.Tests
{
    /// <summary>Matemática do volley (todos os soldados atiram) e balanceamento do boss (Issues 3.1/3.4/3.6).</summary>
    public class VolleyAndBalanceTests
    {
        private const string WEAPONS = "Assets/_Project/ScriptableObjects/Weapons/";
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        private static WeaponDataSO Load(string name)
        {
            WeaponDataSO w = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(WEAPONS + name + ".asset");
            Assert.NotNull(w, $"Preset '{name}' ausente: rode Vanguard/Setup/Weapons.");
            return w;
        }

        private WeaponDataSO Weapon(float rate, float damage, int count = 1, float range = 25f, float speed = 30f)
        {
            WeaponDataSO w = ScriptableObject.CreateInstance<WeaponDataSO>();
            w.fireRate = rate; w.damage = damage; w.projectileCount = count; w.range = range; w.projectileSpeed = speed;
            created.Add(w);
            return w;
        }

        // ---------------------------------------------------------------- Projéteis por volley

        [TestCase(1, 1)]
        [TestCase(10, 10)]
        [TestCase(50, 50)]
        [TestCase(100, 56)]
        public void Rifle_OneProjectilePerSoldier_UpToTheVolleyCap(int soldiers, int expected)
        {
            Assert.AreEqual(expected, VolleyMath.ProjectilesPerVolley(Weapon(4f, 1f), soldiers));
        }

        [Test]
        public void Shotgun_EverySoldierFiresAllPellets_UpToTheCap()
        {
            WeaponDataSO shotgun = Weapon(1.5f, 0.6f, count: 5, range: 12f, speed: 26f);

            Assert.AreEqual(5, VolleyMath.ProjectilesPerVolley(shotgun, 1));
            Assert.AreEqual(50, VolleyMath.ProjectilesPerVolley(shotgun, 10));
            Assert.AreEqual(VolleyMath.MAX_PER_VOLLEY, VolleyMath.ProjectilesPerVolley(shotgun, 100));
        }

        [Test]
        public void FastWeapons_GetASmallerVolley_SoTheAirBudgetHolds()
        {
            WeaponDataSO rifle = Weapon(4f, 1f);
            WeaponDataSO minigun = Weapon(12f, 0.6f, speed: 34f);

            Assert.Less(VolleyMath.MaxPerVolley(minigun), VolleyMath.MaxPerVolley(rifle));
            Assert.GreaterOrEqual(VolleyMath.MaxPerVolley(minigun), 1);
        }

        // ---------------------------------------------------------------- Dano total

        [TestCase(1)]
        [TestCase(10)]
        [TestCase(37)]
        [TestCase(100)]
        [TestCase(250)]
        [TestCase(9999)]
        public void TotalDamage_IsConserved_AcrossTheProjectilesOfTheVolley(int active)
        {
            WeaponDataSO rifle = Weapon(4f, 1f);
            int visible = SquadRules.VisualCount(active);

            float sum = VolleyMath.DamagePerProjectile(rifle, active, visible) * VolleyMath.ProjectilesPerVolley(rifle, visible);

            Assert.AreEqual(VolleyMath.TotalVolleyDamage(rifle, active), sum, 1e-2f);
        }

        [Test]
        public void TotalDamage_GrowsLinearlyWithTheSquad()
        {
            WeaponDataSO rifle = Weapon(4f, 1f);

            Assert.AreEqual(10f, VolleyMath.TotalVolleyDamage(rifle, 10));
            Assert.AreEqual(20f, VolleyMath.TotalVolleyDamage(rifle, 20));
            Assert.AreEqual(10000f, VolleyMath.TotalVolleyDamage(rifle, 10000), 1e-3f);
            Assert.AreEqual(0f, VolleyMath.TotalVolleyDamage(rifle, 0));
        }

        [Test]
        public void BelowTheCap_EachProjectileDoesTheWeaponDamage()
        {
            WeaponDataSO rifle = Weapon(4f, 1.5f);

            Assert.AreEqual(1.5f, VolleyMath.DamagePerProjectile(rifle, 25, 25), 1e-4f);
        }

        [Test]
        public void AboveTheVisualCap_EachProjectileCarriesActiveOverVisible()
        {
            // Regra do CLAUDE.md §3.4: dano multiplicado por activeCount/visualCap. Com projéteis = soldados visíveis:
            WeaponDataSO slow = Weapon(0.5f, 1f); // volley cabe inteiro no orçamento (sem repartir)
            int perVolley = VolleyMath.ProjectilesPerVolley(slow, 100);
            Assume.That(perVolley, Is.EqualTo(60));

            float damage = VolleyMath.DamagePerProjectile(slow, 400, 100);

            Assert.AreEqual(400f / 60f, damage, 1e-3f);
        }

        // ---------------------------------------------------------------- Orçamento de projéteis (presets reais)

        [TestCase("Rifle")]
        [TestCase("Shotgun")]
        [TestCase("Minigun")]
        [TestCase("RocketLauncher")]
        public void RealPresets_StayWithinTheAirBudget_AndThePoolCoversIt(string name)
        {
            WeaponDataSO weapon = Load(name);

            int peak = VolleyMath.MaxPerVolley(weapon) * VolleyMath.VolleysInFlight(weapon);

            Assert.LessOrEqual(peak, VolleyMath.MAX_ACTIVE, $"{name}: projéteis no ar no pior caso");
            Assert.GreaterOrEqual(VolleyMath.PoolSize(weapon), peak, $"{name}: pool cobre o pico, sem Instantiate em combate");
        }

        [Test]
        public void RealPresets_KeepTheirOldDpsForTheStartingSquad()
        {
            // Mesmo dano por segundo de antes para os 10 soldados iniciais (o poder de fogo agora cresce com a tropa).
            Assert.AreEqual(40f, Dps(Load("Rifle"), 10), 1e-2f);
            Assert.AreEqual(45f, Dps(Load("Shotgun"), 10), 1e-2f);
            Assert.AreEqual(72f, Dps(Load("Minigun"), 10), 1e-2f);
            Assert.AreEqual(32f, Dps(Load("RocketLauncher"), 10), 1e-2f);
        }

        private static float Dps(WeaponDataSO weapon, int squad)
        {
            return VolleyMath.TotalVolleyDamage(weapon, squad) * weapon.fireRate;
        }

        // ---------------------------------------------------------------- Balanceamento do boss

        private StageConfigSO Stage(int number, DifficultyCurveSO curve)
        {
            StageConfigSO stage = ScriptableObject.CreateInstance<StageConfigSO>();
            created.Add(stage);
            WeaponDataSO crate = Weapon(1.5f, 0.6f);
            StageGenerator.Fill(stage, curve, number, new[] { crate });
            return stage;
        }

        private DifficultyCurveSO Curve()
        {
            DifficultyCurveSO curve = ScriptableObject.CreateInstance<DifficultyCurveSO>();
            created.Add(curve);
            return curve;
        }

        [Test]
        public void Curve_ConstantsMatchTheShippedAssets()
        {
            DifficultyCurveSO curve = AssetDatabase.LoadAssetAtPath<DifficultyCurveSO>("Assets/_Project/ScriptableObjects/Stages/DifficultyCurve.asset");
            BossDataSO boss = AssetDatabase.LoadAssetAtPath<BossDataSO>("Assets/_Project/ScriptableObjects/Enemies/Boss_Default.asset");
            WeaponDataSO rifle = Load("Rifle");

            Assert.AreEqual(rifle.damage * rifle.fireRate, curve.soldierDps, 1e-3f, "soldierDps = dano x cadência do Rifle");
            Assert.AreEqual(boss.baseHealth, curve.bossReferenceHealth, 1e-3f, "bossReferenceHealth = BossDataSO.baseHealth");
            Assert.AreEqual(10, curve.startSquad);
            Assert.AreEqual(DifficultyCurveSO.CURRENT_BALANCE_VERSION, curve.balanceVersion, "O asset recebeu os padrões atuais.");
        }

        [Test]
        public void EveryStage_NeedsLittleOfTheBestCase_ToBeatTheBossWithTheRifle()
        {
            DifficultyCurveSO curve = Curve();
            const float WINDOW_SECONDS = (30f - 5f) / 0.8f;

            for (int n = 1; n <= curve.stageCount; n++)
            {
                StageConfigSO stage = Stage(n, curve);
                float hp = stage.bossHealthMultiplier * curve.bossReferenceHealth;
                float neededWithRifle = hp / (curve.soldierDps * WINDOW_SECONDS);

                Assert.LessOrEqual(neededWithRifle, StageBalance.OptimisticSquad(stage, curve.startSquad) * 0.2f,
                    $"Fase {n}: com o rifle basta 20% da tropa do melhor caso (sobra margem para quem erra portões).");
            }
        }

        [Test]
        public void Stage10_RifleNeedsFewerThan160Soldiers_AndTheMinigunFewerThan100()
        {
            // Relato de teste: com muitos soldados e o rifle a fase 10 não passava. Esta é a meta de projeto.
            DifficultyCurveSO curve = Curve();
            StageConfigSO stage = Stage(10, curve);
            float hp = stage.bossHealthMultiplier * curve.bossReferenceHealth;
            const float WINDOW_SECONDS = (30f - 5f) / 0.8f;
            WeaponDataSO minigun = Load("Minigun");

            float rifle = hp / (curve.soldierDps * WINDOW_SECONDS);
            float minigunDps = VolleyMath.TotalVolleyDamage(minigun, 1) * minigun.fireRate;

            Assert.Less(rifle, 160f, "soldados necessários com o rifle");
            Assert.Less(hp / (minigunDps * WINDOW_SECONDS), 100f, "soldados necessários com o minigun");
        }

        [Test]
        public void ExpectedSquad_FollowsTheBestGateOfEachPair()
        {
            StageConfigSO stage = ScriptableObject.CreateInstance<StageConfigSO>();
            created.Add(stage);
            stage.events.Add(new StageEvent
            {
                time = 5f, type = StageEventType.GatePair,
                left = new GateSpec { operation = GateOperation.Add, value = 10 },
                right = new GateSpec { operation = GateOperation.Subtract, value = 4 }
            });
            stage.events.Add(new StageEvent
            {
                time = 10f, type = StageEventType.GatePair,
                left = new GateSpec { operation = GateOperation.Multiply, value = 2 },
                right = new GateSpec { operation = GateOperation.Add, value = 5 }
            });
            stage.events.Add(new StageEvent { time = 20f, type = StageEventType.Boss });

            // 10 -> (+10 vence -4) 20 -> (x2 vence +5) 40.
            Assert.AreEqual(40, StageBalance.OptimisticSquad(stage, 10));
            Assert.AreEqual(20f, StageBalance.ExpectedSquad(stage, 10, 0.5f), 1e-3f);
        }

        [Test]
        public void BossHealth_AndKillSeconds_AreInverse()
        {
            float hp = StageBalance.BossHealth(30f, 4f, 12f);

            Assert.AreEqual(1440f, hp);
            Assert.AreEqual(12f, StageBalance.KillSeconds(hp, 30f, 4f), 1e-4f);
        }

        [Test]
        public void EveryBoss_DiesInTheTargetTime_ToTheExpectedSquad()
        {
            DifficultyCurveSO curve = Curve();

            for (int n = 1; n <= curve.stageCount; n++)
            {
                StageConfigSO stage = Stage(n, curve);
                float t01 = curve.Normalize(n);
                float expectedSquad = StageBalance.ExpectedSquad(stage, curve.startSquad, curve.squadSurvival.Evaluate(t01));
                float hp = stage.bossHealthMultiplier * curve.bossReferenceHealth;
                float seconds = StageBalance.KillSeconds(hp, expectedSquad, curve.soldierDps);
                float target = curve.bossKillSeconds.Evaluate(t01) * (stage.isMilestone ? curve.milestoneBossFactor : 1f);

                Assert.AreEqual(target, seconds, target * 0.03f + 0.2f, $"Fase {n}");
            }
        }

        [Test]
        public void EveryBoss_IsBeatenBeforeItReachesTheSquad_ByTheExpectedSquad()
        {
            DifficultyCurveSO curve = Curve();
            // Os tiros só acertam o que já aparece na tela (CombatBounds) e o boss nasce logo acima disso: ele fica ao alcance
            // desde que a frente dele entra na zona de tiro até encostar na tropa. Calculado para a tela de referência (9:16).
            Vector3 design = new Vector3(0f, 16.1f, -8.5f);
            Vector3 camera = CameraFraming.Fit(design, 50f, 45f, 9f / 16f);
            float maxHitZ = Mathf.Min(CameraFraming.MIN_VISIBLE_FAR_Z, CameraFraming.VisibleZForHeight(camera, 50f, 45f, CombatBounds.TARGET_HEIGHT));
            const float BOSS_HALF_DEPTH = 1f;       // BossSetup.DEPTH / 2
            const float SQUAD_CONTACT_CENTER_Z = 2f; // centro do boss quando a frente dele toca a tropa
            float windowSeconds = (maxHitZ + BOSS_HALF_DEPTH - SQUAD_CONTACT_CENTER_Z) / BossDataSO.DEFAULT_APPROACH_SPEED;
            Assert.Greater(windowSeconds, 15f, "a janela de luta não pode ficar curta demais");

            for (int n = 1; n <= curve.stageCount; n++)
            {
                StageConfigSO stage = Stage(n, curve);
                float t01 = curve.Normalize(n);
                float expectedSquad = StageBalance.ExpectedSquad(stage, curve.startSquad, curve.squadSurvival.Evaluate(t01));
                float hp = stage.bossHealthMultiplier * curve.bossReferenceHealth;

                float seconds = StageBalance.KillSeconds(hp, expectedSquad, curve.soldierDps);

                Assert.Less(seconds, windowSeconds - 4f, $"Fase {n}: o boss cai com folga antes de encostar (janela de {windowSeconds:F1} s).");
            }
        }

        [Test]
        public void Milestones_FightLastLonger_ByTheMilestoneFactor()
        {
            DifficultyCurveSO curve = Curve();

            foreach (int n in new[] { 10, 20, 30 })
            {
                StageConfigSO stage = Stage(n, curve);
                float t01 = curve.Normalize(n);
                float expected = StageBalance.ExpectedSquad(stage, curve.startSquad, curve.squadSurvival.Evaluate(t01));
                float seconds = StageBalance.KillSeconds(stage.bossHealthMultiplier * curve.bossReferenceHealth, expected, curve.soldierDps);

                Assert.AreEqual(curve.bossKillSeconds.Evaluate(t01) * curve.milestoneBossFactor, seconds, 0.6f, $"Fase {n}");
            }
        }

        [Test]
        public void Stage10Boss_NeedsASquadWellWithinWhatTheGatesOffer()
        {
            // Antes: o rifle dava no máximo 1.500 de dano até o boss chegar, com qualquer tropa até 100 soldados, e o boss
            // da fase 10 tinha ~3.966 de vida: impossível. Agora o dano cresce com a tropa e a vida do boss vem dela.
            DifficultyCurveSO curve = Curve();
            StageConfigSO stage = Stage(10, curve);
            float hp = stage.bossHealthMultiplier * curve.bossReferenceHealth;
            const float WINDOW_SECONDS = (30f - 5f) / 0.8f;

            float squadNeeded = hp / (curve.soldierDps * WINDOW_SECONDS);

            Assert.Less(squadNeeded, StageBalance.OptimisticSquad(stage, curve.startSquad) * 0.5f,
                "Basta menos da metade da tropa do melhor caso: sobra margem para quem perde soldados.");
        }

        [Test]
        public void Stages_AreStillValid_AfterTheBalanceChange()
        {
            DifficultyCurveSO curve = Curve();

            for (int n = 1; n <= curve.stageCount; n++)
            {
                List<string> errors = new List<string>();
                StageValidator.Validate(Stage(n, curve), errors);
                Assert.IsEmpty(errors, string.Join("\n", errors));
            }
        }

        // ---------------------------------------------------------------- Evolução do portão pelo dano

        [Test]
        public void GateEvolution_DependsOnDamageNotOnProjectileCount_Constant()
        {
            Assert.AreEqual(10f, MathGate.DAMAGE_PER_STEP, "Um passo = um tiro de rifle de uma tropa de 10 (como antes).");
        }

        // ---------------------------------------------------------------- Recomeço

        [Test]
        public void SaveData_ResetStageProgress_KeepsGoldAndUpgrades()
        {
            SaveData data = SaveData.CreateNew();
            data.currentStage = 12;
            data.gold = 500;
            data.startSquadLevel = 3;
            data.firePowerLevel = 2;
            data.goldBonusLevel = 4;

            data.ResetStageProgress();

            Assert.AreEqual(0, data.currentStage);
            Assert.AreEqual(500, data.gold);
            Assert.AreEqual(3, data.startSquadLevel);
            Assert.AreEqual(2, data.firePowerLevel);
            Assert.AreEqual(4, data.goldBonusLevel);
        }
    }
}
