using System.Collections;
using TMPro;
using Unity.Profiling;
using UnityEngine;

namespace Vanguard
{
    /// <summary>Resultado de uma rodada do teste de stress.</summary>
    public struct StressReport
    {
        public int frames;
        public float seconds;
        public float averageFrameMs;
        public float maxFrameMs;

        /// <summary>Bytes alocados no heap gerenciado durante a janela de medição (alvo: 0).</summary>
        public long gcBytes;

        /// <summary>Quantos frames da janela alocaram alguma coisa.</summary>
        public int gcFrames;

        /// <summary>Maior alocação de um único frame.</summary>
        public long gcWorstFrameBytes;

        /// <summary>Instâncias de pool ao começar o combate e ao fim da medição (se crescer, houve Instantiate em combate).</summary>
        public int poolInstancesStart;
        public int poolInstancesEnd;

        /// <summary>Pico de objetos de pool ativos ao mesmo tempo (soldados + projéteis + inimigos + ...).</summary>
        public int peakPooledActive;

        public bool gcRecorderAvailable;

        /// <summary>
        /// Média do tempo de CPU da thread principal e da GPU por frame (ms), pelo FrameTimingManager. Servem para separar o gargalo:
        /// se o frame total (averageFrameMs) está acima de 16,6 ms, o maior dos dois é o limitante. Zero se o aparelho não informa.
        /// </summary>
        public float averageCpuMainMs;
        public float averageGpuMs;
        public int frameTimingSamples;
    }

    /// <summary>
    /// Cena de stress (Issue 6.1): monta uma fase sintética pesada (tropa grande, arma rápida, dezenas de inimigos
    /// que não morrem) e mede, depois de um aquecimento, tempo de frame, alocação de memória por frame e
    /// crescimento dos pools. Serve ao teste PlayMode e à checagem em aparelho (texto de estatísticas na tela).
    /// O próprio runner não aloca por frame; o relatório final é montado e registrado só depois da medição.
    /// </summary>
    public sealed class StressTestRunner : MonoBehaviour
    {
        [Header("Cenário")]
        [Tooltip("Tamanho da tropa (o teto visual é 100 soldados; acima disso o dano é multiplicado).")]
        [Min(1)] [SerializeField] private int soldiers = 100;

        [Tooltip("Arma da tropa. A mais rápida (Minigun) enche o ar de projéteis.")]
        [SerializeField] private WeaponDataSO weapon;

        [Tooltip("Grupos de inimigos.")]
        [Min(1)] [SerializeField] private int enemyGroups = 5;

        [Tooltip("Inimigos por grupo (total = grupos × inimigos por grupo).")]
        [Min(1)] [SerializeField] private int enemiesPerGroup = 10;

        [Tooltip("Segundos entre um grupo e o seguinte.")]
        [Min(0.1f)] [SerializeField] private float groupInterval = 1f;

        [Tooltip("Multiplicador de vida: alto o bastante para ninguém morrer durante o teste (os tiros continuam acertando).")]
        [Min(1f)] [SerializeField] private float enemyHealthMultiplier = 100000f;

        [Header("Medição")]
        [Tooltip("Segundos de aquecimento antes de medir: os inimigos precisam entrar no alcance para a medição pegar acertos.")]
        [Min(0f)] [SerializeField] private float warmupSeconds = 14f;

        [Tooltip("Segundos de medição.")]
        [Min(1f)] [SerializeField] private float measureSeconds = 10f;

        [Tooltip("Inicia sozinho no Start (cena de stress). Desmarque para controlar por código (testes).")]
        [SerializeField] private bool autoStart = true;

        [Tooltip("Texto opcional com FPS, tempo de frame e alocação, atualizado a cada 0,5 s.")]
        [SerializeField] private TMP_Text statsLabel;

        private enum Phase { Idle, Warmup, Measuring, Done }

        private Phase phase;
        private float phaseTime;
        private StageConfigSO stage;
        private ProfilerRecorder gcRecorder;
        private StressReport report;
        private float sumFrameMs;

        // FrameTimingManager: vetor pré-alocado (nenhuma alocação por frame).
        private static readonly FrameTiming[] FRAME_TIMINGS = new FrameTiming[1];
        private double sumCpuMainMs;
        private double sumGpuMs;

