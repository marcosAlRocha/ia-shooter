using System;
using UnityEngine;

namespace Vanguard
{
    public enum VfxType
    {
        /// <summary>Faísca no ponto onde um tiro acerta.</summary>
        Impact = 0,

        /// <summary>Explosão de barril ou foguete.</summary>
        Explosion = 1,

        /// <summary>Estilhaços de um inimigo que morre.</summary>
        Death = 2,

        /// <summary>Explosão grande ao derrotar o boss.</summary>
        BossDeath = 3,

        /// <summary>Brilho azul ao pegar um portão bom.</summary>
        GateGood = 4,

        /// <summary>Brilho vermelho ao pegar um portão ruim.</summary>
        GateBad = 5,

        /// <summary>Lascas ao quebrar um caixote de arma.</summary>
        CrateBreak = 6
    }

    /// <summary>
    /// Toca efeitos de partículas e números flutuantes a partir de pools. Cada tipo tem um intervalo mínimo
    /// entre disparos e há um teto de efeitos ativos, para que 60 projéteis acertando no mesmo frame não
    /// virem 60 sistemas de partículas. Nunca chama Instantiate/Destroy em combate.
    /// </summary>
    public sealed class VfxManager : MonoBehaviour
    {
        [Serializable]
        public struct Entry
        {
            [Tooltip("Tipo de efeito.")]
            public VfxType type;

            [Tooltip("Prefab com ParticleSystem + PooledEffect.")]
            public GameObject prefab;

            [Tooltip("Instâncias criadas antes do combate.")]
            [Min(1)] public int prewarm;

            [Tooltip("Intervalo mínimo entre dois disparos deste tipo (s). Evita enxurrada de partículas.")]
            [Min(0f)] public float minInterval;
        }

        private const int TYPE_COUNT = 7;

        [Header("Partículas")]
        [Tooltip("Um prefab por tipo de efeito.")]
        [SerializeField] private Entry[] effects = new Entry[0];

        [Tooltip("Teto de efeitos de partículas tocando ao mesmo tempo.")]
        [Min(1)] [SerializeField] private int maxActiveEffects = 40;

        [Header("Números flutuantes")]
        [Tooltip("Prefab do número flutuante (TextMeshPro 3D + FloatingText).")]
        [SerializeField] private GameObject floatingTextPrefab;

        [Tooltip("Teto de números na tela ao mesmo tempo.")]
        [Min(1)] [SerializeField] private int maxActiveTexts = 24;

        private readonly GameObject[] prefabs = new GameObject[TYPE_COUNT];
        private readonly float[] intervals = new float[TYPE_COUNT];
        private readonly float[] lastPlay = new float[TYPE_COUNT];
        private PoolManager poolManager;
        private int activeEffects;
        private int activeTexts;

        public static VfxManager Instance { get; private set; }

        public int ActiveEffects => activeEffects;

        public int ActiveTexts => activeTexts;

        private void Awake()
        {
            Instance = this;
            for (int i = 0; i < TYPE_COUNT; i++) lastPlay[i] = -100f;
        }

        private void Start()
        {
            poolManager = PoolManager.Instance;
            if (poolManager == null)
            {
                Debug.LogError("[VfxManager] PoolManager ausente na cena.");
                enabled = false;
                return;
            }

            for (int i = 0; i < effects.Length; i++)
            {
                Entry entry = effects[i];
                if (entry.prefab == null) continue;

                int index = (int)entry.type;
                prefabs[index] = entry.prefab;
                intervals[index] = entry.minInterval;
                poolManager.Register(entry.prefab, entry.prewarm, Mathf.Max(entry.prewarm * 2, 8));
            }

            if (floatingTextPrefab != null) poolManager.Register(floatingTextPrefab, maxActiveTexts, maxActiveTexts * 2);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Injeta os prefabs por código (testes e montagem sem Inspector). Chamar antes do Start.</summary>
        public void Configure(Entry[] entries, GameObject textPrefab, int effectCap = 40, int textCap = 24)
        {
            effects = entries;
            floatingTextPrefab = textPrefab;
            maxActiveEffects = effectCap;
            maxActiveTexts = textCap;
        }

        /// <summary>Toca um efeito. Retorna false se desligado nas opções, sem prefab, em intervalo ou no teto.</summary>
        public bool Play(VfxType type, Vector3 position, float scale = 1f)
        {
            if (!FeedbackSettings.Vfx || poolManager == null) return false;

            int index = (int)type;
            GameObject prefab = prefabs[index];
            if (prefab == null) return false;

            float now = Time.time;
            if (now - lastPlay[index] < intervals[index]) return false;
            if (activeEffects >= maxActiveEffects) return false;

            GameObject instance = poolManager.Get(prefab, position, Quaternion.identity);
            if (!PooledEffect.TryGet(instance, out PooledEffect effect))
            {
                poolManager.Release(instance);
                return false;
            }

            lastPlay[index] = now;
            activeEffects++;
            effect.Play(position, scale);
            return true;
        }

        /// <summary>Mostra um número flutuante (formato TMP: "{0}", "+{0}", "-{0}"). Retorna false se desligado ou no teto.</summary>
        public bool ShowNumber(Vector3 position, int value, string format, Color color, float scale = 1f)
        {
            if (!FeedbackSettings.DamageNumbers || poolManager == null || floatingTextPrefab == null) return false;
            if (activeTexts >= maxActiveTexts) return false;

            GameObject instance = poolManager.Get(floatingTextPrefab, position, Quaternion.identity);
            if (!FloatingText.TryGet(instance, out FloatingText text))
            {
                poolManager.Release(instance);
                return false;
            }

            activeTexts++;
            text.Show(value, format, color, position, scale);
            return true;
        }

        /// <summary>Chamado pelo efeito quando termina: devolve ao pool e libera o espaço no teto.</summary>
        public void Release(PooledEffect effect)
        {
            if (poolManager != null) poolManager.Release(effect.gameObject);
            else effect.gameObject.SetActive(false);

            NotifyEffectEnded();
        }

        public void NotifyEffectEnded()
        {
            if (activeEffects > 0) activeEffects--;
        }

        /// <summary>Chamado pelo número flutuante ao terminar.</summary>
        public void NotifyTextEnded()
        {
            if (activeTexts > 0) activeTexts--;
        }
    }
}
