using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    /// <summary>
    /// Cena de stress da Issue 6.1 sobre a MainScene real (prefabs, pools e feedback de verdade):
    /// 100 soldados, arma mais rápida (Minigun), projéteis no teto e 50 inimigos que não morrem.
    /// Confere que o jogo se mantém dentro dos limites de projéteis e de soldados, que nada é criado em
    /// combate (pools não crescem) e que não há alocação por frame (GC Alloc = 0 B).
    /// </summary>
    public class StressTests : SceneTestBase
    {
        private const string MINIGUN = "Assets/_Project/ScriptableObjects/Weapons/Minigun.asset";

        private static WeaponDataSO LoadMinigun()
        {
            WeaponDataSO weapon = null;
#if UNITY_EDITOR
            weapon = UnityEditor.AssetDatabase.LoadAssetAtPath<WeaponDataSO>(MINIGUN);
#endif
            Assert.NotNull(weapon, "Minigun.asset ausente: rode Vanguard/Setup/Weapons");
            return weapon;
        }

        private static StressTestRunner CreateRunner(int soldiers, int groups, int perGroup, float warmup, float measure)
        {
            GameObject host = new GameObject("StressRunnerTest");
            StressTestRunner runner = host.AddComponent<StressTestRunner>();
            runner.Configure(soldiers, LoadMinigun(), groups, perGroup, warmup, measure);
            return runner;
        }

        private static int CountActive<T>() where T : Component
        {
            int count = 0;
            foreach (T item in Object.FindObjectsByType<T>())
            {
                if (item.gameObject.activeInHierarchy) count++;
            }

            return count;
        }

        private static int CountLiveEnemies()
        {
            int count = 0;
            foreach (EnemyBase enemy in Object.FindObjectsByType<EnemyBase>())
            {
                if (enemy.IsAlive) count++;
            }

            return count;
        }

        /// <summary>Roda o cenário até o fim da medição e devolve o pico de projéteis e de inimigos vivos observados.</summary>
        private static IEnumerator RunToEnd(StressTestRunner runner, int[] peaks)
        {
            runner.Begin();
            float deadline = Time.realtimeSinceStartup + 120f;
            float nextSample = 0f;

            while (!runner.IsDone && Time.realtimeSinceStartup < deadline)
            {
                if (runner.IsMeasuring && Time.realtimeSinceStartup >= nextSample)
                {
                    nextSample = Time.realtimeSinceStartup + 0.5f;
                    peaks[0] = Mathf.Max(peaks[0], CountActive<Projectile>());
                    peaks[1] = Mathf.Max(peaks[1], CountLiveEnemies());
                }

                yield return null;
            }

            Assert.IsTrue(runner.IsDone, "o teste de stress não terminou a tempo");
        }


        /// <summary>
        /// Mede, sem ruído do Editor, quantos bytes cada script do jogo aloca por frame: chama o Update, o LateUpdate e o
        /// FixedUpdate de todos os componentes ativos (via delegates, que não alocam) e conta com
        /// GC.GetAllocatedBytesForCurrentThread. Devolve só os tipos que alocaram.
        /// </summary>
        private static string FindScriptAllocations()
        {
            var groups = new Dictionary<string, List<System.Action>>();
            foreach (MonoBehaviour behaviour in Object.FindObjectsByType<MonoBehaviour>())
            {
                System.Type type = behaviour.GetType();
                if (type.Namespace != "Vanguard") continue;

                foreach (string name in new[] { "Update", "LateUpdate", "FixedUpdate" })
                {
                    MethodInfo method = type.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                    if (method == null || method.GetParameters().Length != 0) continue;

                    var action = (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), behaviour, method);
                    string key = type.Name + "." + name;
                    if (!groups.TryGetValue(key, out List<System.Action> list)) groups[key] = list = new List<System.Action>();
                    list.Add(action);
                }
            }

            Assert.Greater(groups.Count, 8, "devem existir vários scripts do jogo com Update na cena");
            Assert.IsTrue(groups.ContainsKey("Projectile.Update") && groups.ContainsKey("EnemyBase.Update"),
                "o cenário precisa ter projéteis e inimigos ativos para a medição valer");

            const int rounds = 30;
            string offenders = "";
            foreach (KeyValuePair<string, List<System.Action>> group in groups)
            {
                List<System.Action> actions = group.Value;
                for (int i = 0; i < actions.Count; i++) actions[i](); // aquecimento

                long before = System.GC.GetAllocatedBytesForCurrentThread();
                for (int r = 0; r < rounds; r++)
                {
                    for (int i = 0; i < actions.Count; i++) actions[i]();
                }

                long perFrame = (System.GC.GetAllocatedBytesForCurrentThread() - before) / rounds;
                if (perFrame > 0) offenders += $"\n  {group.Key} x{actions.Count}: {perFrame} B/frame";
            }

            return offenders;
        }

        [UnityTest]
        public IEnumerator Stress_100Soldiers_MinigunAndFiftyEnemies_StaysWithinLimits()
        {
            StressTestRunner runner = CreateRunner(100, 5, 10, 14f, 8f);
            int[] peaks = new int[2];

            yield return RunToEnd(runner, peaks);

            StressReport report = runner.Report;
            SquadManager squad = SquadManager.Instance;

            Assert.AreEqual(100, squad.ActiveCount, "a tropa não pode perder soldados no cenário");
            Assert.AreEqual(100, squad.VisibleCount, "100 soldados visíveis");
            Assert.AreEqual(50, peaks[1], "todos os 50 inimigos vivos ao mesmo tempo");
            Assert.GreaterOrEqual(peaks[0], 200, "o ar deve ficar cheio de projéteis (perto do teto)");
            Assert.LessOrEqual(peaks[0], VolleyMath.MAX_ACTIVE + 20, "o pool de projéteis tem teto");
            Assert.AreEqual(report.poolInstancesStart, report.poolInstancesEnd, "nenhum Instantiate em combate: os pools não podem crescer");
            Assert.Greater(report.frames, 30, "a medição precisa ter frames");

            float bytesPerFrame = report.gcBytes / (float)report.frames;
            TestContext.WriteLine($"[Stress] frames={report.frames} média={report.averageFrameMs:F2}ms pior={report.maxFrameMs:F2}ms " +
                                  $"GC={report.gcBytes}B ({bytesPerFrame:F0} B/frame, pior frame {report.gcWorstFrameBytes}B) " +
                                  $"projéteis={peaks[0]} inimigos={peaks[1]} ativosPool={report.peakPooledActive}");

            // O GC por frame medido pelo Profiler inclui o ruído do Editor (~350 B/frame com o jogo parado no menu) e código
            // da engine/TMP, então aqui é só uma guarda contra regressões grandes (ex.: string ou lista nova por frame).
            // O "0 B" exato dos scripts do jogo é conferido abaixo, sem esse ruído.
            Assert.IsTrue(report.gcRecorderAvailable, "o ProfilerRecorder de GC precisa estar disponível");
            Assert.Less(bytesPerFrame, 3000f, $"GC por frame muito alto: {bytesPerFrame:F0} B/frame (pior frame {report.gcWorstFrameBytes} B)");

            string offenders = FindScriptAllocations();
            Assert.IsEmpty(offenders, "scripts do jogo alocando no combate (GC Alloc deve ser 0 B):" + offenders);
        }

        [UnityTest]
        public IEnumerator Stress_AboveVisualCap_KeepsOnly100ModelsAndScalesDamage()
        {
            StressTestRunner runner = CreateRunner(250, 5, 10, 14f, 4f);
            int[] peaks = new int[2];

            yield return RunToEnd(runner, peaks);

            StressReport report = runner.Report;
            SquadManager squad = SquadManager.Instance;

            Assert.AreEqual(250, squad.ActiveCount);
            Assert.AreEqual(SquadRules.VISUAL_CAP, squad.VisibleCount, "no máximo 100 modelos na cena");
            Assert.AreEqual(2.5f, squad.DamageMultiplier, 1e-4f, "o dano compensa os soldados que não aparecem");
            Assert.LessOrEqual(peaks[0], VolleyMath.MAX_ACTIVE + 20);
            Assert.AreEqual(report.poolInstancesStart, report.poolInstancesEnd, "nenhum Instantiate em combate");
        }
    }
}
