using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    public class AudioPlayTests
    {
        private readonly List<UnityEngine.Object> extras = new List<UnityEngine.Object>();
        private AudioManager manager;

        [SetUp]
        public void SetUp()
        {
            SoundSettings.ResetDefaults();
        }

        [TearDown]
        public void TearDown()
        {
            SoundSettings.ResetDefaults();
            foreach (UnityEngine.Object o in extras)
            {
                if (o != null) UnityEngine.Object.DestroyImmediate(o);
            }

            extras.Clear();
        }

        private AudioClip MakeClip(string name, float seconds)
        {
            AudioClip clip = AudioClip.Create(name, Mathf.RoundToInt(22050 * seconds), 1, 22050, false);
            float[] data = new float[Mathf.RoundToInt(22050 * seconds)];
            for (int i = 0; i < data.Length; i++) data[i] = Mathf.Sin(i * 0.1f) * 0.3f;
            clip.SetData(data, 0);
            extras.Add(clip);
            return clip;
        }

        private AudioManager.SoundEntry Entry(SoundId id, float seconds, int variants = 1, float minInterval = 0f, int maxVoices = 4, bool priority = false)
        {
            AudioClip[] clips = new AudioClip[variants];
            for (int i = 0; i < variants; i++) clips[i] = MakeClip($"{id}{i}", seconds);
            return new AudioManager.SoundEntry { id = id, clips = clips, volume = 0.8f, minInterval = minInterval, maxVoices = maxVoices, priority = priority };
        }

        private AudioManager Build(AudioManager.SoundEntry[] entries, int voices = 8, AudioClip music = null, GameEventSO over = null, GameEventSO won = null)
        {
            GameObject host = new GameObject("AudioManagerTest");
            extras.Add(host);
            host.SetActive(false);
            manager = host.AddComponent<AudioManager>();
            manager.Configure(entries, voices, music);
            if (over != null || won != null)
            {
                var field = typeof(AudioManager).GetField("gameOver", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                field.SetValue(manager, over);
                field = typeof(AudioManager).GetField("victory", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                field.SetValue(manager, won);
            }

            host.SetActive(true);
            return manager;
        }

        [UnityTest]
        public IEnumerator Play_StartsTheSound_WithPitchInsideTheRange()
        {
            Build(new[] { Entry(SoundId.Hit, 1f) });
            yield return null;

            for (int i = 0; i < 20; i++)
            {
                manager.StopAllVoices();
                Assert.IsTrue(Sfx.Play(SoundId.Hit));
                Assert.GreaterOrEqual(manager.LastPitch, 0.95f);
                Assert.LessOrEqual(manager.LastPitch, 1.05f);
            }

            Assert.AreEqual(20, manager.PlayedCount);
        }

        [UnityTest]
        public IEnumerator Pitch_Varies_BetweenShots()
        {
            Build(new[] { Entry(SoundId.Hit, 1f) });
            yield return null;
            HashSet<float> pitches = new HashSet<float>();

            for (int i = 0; i < 12; i++)
            {
                manager.StopAllVoices();
                manager.Play(SoundId.Hit);
                pitches.Add(manager.LastPitch);
            }

            Assert.Greater(pitches.Count, 6, "o pitch é sorteado a cada disparo");
        }

        [UnityTest]
        public IEnumerator PitchOffset_ShiftsTheRange()
        {
            Build(new[] { Entry(SoundId.Hit, 1f) });
            yield return null;

            manager.Play(SoundId.Hit, 1f, 0.5f);

            Assert.GreaterOrEqual(manager.LastPitch, 1.45f);
        }

        [UnityTest]
        public IEnumerator Voices_OfTheSameSound_AreLimited()
        {
            Build(new[] { Entry(SoundId.ShotRifle, 2f, maxVoices: 3) }, voices: 8);
            yield return null;

            int started = 0;
            for (int i = 0; i < 20; i++)
            {
                if (Sfx.Play(SoundId.ShotRifle)) started++;
            }

            Assert.AreEqual(3, started, "dezenas de tiros não viram dezenas de vozes");
            Assert.AreEqual(3, manager.ActiveVoices(SoundId.ShotRifle));
        }

        [UnityTest]
        public IEnumerator MinInterval_BlocksBursts_ThenReleases()
        {
            Build(new[] { Entry(SoundId.Gold, 0.05f, minInterval: 0.2f) });
            yield return null;

            Assert.IsTrue(manager.Play(SoundId.Gold));
            Assert.IsFalse(manager.Play(SoundId.Gold));

            yield return new WaitForSecondsRealtime(0.3f);

            Assert.IsTrue(manager.Play(SoundId.Gold));
        }

        [UnityTest]
        public IEnumerator FullPool_DropsNormalSounds_ButPriorityStealsTheOldest()
        {
            Build(new[]
            {
                Entry(SoundId.Hit, 3f, maxVoices: 8),
                Entry(SoundId.Explosion, 3f, maxVoices: 8),
                Entry(SoundId.Victory, 3f, maxVoices: 1, priority: true)
            }, voices: 2);
            yield return null;

            Assert.IsTrue(manager.Play(SoundId.Hit));
            Assert.IsTrue(manager.Play(SoundId.Explosion));
            Assert.IsFalse(manager.Play(SoundId.Hit), "pool cheio");

            Assert.IsTrue(manager.Play(SoundId.Victory), "a vitória nunca fica sem voz");
            Assert.AreEqual(1, manager.ActiveVoices(SoundId.Victory));
            Assert.AreEqual(0, manager.ActiveVoices(SoundId.Hit), "tomou o lugar da voz mais antiga");
        }

        [UnityTest]
        public IEnumerator SfxOff_PlaysNothing_AndSilencesWhatWasPlaying()
        {
            Build(new[] { Entry(SoundId.Hit, 3f) });
            yield return null;
            manager.Play(SoundId.Hit);

            SoundSettings.Sfx = false;
            manager.RefreshSettings();

            Assert.IsFalse(manager.Play(SoundId.Hit));
            Assert.AreEqual(0, manager.ActiveVoices(SoundId.Hit));
        }

        [UnityTest]
        public IEnumerator UnknownOrEmptySound_IsIgnoredSafely()
        {
            Build(new[] { new AudioManager.SoundEntry { id = SoundId.Gold, clips = new AudioClip[0] } });
            yield return null;

            Assert.IsFalse(manager.Play(SoundId.Gold));
            Assert.IsFalse(manager.Play(SoundId.Defeat));
        }

        [UnityTest]
        public IEnumerator Facade_IsSafe_WithoutAManager()
        {
            yield return null;

            Assert.IsNull(AudioManager.Instance);
            Assert.DoesNotThrow(() => Sfx.Play(SoundId.Explosion));
            Assert.IsFalse(Sfx.Play(SoundId.Explosion));
        }

        [UnityTest]
        public IEnumerator Music_PlaysInLoop_AndFollowsTheSetting()
        {
            AudioClip music = MakeClip("Bgm", 2f);
            Build(new AudioManager.SoundEntry[0], 4, music);
            yield return null;

            Assert.IsTrue(manager.MusicPlaying);
            AudioSource source = manager.transform.Find("Music").GetComponent<AudioSource>();
            Assert.IsTrue(source.loop);
            Assert.Less(source.volume, 0.5f, "a trilha fica abaixo dos efeitos");

            SoundSettings.Music = false;
            manager.RefreshSettings();
            Assert.IsFalse(manager.MusicPlaying);

            SoundSettings.Music = true;
            manager.RefreshSettings();
            Assert.IsTrue(manager.MusicPlaying);
        }

        [UnityTest]
        public IEnumerator MusicOff_FromTheStart_DoesNotPlay()
        {
            SoundSettings.Music = false;
            Build(new AudioManager.SoundEntry[0], 4, MakeClip("Bgm", 2f));
            yield return null;

            Assert.IsFalse(manager.MusicPlaying);
        }

        [UnityTest]
        public IEnumerator VictoryAndGameOverEvents_PlayTheirStingers()
        {
            GameEventSO over = ScriptableObject.CreateInstance<GameEventSO>();
            GameEventSO won = ScriptableObject.CreateInstance<GameEventSO>();
            extras.Add(over);
            extras.Add(won);
            Build(new[] { Entry(SoundId.Victory, 2f, priority: true), Entry(SoundId.Defeat, 2f, priority: true) }, 4, null, over, won);
            yield return null;

            won.Raise();
            Assert.AreEqual(1, manager.ActiveVoices(SoundId.Victory));
            Assert.AreEqual(0, manager.ActiveVoices(SoundId.Defeat));

            over.Raise();
            Assert.AreEqual(1, manager.ActiveVoices(SoundId.Defeat));
        }

        [UnityTest]
        public IEnumerator FeedbackFacade_PlaysTheMatchingSounds()
        {
            List<AudioManager.SoundEntry> entries = new List<AudioManager.SoundEntry>();
            foreach (SoundId id in Enum.GetValues(typeof(SoundId))) entries.Add(Entry(id, 1f, maxVoices: 2));
            Build(entries.ToArray(), 16);
            yield return null;
            Feedback.ResetRateLimits();

            Feedback.Impact(Vector3.zero);
            Feedback.Explosion(Vector3.zero, 3f);
            Feedback.Death(Vector3.zero);
            Feedback.BossDefeated(Vector3.zero);
            Feedback.GateTaken(Vector3.zero, true);
            Feedback.GateTaken(Vector3.zero, false);
            Feedback.CrateBroken(Vector3.zero);
            Feedback.Gold(Vector3.zero, 5);
            Feedback.SquadHurt(Vector3.zero, 3);

            SoundId[] expected =
            {
                SoundId.Hit, SoundId.Explosion, SoundId.EnemyDeath, SoundId.BossDeath, SoundId.GateGood, SoundId.GateBad,
                SoundId.CrateBreak, SoundId.Gold, SoundId.SquadHurt
            };
            foreach (SoundId id in expected) Assert.AreEqual(1, manager.ActiveVoices(id), id.ToString());
        }

        [UnityTest]
        public IEnumerator Play_AllocatesNothing()
        {
            Build(new[] { Entry(SoundId.ShotRifle, 0.05f, 3, minInterval: 0f, maxVoices: 8) }, 8);
            yield return null;
            for (int i = 0; i < 40; i++) manager.Play(SoundId.ShotRifle);
            yield return new WaitForSecondsRealtime(0.2f);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 300; i++) manager.Play(SoundId.ShotRifle);

            Assert.AreEqual(0L, GC.GetAllocatedBytesForCurrentThread() - before, "tocar um som não pode gerar GC Alloc");
        }
    }
}