        // Texto na tela.
        private float labelTimer;
        private int labelFrames;
        private float labelSeconds;
        private long labelGcBytes;

        public bool IsDone => phase == Phase.Done;
        public bool IsMeasuring => phase == Phase.Measuring;
        public StressReport Report => report;
        public int Soldiers => soldiers;
        public int EnemyCount => enemyGroups * enemiesPerGroup;

        /// <summary>Define o cenário por código (testes) antes de <see cref="Begin"/>.</summary>
        public void Configure(int soldierCount, WeaponDataSO weaponToUse, int groups, int perGroup, float warmup, float measure)
        {
            soldiers = Mathf.Max(1, soldierCount);
            weapon = weaponToUse;
            enemyGroups = Mathf.Max(1, groups);
            enemiesPerGroup = Mathf.Max(1, perGroup);
            warmupSeconds = Mathf.Max(0f, warmup);
            measureSeconds = Mathf.Max(1f, measure);
            autoStart = false;
        }

        private IEnumerator Start()
        {
            if (!autoStart) yield break;

            // Espera um frame: o Start do SquadManager, do StageDirector e dos demais precisa rodar antes (registram os pools).
            yield return null;
            Begin();
        }

        private void OnDestroy()
        {
            if (gcRecorder.Valid) gcRecorder.Dispose();
            if (stage != null) Destroy(stage);
        }

        /// <summary>Monta o cenário e começa o aquecimento. Roda uma vez, fora do combate (aloca o StageConfigSO).</summary>
        public void Begin()
        {
            StageDirector director = StageDirector.Instance;
            SquadManager squad = SquadManager.Instance;
            PoolManager pool = PoolManager.Instance;
            if (director == null || squad == null || pool == null)
            {
                Debug.LogError("[Stress] Faltam StageDirector, SquadManager ou PoolManager na cena.");
                return;
            }

            // Mesmo preparo do início de fase (StageFlowController.ResetWorld), com a tropa do cenário.
            director.Stop();
            squad.ResetSquad();
            pool.ReleaseAllActive();

            DragInput drag = DragInput.Instance;
            if (drag != null) drag.ResetPosition();

            SquadShooter shooter = SquadShooter.Instance;
            if (shooter != null)
            {
                shooter.ResetWeapon();
                if (weapon != null) shooter.SetWeapon(weapon);
            }

            squad.SetPresentationVisible(true);
            squad.SetCount(soldiers);

            // Begin pode rodar de novo (testes): libera o que a rodada anterior deixou.
            if (gcRecorder.Valid) gcRecorder.Dispose();
            if (stage != null) Destroy(stage);

            report = default;
            stage = BuildStage();
            director.BeginStage(stage);

            // A partir daqui é combate: qualquer instância criada nos pools depois deste ponto foi um Instantiate em combate.
            report.poolInstancesStart = pool.TotalInstances;

            gcRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            report.gcRecorderAvailable = gcRecorder.Valid;
            sumFrameMs = 0f;
            sumCpuMainMs = 0.0;
            sumGpuMs = 0.0;
            phase = Phase.Warmup;
            phaseTime = 0f;
        }

        /// <summary>
        /// Fase sintética: os inimigos só andam com a rolagem lenta do mundo (1,2 m/s): entram no alcance da arma
        /// (25 m) depois de ~12 s e só chegariam à tropa depois de ~32 s, então ninguém a alcança durante o teste.
        /// Têm vida enorme (não morrem) e vêm em grupos escalonados no tempo, até o total.
        /// </summary>
        private StageConfigSO BuildStage()
        {
            StageConfigSO config = ScriptableObject.CreateInstance<StageConfigSO>();
            config.name = "StressStage";
            config.stageNumber = 1;
            config.duration = 600f;
            config.act2Start = 590f;
            config.act3Start = 595f;
            config.baseScrollSpeed = 1.2f;
            config.act2SpeedMultiplier = 1f;
            config.enemyHealthMultiplier = enemyHealthMultiplier;
            config.enemySpeedMultiplier = 0f;
            config.goldMultiplier = 1f;

            for (int g = 0; g < enemyGroups; g++)
            {
                config.events.Add(new StageEvent
                {
                    time = 0.1f + g * groupInterval,
                    type = StageEventType.Enemy,
                    laneX = 0f,
                    count = enemiesPerGroup,
                    spacing = Mathf.Min(0.9f, 8f / Mathf.Max(1, enemiesPerGroup))
                });
            }

            return config;
        }

