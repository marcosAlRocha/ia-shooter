using UnityEngine;

namespace Vanguard
{
    public enum HapticStrength
    {
        Light = 0,
        Medium = 1,
        Heavy = 2
    }

    /// <summary>Aparelho de vibração. Troque <see cref="Haptics.Device"/> nos testes.</summary>
    public interface IHapticsDevice
    {
        void Vibrate(int milliseconds, int amplitude);
    }

    /// <summary>
    /// Haptics em eventos-chave (dano na tropa, explosão, portão, vitória, derrota). No máximo uma vibração
    /// a cada <see cref="MIN_INTERVAL"/> segundos, e só se <see cref="FeedbackSettings.Haptics"/> estiver ligado.
    /// No Android usa VibrationEffect (API 26+); no Editor não faz nada. Como são raras e limitadas por taxa,
    /// a chamada JNI do Android é a única exceção tolerada à regra de zero alocação.
    /// </summary>
    public static class Haptics
    {
        public const float MIN_INTERVAL = 0.08f;

        private static float lastPulseTime = -100f;

        public static IHapticsDevice Device { get; set; } = CreateDefaultDevice();

        /// <summary>Quantas vibrações foram aceitas desde o início (diagnóstico e testes).</summary>
        public static int PulsesSent { get; private set; }

        /// <summary>Dispara uma vibração. Retorna false se desligada, limitada por taxa ou sem aparelho.</summary>
        public static bool Pulse(HapticStrength strength)
        {
            if (!FeedbackSettings.Haptics || Device == null) return false;

            float now = Time.realtimeSinceStartup;
            if (now - lastPulseTime < MIN_INTERVAL) return false;

            lastPulseTime = now;
            Device.Vibrate(DurationOf(strength), AmplitudeOf(strength));
            PulsesSent++;
            return true;
        }

        /// <summary>Zera o limitador de taxa (testes).</summary>
        public static void ResetRateLimit()
        {
            lastPulseTime = -100f;
        }

        public static int DurationOf(HapticStrength strength)
        {
            switch (strength)
            {
                case HapticStrength.Light: return 20;
                case HapticStrength.Medium: return 40;
                default: return 90;
            }
        }

        public static int AmplitudeOf(HapticStrength strength)
        {
            switch (strength)
            {
                case HapticStrength.Light: return 80;
                case HapticStrength.Medium: return 150;
                default: return 255;
            }
        }

        private static IHapticsDevice CreateDefaultDevice()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidHapticsDevice();
#else
            return new NullHapticsDevice();
#endif
        }

        private sealed class NullHapticsDevice : IHapticsDevice
        {
            public void Vibrate(int milliseconds, int amplitude)
            {
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private sealed class AndroidHapticsDevice : IHapticsDevice
        {
            private readonly AndroidJavaObject vibrator;

            public AndroidHapticsDevice()
            {
                try
                {
                    using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    {
                        vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    }
                }
                catch (System.Exception)
                {
                    vibrator = null;
                }
            }

            public void Vibrate(int milliseconds, int amplitude)
            {
                if (vibrator == null)
                {
                    Handheld.Vibrate(); // também faz o Unity incluir a permissão VIBRATE no manifesto
                    return;
                }

                try
                {
                    using (AndroidJavaClass effect = new AndroidJavaClass("android.os.VibrationEffect"))
                    using (AndroidJavaObject oneShot = effect.CallStatic<AndroidJavaObject>("createOneShot", (long)milliseconds, amplitude))
                    {
                        vibrator.Call("vibrate", oneShot);
                    }
                }
                catch (System.Exception)
                {
                    Handheld.Vibrate();
                }
            }
        }
#endif
    }
}
