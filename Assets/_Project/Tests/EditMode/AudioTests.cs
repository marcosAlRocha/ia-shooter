using System;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Vanguard.EditorTools;

namespace Vanguard.Tests
{
    public class AudioTests
    {
        private static SoundId[] AllIds => (SoundId[])Enum.GetValues(typeof(SoundId));

        // ---------------------------------------------------------------- Síntese

        [Test]
        public void SoundIds_CountMatchesTheEnum()
        {
            Assert.AreEqual(SoundIds.COUNT, AllIds.Length);
        }

        [Test]
        public void EverySound_IsAudibleBoundedFiniteAndShort()
        {
            foreach (SoundId id in AllIds)
            {
                for (int v = 0; v < SoundSynth.VariantCount(id); v++)
                {
                    float[] samples = SoundSynth.Generate(id, v);
                    string name = $"{id}[{v}]";

                    float peak = 0f;
                    double energy = 0;
                    foreach (float s in samples)
                    {
                        Assert.IsFalse(float.IsNaN(s) || float.IsInfinity(s), name + " tem NaN/infinito");
                        peak = Mathf.Max(peak, Mathf.Abs(s));
                        energy += s * s;
                    }

                    Assert.LessOrEqual(peak, 1f, name + " estoura (clipping)");
                    Assert.Greater(peak, 0.3f, name + " ficou baixo demais");
                    Assert.Greater(Math.Sqrt(energy / samples.Length), 0.02, name + " é praticamente silêncio");
                    Assert.LessOrEqual(samples.Length / (float)SoundSynth.SAMPLE_RATE, 2f, name + " é longo demais para um efeito");
                    Assert.Less(Mathf.Abs(samples[0]), 0.02f, name + " começa com estalo");
                    Assert.Less(Mathf.Abs(samples[samples.Length - 1]), 0.02f, name + " termina com estalo");
                }
            }
        }

        [Test]
        public void Shots_AreShortEnoughForRapidFire()
        {
            Assert.LessOrEqual(SoundSynth.Generate(SoundId.ShotMinigun, 0).Length / (float)SoundSynth.SAMPLE_RATE, 0.1f);
            Assert.LessOrEqual(SoundSynth.Generate(SoundId.ShotRifle, 0).Length / (float)SoundSynth.SAMPLE_RATE, 0.25f);
            Assert.LessOrEqual(SoundSynth.Generate(SoundId.Hit, 0).Length / (float)SoundSynth.SAMPLE_RATE, 0.1f);
        }

        [Test]
        public void Synthesis_IsDeterministic()
        {
            foreach (SoundId id in AllIds)
            {
                CollectionAssert.AreEqual(SoundSynth.Generate(id, 0), SoundSynth.Generate(id, 0), id.ToString());
            }
        }

        [Test]
        public void Variants_AreDifferent()
        {
            foreach (SoundId id in AllIds)
            {
                for (int v = 1; v < SoundSynth.VariantCount(id); v++)
                {
                    CollectionAssert.AreNotEqual(SoundSynth.Generate(id, 0), SoundSynth.Generate(id, v), $"{id} variação {v}");
                }
            }
        }

        [Test]
        public void VictoryAndDefeat_AreLongerThanActionSounds()
        {
            Assert.Greater(SoundSynth.Generate(SoundId.Victory, 0).Length, SoundSynth.Generate(SoundId.Gold, 0).Length * 3);
            Assert.Greater(SoundSynth.Generate(SoundId.BossDeath, 0).Length, SoundSynth.Generate(SoundId.Explosion, 0).Length);
        }

        // ---------------------------------------------------------------- Trilha

        [Test]
        public void Music_Is136Bpm_And16BeatsLong()
        {
            Assert.GreaterOrEqual(SoundSynth.MUSIC_BPM, 130f);
            Assert.LessOrEqual(SoundSynth.MUSIC_BPM, 140f);

            float[] music = SoundSynth.GenerateMusic();
            float seconds = music.Length / (float)SoundSynth.SAMPLE_RATE;

            Assert.AreEqual(SoundSynth.MusicLength, music.Length);
            Assert.AreEqual(SoundSynth.MUSIC_BEATS * 60f / SoundSynth.MUSIC_BPM, seconds, 0.001f, "16 tempos exatos no andamento");
        }

        [Test]
        public void Music_LoopsWithoutASeam_AndStaysBelowTheEffects()
        {
            float[] music = SoundSynth.GenerateMusic();

            float peak = 0f;
            float maxStep = 0f;
            for (int i = 0; i < music.Length; i++)
            {
                Assert.IsFalse(float.IsNaN(music[i]), "NaN na trilha");
                peak = Mathf.Max(peak, Mathf.Abs(music[i]));
                if (i > 0) maxStep = Mathf.Max(maxStep, Mathf.Abs(music[i] - music[i - 1]));
            }

            float seam = Mathf.Abs(music[0] - music[music.Length - 1]);
            Assert.LessOrEqual(peak, 0.71f, "a trilha não pode competir com os efeitos");
            Assert.Greater(peak, 0.3f);
            Assert.LessOrEqual(seam, Mathf.Max(maxStep, 0.02f) * 1.5f, "salto no ponto de emenda do loop (estalo)");
            Assert.Greater(Mathf.Abs(music[0]), -1f); // sanidade
        }

