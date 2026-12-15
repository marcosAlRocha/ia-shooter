using System;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Sintetizador dos sons do jogo, em C# puro e determinístico (mesma semente, mesmas amostras): osciladores,
    /// ruído e filtros simples. Gera todos os efeitos e a trilha de 136 BPM com loop sem emenda, sem usar
    /// amostras de terceiros (não há licença externa). Os WAVs são gravados pelo menu Vanguard/Audio/Generate Sounds.
    /// </summary>
    public static class SoundSynth
    {
        public const int SAMPLE_RATE = 22050;

        /// <summary>Andamento da trilha (o backlog pede de 130 a 140 BPM).</summary>
        public const float MUSIC_BPM = 136f;

        /// <summary>A trilha tem 4 compassos de 4 tempos.</summary>
        public const int MUSIC_BEATS = 16;

        private const float TAU = Mathf.PI * 2f;

        /// <summary>Quantas variações de cada som são geradas (o AudioManager sorteia uma a cada disparo).</summary>
        public static int VariantCount(SoundId id)
        {
            switch (id)
            {
                case SoundId.ShotRifle:
                case SoundId.ShotShotgun:
                case SoundId.ShotMinigun:
                case SoundId.Hit:
                case SoundId.EnemyDeath:
                    return 3;
                case SoundId.Explosion:
                case SoundId.CrateBreak:
                    return 2;
                default:
                    return 1;
            }
        }

        /// <summary>Número de amostras da trilha: 16 tempos exatos no andamento.</summary>
        public static int MusicLength => Mathf.RoundToInt(MUSIC_BEATS * SAMPLE_RATE * 60f / MUSIC_BPM);

        public static float[] Generate(SoundId id, int variant)
        {
            variant = Mathf.Clamp(variant, 0, VariantCount(id) - 1);
            switch (id)
            {
                case SoundId.ShotRifle: return ShotRifle(variant);
                case SoundId.ShotShotgun: return ShotShotgun(variant);
                case SoundId.ShotMinigun: return ShotMinigun(variant);
                case SoundId.ShotRocket: return ShotRocket();
                case SoundId.Hit: return Hit(variant);
                case SoundId.Explosion: return Explosion(variant);
                case SoundId.EnemyDeath: return EnemyDeath(variant);
                case SoundId.BossDeath: return BossDeath();
                case SoundId.GateGood: return GateGood();
                case SoundId.GateBad: return GateBad();
                case SoundId.CrateBreak: return CrateBreak(variant);
                case SoundId.Gold: return Gold();
                case SoundId.SquadHurt: return SquadHurt();
                case SoundId.Victory: return Victory();
                case SoundId.Defeat: return Defeat();
                default: return UiClick();
            }
        }

        // ---------------------------------------------------------------- Ferramentas

        private sealed class Noise
        {
            private uint state;

            public Noise(uint seed)
            {
                state = seed == 0 ? 2463534242u : seed;
            }

            public float Next()
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                return ((state & 0xFFFFFF) / (float)0x1000000) * 2f - 1f;
            }
        }

        private sealed class LowPass
        {
            private float y;
            private float a;

            public LowPass(float cutoff)
            {
                Cutoff(cutoff);
            }

            public void Cutoff(float cutoff)
            {
                a = 1f - Mathf.Exp(-TAU * Mathf.Clamp(cutoff, 20f, SAMPLE_RATE * 0.45f) / SAMPLE_RATE);
            }

            public float Process(float x)
            {
                y += a * (x - y);
                return y;
            }
        }

        private static float Square(float phase)
        {
            return phase - Mathf.Floor(phase) < 0.5f ? 1f : -1f;
        }

        private static float Saw(float phase)
        {
            return 2f * (phase - Mathf.Floor(phase)) - 1f;
        }

        private static float Triangle(float phase)
        {
            return 4f * Mathf.Abs(phase - Mathf.Floor(phase + 0.5f)) - 1f;
        }

        /// <summary>Frequência que cai (ou sobe) exponencialmente de f0 a f1 ao longo de <paramref name="duration"/>.</summary>
        private static float Sweep(float f0, float f1, float t, float duration)
        {
            return f0 * Mathf.Pow(f1 / f0, Mathf.Clamp01(t / duration));
        }

        private static float Decay(float t, float rate)
        {
            return Mathf.Exp(-t * rate);
        }

        private static float[] Build(float duration, Func<float, float> sampleAt)
        {
            int n = Mathf.CeilToInt(duration * SAMPLE_RATE);
            float[] buffer = new float[n];
            for (int i = 0; i < n; i++) buffer[i] = sampleAt(i / (float)SAMPLE_RATE);
            return buffer;
        }

        /// <summary>Normaliza para o pico e aplica fade-in/out curtos (sem estalos no começo e no fim).</summary>
        private static float[] Finish(float[] buffer, float peak)
        {
            float max = 0f;
            for (int i = 0; i < buffer.Length; i++) max = Mathf.Max(max, Mathf.Abs(buffer[i]));
            float gain = max > 1e-6f ? peak / max : 0f;

            int fadeIn = Mathf.Min(24, buffer.Length / 4);
            int fadeOut = Mathf.Min(260, buffer.Length / 3);
            for (int i = 0; i < buffer.Length; i++)
            {
                float g = gain;
                if (i < fadeIn) g *= i / (float)fadeIn;
                int fromEnd = buffer.Length - 1 - i;
                if (fromEnd < fadeOut) g *= fromEnd / (float)fadeOut;
                buffer[i] *= g;
            }

            return buffer;
        }

        // ---------------------------------------------------------------- Tiros

        private static float[] ShotRifle(int variant)
        {
            // Variação em escala pequena do estouro do barril (Explosion): o mesmo trio de camadas, mas curto e seco.
            // O rifle antigo era só um "pew" agudo (5% da energia abaixo de 200 Hz); o estouro tem 71%.
            Noise noise = new Noise(100u + (uint)variant * 7919u);
            LowPass punch = new LowPass(3200f);
            LowPass crackFilter = new LowPass(5500f);
            float phase = 0f;
            float f0 = 170f * (1f + 0.06f * variant);
            const float DURATION = 0.24f;

            return Finish(Build(DURATION, t =>
            {
                punch.Cutoff(Sweep(3200f, 220f, t, DURATION));
                phase += Sweep(f0, 55f, t, DURATION) / SAMPLE_RATE;

                float boom = punch.Process(noise.Next()) * Decay(t, 15f);          // estouro curto (o retumbar do barril)
                float body = Mathf.Sin(TAU * phase) * Decay(t, 18f);               // corpo grave que cai (o "sub" do barril)
                float raw = noise.Next();
                float snap = (raw - crackFilter.Process(raw)) * Decay(t, 130f);    // estalo agudo bem seco (~8 ms)
                return boom * 1.1f + body * 0.7f + snap * 1.0f;
            }), 0.9f);
        }

        private static float[] ShotShotgun(int variant)
        {
            Noise noise = new Noise(200u + (uint)variant * 104729u);
            LowPass blast = new LowPass(2600f);
            float phase = 0f;
            const float DURATION = 0.3f;

            return Finish(Build(DURATION, t =>
            {
                phase += Sweep(130f, 48f, t, DURATION) / SAMPLE_RATE;
                float thump = Mathf.Sin(TAU * phase) * Decay(t, 14f);
                float boom = blast.Process(noise.Next()) * Decay(t, 12f);
                float crack = noise.Next() * Decay(t, 90f) * 0.5f;
                return thump * 0.9f + boom * 1.1f + crack;
            }), 0.9f);
        }

        private static float[] ShotMinigun(int variant)
        {
            Noise noise = new Noise(300u + (uint)variant * 15485863u);
            float phase = 0f;
            float f0 = 240f * (1f + 0.05f * variant);
            const float DURATION = 0.06f;

            return Finish(Build(DURATION, t =>
            {
                phase += Sweep(f0, 120f, t, DURATION) / SAMPLE_RATE;
                float tone = Square(phase) * Decay(t, 55f);
                float tick = noise.Next() * Decay(t, 160f);
                return tone * 0.45f + tick * 0.7f;
            }), 0.7f);
        }

        private static float[] ShotRocket()
        {
            Noise noise = new Noise(400u);
            LowPass whoosh = new LowPass(4000f);
            float phase = 0f;
            const float DURATION = 0.55f;

            return Finish(Build(DURATION, t =>
            {
                whoosh.Cutoff(Sweep(4000f, 400f, t, DURATION));
                phase += Sweep(280f, 70f, t, DURATION) / SAMPLE_RATE;
                float attack = Mathf.Clamp01(t / 0.02f);
                float air = whoosh.Process(noise.Next()) * Decay(t, 5f) * attack;
                float engine = Mathf.Sin(TAU * phase) * Decay(t, 4f) * attack;
                return air * 1.1f + engine * 0.6f;
            }), 0.85f);
        }

        // ---------------------------------------------------------------- Acertos, explosões e mortes

        private static float[] Hit(int variant)
        {
            Noise noise = new Noise(500u + (uint)variant * 2654435u);
            LowPass filter = new LowPass(3500f);
            float phase = 0f;
            float pitch = 1800f * (1f + 0.1f * variant);
            const float DURATION = 0.07f;

            return Finish(Build(DURATION, t =>
            {
                phase += pitch / SAMPLE_RATE;
                float raw = noise.Next();
                float tick = (raw - filter.Process(raw)) * Decay(t, 60f);
                float ping = Mathf.Sin(TAU * phase) * Decay(t, 90f);
                return tick * 0.8f + ping * 0.4f;
            }), 0.6f);
        }

        private static float[] Explosion(int variant)
        {
            Noise noise = new Noise(600u + (uint)variant * 40503u);
            LowPass rumble = new LowPass(1800f);
            float phase = 0f;
            float duration = variant == 0 ? 0.8f : 0.7f;

            return Finish(Build(duration, t =>
            {
                rumble.Cutoff(Sweep(1800f, 120f, t, duration));
                phase += Sweep(90f, 35f, t, duration) / SAMPLE_RATE;
                float blast = rumble.Process(noise.Next()) * Decay(t, 4.5f);
                float sub = Mathf.Sin(TAU * phase) * Decay(t, 5f);
                float crack = noise.Next() * Decay(t, 45f) * 0.6f;
                return blast * 1.2f + sub * 0.9f + crack;
            }), 0.95f);
        }

        private static float[] EnemyDeath(int variant)
        {
            Noise noise = new Noise(700u + (uint)variant * 69069u);
            float phase = 0f;
            float f0 = 320f * (1f + 0.12f * variant);
            const float DURATION = 0.2f;

            return Finish(Build(DURATION, t =>
            {
                phase += Sweep(f0, 90f, t, DURATION) / SAMPLE_RATE;
                float tone = Square(phase) * Decay(t, 14f);
                float puff = noise.Next() * Decay(t, 30f) * 0.5f;
                return tone * 0.6f + puff;
            }), 0.7f);
        }

        private static float[] BossDeath()
        {
            Noise noise = new Noise(800u);
            LowPass rumble = new LowPass(1200f);
            float phaseSub = 0f;
            float phaseFall = 0f;
            const float DURATION = 1.6f;

            return Finish(Build(DURATION, t =>
            {
                rumble.Cutoff(Sweep(1200f, 60f, t, DURATION));
                phaseSub += Sweep(70f, 25f, t, DURATION) / SAMPLE_RATE;
                phaseFall += Sweep(400f, 80f, t, DURATION) / SAMPLE_RATE;
                float blast = rumble.Process(noise.Next()) * Decay(t, 2.2f);
                float sub = Mathf.Sin(TAU * phaseSub) * Decay(t, 2.6f);
                float fall = Saw(phaseFall) * Decay(t, 3f) * 0.25f;
                float crack = noise.Next() * Decay(t, 30f) * 0.5f;
                return blast * 1.3f + sub + fall + crack;
            }), 1f);
        }

        // ---------------------------------------------------------------- Portões, caixote, ouro

        /// <summary>Soma uma nota com envelope exponencial que começa em <paramref name="start"/>.</summary>
        private static float Note(float t, float start, float frequency, float decayRate, Func<float, float> wave)
        {
            if (t < start) return 0f;

            float local = t - start;
            float attack = Mathf.Clamp01(local / 0.004f);
            return wave(frequency * local) * Decay(local, decayRate) * attack;
        }

        private static float[] GateGood()
        {
            return Finish(Build(0.4f, t =>
                Note(t, 0.00f, 523.25f, 9f, Triangle) +
                Note(t, 0.07f, 659.25f, 9f, Triangle) +
                Note(t, 0.14f, 783.99f, 7f, Triangle) +
                Note(t, 0.14f, 1567.98f, 12f, x => Mathf.Sin(TAU * x)) * 0.4f), 0.8f);
        }

        private static float[] GateBad()
        {
            LowPass filter = new LowPass(1500f);
            return Finish(Build(0.34f, t =>
            {
                float raw = Note(t, 0.00f, 311.13f, 10f, Square) + Note(t, 0.12f, 233.08f, 8f, Square);
                return filter.Process(raw);
            }), 0.75f);
        }

        private static float[] CrateBreak(int variant)
        {
            Noise noise = new Noise(900u + (uint)variant * 7907u);
            LowPass low = new LowPass(5000f);
            LowPass high = new LowPass(800f);
            float knock = 0f;

            return Finish(Build(0.3f, t =>
            {
                knock += Sweep(190f, 110f, t, 0.3f) / SAMPLE_RATE;
                float burst = 0f;
                foreach (float start in new[] { 0f, 0.04f, 0.09f })
                {
                    if (t >= start) burst += Decay(t - start, 40f);
                }

                float raw = noise.Next();
                float band = low.Process(raw) - high.Process(raw);
                return band * burst * 0.9f + Mathf.Sin(TAU * knock) * Decay(t, 30f) * 0.5f;
            }), 0.8f);
        }

        private static float[] Gold()
        {
            return Finish(Build(0.17f, t =>
                Note(t, 0f, 1318.5f, 14f, x => Mathf.Sin(TAU * x)) +
                Note(t, 0.05f, 1760f, 12f, x => Mathf.Sin(TAU * x)) +
                Note(t, 0.05f, 3520f, 25f, x => Mathf.Sin(TAU * x)) * 0.2f), 0.6f);
        }

        private static float[] SquadHurt()
        {
            Noise noise = new Noise(1000u);
            LowPass dull = new LowPass(900f);
            float phase = 0f;
            const float DURATION = 0.22f;

            return Finish(Build(DURATION, t =>
            {
                phase += Sweep(150f, 55f, t, DURATION) / SAMPLE_RATE;
                return Mathf.Sin(TAU * phase) * Decay(t, 16f) + dull.Process(noise.Next()) * Decay(t, 30f) * 0.5f;
            }), 0.8f);
        }

        // ---------------------------------------------------------------- Vitória, derrota, interface

        private static float[] Victory()
        {
            return Finish(Build(1.3f, t =>
            {
                float sum = 0f;
                float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
                for (int i = 0; i < notes.Length; i++)
                {
                    float rate = i == notes.Length - 1 ? 2.2f : 5f;
                    sum += Note(t, i * 0.14f, notes[i], rate, Square) * 0.35f;
                    sum += Note(t, i * 0.14f, notes[i], rate, Triangle) * 0.5f;
                    sum += Note(t, i * 0.14f, notes[i] * 2f, rate + 3f, x => Mathf.Sin(TAU * x)) * 0.15f;
                }

                return sum;
            }), 0.8f);
        }

        private static float[] Defeat()
        {
            LowPass filter = new LowPass(1500f);
            return Finish(Build(1.2f, t =>
            {
                float sum = 0f;
                float[] notes = { 440f, 349.23f, 293.66f, 220f };
                for (int i = 0; i < notes.Length; i++)
                {
                    float rate = i == notes.Length - 1 ? 2.5f : 6f;
                    sum += Note(t, i * 0.22f, notes[i], rate, Saw);
                }

                return filter.Process(sum);
            }), 0.75f);
        }

        private static float[] UiClick()
        {
            return Finish(Build(0.06f, t =>
                Note(t, 0f, 1200f, 60f, x => Mathf.Sin(TAU * x)) + Note(t, 0f, 1800f, 70f, x => Mathf.Sin(TAU * x)) * 0.3f), 0.5f);
        }

        // ---------------------------------------------------------------- Trilha (136 BPM, loop sem emenda)

        /// <summary>
        /// Trilha de 16 tempos: bumbo em todo tempo, caixa nos tempos 2 e 4, chimbal nas colcheias, baixo e arpejo em
        /// Lá menor (Am, F, C, G). Cada nota é escrita com "wrap-around" no início do buffer, então as caudas que passam do
        /// fim reaparecem no começo e o loop não tem emenda audível.
        /// </summary>
        public static float[] GenerateMusic()
        {
            int length = MusicLength;
            float[] buffer = new float[length];
            float samplesPerBeat = SAMPLE_RATE * 60f / MUSIC_BPM;
            Noise noise = new Noise(4242u);

            float[] bassRoots = { 55f, 43.65f, 65.41f, 49f };               // A1, F1, C2, G1
            float[][] arpeggios =
            {
                new[] { 220f, 261.63f, 329.63f, 261.63f },                  // Am: A3 C4 E4 C4
                new[] { 174.61f, 220f, 261.63f, 220f },                     // F:  F3 A3 C4 A3
                new[] { 261.63f, 329.63f, 392f, 329.63f },                  // C:  C4 E4 G4 E4
                new[] { 196f, 246.94f, 293.66f, 246.94f }                   // G:  G3 B3 D4 B3
            };

            for (int beat = 0; beat < MUSIC_BEATS; beat++)
            {
                int bar = beat / 4;
                int beatInBar = beat % 4;
                int start = Mathf.RoundToInt(beat * samplesPerBeat);

                AddKick(buffer, start);
                if (beatInBar == 1 || beatInBar == 3) AddClap(buffer, start, noise);

                for (int half = 0; half < 2; half++)
                {
                    int eighth = Mathf.RoundToInt((beat + half * 0.5f) * samplesPerBeat);
                    AddHat(buffer, eighth, half == 1 ? 0.2f : 0.09f, noise);
                    AddBass(buffer, eighth, bassRoots[bar] * (half == 1 && beatInBar % 2 == 1 ? 2f : 1f));
                    AddLead(buffer, eighth, arpeggios[bar][(beatInBar * 2 + half) % 4] * (beatInBar >= 2 ? 2f : 1f));
                }
            }

            float peak = 0f;
            for (int i = 0; i < length; i++) peak = Mathf.Max(peak, Mathf.Abs(buffer[i]));
            float gain = peak > 1e-6f ? 0.7f / peak : 0f;
            for (int i = 0; i < length; i++) buffer[i] *= gain;
            return buffer;
        }

        private static void Mix(float[] buffer, int start, int samples, Func<float, float> voice)
        {
            int length = buffer.Length;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SAMPLE_RATE;
                float attack = Mathf.Clamp01(t / 0.0015f);
                buffer[(start + i) % length] += voice(t) * attack;
            }
        }

        private static void AddKick(float[] buffer, int start)
        {
            float phase = 0f;
            Mix(buffer, start, (int)(0.3f * SAMPLE_RATE), t =>
            {
                phase += Sweep(130f, 46f, t, 0.18f) / SAMPLE_RATE;
                return Mathf.Sin(TAU * phase) * Decay(t, 14f) * 1.0f;
            });
        }

        private static void AddClap(float[] buffer, int start, Noise noise)
        {
            LowPass filter = new LowPass(2500f);
            float phase = 0f;
            Mix(buffer, start, (int)(0.2f * SAMPLE_RATE), t =>
            {
                phase += 190f / SAMPLE_RATE;
                float raw = noise.Next();
                float band = raw - filter.Process(raw);
                return band * Decay(t, 26f) * 0.45f + Mathf.Sin(TAU * phase) * Decay(t, 30f) * 0.15f;
            });
        }

        private static void AddHat(float[] buffer, int start, float volume, Noise noise)
        {
            LowPass filter = new LowPass(6500f);
            Mix(buffer, start, (int)(0.06f * SAMPLE_RATE), t =>
            {
                float raw = noise.Next();
                return (raw - filter.Process(raw)) * Decay(t, 90f) * volume;
            });
        }

        private static void AddBass(float[] buffer, int start, float frequency)
        {
            LowPass filter = new LowPass(420f);
            float phase = 0f;
            Mix(buffer, start, (int)(0.2f * SAMPLE_RATE), t =>
            {
                phase += frequency / SAMPLE_RATE;
                return (filter.Process(Saw(phase)) * 0.55f + Mathf.Sin(TAU * phase) * 0.45f) * Decay(t, 7f) * 0.5f;
            });
        }

        private static void AddLead(float[] buffer, int start, float frequency)
        {
            LowPass filter = new LowPass(2200f);
            float phase = 0f;
            Mix(buffer, start, (int)(0.18f * SAMPLE_RATE), t =>
            {
                phase += frequency / SAMPLE_RATE;
                return filter.Process(Square(phase)) * Decay(t, 11f) * 0.1f;
            });
        }
    }
}
