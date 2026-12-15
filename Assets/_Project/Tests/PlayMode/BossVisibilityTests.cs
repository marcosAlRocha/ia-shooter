using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    /// <summary>
    /// Issue 6.7 (reportado no teste em aparelho): o boss "morria sem nem aparecer na tela". Com a câmera real da MainScene, confere que
    /// ele nasce fora do alcance dos tiros e que o primeiro dano só acontece depois que o topo dele já cruzou a borda da tela.
    /// </summary>
    public class BossVisibilityTests : SceneTestBase
    {
        private static readonly float[] ASPECTS = { 9f / 16f, 1220f / 2712f };

        private static StageConfigSO BossOnlyStage()
        {
            StageConfigSO stage = ScriptableObject.CreateInstance<StageConfigSO>();
            stage.stageNumber = 1;
            stage.duration = 90f;
            stage.act2Start = 30f;
            stage.act3Start = 60f;
            stage.baseScrollSpeed = 1f;
            stage.bossHealthMultiplier = 2000f; // 1 milhão de vida: não morre no teste, e um tiro de dano ~1 ainda muda o float (com 50 milhões não mudava)
            stage.events.Add(new StageEvent { time = 0.1f, type = StageEventType.Boss });
            return stage;
        }

        private static bool TopFrontCornerVisible(Camera camera, BossController boss)
        {
            // Ponto do collider do boss que aparece primeiro: o canto de cima voltado para a câmera (profundidade 2 m, altura 2,5 m).
            Vector3 corner = new Vector3(0f, CombatBounds.TARGET_HEIGHT, boss.transform.position.z - 1f);
            Vector3 viewport = camera.WorldToViewportPoint(corner);
            return viewport.z > 0f && viewport.y <= 1.0f;
        }

        [UnityTest]
        public IEnumerator Boss_IsNeverHitBeforeItIsOnScreen([ValueSource(nameof(ASPECTS))] float aspect)
        {
            Camera camera = Camera.main;
            camera.aspect = aspect;
            camera.GetComponent<CameraAspectFitter>().Apply(aspect);
            Assert.IsTrue(CombatBounds.HasLimit, "o fitter define o limite de acerto");

            SquadManager.Instance.SetPresentationVisible(true);
            SquadManager.Instance.SetCount(100);
            StageConfigSO stage = BossOnlyStage();
            StageDirector.Instance.BeginStage(stage);

            // Espera o boss nascer.
            BossController boss = null;
            float deadline = Time.realtimeSinceStartup + 10f;
            while (boss == null && Time.realtimeSinceStartup < deadline)
            {
                foreach (BossController candidate in Object.FindObjectsByType<BossController>())
                {
                    if (candidate.IsAlive) boss = candidate;
                }

                yield return null;
            }

            Assert.NotNull(boss, "o boss não nasceu");

            float spawnZ = boss.transform.position.z;
            Assert.AreEqual(CombatBounds.BossSpawnZ(30f), spawnZ, 0.5f, "o boss nasce logo acima do limite de acerto, não mais em z = 30");
            Assert.Greater(spawnZ - 1f, CombatBounds.MaxHitZ, "ao nascer, a frente do boss está fora da zona de tiro");
            Assert.IsFalse(TopFrontCornerVisible(camera, boss), "ao nascer, o boss ainda está acima da borda da tela (entra deslizando)");

            // Acompanha a descida: o primeiro dano só pode vir com o boss já visível.
            float maxHealth = boss.MaxHealth;
            bool hit = false;
            bool visibleAtFirstHit = false;
            float zAtFirstHit = 0f;
            deadline = Time.realtimeSinceStartup + 40f;
            while (!hit && boss.IsAlive && !boss.HasReachedSquad && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                if (boss.Health < maxHealth)
                {
                    hit = true;
                    zAtFirstHit = boss.transform.position.z;
                    visibleAtFirstHit = TopFrontCornerVisible(camera, boss);
                }
            }

            Assert.IsTrue(hit, "a tropa de 100 soldados deveria ter acertado o boss antes de ele chegar " +
                               $"(tiros={SquadShooter.Instance.ShotsFired}, volleys={SquadShooter.Instance.VolleysFired}, boss z={boss.transform.position.z:F1}, " +
                               $"vida={boss.Health}/{maxHealth}, alcançou a tropa={boss.HasReachedSquad}, limite de acerto={CombatBounds.MaxHitZ:F1}, " +
                               $"estado={GameManager.Instance.State}, soldados={SquadManager.Instance.ActiveCount}, arma={SquadShooter.Instance.Weapon?.displayName})");
            Assert.IsTrue(visibleAtFirstHit, $"proporção {aspect:F3}: o primeiro dano veio com o boss (z = {zAtFirstHit:F1}) ainda fora da tela");
            Assert.LessOrEqual(zAtFirstHit - 1f, CombatBounds.MaxHitZ + 0.6f, "o dano só começa com a frente do boss dentro da zona de tiro");
        }

        [UnityTest]
        public IEnumerator Shots_NeverTravelPastWhatTheScreenShows()
        {
            Camera camera = Camera.main;
            camera.aspect = 9f / 16f;
            camera.GetComponent<CameraAspectFitter>().Apply(9f / 16f);

            Assert.Less(CombatBounds.ClampRange(25f, 0f), 25f, "na tela de referência o alcance de 25 m passa do que aparece");
            Assert.AreEqual(CombatBounds.MaxHitZ, CombatBounds.ClampRange(25f, 0f), 1e-3f);
            Assert.AreEqual(5f, CombatBounds.ClampRange(5f, 0f), 1e-3f, "uma arma de alcance curto não é afetada");
            yield return null;
        }
    }
}
