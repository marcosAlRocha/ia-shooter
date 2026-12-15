using System;
using UnityEngine;

namespace Vanguard
{
    /// <summary>Codifica amostras float (-1..1) em WAV PCM de 16 bits, mono. Lógica pura.</summary>
    public static class WavEncoder
    {
        public const int HEADER_SIZE = 44;

        public static byte[] Encode(float[] samples, int sampleRate)
        {
            int dataBytes = samples.Length * 2;
            byte[] wav = new byte[HEADER_SIZE + dataBytes];

            Write(wav, 0, "RIFF");
            WriteInt(wav, 4, 36 + dataBytes);
            Write(wav, 8, "WAVE");
            Write(wav, 12, "fmt ");
            WriteInt(wav, 16, 16);                  // tamanho do bloco fmt
            WriteShort(wav, 20, 1);                 // PCM
            WriteShort(wav, 22, 1);                 // mono
            WriteInt(wav, 24, sampleRate);
            WriteInt(wav, 28, sampleRate * 2);      // bytes por segundo
            WriteShort(wav, 32, 2);                 // alinhamento do bloco
            WriteShort(wav, 34, 16);                // bits por amostra
            Write(wav, 36, "data");
            WriteInt(wav, 40, dataBytes);

            for (int i = 0; i < samples.Length; i++)
            {
                short value = (short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * short.MaxValue);
                WriteShort(wav, HEADER_SIZE + i * 2, value);
            }

            return wav;
        }

        /// <summary>Lê de volta um WAV produzido por <see cref="Encode"/> (usado nos testes).</summary>
        public static float[] Decode(byte[] wav, out int sampleRate)
        {
            if (wav.Length < HEADER_SIZE) throw new ArgumentException("WAV curto demais.");

            sampleRate = BitConverter.ToInt32(wav, 24);
            int dataBytes = BitConverter.ToInt32(wav, 40);
            float[] samples = new float[dataBytes / 2];
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] = BitConverter.ToInt16(wav, HEADER_SIZE + i * 2) / (float)short.MaxValue;
            }

            return samples;
        }

        private static void Write(byte[] target, int offset, string text)
        {
            for (int i = 0; i < text.Length; i++) target[offset + i] = (byte)text[i];
        }

        private static void WriteInt(byte[] target, int offset, int value)
        {
            target[offset] = (byte)value;
            target[offset + 1] = (byte)(value >> 8);
            target[offset + 2] = (byte)(value >> 16);
            target[offset + 3] = (byte)(value >> 24);
        }

        private static void WriteShort(byte[] target, int offset, short value)
        {
            target[offset] = (byte)value;
            target[offset + 1] = (byte)(value >> 8);
        }
    }
}
