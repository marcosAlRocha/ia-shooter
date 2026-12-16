using TMPro;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Tropa. Mantém o contador matemático (até 9999) e no máximo 100 soldados visíveis,
    /// dispostos em Espiral de Fermat com Lerp. Soldados não têm Rigidbody, Collider nem Animator:
    /// só o objeto pai tem BoxCollider (trigger) + Rigidbody (kinematic) para portões e inimigos.
    /// </summary>
    public sealed class SquadManager : MonoBehaviour
    {
        private const float MUZZLE_HEIGHT = 0.3f;
        private const float MUZZLE_FORWARD = 0.25f;

        [Header("Referências")]
        [Tooltip("Prefab do soldado (sem Rigidbody/Collider/Animator).")]
        [SerializeField] private GameObject soldierPrefab;

        [Tooltip("Trigger do esquadrão, redimensionado conforme a formação.")]
        [SerializeField] private BoxCollider triggerCollider;

        [Tooltip("Contador flutuante com o total real de soldados (TextMeshPro 3D).")]
        [SerializeField] private TMP_Text counterLabel;

        [Tooltip("Objetos (rótulos) escondidos junto com os soldados quando a tropa não deve aparecer (menu).")]
        [SerializeField] private GameObject[] hiddenWithSquad;

        [Header("Eventos publicados")]
        [Tooltip("Disparado quando o contador muda, com o novo total.")]
        [SerializeField] private IntEventSO squadCountChanged;

        [Tooltip("Disparado quando a tropa sofre dano, com a quantidade de soldados perdidos.")]
        [SerializeField] private IntEventSO squadDamaged;

        [Tooltip("Disparado quando o contador cai de >0 para 0 (GameManager vai para GameOver).")]
        [SerializeField] private GameEventSO squadEliminated;

        [Header("Formação")]
        [Tooltip("Quantidade inicial de soldados.")]
        [SerializeField] private int startCount = 10;

        private int startBonus;

        [Tooltip("Distância base da Espiral de Fermat (m).")]
        [SerializeField] private float spacing = 0.28f;

        [Tooltip("Velocidade com que o soldado converge à sua posição (1/s).")]
        [SerializeField] private float formationSpeed = 12f;

        [Header("Animação procedural")]
        [Tooltip("Amplitude do balanço vertical (m).")]
        [SerializeField] private float bobAmplitude = 0.06f;

        [Tooltip("Frequência do balanço (rad/s).")]
        [SerializeField] private float bobFrequency = 9f;

        [Tooltip("Recuo máximo ao atirar (m).")]
        [SerializeField] private float recoilDistance = 0.18f;

        [Tooltip("Velocidade de recuperação do recuo (1/s).")]
        [SerializeField] private float recoilRecovery = 10f;

        private readonly GameObject[] soldierObjects = new GameObject[SquadRules.VISUAL_CAP];
        private readonly Transform[] soldierTransforms = new Transform[SquadRules.VISUAL_CAP];
        private readonly float[] phases = new float[SquadRules.VISUAL_CAP];
        private readonly Vector3[] offsets = new Vector3[SquadRules.VISUAL_CAP];

        private Transform cachedTransform;
        private PoolManager poolManager;
        private DragInput dragInput;
        private bool initialized;
        private bool presentationVisible = true;
        private int activeCount;
        private int visibleCount;
        private float animTime;
        private float recoil;

        public static SquadManager Instance { get; private set; }

        public int ActiveCount => activeCount;

        /// <summary>A tropa (soldados e rótulos) está sendo exibida? É falso no menu.</summary>
        public bool PresentationVisible => presentationVisible;

        /// <summary>Soldados extras no início de cada fase (melhoria permanente 'Tropa Inicial').</summary>
        public int StartBonus
        {
            get => startBonus;
            set => startBonus = Mathf.Max(0, value);
        }

        /// <summary>Tamanho inicial da tropa a cada fase (base + melhoria permanente).</summary>
        public int StartCount => startCount + startBonus;

        public int VisibleCount => visibleCount;

        /// <summary>Raio de contato da formação (espiral dos soldados visíveis + corpo do soldado).</summary>
        public float ContactRadius => SquadContact.ContactRadius(visibleCount, spacing);

        /// <summary>
        /// Verdadeiro se o alvo toca o círculo da formação (plano XZ). O trigger quadrado só detecta a aproximação;
        /// o dano de inimigos, concreto, barril e boss exige este teste (Issue 6.16).
        /// </summary>
        public bool Touches(Bounds target)
        {
            return SquadContact.Touches(cachedTransform.position, ContactRadius, target);
        }

        /// <summary>Multiplicador de dano dos disparos (1 até 100 soldados; acima, activeCount/100).</summary>
        public float DamageMultiplier => SquadRules.DamageMultiplier(activeCount);

        private void Awake()
        {
            Instance = this;
            cachedTransform = transform;
            FermatSpiral.Fill(offsets, SquadRules.VISUAL_CAP, spacing);

            // O dano por contato usa OnTriggerStay nos alvos: um corpo kinematic parado dormiria e o Unity deixaria
            // de enviar o Stay. Sem sono, a tropa parada continua sendo tocada (Issue 6.16).
            if (TryGetComponent(out Rigidbody body)) body.sleepThreshold = 0f;

            // Fases fixas e determinísticas: evita soldados sincronizados sem usar Random por frame.
            for (int i = 0; i < phases.Length; i++) phases[i] = i * 0.73f;
        }

        private void Start()
        {
            poolManager = PoolManager.Instance;
            if (poolManager == null)
            {
                Debug.LogError("[SquadManager] PoolManager ausente na cena.");
                enabled = false;
                return;
            }

            poolManager.Register(soldierPrefab, SquadRules.VISUAL_CAP, SquadRules.VISUAL_CAP);
            if (!presentationVisible) SetPresentationVisible(false); // rótulos também

            if (dragInput == null) dragInput = DragInput.Instance;
            if (dragInput != null) SnapToInput();

            SetCount(StartCount);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Injeta dependências antes do Start (testes e montagem por código).</summary>
        public void Configure(GameObject soldierPrefabToUse, DragInput input, int initialCount)
        {
            soldierPrefab = soldierPrefabToUse;
            dragInput = input;
            startCount = initialCount;
        }

        public void Add(int amount)
        {
            SetCount(activeCount + amount);
        }

        /// <summary>Define o contador (limitado a 0..9999) e ajusta os soldados visíveis.</summary>
        public void SetCount(int count)
        {
            int clamped = SquadRules.ClampCount(count);
            if (initialized && clamped == activeCount) return;

            int previous = activeCount;
            initialized = true;
            activeCount = clamped;
            SyncVisibleSoldiers(SquadRules.VisualCount(activeCount));

            if (counterLabel != null) counterLabel.SetText("{0}", activeCount);
            if (squadCountChanged != null) squadCountChanged.Raise(activeCount);

            // activeCount == 0 -> GameOver (CLAUDE.md §6). Só dispara na transição, não no estado inicial.
            if (previous > 0 && activeCount == 0 && squadEliminated != null) squadEliminated.Raise();
        }

        /// <summary>
        /// Esvazia a tropa em silêncio (reinício de fase): devolve os soldados ao pool sem disparar
        /// SquadEliminated. Depois chame <see cref="SetCount"/> com o tamanho inicial.
        /// </summary>
        public void ResetSquad()
        {
            SyncVisibleSoldiers(0);
            activeCount = 0;
            initialized = false;
            recoil = 0f;
        }

        /// <summary>Remove até <paramref name="soldiers"/> soldados e publica o dano efetivo.</summary>
        public int TakeDamage(int soldiers)
        {
            int loss = SquadDamageRules.ContactLoss(activeCount, soldiers);
            return ApplyLoss(loss);
        }

        /// <summary>Esmaga uma fração da tropa (obstáculo de concreto).</summary>
        public int Crush(float fraction)
        {
            int loss = SquadDamageRules.CrushLoss(activeCount, fraction);
            return ApplyLoss(loss);
        }

        private int ApplyLoss(int loss)
        {
            if (loss <= 0) return 0;

            SetCount(activeCount - loss);
            if (squadDamaged != null) squadDamaged.Raise(loss);
            return loss;
        }

        /// <summary>
        /// Posição de mundo de onde sai o tiro número <paramref name="index"/>: os soldados visíveis
        /// atiram em rodízio. Sem soldados visíveis, devolve o centro da tropa. Zero alocação.
        /// </summary>
        public Vector3 GetMuzzlePosition(int index)
        {
            if (visibleCount <= 0) return cachedTransform.position;

            Vector3 position = soldierTransforms[index % visibleCount].position;
            position.y += MUZZLE_HEIGHT;
            position.z += MUZZLE_FORWARD;
            return position;
        }

        /// <summary>
        /// Mostra ou esconde a tropa (soldados, contador e nome da arma) sem mexer nos números: no menu ela não
        /// aparece. Soldados criados enquanto escondida já nascem escondidos.
        /// </summary>
        public void SetPresentationVisible(bool visible)
        {
            presentationVisible = visible;

            for (int i = 0; i < visibleCount; i++)
            {
                if (soldierObjects[i] != null) soldierObjects[i].SetActive(visible);
            }

            if (hiddenWithSquad == null) return;
            for (int i = 0; i < hiddenWithSquad.Length; i++)
            {
                if (hiddenWithSquad[i] != null) hiddenWithSquad[i].SetActive(visible);
            }
        }

        /// <summary>Dispara o recuo procedural (chamado ao atirar).</summary>
        public void TriggerRecoil()
        {
            recoil = 1f;
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Passo de simulação por frame. Zero alocação.</summary>
        public void Tick(float deltaTime)
        {
            if (dragInput != null)
            {
                Vector3 position = cachedTransform.position;
                position.x = dragInput.TargetX;
                cachedTransform.position = position;
            }

            animTime += deltaTime;
            recoil = Mathf.MoveTowards(recoil, 0f, recoilRecovery * deltaTime);

            float blend = 1f - Mathf.Exp(-formationSpeed * deltaTime);
            float recoilOffset = recoil * recoilDistance;

            for (int i = 0; i < visibleCount; i++)
            {
                Transform soldier = soldierTransforms[i];
                Vector3 current = soldier.localPosition;
                Vector3 target = offsets[i];
                target.z -= recoilOffset;

                Vector3 next = Vector3.Lerp(current, target, blend);
                next.y = Mathf.Sin(animTime * bobFrequency + phases[i]) * bobAmplitude;
                soldier.localPosition = next;
            }
        }

        private void SnapToInput()
        {
            Vector3 position = cachedTransform.position;
            position.x = dragInput.TargetX;
            cachedTransform.position = position;
        }

        private void SyncVisibleSoldiers(int targetVisible)
        {
            while (visibleCount < targetVisible)
            {
                GameObject soldier = poolManager.Get(soldierPrefab, cachedTransform.position, Quaternion.identity);
                Transform t = soldier.transform;
                t.SetParent(cachedTransform, false);
                t.localPosition = Vector3.zero; // nasce no centro e se espalha pelo Lerp
                t.localRotation = Quaternion.identity;
                soldierObjects[visibleCount] = soldier;
                soldierTransforms[visibleCount] = t;
                if (!presentationVisible) soldier.SetActive(false);
                visibleCount++;
            }

            while (visibleCount > targetVisible)
            {
                visibleCount--;
                poolManager.Release(soldierObjects[visibleCount]);
                soldierObjects[visibleCount] = null;
                soldierTransforms[visibleCount] = null;
            }

            ResizeTrigger();
        }

        private void ResizeTrigger()
        {
            if (triggerCollider == null) return;

            float radius = SquadContact.TriggerHalfSize(visibleCount, spacing);
            triggerCollider.center = new Vector3(0f, 0.5f, 0f);
            triggerCollider.size = new Vector3(radius * 2f, 1f, radius * 2f);
        }
    }
}