        [Test]
        public void Music_HasABeatInEveryQuarterNote()
        {
            float[] music = SoundSynth.GenerateMusic();
            int beat = music.Length / SoundSynth.MUSIC_BEATS;
            for (int b = 0; b < SoundSynth.MUSIC_BEATS; b++)
            {
                double energy = 0;
                for (int i = 0; i < beat / 4; i++)
                {
                    float s = music[b * beat + i];
                    energy += s * s;
                }

                Assert.Greater(energy / (beat / 4), 0.005, $"o tempo {b} está sem ataque (bumbo)");
            }
        }

        // ---------------------------------------------------------------- WAV

        [Test]
        public void Wav_HasAValidHeader_AndRoundTrips()
        {
            float[] samples = { 0f, 0.5f, -0.5f, 1f, -1f, 0.25f };
            byte[] wav = WavEncoder.Encode(samples, 22050);

            Assert.AreEqual(WavEncoder.HEADER_SIZE + samples.Length * 2, wav.Length);
            Assert.AreEqual("RIFF", System.Text.Encoding.ASCII.GetString(wav, 0, 4));
            Assert.AreEqual("WAVE", System.Text.Encoding.ASCII.GetString(wav, 8, 4));
            Assert.AreEqual("data", System.Text.Encoding.ASCII.GetString(wav, 36, 4));

            float[] back = WavEncoder.Decode(wav, out int rate);
            Assert.AreEqual(22050, rate);
            Assert.AreEqual(samples.Length, back.Length);
            for (int i = 0; i < samples.Length; i++) Assert.AreEqual(samples[i], back[i], 1f / 16000f);
        }

        [Test]
        public void Wav_ClampsOutOfRangeSamples()
        {
            float[] back = WavEncoder.Decode(WavEncoder.Encode(new[] { 3f, -3f }, 22050), out _);

            Assert.AreEqual(1f, back[0], 0.0001f);
            Assert.AreEqual(-1f, back[1], 0.0001f);
        }

        // ---------------------------------------------------------------- Regras

        [Test]
        public void Pitch_StaysInsideTheBacklogRange()
        {
            Assert.AreEqual(0.95f, SoundRules.PITCH_MIN);
            Assert.AreEqual(1.05f, SoundRules.PITCH_MAX);
            for (float u = -0.5f; u <= 1.5f; u += 0.05f)
            {
                float p = SoundRules.PitchFromUnit(u);
                Assert.GreaterOrEqual(p, 0.95f);
                Assert.LessOrEqual(p, 1.05f);
            }

            Assert.AreEqual(1f, SoundRules.PitchFromUnit(0.5f), 0.0001f);
            Assert.AreEqual(0.5f, SoundRules.Pitch(0f, -5f), "o deslocamento tem piso");
        }

        private static WeaponDataSO Weapon(Action<WeaponDataSO> setup)
        {
            WeaponDataSO weapon = ScriptableObject.CreateInstance<WeaponDataSO>();
            setup(weapon);
            return weapon;
        }

        [Test]
        public void ShotSound_FollowsTheWeaponKind()
        {
            Assert.AreEqual(SoundId.ShotRifle, SoundRules.ShotFor(null));
            Assert.AreEqual(SoundId.ShotRifle, SoundRules.ShotFor(Weapon(w => { })));
            Assert.AreEqual(SoundId.ShotShotgun, SoundRules.ShotFor(Weapon(w => { w.projectileCount = 5; w.spreadAngle = 15f; })));
            Assert.AreEqual(SoundId.ShotMinigun, SoundRules.ShotFor(Weapon(w => { w.spreadMode = SpreadMode.Random; w.spreadAngle = 3f; })));
            Assert.AreEqual(SoundId.ShotRocket, SoundRules.ShotFor(Weapon(w => { w.splashRadius = 3f; w.projectileCount = 5; })));
        }

        [Test]
        public void TheFourRealPresets_MapToTheirOwnShot()
        {
            string[] names = { "Rifle", "Shotgun", "Minigun", "RocketLauncher" };
            SoundId[] expected = { SoundId.ShotRifle, SoundId.ShotShotgun, SoundId.ShotMinigun, SoundId.ShotRocket };
            for (int i = 0; i < names.Length; i++)
            {
                WeaponDataSO weapon = AssetDatabase.LoadAssetAtPath<WeaponDataSO>($"Assets/_Project/ScriptableObjects/Weapons/{names[i]}.asset");
                Assert.NotNull(weapon, names[i]);
                Assert.AreEqual(expected[i], SoundRules.ShotFor(weapon), names[i]);
            }
        }