        private void Update()
        {
            if (phase == Phase.Idle || phase == Phase.Done) return;

            float dt = Time.unscaledDeltaTime;
            phaseTime += dt;

            PoolManager pool = PoolManager.Instance;

            if (phase == Phase.Warmup)
            {
                if (phaseTime >= warmupSeconds)
                {
                    phase = Phase.Measuring;
                    phaseTime = 0f;
                    report.peakPooledActive = pool != null ? pool.TotalActive : 0;
                }

                return;
            }

            // Medição: o recorder devolve o valor do frame anterior (fechado).
            float frameMs = dt * 1000f;
            report.frames++;
            report.seconds += dt;
            sumFrameMs += frameMs;
            if (frameMs > report.maxFrameMs) report.maxFrameMs = frameMs;

            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, FRAME_TIMINGS) > 0 && FRAME_TIMINGS[0].cpuMainThreadFrameTime > 0.0)
            {
                sumCpuMainMs += FRAME_TIMINGS[0].cpuMainThreadFrameTime;
                sumGpuMs += FRAME_TIMINGS[0].gpuFrameTime;
                report.frameTimingSamples++;
            }

            long gc = gcRecorder.Valid ? gcRecorder.LastValue : 0L;
            if (gc > 0)
            {
                report.gcBytes += gc;
                report.gcFrames++;
                if (gc > report.gcWorstFrameBytes) report.gcWorstFrameBytes = gc;
            }

            if (pool != null)
            {
                int active = pool.TotalActive;
                if (active > report.peakPooledActive) report.peakPooledActive = active;
            }

            UpdateLabel(dt, frameMs, gc);

            if (phaseTime >= measureSeconds) Finish(pool);
        }

        private void UpdateLabel(float dt, float frameMs, long gc)
        {
            labelFrames++;
            labelSeconds += dt;
            labelGcBytes += gc;
            labelTimer += dt;
            if (labelTimer < 0.5f) return;

            if (statsLabel != null)
            {
                int fps = Mathf.RoundToInt(labelFrames / Mathf.Max(0.0001f, labelSeconds));
                int active = PoolManager.Instance != null ? PoolManager.Instance.TotalActive : 0;
                statsLabel.SetText("FPS {0}  GC {1} B\nAtivos {2}", fps, labelGcBytes, active);
            }

            labelTimer = 0f;
            labelFrames = 0;
            labelSeconds = 0f;
            labelGcBytes = 0;
        }

        private void Finish(PoolManager pool)
        {
            report.poolInstancesEnd = pool != null ? pool.TotalInstances : 0;
            report.averageFrameMs = report.frames > 0 ? sumFrameMs / report.frames : 0f;
            report.averageCpuMainMs = report.frameTimingSamples > 0 ? (float)(sumCpuMainMs / report.frameTimingSamples) : 0f;
            report.averageGpuMs = report.frameTimingSamples > 0 ? (float)(sumGpuMs / report.frameTimingSamples) : 0f;
            phase = Phase.Done;

            if (gcRecorder.Valid) gcRecorder.Stop();

            Debug.Log($"[Stress] {soldiers} soldados, {EnemyCount} inimigos: {report.frames} frames em {report.seconds:F1}s, " +
                      $"média {report.averageFrameMs:F2} ms (pior {report.maxFrameMs:F2} ms), GC {report.gcBytes} B em {report.gcFrames} frames " +
                      $"(pior frame {report.gcWorstFrameBytes} B), pico de {report.peakPooledActive} objetos de pool ativos, " +
                      $"instâncias de pool {report.poolInstancesStart} -> {report.poolInstancesEnd}. " +
                      $"CPU da thread principal {report.averageCpuMainMs:F2} ms, GPU {report.averageGpuMs:F2} ms ({report.frameTimingSamples} amostras).");
        }
    }
}
