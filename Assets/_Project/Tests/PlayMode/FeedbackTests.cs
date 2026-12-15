using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    public class FeedbackTests : CombatFixture
    {
        private sealed class FakeHaptics : IHapticsDevice
        {
            public readonly List<int> durations = new List<int>(2048); // capacidade fixa: não aloca durante a medição de GC

            public void Vibrate(int milliseconds, int amplitude)
            {
                durations.Add(milliseconds);
            }
        }

        private FakeHaptics haptics;
        private IHapticsDevice previousDevice;
        private VfxManager vfx;
        private GameObject textPrefab;
        private readonly Dictionary<VfxType, GameObject> effectPrefabs = new Dictionary<VfxType, GameObject>();

        [SetUp]
        public void SetUp()
        {
            FeedbackSettings.ResetDefaults();
            Feedback.ResetRateLimits();
            haptics = new FakeHaptics();
            previousDevice = Haptics.Device;
            Haptics.Device = haptics;
            Haptics.ResetRateLimit();
        }

        [TearDown]
        public void TearDown()
        {
            FeedbackSettings.ResetDefaults();
            Haptics.Device = previousDevice;
            Haptics.ResetRateLimit();
        }

        // ---------------------------------------------------------------- Montagem

        /// <summary>Efeito de partículas mínimo: um burst curto que termina e volta ao pool pelo callback.</summary>
        private GameObject CreateEffectPrefab(string name, float duration = 0.2f)
        {
            GameObject go = Track(new GameObject(name));
            go.SetActive(false);

            ParticleSystem system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.duration = duration;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = duration;
            main.maxParticles = 8;
            main.stopAction = ParticleSystemStopAction.Callback;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 3) });

            PooledEffect effect = go.AddComponent<PooledEffect>();
            SetField(effect, "system", system);
            return go;
        }

        private GameObject CreateTextPrefab()
        {
            GameObject go = Track(new GameObject("DamageTextTest"));
            go.SetActive(false);
            TextMeshPro label = go.AddComponent<TextMeshPro>();
            FloatingText floating = go.AddComponent<FloatingText>();
            SetField(floating, "label", label);
            return go;
        }

        private void BuildVfx(int effectCap = 40, int textCap = 24, float minInterval = 0f, float duration = 0.2f)
        {
            VfxManager.Entry[] entries = new VfxManager.Entry[7];
            VfxType[] types = (VfxType[])Enum.GetValues(typeof(VfxType));
            for (int i = 0; i < types.Length; i++)
            {
                GameObject prefab = CreateEffectPrefab($"Vfx_{types[i]}", duration);
                effectPrefabs[types[i]] = prefab;
                entries[i] = new VfxManager.Entry { type = types[i], prefab = prefab, prewarm = 3, minInterval = minInterval };
            }

            textPrefab = CreateTextPrefab();

            GameObject host = Track(new GameObject("VfxManagerTest"));
            host.SetActive(false);
            vfx = host.AddComponent<VfxManager>();
            vfx.Configure(entries, textPrefab, effectCap, textCap);
            host.SetActive(true);
        }

        private int ActiveInstances(GameObject prefab)
        {
            return Pool.Register(prefab, 1, 64).CountActive;
        }

        // ---------------------------------------------------------------- Partículas

        [UnityTest]
        public IEnumerator Play_SpawnsTheEffect_AtThePositionAndScale()
        {
            BuildVfx();
            yield return null;

            Assert.IsTrue(vfx.Play(VfxType.Explosion, new Vector3(2f, 1f, 5f), 2f));

            Assert.AreEqual(1, vfx.ActiveEffects);
            Assert.AreEqual(1, ActiveInstances(effectPrefabs[VfxType.Explosion]));
            foreach (PooledEffect e in UnityEngine.Object.FindObjectsByType<PooledEffect>(FindObjectsSortMode.None))
            {
                if (!e.gameObject.activeInHierarchy) continue;
                Assert.AreEqual(new Vector3(2f, 1f, 5f), e.transform.position);
                Assert.AreEqual(2f, e.transform.localScale.x);
            }
        }

        [UnityTest]
        public IEnumerator Effect_ReturnsToThePoolBy_Itself_WhenTheParticlesEnd()
        {
            BuildVfx(duration: 0.15f);
            yield return null;
            vfx.Play(VfxType.Death, Vector3.zero);
            Assert.AreEqual(1, vfx.ActiveEffects);

            yield return new WaitForSeconds(0.8f);

            Assert.AreEqual(0, vfx.ActiveEffects, "o callback do sistema de partículas devolveu o efeito");
            Assert.AreEqual(0, ActiveInstances(effectPrefabs[VfxType.Death]));
        }

        [UnityTest]
        public IEnumerator Effects_AreRateLimitedPerType()
        {
            BuildVfx(minInterval: 5f);
            yield return null;

            Assert.IsTrue(vfx.Play(VfxType.Impact, Vector3.zero));
            Assert.IsFalse(vfx.Play(VfxType.Impact, Vector3.zero), "60 projéteis no mesmo frame não viram 60 efeitos");
            Assert.IsTrue(vfx.Play(VfxType.Explosion, Vector3.zero), "outro tipo tem o próprio intervalo");
            Assert.AreEqual(2, vfx.ActiveEffects);
        }

        [UnityTest]
        public IEnumerator ActiveEffects_AreCapped()
        {
            BuildVfx(effectCap: 2, duration: 5f);
            yield return null;

            Assert.IsTrue(vfx.Play(VfxType.Impact, Vector3.zero));
            Assert.IsTrue(vfx.Play(VfxType.Death, Vector3.zero));
            Assert.IsFalse(vfx.Play(VfxType.Explosion, Vector3.zero), "teto de efeitos ativos");
        }

        [UnityTest]
        public IEnumerator VfxOff_PlaysNothing()
        {
            BuildVfx();
            yield return null;
            FeedbackSettings.Vfx = false;

            Assert.IsFalse(vfx.Play(VfxType.Explosion, Vector3.zero));
            Assert.AreEqual(0, vfx.ActiveEffects);
        }

        [UnityTest]
        public IEnumerator PlayingManyEffects_NeverCreatesNewInstancesInCombat()
        {
            BuildVfx(duration: 0.1f);
            yield return null;
            GameObjectPool pool = Pool.Register(effectPrefabs[VfxType.Impact], 1, 64);
            int created = pool.CountAll;

            for (int i = 0; i < 12; i++)
            {
                vfx.Play(VfxType.Impact, Vector3.zero);
                yield return new WaitForSeconds(0.25f);
            }

            Assert.AreEqual(created, pool.CountAll, "o pool já tinha instâncias suficientes: nada de Instantiate em combate");
        }

        // ---------------------------------------------------------------- Números flutuantes

        private static string TextOf(GameObject instance)
        {
            TMP_Text label = instance.GetComponent<TMP_Text>();
            label.ForceMeshUpdate();
            return label.GetParsedText();
        }

        private FloatingText FirstActiveText()
        {
            foreach (FloatingText t in UnityEngine.Object.FindObjectsByType<FloatingText>(FindObjectsSortMode.None))
            {
                if (t.IsActive) return t;
            }

            return null;
        }

        [UnityTest]
        public IEnumerator Number_ShowsTheValueWithItsFormat_AndRises()
        {
            BuildVfx();
            yield return null;

            Assert.IsTrue(vfx.ShowNumber(new Vector3(1f, 1f, 4f), 12, "+{0}", Color.yellow));
            FloatingText text = FirstActiveText();

            Assert.NotNull(text);
            Assert.AreEqual("+12", TextOf(text.gameObject));
            float y = text.transform.position.y;
            text.Tick(0.3f);
            Assert.Greater(text.transform.position.y, y, "sobe");
            Assert.AreEqual(1, vfx.ActiveTexts);
        }

        [UnityTest]
        public IEnumerator Number_FadesOutAndReturnsToThePool()
        {
            BuildVfx();
            yield return null;
            vfx.ShowNumber(Vector3.zero, 5, "-{0}", Color.red);
            FloatingText text = FirstActiveText();

            text.Tick(text.Lifetime * 0.9f);
            TMP_Text label = text.GetComponent<TMP_Text>();
            Assert.Less(label.color.a, 0.5f, "quase transparente no fim");

            text.Tick(text.Lifetime);

            Assert.IsFalse(text.IsActive);
            Assert.IsFalse(text.gameObject.activeSelf, "voltou ao pool");
            Assert.AreEqual(0, vfx.ActiveTexts);
        }

        [UnityTest]
        public IEnumerator Numbers_AreCapped_AndRespectTheSetting()
        {
            BuildVfx(textCap: 2);
            yield return null;

            Assert.IsTrue(vfx.ShowNumber(Vector3.zero, 1, "{0}", Color.white));
            Assert.IsTrue(vfx.ShowNumber(Vector3.zero, 2, "{0}", Color.white));
            Assert.IsFalse(vfx.ShowNumber(Vector3.zero, 3, "{0}", Color.white), "teto de números na tela");

            FeedbackSettings.DamageNumbers = false;
            Assert.IsFalse(vfx.ShowNumber(Vector3.zero, 4, "{0}", Color.white));
        }

        [UnityTest]
        public IEnumerator FeedbackDamage_RoundsUp_AndIgnoresNonPositive()
        {
            BuildVfx();
            yield return null;

            Feedback.Damage(Vector3.zero, 0f);
            Feedback.Damage(Vector3.zero, -3f);
            Assert.AreEqual(0, vfx.ActiveTexts);

            Feedback.Damage(Vector3.zero, 2.2f);
            Assert.AreEqual(1, vfx.ActiveTexts);
            Assert.AreEqual("3", TextOf(FirstActiveText().gameObject));
        }

        [UnityTest]
        public IEnumerator FeedbackGoldAndLoss_UsePlusAndMinusFormats()
        {
            BuildVfx();
            yield return null;

            Feedback.Gold(Vector3.zero, 7);
            Feedback.SquadHurt(Vector3.zero, 4);

            List<string> texts = new List<string>();
            foreach (FloatingText t in UnityEngine.Object.FindObjectsByType<FloatingText>(FindObjectsSortMode.None))
            {
                if (t.IsActive) texts.Add(TextOf(t.gameObject));
            }

            CollectionAssert.AreEquivalent(new[] { "+7", "-4" }, texts);
        }

        // ---------------------------------------------------------------- Fachada sem gerenciadores

        [UnityTest]
        public IEnumerator Facade_IsSafe_WithoutAnyManagerInTheScene()
        {
            yield return null;

            Assert.DoesNotThrow(() =>
            {
                Feedback.Impact(Vector3.zero);
                Feedback.Explosion(Vector3.zero, 3f);
                Feedback.Death(Vector3.zero);
                Feedback.BossDefeated(Vector3.zero);
                Feedback.GateTaken(Vector3.zero, true);
                Feedback.CrateBroken(Vector3.zero);
                Feedback.Damage(Vector3.zero, 10f);
                Feedback.Gold(Vector3.zero, 5);
                Feedback.SquadHurt(Vector3.zero, 3);
            });
        }

        // ---------------------------------------------------------------- Tremor de câmera

        private CameraShake CreateShake(out Transform cameraTransform)
        {
            GameObject go = Track(new GameObject("ShakeCamera"));
            go.SetActive(false);
            go.transform.position = new Vector3(0f, 16.1f, -8.5f);
            CameraShake shake = go.AddComponent<CameraShake>();
            go.SetActive(true);
            cameraTransform = go.transform;
            return shake;
        }

        [UnityTest]
        public IEnumerator Shake_MovesTheCameraSlightly_ThenSettlesExactly()
        {
            CameraShake shake = CreateShake(out Transform cam);
            yield return null;
            Vector3 rest = cam.position;

            shake.AddTrauma(0.8f);
            float maxSeen = 0f;
            for (int i = 0; i < 90; i++)
            {
                shake.Tick(0.016f);
                maxSeen = Mathf.Max(maxSeen, (cam.position - rest).magnitude);
                Assert.AreEqual(rest.z, cam.position.z, "o Z é do CameraFollowZ: o tremor nunca mexe nele");
            }

            Assert.Greater(maxSeen, 0.005f, "tremeu");
            Assert.LessOrEqual(maxSeen, 0.3f * 1.5f, "leve: no máximo ~0,3 m");
            Assert.AreEqual(0f, shake.Trauma);
            Assert.AreEqual(rest, cam.position, "volta exatamente ao repouso, sem resíduo");
        }

        [UnityTest]
        public IEnumerator Shake_TraumaIsCappedAtOne_AndAccumulates()
        {
            CameraShake shake = CreateShake(out _);
            yield return null;

            shake.AddTrauma(0.7f);
            shake.AddTrauma(0.7f);

            Assert.AreEqual(1f, shake.Trauma);
        }

        [UnityTest]
        public IEnumerator Shake_IsIgnored_WhenTurnedOff()
        {
            CameraShake shake = CreateShake(out Transform cam);
            yield return null;
            Vector3 rest = cam.position;
            FeedbackSettings.ScreenShake = false;

            shake.AddTrauma(1f);
            shake.Tick(0.016f);

            Assert.AreEqual(0f, shake.Trauma);
            Assert.AreEqual(rest, cam.position);
        }

        [UnityTest]
        public IEnumerator Shake_RestIsRecaptured_AfterTheCameraMoves()
        {
            CameraShake shake = CreateShake(out Transform cam);
            yield return null;
            shake.AddTrauma(0.5f);
            for (int i = 0; i < 120; i++) shake.Tick(0.016f);

            cam.position += new Vector3(0f, 1f, 0f); // por exemplo, a câmera foi reposicionada
            Vector3 newRest = cam.position;
            shake.AddTrauma(0.5f);
            for (int i = 0; i < 120; i++) shake.Tick(0.016f);

            Assert.AreEqual(newRest, cam.position);
        }

        [UnityTest]
        public IEnumerator Shake_AllocatesNothing()
        {
            CameraShake shake = CreateShake(out _);
            yield return null;
            shake.AddTrauma(1f);
            for (int i = 0; i < 30; i++) shake.Tick(0.016f);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 300; i++)
            {
                shake.AddTrauma(0.2f);
                shake.Tick(0.016f);
            }

            Assert.AreEqual(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        // ---------------------------------------------------------------- Flash de acerto

        private HitFlash CreateFlashTarget(out MeshRenderer renderer, out Material normal, out Material flashMaterial)
        {
            GameObject root = Track(new GameObject("FlashTarget"));
            root.SetActive(false);
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.AddComponent<MeshFilter>();
            renderer = visual.AddComponent<MeshRenderer>();

            Shader shader = Shader.Find("Hidden/InternalErrorShader");
            normal = Track(new Material(shader) { name = "Normal" });
            flashMaterial = Track(new Material(shader) { name = "Flash" });
            renderer.sharedMaterial = normal;

            HitFlash flash = root.AddComponent<HitFlash>();
            SetField(flash, "visualRoot", visual.transform);
            SetField(flash, "flashMaterial", flashMaterial);
            SetField(flash, "duration", 0.1f);
            root.SetActive(true);
            return flash;
        }

        [UnityTest]
        public IEnumerator Flash_SwapsTheMaterial_ThenRestoresIt()
        {
            HitFlash flash = CreateFlashTarget(out MeshRenderer renderer, out Material normal, out Material flashMaterial);
            yield return null;

            flash.Flash();
            Assert.IsTrue(flash.IsFlashing);
            Assert.AreSame(flashMaterial, renderer.sharedMaterial);

            yield return new WaitForSeconds(0.3f);

            Assert.IsFalse(flash.IsFlashing);
            Assert.AreSame(normal, renderer.sharedMaterial);
        }

        [UnityTest]
        public IEnumerator Flash_RestoresTheMaterial_WhenDisabledMidFlash()
        {
            HitFlash flash = CreateFlashTarget(out MeshRenderer renderer, out Material normal, out _);
            yield return null;
            flash.Flash();

            flash.gameObject.SetActive(false); // devolvido ao pool no meio do flash

            Assert.AreSame(normal, renderer.sharedMaterial);
            Assert.IsFalse(flash.IsFlashing);
        }

        [UnityTest]
        public IEnumerator Flash_IsIgnored_WhenVfxIsOff()
        {
            HitFlash flash = CreateFlashTarget(out MeshRenderer renderer, out Material normal, out _);
            yield return null;
            FeedbackSettings.Vfx = false;

            flash.Flash();

            Assert.IsFalse(flash.IsFlashing);
            Assert.AreSame(normal, renderer.sharedMaterial);
        }

        // ---------------------------------------------------------------- Haptics

        [UnityTest]
        public IEnumerator Haptics_SendsTheStrengthDuration()
        {
            yield return null;

            Assert.IsTrue(Haptics.Pulse(HapticStrength.Heavy));

            CollectionAssert.AreEqual(new[] { Haptics.DurationOf(HapticStrength.Heavy) }, haptics.durations);
        }

        [UnityTest]
        public IEnumerator Haptics_AreRateLimited()
        {
            yield return null;

            Assert.IsTrue(Haptics.Pulse(HapticStrength.Light));
            Assert.IsFalse(Haptics.Pulse(HapticStrength.Light), "no máximo uma vibração a cada 80 ms");

            yield return new WaitForSecondsRealtime(Haptics.MIN_INTERVAL + 0.05f);

            Assert.IsTrue(Haptics.Pulse(HapticStrength.Light));
            Assert.AreEqual(2, haptics.durations.Count);
        }

        [UnityTest]
        public IEnumerator Haptics_RespectTheSetting_AndAMissingDevice()
        {
            yield return null;

            FeedbackSettings.Haptics = false;
            Assert.IsFalse(Haptics.Pulse(HapticStrength.Heavy));
            Assert.AreEqual(0, haptics.durations.Count);

            FeedbackSettings.Haptics = true;
            Haptics.Device = null;
            Assert.IsFalse(Haptics.Pulse(HapticStrength.Heavy));
        }

        // ---------------------------------------------------------------- Eventos globais

        private FeedbackManager BuildFeedbackManager(out IntEventSO damaged, out GameEventSO over, out GameEventSO won)
        {
            damaged = Track(ScriptableObject.CreateInstance<IntEventSO>());
            over = Track(ScriptableObject.CreateInstance<GameEventSO>());
            won = Track(ScriptableObject.CreateInstance<GameEventSO>());

            GameObject host = Track(new GameObject("FeedbackManagerTest"));
            host.SetActive(false);
            FeedbackManager manager = host.AddComponent<FeedbackManager>();
            SetField(manager, "squadDamaged", damaged);
            SetField(manager, "gameOver", over);
            SetField(manager, "victory", won);
            host.SetActive(true);
            return manager;
        }

        [UnityTest]
        public IEnumerator SquadDamage_ShowsALossNumber_Shakes_AndVibrates()
        {
            BuildVfx();
            CameraShake shake = CreateShake(out _);
            BuildFeedbackManager(out IntEventSO damaged, out _, out _);
            yield return null;

            damaged.Raise(6);

            Assert.AreEqual("-6", TextOf(FirstActiveText().gameObject));
            Assert.Greater(shake.Trauma, 0f);
            Assert.AreEqual(1, haptics.durations.Count);
        }

        [UnityTest]
        public IEnumerator BigSquadLoss_ShakesAndVibratesMoreThanASmallOne()
        {
            CameraShake shake = CreateShake(out _);
            BuildFeedbackManager(out IntEventSO damaged, out _, out _);
            yield return null;

            damaged.Raise(2);
            float small = shake.Trauma;
            int smallDuration = haptics.durations[0];
            Haptics.ResetRateLimit();
            shake.Tick(10f); // zera o trauma
            damaged.Raise(30);

            Assert.Greater(shake.Trauma, small);
            Assert.Greater(haptics.durations[1], smallDuration);
        }

        [UnityTest]
        public IEnumerator GameOver_VibratesHard_AndVictoryVibratesMedium()
        {
            CameraShake shake = CreateShake(out _);
            BuildFeedbackManager(out _, out GameEventSO over, out GameEventSO won);
            yield return null;

            over.Raise();
            Assert.AreEqual(Haptics.DurationOf(HapticStrength.Heavy), haptics.durations[0]);
            Assert.Greater(shake.Trauma, 0.4f);

            Haptics.ResetRateLimit();
            won.Raise();
            Assert.AreEqual(Haptics.DurationOf(HapticStrength.Medium), haptics.durations[1]);
        }

        // ---------------------------------------------------------------- Integração com o gameplay

        private EnemyBase SpawnEnemyWithFlash(out HitFlash flash, out MeshRenderer renderer, out Material normal, out Material flashMaterial)
        {
            EnemyDataSO data = CreateEnemyData(health: 100f, gold: 3);
            GameObject prefab = CreateEnemyPrefab(data, out _);

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(prefab.transform, false);
            visual.AddComponent<MeshFilter>();
            renderer = visual.AddComponent<MeshRenderer>();
            Shader shader = Shader.Find("Hidden/InternalErrorShader");
            normal = Track(new Material(shader) { name = "Normal" });
            flashMaterial = Track(new Material(shader) { name = "Flash" });
            renderer.sharedMaterial = normal;

            flash = prefab.AddComponent<HitFlash>();
            SetField(flash, "visualRoot", visual.transform);
            SetField(flash, "flashMaterial", flashMaterial);
            SetField(prefab.GetComponent<EnemyBase>(), "hitFlash", flash);

            Pool.Register(prefab, 2, 16);
            return SpawnEnemy(prefab, new Vector3(30f, 0f, 30f));
        }

        [UnityTest]
        public IEnumerator Enemy_Hit_FlashesAndShowsOneAggregatedDamageNumber()
        {
            BuildVfx();
            yield return null;
            EnemyBase enemy = SpawnEnemyWithFlash(out _, out _, out _, out Material flashMaterial);
            MeshRenderer live = enemy.GetComponentInChildren<MeshRenderer>(true); // o renderer da instância do pool, não o do protótipo

            for (int i = 0; i < 20; i++) enemy.ApplyProjectileDamage(1f, Vector3.zero); // 20 projéteis no mesmo instante

            Assert.AreSame(flashMaterial, live.sharedMaterial, "flash de acerto");
            Assert.AreEqual(1, vfx.ActiveTexts, "um número só, não vinte");
            Assert.AreEqual("1", TextOf(FirstActiveText().gameObject), "o primeiro acerto aparece na hora");

            yield return new WaitForSeconds(0.4f);
            enemy.ApplyProjectileDamage(1f, Vector3.zero);
            Assert.AreEqual("20", TextOf(LastActiveText().gameObject),
                "no próximo ciclo sai o acumulado dos 19 acertos que ficaram retidos mais o novo");
        }

        private FloatingText LastActiveText()
        {
            FloatingText last = null;
            foreach (FloatingText t in UnityEngine.Object.FindObjectsByType<FloatingText>(FindObjectsSortMode.None))
            {
                if (t.IsActive && (last == null || t.transform.position.y < last.transform.position.y)) last = t;
            }

            return last;
        }

        [UnityTest]
        public IEnumerator Enemy_Death_PlaysTheDeathEffect_AndShowsTheGold()
        {
            BuildVfx();
            yield return null;
            EnemyBase enemy = SpawnEnemyWithFlash(out _, out _, out _, out _);

            enemy.ApplyProjectileDamage(1000f, Vector3.zero);

            Assert.AreEqual(1, ActiveInstances(effectPrefabs[VfxType.Death]), "estilhaços");
            bool hasGold = false;
            foreach (FloatingText t in UnityEngine.Object.FindObjectsByType<FloatingText>(FindObjectsSortMode.None))
            {
                if (t.IsActive && TextOf(t.gameObject) == "+3") hasGold = true;
            }

            Assert.IsTrue(hasGold, "+3 de ouro sobre o inimigo");
        }

        [UnityTest]
        public IEnumerator ContactDeath_DoesNotPlayTheKillEffect()
        {
            BuildVfx();
            yield return null;
            EnemyDataSO data = CreateEnemyData(health: 10f, contactDamage: 1);
            GameObject prefab = CreateEnemyPrefab(data, out _);
            Pool.Register(prefab, 2, 16);
            SpawnEnemy(prefab, Vector3.zero); // em cima da tropa
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.AreEqual(0, ActiveInstances(effectPrefabs[VfxType.Death]));
        }

        [UnityTest]
        public IEnumerator Barrel_Explosion_PlaysTheEffect_Shakes_AndVibrates()
        {
            BuildVfx();
            CameraShake shake = CreateShake(out _);
            BarrelDataSO data = CreateBarrelData(health: 5f);
            GameObject prefab = CreateBarrelPrefab(data);
            Pool.Register(prefab, 2, 16);
            yield return null;
            GameObject instance = Pool.Get(prefab, new Vector3(10f, 0f, 20f), Quaternion.identity);
            ExplosiveBarrel barrel = instance.GetComponent<ExplosiveBarrel>();
            barrel.ResetBarrel();

            barrel.ApplyProjectileDamage(50f, Vector3.zero);

            Assert.AreEqual(1, ActiveInstances(effectPrefabs[VfxType.Explosion]));
            Assert.Greater(shake.Trauma, 0f);
            Assert.AreEqual(1, haptics.durations.Count);
        }

        [UnityTest]
        public IEnumerator Gate_PlaysTheGoodOrBadEffect_ByFavorability()
        {
            BuildVfx();
            yield return null;
            GameObject prefab = CreateGatePrefab();
            Pool.Register(prefab, 2, 16);
            GameObject a = Pool.Get(prefab, new Vector3(0f, 0f, 50f), Quaternion.identity);
            GameObject b = Pool.Get(prefab, new Vector3(5f, 0f, 50f), Quaternion.identity);
            MathGate good = a.GetComponent<MathGate>();
            MathGate bad = b.GetComponent<MathGate>();
            good.Setup(GateOperation.Add, 5, false, 0);
            bad.Setup(GateOperation.Subtract, 2, false, 0);

            good.Activate(Squad);
            Assert.AreEqual(1, ActiveInstances(effectPrefabs[VfxType.GateGood]));
            Assert.AreEqual(0, ActiveInstances(effectPrefabs[VfxType.GateBad]));

            Haptics.ResetRateLimit();
            bad.Activate(Squad);
            Assert.AreEqual(1, ActiveInstances(effectPrefabs[VfxType.GateBad]));
            Assert.AreEqual(2, haptics.durations.Count, "vibração leve em cada portão");
        }

        [UnityTest]
        public IEnumerator Crate_Break_PlaysTheCrateEffect()
        {
            BuildVfx();
            yield return null;
            GameObject prefab = CreateCratePrefab();
            Pool.Register(prefab, 2, 16);
            GameObject instance = Pool.Get(prefab, new Vector3(0f, 0f, 30f), Quaternion.identity);
            WeaponCrate crate = instance.GetComponent<WeaponCrate>();
            crate.ResetCrate();

            crate.ApplyProjectileDamage(1000f, Vector3.zero);

            Assert.AreEqual(1, ActiveInstances(effectPrefabs[VfxType.CrateBreak]));
        }

        [UnityTest]
        public IEnumerator BossDefeat_PlaysTheBigEffect_ShakesHard_AndVibratesHeavy()
        {
            BuildVfx();
            CameraShake shake = CreateShake(out _);
            yield return null;
            BossDataSO bossData = Track(ScriptableObject.CreateInstance<BossDataSO>());
            bossData.baseHealth = 10f;
            GameObject prefab = CreateBossPrefab(bossData);
            Pool.Register(prefab, 1, 2);
            GameObject instance = Pool.Get(prefab, new Vector3(0f, 0f, 30f), Quaternion.identity);
            BossController boss = instance.GetComponent<BossController>();
            boss.Spawn(new Vector3(0f, 0f, 30f), 1f, 1f);

            boss.ApplyProjectileDamage(100f, Vector3.zero);

            Assert.AreEqual(1, ActiveInstances(effectPrefabs[VfxType.BossDeath]));
            Assert.Greater(shake.Trauma, 0.7f);
            Assert.AreEqual(Haptics.DurationOf(HapticStrength.Heavy), haptics.durations[0]);
        }

        [UnityTest]
        public IEnumerator Projectile_Hit_PlaysTheImpact_AndRocketsPlayTheExplosion()
        {
            BuildVfx();
            yield return null;
            TestTarget target = TestTarget.Create(ProjectLayers.ENEMIES, new Vector3(0f, 0f, 5f));
            Track(target.gameObject);
            GameObject projectilePrefab = Track(new GameObject("ProjectileTest"));
            projectilePrefab.AddComponent<Projectile>();
            projectilePrefab.SetActive(false);
            Pool.Register(projectilePrefab, 2, 16);
            yield return new WaitForFixedUpdate();

            GameObject shot = Pool.Get(projectilePrefab, Vector3.zero, Quaternion.identity);
            Projectile.TryGet(shot, out Projectile bullet);
            bullet.Launch(Vector3.forward, 5f, 30f, 25f, 0f);
            for (int i = 0; i < 20 && bullet.IsActive; i++) bullet.Tick(0.05f);
            Assert.AreEqual(1, ActiveInstances(effectPrefabs[VfxType.Impact]), "faísca no acerto");

            Feedback.ResetRateLimits();
            shot = Pool.Get(projectilePrefab, Vector3.zero, Quaternion.identity);
            Projectile.TryGet(shot, out Projectile rocket);
            rocket.Launch(Vector3.forward, 5f, 30f, 25f, 3f);
            for (int i = 0; i < 20 && rocket.IsActive; i++) rocket.Tick(0.05f);
            Assert.AreEqual(1, ActiveInstances(effectPrefabs[VfxType.Explosion]), "explosão do foguete");
        }

        // ---------------------------------------------------------------- Alocação

        [UnityTest]
        public IEnumerator HotPath_AllocatesNothing()
        {
            BuildVfx(minInterval: 0.05f, duration: 0.1f);
            CameraShake shake = CreateShake(out _);
            yield return null;

            // aquece pools, fontes e JIT
            for (int i = 0; i < 40; i++)
            {
                Feedback.Impact(Vector3.zero);
                Feedback.Explosion(Vector3.zero, 3f);
                Feedback.Damage(Vector3.zero, 12f);
                Feedback.Gold(Vector3.zero, 3);
                shake.Tick(0.016f);
                foreach (FloatingText t in UnityEngine.Object.FindObjectsByType<FloatingText>(FindObjectsSortMode.None)) t.Tick(0.2f);
                yield return null;
            }

            yield return new WaitForSeconds(0.5f);
            FloatingText[] texts = UnityEngine.Object.FindObjectsByType<FloatingText>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++)
            {
                Feedback.Impact(Vector3.zero);
                Feedback.Explosion(Vector3.zero, 3f);
                Feedback.Damage(Vector3.zero, 12f);
                Feedback.Gold(Vector3.zero, 3);
                shake.Tick(0.016f);
                for (int t = 0; t < texts.Length; t++) texts[t].Tick(0.3f);
            }

            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0L, allocated, "O caminho quente do feedback não pode gerar GC Alloc.");
        }
    }
}