        // ---------------------------------------------------------------- Assets e cena

        [Test]
        public void SoundFiles_ExistAndMatchTheSynthesis()
        {
            foreach (AudioSetup.Spec spec in AudioSetup.SPECS)
            {
                for (int v = 0; v < SoundSynth.VariantCount(spec.id); v++)
                {
                    string path = AudioSetup.SfxPath(spec.id, v);
                    AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    Assert.NotNull(clip, path);
                    Assert.AreEqual(SoundSynth.Generate(spec.id, v).Length / (float)SoundSynth.SAMPLE_RATE, clip.length, 0.01f, path);
                }
            }

            AudioClip music = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioSetup.MUSIC_PATH);
            Assert.NotNull(music);
            Assert.AreEqual(SoundSynth.MusicLength / (float)SoundSynth.SAMPLE_RATE, music.length, 0.01f);
        }

        [Test]
        public void SpecsCoverEverySound_WithSaneLimits()
        {
            Assert.AreEqual(SoundIds.COUNT, AudioSetup.SPECS.Length);
            bool[] seen = new bool[SoundIds.COUNT];
            foreach (AudioSetup.Spec spec in AudioSetup.SPECS)
            {
                Assert.IsFalse(seen[(int)spec.id], "repetido: " + spec.id);
                seen[(int)spec.id] = true;
                Assert.Greater(spec.volume, 0f);
                Assert.LessOrEqual(spec.volume, 1f);
                Assert.GreaterOrEqual(spec.maxVoices, 1);
            }

            AudioSetup.Spec rifle = Array.Find(AudioSetup.SPECS, s => s.id == SoundId.ShotRifle);
            Assert.LessOrEqual(rifle.maxVoices, 4, "tiros têm limite de vozes (backlog 4.3)");
            Assert.Greater(rifle.minInterval, 0f);
        }

        [Test]
        public void ImportSettings_AreLightForMobile()
        {
            foreach (AudioSetup.Spec spec in AudioSetup.SPECS)
            {
                AudioImporter importer = AssetImporter.GetAtPath(AudioSetup.SfxPath(spec.id, 0)) as AudioImporter;
                Assert.NotNull(importer, spec.id.ToString());
                Assert.IsTrue(importer.forceToMono, spec.id + " deve ser mono");
                Assert.AreEqual(AudioClipLoadType.DecompressOnLoad, importer.defaultSampleSettings.loadType, spec.id.ToString());
            }
        }

        [Test]
        public void MainScene_HasTheAudioManagerFullyWired()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainScene.unity", OpenSceneMode.Single);
            AudioManager manager = UnityEngine.Object.FindFirstObjectByType<AudioManager>();
            Assert.NotNull(manager, "rode Vanguard/Setup/Audio");

            SerializedObject so = new SerializedObject(manager);
            SerializedProperty sounds = so.FindProperty("sounds");
            Assert.AreEqual(SoundIds.COUNT, sounds.arraySize);
            for (int i = 0; i < sounds.arraySize; i++)
            {
                SerializedProperty entry = sounds.GetArrayElementAtIndex(i);
                SoundId id = (SoundId)entry.FindPropertyRelative("id").enumValueIndex;
                SerializedProperty clips = entry.FindPropertyRelative("clips");
                Assert.AreEqual(SoundSynth.VariantCount(id), clips.arraySize, id.ToString());
                for (int c = 0; c < clips.arraySize; c++) Assert.NotNull(clips.GetArrayElementAtIndex(c).objectReferenceValue, $"{id}[{c}]");
            }

            Assert.NotNull(so.FindProperty("music").objectReferenceValue, "trilha");
            Assert.NotNull(so.FindProperty("gameOver").objectReferenceValue);
            Assert.NotNull(so.FindProperty("victory").objectReferenceValue);
            Assert.GreaterOrEqual(so.FindProperty("voices").intValue, 8);
        }

        [Test]
        public void AudioScripts_NeverInstantiateOrDestroy()
        {
            string folder = Path.GetFullPath("Assets/_Project/Scripts/Audio");
            foreach (string file in Directory.GetFiles(folder, "*.cs"))
            {
                string text = File.ReadAllText(file);
                Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(text, @"(Instantiate|Destroy|DestroyImmediate)\s*\("), file);
            }
        }

        [Test]
        public void Credits_DeclareTheSynthesizedAudio()
        {
            string text = File.ReadAllText(Path.GetFullPath("CREDITS.md"));
            StringAssert.Contains("sintetizados por código", text);
            StringAssert.Contains("Bgm.wav", text);
        }
    }
}
