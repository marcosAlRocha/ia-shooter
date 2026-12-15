using TMPro;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Portão matemático. Ao tocar a tropa aplica +, -, x ou ÷ ao contador.
    /// Portões lado a lado referenciam um ao outro (<see cref="pairedGate"/>) e desativam
    /// seus colisores no mesmo frame. No modo evolutivo cada projétil soma <see cref="stepPerHit"/>
    /// ao valor; ao tornar-se favorável o material muda de vermelho para azul.
    /// </summary>
    public sealed class MathGate : MonoBehaviour, IProjectileTarget
    {
        [Header("Operação")]
        [Tooltip("Operação aplicada ao contador da tropa.")]
        [SerializeField] private GateOperation operation = GateOperation.Add;

        [Tooltip("Operando do portão. Em Add pode ser negativo (portão vermelho).")]
        [SerializeField] private int value = 10;

        [Header("Modo evolutivo")]
        [Tooltip("Se verdadeiro, cada impacto de projétil soma 'stepPerHit' ao valor.")]
        [SerializeField] private bool isEvolvable;

        [Tooltip("Incremento por impacto (pode ser negativo, p.ex. em Subtract).")]
        [SerializeField] private int stepPerHit = 1;

        [Header("Par")]
        [Tooltip("Portão ao lado: ambos desativam os colisores no mesmo frame.")]
        [SerializeField] private MathGate pairedGate;

        [Header("Visual")]
        [Tooltip("Trigger do portão (layer Gates).")]
        [SerializeField] private Collider triggerCollider;

        [Tooltip("Renderer cujo material alterna entre favorável e desfavorável.")]
        [SerializeField] private Renderer visual;

        [Tooltip("Material azul (#00A8FF).")]
        [SerializeField] private Material favorableMaterial;

        [Tooltip("Material vermelho (#FF3B30).")]
        [SerializeField] private Material unfavorableMaterial;

        [Tooltip("Texto do valor (TextMeshPro 3D).")]
        [SerializeField] private TMP_Text label;

        /// <summary>Dano acumulado que equivale a um passo de evolução (um tiro de rifle de uma tropa de 10).</summary>
        public const float DAMAGE_PER_STEP = 10f;

        private int initialValue;
        private float damageBuffer;
        private bool consumed;
        private bool lastFavorable;
        private bool visualInitialized;

        public GateOperation Operation => operation;

        public int Value => value;

        public bool IsEvolvable => isEvolvable;

        public bool IsConsumed => consumed;

        public bool IsFavorable => GateMath.IsFavorable(operation, value);

        public MathGate PairedGate
        {
            get => pairedGate;
            set => pairedGate = value;
        }

        private void Awake()
        {
            PooledLookup<MathGate>.Add(gameObject, this);
            initialValue = value;
            RefreshVisual(true);
        }

        /// <summary>Só portões evolutivos ainda ativos param projéteis; os demais são atravessados.</summary>
        public bool BlocksProjectiles => isEvolvable && !consumed && !IsMaxedOut;

        /// <summary>O portão evolutivo chegou ao limite (|valor inicial|) e deixa de absorver tiros.</summary>
        public bool IsMaxedOut =>
            isEvolvable && (stepPerHit > 0 ? value >= Mathf.Abs(initialValue) : value <= -Mathf.Abs(initialValue));

        void IProjectileTarget.ApplyProjectileDamage(float damage, Vector3 point)
        {
            EvolveByDamage(damage);
        }

        private void OnDestroy()
        {
            PooledLookup<MathGate>.Remove(gameObject);
        }

        private void OnEnable()
        {
            ProjectileTargets.Register(triggerCollider, this);
        }

        private void OnDisable()
        {
            ProjectileTargets.Unregister(triggerCollider);
        }

        private void OnTriggerEnter(Collider other)
        {
            // A matriz de colisão só deixa a layer Squad chegar aqui.
            SquadManager squad = SquadManager.Instance;
            if (squad != null) Activate(squad);
        }

        /// <summary>Aplica o portão à tropa e consome este portão e o par no mesmo frame.</summary>
        public bool Activate(SquadManager squad)
        {
            if (consumed || squad == null) return false;

            Consume();
            if (pairedGate != null) pairedGate.Consume();

            squad.SetCount(GateMath.Apply(operation, value, squad.ActiveCount));
            Feedback.GateTaken(transform.position + new Vector3(0f, 1f, 0f), IsFavorable);
            return true;
        }

        /// <summary>
        /// Evolui o portão pelo dano recebido: cada <see cref="DAMAGE_PER_STEP"/> de dano soma um
        /// <c>stepPerHit</c>. Assim o ritmo depende do poder de fogo, não da quantidade de projéteis.
        /// </summary>
        public bool EvolveByDamage(float damage)
        {
            if (!isEvolvable || consumed || damage <= 0f) return false;

            damageBuffer += damage;
            bool changed = false;
            while (damageBuffer >= DAMAGE_PER_STEP)
            {
                damageBuffer -= DAMAGE_PER_STEP;
                if (!StepOnce())
                {
                    damageBuffer = 0f;
                    break;
                }

                changed = true;
            }

            if (changed) RefreshVisual(false);
            return changed;
        }

        /// <summary>Um impacto de força total (um passo inteiro de evolução). Só vale em portão evolutivo ativo.</summary>
        public bool OnProjectileHit()
        {
            if (!isEvolvable || consumed) return false;
            if (!StepOnce()) return false;

            RefreshVisual(false);
            return true;
        }

        /// <summary>Soma um passo, sem ultrapassar |valor inicial| (o vermelho vira azul, mas não vira um bônus infinito).</summary>
        private bool StepOnce()
        {
            if (IsMaxedOut) return false;

            int limit = Mathf.Abs(initialValue);
            value = stepPerHit > 0 ? Mathf.Min(value + stepPerHit, limit) : Mathf.Max(value + stepPerHit, -limit);
            return true;
        }

        /// <summary>Restaura valor e colisor (para reaproveitar o portão no pool).</summary>
        public void ResetGate()
        {
            value = initialValue;
            damageBuffer = 0f;
            consumed = false;
            if (triggerCollider != null) triggerCollider.enabled = true;
            RefreshVisual(true);
        }

        /// <summary>Configura o portão por código (StageDirector). Chamar antes de ativar.</summary>
        public void Setup(GateOperation newOperation, int newValue, bool evolvable, int step)
        {
            operation = newOperation;
            value = newValue;
            initialValue = newValue;
            isEvolvable = evolvable;
            stepPerHit = step;
            damageBuffer = 0f;
            consumed = false;
            if (triggerCollider != null) triggerCollider.enabled = true;
            RefreshVisual(true);
        }

        private void Consume()
        {
            consumed = true;
            if (triggerCollider != null) triggerCollider.enabled = false;
        }

        private void RefreshVisual(bool force)
        {
            bool favorable = GateMath.IsFavorable(operation, value);

            if (visual != null && (force || !visualInitialized || favorable != lastFavorable))
            {
                Material material = favorable ? favorableMaterial : unfavorableMaterial;
                if (material != null) visual.sharedMaterial = material;
            }

            lastFavorable = favorable;
            visualInitialized = true;

            if (label != null)
            {
                string format = GateMath.GetLabelFormat(operation, value, out int number);
                label.SetText(format, number);
            }
        }
    }
}
