
using NUnit.Framework;
using UnityEngine;

namespace Vanguard.Tests
{
    /// <summary>
    /// O rifle é a arma que mais dispara: no teste em aparelho o som soou fraco (só 5% da energia abaixo de 200 Hz, contra
    /// 71% do estouro do barril). Estes testes seguram o "corpo" do novo som, derivado do estouro, sem deixá-lo igual ao shotgun.
    /// </summary>
    public class RifleSoundTests
    {
        private static float LowEnergyFraction(float[] samples, float cutoffHz)
        {
            float a = 1f - Mathf.Exp(-2f * Mathf.PI * cutoffHz / SoundSynth.SAMPLE_RATE);
            float y = 0f;
            double low = 0.0;
            double total = 0.0;
            foreach (float x in samples)
            {
                y += a * (x - y);
                low += y * y;
                total += x * x;
            }

            return total > 0.0 ? (float)(low / total) : 0f;
        }

        private static float Seconds(float[] samples)
        {
            return samples.Length / (float)SoundSynth.SAMPLE_RATE;
        }

        [Test]
        public void Rifle_HasBody_LikeTheBarrelBlastInSmallScale()
        {
            for (int variant = 0; variant < SoundSynth.VariantCount(SoundId.ShotRifle); variant++)
            {
                float low = LowEnergyFraction(SoundSynth.Generate(SoundId.ShotRifle, variant), 200f);
                Assert.Greater(low, 0.25f, $"variante {variant}: o rifle ficou fino (graves {low:P0}); o antigo tinha 5%");
            }
        }

        [Test]
        public void Rifle_IsDistinctFromTheShotgunAndTheMinigun()
        {
            float rifle = LowEnergyFraction(SoundSynth.Generate(SoundId.ShotRifle, 0), 200f);
            float shotgun = LowEnergyFraction(SoundSynth.Generate(SoundId.ShotShotgun, 0), 200f);
            float minigun = LowEnergyFraction(SoundSynth.Generate(SoundId.ShotMinigun, 0), 200f);

            Assert.Less(rifle, shotgun, "o rifle não pode ser mais grave que o shotgun");
            Assert.Greater(rifle, minigun, "o rifle tem mais corpo que o minigun");
            Assert.Less(Seconds(SoundSynth.Generate(SoundId.ShotRifle, 0)), Seconds(SoundSynth.Generate(SoundId.ShotShotgun, 0)), "o rifle é mais curto que o shotgun");
        }

        [Test]
        public void Rifle_KeepsItsSnap_AndAShortTail()
        {
            float[] samples = SoundSynth.Generate(SoundId.ShotRifle, 0);

            // Estalo: pico logo no começo (primeiros 15 ms).
            int early = Mathf.RoundToInt(0.015f * SoundSynth.SAMPLE_RATE);
            float earlyPeak = 0f;
            float peak = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float v = Mathf.Abs(samples[i]);
                peak = Mathf.Max(peak, v);
                if (i < early) earlyPeak = Mathf.Max(earlyPeak, v);
            }

            Assert.Greater(earlyPeak, peak * 0.6f, "o tiro precisa começar com ataque forte");

            // Cauda curta: a segunda metade tem bem menos energia que a primeira (não vira um estouro longo).
            double first = 0.0;
            double second = 0.0;
            for (int i = 0; i < samples.Length; i++)
            {
                if (i < samples.Length / 2) first += samples[i] * samples[i];
                else second += samples[i] * samples[i];
            }

            Assert.Less(second, first * 0.15, "a cauda do rifle deve cair rápido");
        }

        [Test]
        public void Rifle_VariantsDiffer_AndAreDeterministic()
        {
            float[] a = SoundSynth.Generate(SoundId.ShotRifle, 0);
            float[] b = SoundSynth.Generate(SoundId.ShotRifle, 1);
            float[] again = SoundSynth.Generate(SoundId.ShotRifle, 0);

            CollectionAssert.AreEqual(a, again, "mesmo som a cada geração");
            Assert.IsFalse(AreEqual(a, b), "as variantes devem diferir");
        }

        [Test]
        public void Rifle_IsNotLouderThanTheBarrelBlast_AndNotQuieterThanBefore()
        {
            float rifleVolume = 0f;
            float explosionVolume = 0f;
            foreach (var spec in Vanguard.EditorTools.AudioSetup.SPECS)
            {
                if (spec.id == SoundId.ShotRifle) rifleVolume = spec.volume;
                if (spec.id == SoundId.Explosion) explosionVolume = spec.volume;
            }

            Assert.GreaterOrEqual(rifleVolume, 0.35f, "não pode ficar mais baixo que o antigo");
            Assert.Less(rifleVolume, explosionVolume, "o rifle dispara várias vezes por segundo: não pode competir com o estouro");
        }

        private static bool AreEqual(float[] a, float[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i]) return false;
            }

            return true;
        }
    }
}
