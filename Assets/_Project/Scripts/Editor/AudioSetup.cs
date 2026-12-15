using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Menu Vanguard/Setup/Audio: sintetiza todos os sons por código (<see cref="SoundSynth"/>), grava os WAVs em
    /// Assets/_Project/Audio, configura a importação e instala o AudioManager na MainScene. Idempotente: os WAVs são
    /// determinísticos, então reexecutar não muda nada. Pré-requisito: Core (eventos) e Project (cena).
    /// </summary>
    public static class AudioSetup
    {
        public const string AUDIO_FOLDER = "Assets/_Project/Audio";
        public const string SFX_FOLDER = AUDIO_FOLDER + "/Sfx";
        public const string MUSIC_FOLDER = AUDIO_FOLDER + "/Music";
        public const string MUSIC_PATH = MUSIC_FOLDER + "/Bgm.wav";
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainScene.unity";
        private const string EVENTS = "Assets/_Project/ScriptableObjects/Events/";
        private const string MANAGERS_ROOT = "--- Managers ---";

        /// <summary>Parâmetros de mixagem de cada som.</summary>
        public struct Spec
        {
            public SoundId id;
            public float volume;
            public float minInterval;
            public int maxVoices;
            public bool priority;
        }

        public static readonly Spec[] SPECS =
        {
            new Spec { id = SoundId.ShotRifle,    volume = 0.35f, minInterval = 0.06f, maxVoices = 3 },
            new Spec { id = SoundId.ShotShotgun,  volume = 0.45f, minInterval = 0.08f, maxVoices = 2 },
            new Spec { id = SoundId.ShotMinigun,  volume = 0.25f, minInterval = 0.05f, maxVoices = 3 },
            new Spec { id = SoundId.ShotRocket,   volume = 0.5f,  minInterval = 0.1f,  maxVoices = 2 },
            new Spec { id = SoundId.Hit,          volume = 0.25f, minInterval = 0.05f, maxVoices = 3 },
            new Spec { id = SoundId.Explosion,    volume = 0.7f,  minInterval = 0.12f, maxVoices = 3 },
            new Spec { id = SoundId.EnemyDeath,   volume = 0.4f,  minInterval = 0.07f, maxVoices = 3 },
            new Spec { id = SoundId.BossDeath,    volume = 1f,    minInterval = 0.5f,  maxVoices = 1, priority = true },
            new Spec { id = SoundId.GateGood,     volume = 0.7f,  minInterval = 0.1f,  maxVoices = 2, priority = true },
            new Spec { id = SoundId.GateBad,      volume = 0.7f,  minInterval = 0.1f,  maxVoices = 2, priority = true },
            new Spec { id = SoundId.CrateBreak,   volume = 0.6f,  minInterval = 0.1f,  maxVoices = 2 },
            new Spec { id = SoundId.Gold,         volume = 0.35f, minInterval = 0.08f, maxVoices = 2 },
            new Spec { id = SoundId.SquadHurt,    volume = 0.6f,  minInterval = 0.15f, maxVoices = 2 },
            new Spec { id = SoundId.Victory,      volume = 0.9f,  minInterval = 1f,    maxVoices = 1, priority = true },
            new Spec { id = SoundId.Defeat,       volume = 0.9f,  minInterval = 1f,    maxVoices = 1, priority = true },
            new Spec { id = SoundId.UiClick,      volume = 0.5f,  minInterval = 0.05f, maxVoices = 2, priority = true }
        };

        public static string SfxPath(SoundId id, int variant)
        {
            return $"{SFX_FOLDER}/{id}_{variant}.wav";
        }

        [MenuItem("Vanguard/Audio/Generate Sounds")]
        public static void GenerateSounds()
        {
            EnsureFolders();

            int files = 0;
            foreach (Spec spec in SPECS)
            {
                int variants = SoundSynth.VariantCount(spec.id);
                for (int v = 0; v < variants; v++)
                {
                    files += WriteIfChanged(SfxPath(spec.id, v), SoundSynth.Generate(spec.id, v));
                }
            }

            files += WriteIfChanged(MUSIC_PATH, SoundSynth.GenerateMusic());
            AssetDatabase.Refresh();

            foreach (Spec spec in SPECS)
            {
                for (int v = 0; v < SoundSynth.VariantCount(spec.id); v++) ConfigureImport(SfxPath(spec.id, v), false);
            }

            ConfigureImport(MUSIC_PATH, true);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Vanguard] Sons gerados ({files} arquivos novos ou alterados).");
        }

        [MenuItem("Vanguard/Setup/Audio")]
        public static void Apply()
        {
            GenerateSounds();
            InstallManager();
            AssetDatabase.SaveAssets();
            Debug.Log("[Vanguard] Setup de áudio concluído (16 sons, trilha, AudioManager na cena).");
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(AUDIO_FOLDER)) AssetDatabase.CreateFolder("Assets/_Project", "Audio");
            if (!AssetDatabase.IsValidFolder(SFX_FOLDER)) AssetDatabase.CreateFolder(AUDIO_FOLDER, "Sfx");
            if (!AssetDatabase.IsValidFolder(MUSIC_FOLDER)) AssetDatabase.CreateFolder(AUDIO_FOLDER, "Music");
        }

        private static int WriteIfChanged(string assetPath, float[] samples)
        {
            byte[] wav = WavEncoder.Encode(samples, SoundSynth.SAMPLE_RATE);
            string full = Path.GetFullPath(assetPath);
            if (File.Exists(full) && File.ReadAllBytes(full).Length == wav.Length)
            {
                byte[] current = File.ReadAllBytes(full);
                bool same = true;
                for (int i = 0; i < wav.Length && same; i++) same = current[i] == wav[i];
                if (same) return 0;
            }

            File.WriteAllBytes(full, wav);
            return 1;
        }

        private static void ConfigureImport(string assetPath, bool isMusic)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            AudioImporter importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (importer == null) return;

            importer.forceToMono = true;
            importer.loadInBackground = false;

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.preloadAudioData = true;
            // Efeitos curtos descomprimidos (sem custo de CPU por tiro); a trilha (~7 s) também, para o loop sem emenda.
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.ADPCM;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }

        private static void InstallManager()
        {
            Scene scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);

            GameObject root = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == MANAGERS_ROOT) root = go;
            }

            if (root == null) root = new GameObject(MANAGERS_ROOT);

            AudioManager manager = Object.FindFirstObjectByType<AudioManager>();
            if (manager == null)
            {
                GameObject go = new GameObject("AudioManager");
                go.transform.SetParent(root.transform, false);
                manager = go.AddComponent<AudioManager>();
            }

            SerializedObject so = new SerializedObject(manager);
            SerializedProperty sounds = so.FindProperty("sounds");
            sounds.arraySize = SPECS.Length;
            for (int i = 0; i < SPECS.Length; i++)
            {
                Spec spec = SPECS[i];
                SerializedProperty entry = sounds.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("id").enumValueIndex = (int)spec.id;
                entry.FindPropertyRelative("volume").floatValue = spec.volume;
                entry.FindPropertyRelative("minInterval").floatValue = spec.minInterval;
                entry.FindPropertyRelative("maxVoices").intValue = spec.maxVoices;
                entry.FindPropertyRelative("priority").boolValue = spec.priority;

                SerializedProperty clips = entry.FindPropertyRelative("clips");
                int variants = SoundSynth.VariantCount(spec.id);
                clips.arraySize = variants;
                for (int v = 0; v < variants; v++)
                {
                    clips.GetArrayElementAtIndex(v).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxPath(spec.id, v));
                }
            }

            so.FindProperty("music").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(MUSIC_PATH);
            so.FindProperty("gameOver").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameEventSO>(EVENTS + "GameOver.asset");
            so.FindProperty("victory").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameEventSO>(EVENTS + "Victory.asset");
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
