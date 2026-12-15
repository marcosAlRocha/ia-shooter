using System;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Áudio do jogo: um pool fixo de <see cref="AudioSource"/> (criado uma vez, nunca em combate), pitch aleatório de
    /// 0,95 a 1,05, intervalo mínimo e limite de vozes por som (dezenas de tiros por segundo não viram dezenas de vozes) e a
    /// trilha em loop. Vitória e derrota chegam por Event Channels; o gameplay usa a fachada <see cref="Sfx"/>.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        [Serializable]
        public sealed class SoundEntry
        {
            public SoundId id;

            [Tooltip("Variações do som; uma é sorteada a cada disparo.")]
            public AudioClip[] clips;

            [Range(0f, 1f)] public float volume = 1f;

            [Tooltip("Intervalo mínimo entre dois disparos deste som, em segundos.")]
            [Min(0f)] public float minInterval;

            [Tooltip("Vozes simultâneas deste som.")]
            [Min(1)] public int maxVoices = 4;

            [Tooltip("Som importante (vitória, derrota, boss): se o pool estiver cheio, toma o lugar da voz mais antiga.")]
            public bool priority;
        }

        [Header("Sons")]
        [SerializeField] private SoundEntry[] sounds;

        [Header("Pool")]
        [Tooltip("AudioSources do pool (vozes simultâneas no total).")]
        [SerializeField, Min(2)] private int voices = 16;

        [Header("Trilha")]
        [SerializeField] private AudioClip music;

        [Range(0f, 1f)]
        [SerializeField] private float musicVolume = 0.3f;

        [Header("Eventos escutados")]
        [Tooltip("Derrota: som de derrota.")]
        [SerializeField] private GameEventSO gameOver;

        [Tooltip("Vitória: som de vitória.")]
        [SerializeField] private GameEventSO victory;

        private AudioSource[] sources;
        private SoundId[] sourceSound;
        private float[] sourceStart;
        private SoundEntry[] byId;
        private float[] nextAllowed;
        private AudioSource musicSource;

        public static AudioManager Instance { get; private set; }

        /// <summary>Sons iniciados desde o começo (testes).</summary>
        public int PlayedCount { get; private set; }

        /// <summary>Pitch do último som tocado (testes).</summary>
        public float LastPitch { get; private set; }

        public int VoiceCount => sources == null ? 0 : sources.Length;

        public bool MusicPlaying => musicSource != null && musicSource.isPlaying;

        public float MusicVolume => musicVolume;

        /// <summary>Configura o gerenciador por código (testes). Chamar antes de ativar o objeto.</summary>
        public void Configure(SoundEntry[] entries, int voiceCount, AudioClip musicClip)
        {
            sounds = entries;
            voices = Mathf.Max(2, voiceCount);
            music = musicClip;
        }

        private void Awake()
        {
            Instance = this;

            byId = new SoundEntry[SoundIds.COUNT];
            nextAllowed = new float[SoundIds.COUNT];
            if (sounds != null)
            {
                for (int i = 0; i < sounds.Length; i++)
                {
                    if (sounds[i] != null) byId[(int)sounds[i].id] = sounds[i];
                }
            }

            sources = new AudioSource[voices];
            sourceSound = new SoundId[voices];
            sourceStart = new float[voices];
            for (int i = 0; i < voices; i++)
            {
                GameObject child = new GameObject("Voice" + i);
                child.transform.SetParent(transform, false);
                sources[i] = CreateSource(child, false);
            }

            GameObject musicObject = new GameObject("Music");
            musicObject.transform.SetParent(transform, false);
            musicSource = CreateSource(musicObject, true);
            musicSource.clip = music;
            musicSource.volume = musicVolume;
        }

        private static AudioSource CreateSource(GameObject host, bool loop)
        {
            AudioSource source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f; // som 2D: o jogo é de câmera fixa
            source.dopplerLevel = 0f;
            return source;
        }

        private void Start()
        {
            RefreshSettings();
        }

        private void OnEnable()
        {
            if (gameOver != null) gameOver.RegisterListener(OnGameOver);
            if (victory != null) victory.RegisterListener(OnVictory);
        }

        private void OnDisable()
        {
            if (gameOver != null) gameOver.UnregisterListener(OnGameOver);
            if (victory != null) victory.UnregisterListener(OnVictory);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnGameOver()
        {
            Play(SoundId.Defeat);
        }

        private void OnVictory()
        {
            Play(SoundId.Victory);
        }

        /// <summary>Aplica as opções de áudio: liga ou desliga a trilha e silencia os efeitos em andamento.</summary>
        public void RefreshSettings()
        {
            if (musicSource == null) return;

            musicSource.volume = musicVolume;
            if (SoundSettings.Music && musicSource.clip != null)
            {
                if (!musicSource.isPlaying) musicSource.Play();
            }
            else if (musicSource.isPlaying)
            {
                musicSource.Stop();
            }

            if (!SoundSettings.Sfx) StopAllVoices();
        }

        public void StopAllVoices()
        {
            for (int i = 0; i < sources.Length; i++) sources[i].Stop();
        }

        /// <summary>Quantas vozes deste som estão tocando agora.</summary>
        public int ActiveVoices(SoundId id)
        {
            int count = 0;
            for (int i = 0; i < sources.Length; i++)
            {
                if (sources[i].isPlaying && sourceSound[i] == id) count++;
            }

            return count;
        }

        /// <summary>Toca um efeito. Retorna false se a opção, o intervalo mínimo, o limite de vozes ou o pool cheio barraram.</summary>
        public bool Play(SoundId id, float volume = 1f, float pitchOffset = 0f)
        {
            if (!SoundSettings.Sfx) return false;

            SoundEntry entry = byId[(int)id];
            if (entry == null || entry.clips == null || entry.clips.Length == 0) return false;

            float now = Time.unscaledTime;
            if (now < nextAllowed[(int)id]) return false;

            int sameSound = 0;
            int free = -1;
            int oldest = 0;
            for (int i = 0; i < sources.Length; i++)
            {
                if (!sources[i].isPlaying)
                {
                    if (free < 0) free = i;
                    continue;
                }

                if (sourceSound[i] == id) sameSound++;
                if (sourceStart[i] < sourceStart[oldest] || !sources[oldest].isPlaying) oldest = i;
            }

            if (sameSound >= entry.maxVoices) return false;

            if (free < 0)
            {
                if (!entry.priority) return false;
                free = oldest; // vitória, derrota e boss nunca ficam sem voz
            }

            AudioClip clip = entry.clips[entry.clips.Length == 1 ? 0 : UnityEngine.Random.Range(0, entry.clips.Length)];
            AudioSource source = sources[free];
            source.Stop();
            source.clip = clip;
            LastPitch = SoundRules.Pitch(UnityEngine.Random.value, pitchOffset);
            source.pitch = LastPitch;
            source.volume = Mathf.Clamp01(entry.volume * volume);
            source.Play();

            sourceSound[free] = id;
            sourceStart[free] = now;
            nextAllowed[(int)id] = now + entry.minInterval;
            PlayedCount++;
            return true;
        }
    }
}
