using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Interpreta um <see cref="StageConfigSO"/>: avança o relógio da fase, controla a rolagem do mundo
    /// (+20% a partir do Ato 2) e cria, a partir do pool, os itens de cada evento no instante marcado.
    /// Não contém regra de fase: tudo vem do asset. Zero alocação por frame.
    /// </summary>
    public sealed class StageDirector : MonoBehaviour
    {
        /// <summary>Z em que os itens aparecem, na frente da tropa (que fica em Z = 0).</summary>
        public const float SPAWN_Z = 40f;

        /// <summary>
        /// Pool de inimigos comuns, pré-aquecido para o pior caso das hordes (ver HordeTests: pico de vivos nas fases finais),
        /// de modo que nunca haja Instantiate em combate.
        /// </summary>
        public const int ENEMY_POOL_PREWARM = 160;
        public const int ENEMY_POOL_MAX = 320;

        private const float BOSS_SPAWN_Z = 30f;

        [Header("Fases")]
        [Tooltip("Catálogo ordenado das fases.")]
        [SerializeField] private StageCatalogSO catalog;

        [Tooltip("Índice da fase a iniciar (0 = fase 1). O save passará a definir isso (Epic 5).")]
        [SerializeField] private int startStageIndex;

        [Tooltip("Inicia a fase sozinho no Start. Provisório até existir o menu (Epic 5).")]
        [SerializeField] private bool autoStart = true;

        [Header("Prefabs (todos criados a partir do PoolManager)")]
        [SerializeField] private GameObject gatePrefab;
        [SerializeField] private GameObject enemyPrefab;
        [SerializeField] private GameObject armoredPrefab;
        [SerializeField] private GameObject barrelPrefab;
        [SerializeField] private GameObject concretePrefab;
        [SerializeField] private GameObject cratePrefab;
        [SerializeField] private GameObject bossPrefab;

        [Tooltip("Boss por variante da fase (0 = Brute, 1 = Tank, 2 = Colossus). Vazio = usa o bossPrefab.")]
        [SerializeField] private GameObject[] bossVariantPrefabs;

        [Header("Eventos publicados")]
        [Tooltip("Disparado ao iniciar a fase.")]
        [SerializeField] private GameEventSO stageStarted;

        [Tooltip("Progresso normalizado (0..1) até o boss aparecer, para o HUD.")]
        [SerializeField] private FloatEventSO stageProgress;

        [Tooltip("Número da fase (1 = primeira) ao iniciar, para HUD e menu.")]
        [SerializeField] private IntEventSO stageNumberChanged;

        private PoolManager poolManager;
        private StageConfigSO current;
        private float elapsed;
        private float bossTime;
        private int nextEvent;
        private bool running;
        private bool bossSpawned;

        public static StageDirector Instance { get; private set; }

        public StageConfigSO CurrentStage => current;

        public float Elapsed => elapsed;

        public bool IsRunning => running;

        public bool BossHasSpawned => bossSpawned;

        public int NextEventIndex => nextEvent;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            poolManager = PoolManager.Instance;
            if (poolManager == null)
            {
                Debug.LogError("[StageDirector] PoolManager ausente na cena.");
                enabled = false;
                return;
            }

            RegisterPools();
            if (autoStart && catalog != null) BeginStage(catalog.Get(startStageIndex));
        }

        /// <summary>Injeta dependências antes do Start (testes e montagem por código).</summary>
        public void Configure(GameObject gate, GameObject enemy, GameObject armored, GameObject barrel,
            GameObject concrete, GameObject crate, GameObject boss, GameObject[] bossVariants = null)
        {
            bossVariantPrefabs = bossVariants;
            gatePrefab = gate;
            enemyPrefab = enemy;
            armoredPrefab = armored;
            barrelPrefab = barrel;
            concretePrefab = concrete;
            cratePrefab = crate;
            bossPrefab = boss;
            autoStart = false;
        }

        /// <summary>Inicia uma fase: zera o relógio, define a rolagem do Ato 1 e entra em Playing.</summary>
        public void BeginStage(StageConfigSO stage)
        {
            if (stage == null) return;
            if (poolManager == null) poolManager = PoolManager.Instance;

            current = stage;
            elapsed = 0f;
            nextEvent = 0;
            bossSpawned = false;
            bossTime = Mathf.Max(0.1f, stage.BossTime);
            running = true;
            WorldScroll.Speed = StageTimeline.ScrollSpeedAt(stage, 0f);

            GameManager manager = GameManager.Instance;
            if (manager != null) manager.SetState(GameState.Playing);

            if (stageNumberChanged != null) stageNumberChanged.Raise(stage.stageNumber);
            if (stageStarted != null) stageStarted.Raise();
        }

        /// <summary>Para a fase em andamento e a rolagem do mundo (volta ao menu).</summary>
        public void Stop()
        {
            running = false;
            WorldScroll.Speed = 0f;
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Passo de simulação por frame. Zero alocação.</summary>
        public void Tick(float deltaTime)
        {
            if (!running || current == null) return;

            GameManager manager = GameManager.Instance;
            if (manager != null && manager.State != GameState.Playing && manager.State != GameState.BossFight)
            {
                WorldScroll.Speed = 0f; // vitória ou derrota: o mundo para
                running = false;
                return;
            }

            elapsed += deltaTime;

            if (!bossSpawned) WorldScroll.Speed = StageTimeline.ScrollSpeedAt(current, elapsed);

            while (nextEvent < current.events.Count && current.events[nextEvent].time <= elapsed)
            {
                SpawnEvent(current.events[nextEvent]);
                nextEvent++;
            }

            if (stageProgress != null && !bossSpawned) stageProgress.Raise(Mathf.Clamp01(elapsed / bossTime));
        }

        // ---------------------------------------------------------------- Spawn

        private void RegisterPools()
        {
            Register(gatePrefab, 16, 64);
            // Pré-aquecer o pior caso (cena de stress: 50 inimigos vivos) para nunca haver Instantiate em combate.
            // Hordas (Issue 6.7): o pico de vivos nas fases finais é medido em HordeTests; o pré-aquecimento cobre com folga.
            Register(enemyPrefab, ENEMY_POOL_PREWARM, ENEMY_POOL_MAX);
            Register(armoredPrefab, 16, 32);
            Register(barrelPrefab, 8, 32);
            Register(concretePrefab, 8, 32);
            Register(cratePrefab, 4, 16);
            Register(bossPrefab, 1, 2);
            if (bossVariantPrefabs != null)
            {
                for (int i = 0; i < bossVariantPrefabs.Length; i++) Register(bossVariantPrefabs[i], 1, 2);
            }
        }

        private void Register(GameObject prefab, int prewarm, int max)
        {
            if (prefab != null) poolManager.Register(prefab, prewarm, max);
        }

        private void SpawnEvent(StageEvent e)
        {
            switch (e.type)
            {
                case StageEventType.GatePair: SpawnGatePair(e); break;
                case StageEventType.Enemy: SpawnEnemies(e, enemyPrefab); break;
                case StageEventType.ArmoredEnemy: SpawnEnemies(e, armoredPrefab); break;
                case StageEventType.Barrel: SpawnBarrel(e); break;
                case StageEventType.Concrete: SpawnConcrete(e); break;
                case StageEventType.WeaponCrate: SpawnCrate(e); break;
                case StageEventType.Boss: SpawnBoss(); break;
            }
        }

        private void SpawnGatePair(StageEvent e)
        {
            if (gatePrefab == null) return;

            MathGate left = SpawnGate(StageGenerator.LeftGateX, e.left);
            MathGate right = SpawnGate(StageGenerator.RightGateX, e.right);
            if (left == null || right == null) return;

            left.PairedGate = right;
            right.PairedGate = left;
        }

        private MathGate SpawnGate(float x, GateSpec spec)
        {
            GameObject instance = poolManager.Get(gatePrefab, new Vector3(x, 0f, SPAWN_Z), Quaternion.identity);
            if (!PooledLookup<MathGate>.TryGet(instance, out MathGate gate))
            {
                poolManager.Release(instance);
                return null;
            }

            gate.Setup(spec.operation, spec.value, spec.evolvable, spec.stepPerHit);
            return gate;
        }

        private void SpawnEnemies(StageEvent e, GameObject prefab)
        {
            if (prefab == null) return;

            int count = Mathf.Max(1, e.count);
            for (int i = 0; i < count; i++)
            {
                float x = e.laneX + (i - (count - 1) * 0.5f) * e.spacing;
                Vector3 position = new Vector3(x, 0f, SPAWN_Z);
                GameObject instance = poolManager.Get(prefab, position, Quaternion.identity);

                if (EnemyBase.TryGet(instance, out EnemyBase enemy))
                {
                    enemy.Spawn(position, current.enemyHealthMultiplier, current.enemySpeedMultiplier, current.goldMultiplier);
                }
                else
                {
                    poolManager.Release(instance);
                }
            }
        }

        private void SpawnBarrel(StageEvent e)
        {
            if (barrelPrefab == null) return;

            GameObject instance = poolManager.Get(barrelPrefab, new Vector3(e.laneX, 0f, SPAWN_Z), Quaternion.identity);
            if (PooledLookup<ExplosiveBarrel>.TryGet(instance, out ExplosiveBarrel barrel)) barrel.ResetBarrel();
        }

        private void SpawnConcrete(StageEvent e)
        {
            if (concretePrefab == null) return;

            GameObject instance = poolManager.Get(concretePrefab, new Vector3(e.laneX, 0f, SPAWN_Z), Quaternion.identity);
            if (PooledLookup<CrushObstacle>.TryGet(instance, out CrushObstacle obstacle)) obstacle.ResetObstacle();
        }

        private void SpawnCrate(StageEvent e)
        {
            if (cratePrefab == null) return;

            GameObject instance = poolManager.Get(cratePrefab, new Vector3(e.laneX, 0f, SPAWN_Z), Quaternion.identity);
            if (PooledLookup<WeaponCrate>.TryGet(instance, out WeaponCrate crate))
            {
                crate.ResetCrate();
                if (e.weapon != null) crate.Weapon = e.weapon;
            }
        }

        /// <summary>Prefab do boss da fase atual: a variante escolhida pelo StageConfigSO, ou o prefab padrão.</summary>
        private GameObject BossPrefabForStage()
        {
            int variant = current != null ? current.bossVariant : 0;
            if (bossVariantPrefabs != null && variant >= 0 && variant < bossVariantPrefabs.Length && bossVariantPrefabs[variant] != null)
            {
                return bossVariantPrefabs[variant];
            }

            return bossPrefab;
        }

        private void SpawnBoss()
        {
            GameObject prefab = BossPrefabForStage();
            if (prefab == null || bossSpawned) return;

            // O boss nasce logo acima do que aparece na tela (e fora do alcance dos tiros): nunca é atingido antes de ser visto.
            Vector3 position = new Vector3(0f, 0f, CombatBounds.BossSpawnZ(BOSS_SPAWN_Z));
            GameObject instance = poolManager.Get(prefab, position, Quaternion.identity);
            if (BossController.TryGet(instance, out BossController boss))
            {
                bossSpawned = true;
                WorldScroll.Speed = 0f; // arena do boss: o mundo para
                boss.Spawn(position, current.bossHealthMultiplier, current.goldMultiplier);
            }
            else
            {
                poolManager.Release(instance);
            }
        }
    }
}
