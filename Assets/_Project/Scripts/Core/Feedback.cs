using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Fachada de feedback para o gameplay: partículas, números flutuantes, tremor de câmera e haptics.
    /// Cada método é seguro sem os gerenciadores na cena (testes, menu) e sem alocação. Quem decide se o
    /// efeito acontece são as opções (<see cref="FeedbackSettings"/>), os limites de taxa e os tetos.
    /// </summary>
    public static class Feedback
    {
        private static readonly Color DAMAGE_COLOR = new Color(1f, 1f, 1f);
        private static readonly Color CRIT_COLOR = new Color(1f, 0.85f, 0.25f);
        private static readonly Color GOLD_COLOR = new Color(1f, 0.82f, 0.2f);
        private static readonly Color LOSS_COLOR = new Color(1f, 0.3f, 0.25f);

        private const float EXPLOSION_REFERENCE_RADIUS = 3.5f;
        private const float EXPLOSION_SHAKE = 0.3f;
        private const float BOSS_SHAKE = 0.85f;
        private const float POPUP_HEIGHT = 1.2f;
        private const float EXPLOSION_FEEDBACK_INTERVAL = 0.18f;

        private static float nextExplosionFeedback;

        /// <summary>Zera os limitadores de taxa (testes).</summary>
        public static void ResetRateLimits()
        {
            nextExplosionFeedback = 0f;
        }

        /// <summary>Faísca onde um tiro acertou.</summary>
        public static void Impact(Vector3 position)
        {
            VfxManager vfx = VfxManager.Instance;
            if (vfx != null) vfx.Play(VfxType.Impact, position);
            Sfx.Play(SoundId.Hit);
        }

        /// <summary>Explosão (barril ou foguete): partículas escaladas pelo raio, tremor e vibração média.</summary>
        public static void Explosion(Vector3 position, float radius)
        {
            VfxManager vfx = VfxManager.Instance;
            if (vfx != null) vfx.Play(VfxType.Explosion, position, Mathf.Max(0.5f, radius / EXPLOSION_REFERENCE_RADIUS));
            Sfx.Play(SoundId.Explosion);

            // Um volley de foguetes são dezenas de explosões no mesmo instante: tremor e vibração saem uma vez só.
            if (Time.time < nextExplosionFeedback) return;
            nextExplosionFeedback = Time.time + EXPLOSION_FEEDBACK_INTERVAL;

            AddShake(EXPLOSION_SHAKE);
            Haptics.Pulse(HapticStrength.Medium);
        }

        /// <summary>Inimigo morreu.</summary>
        public static void Death(Vector3 position)
        {
            VfxManager vfx = VfxManager.Instance;
            if (vfx != null) vfx.Play(VfxType.Death, position);
            Sfx.Play(SoundId.EnemyDeath);
        }

        /// <summary>Boss derrotado: explosão grande, tremor forte e vibração forte.</summary>
        public static void BossDefeated(Vector3 position)
        {
            VfxManager vfx = VfxManager.Instance;
            if (vfx != null) vfx.Play(VfxType.BossDeath, position);
            Sfx.Play(SoundId.BossDeath);

            AddShake(BOSS_SHAKE);
            Haptics.Pulse(HapticStrength.Heavy);
        }

        /// <summary>A tropa atravessou um portão.</summary>
        public static void GateTaken(Vector3 position, bool favorable)
        {
            VfxManager vfx = VfxManager.Instance;
            if (vfx != null) vfx.Play(favorable ? VfxType.GateGood : VfxType.GateBad, position);
            Sfx.Play(favorable ? SoundId.GateGood : SoundId.GateBad);

            Haptics.Pulse(HapticStrength.Light);
        }

        /// <summary>Caixote de arma quebrado.</summary>
        public static void CrateBroken(Vector3 position)
        {
            VfxManager vfx = VfxManager.Instance;
            if (vfx != null) vfx.Play(VfxType.CrateBreak, position);
            Sfx.Play(SoundId.CrateBreak);
        }

        /// <summary>Número de dano sobre um alvo (o chamador já agrupa os acertos).</summary>
        public static void Damage(Vector3 position, float amount)
        {
            int value = Mathf.CeilToInt(amount);
            if (value <= 0) return;

            VfxManager vfx = VfxManager.Instance;
            if (vfx == null) return;

            position.y += POPUP_HEIGHT;
            bool big = value >= 100;
            vfx.ShowNumber(position, value, "{0}", big ? CRIT_COLOR : DAMAGE_COLOR, big ? 1.35f : 1f);
        }

        /// <summary>Ouro ganho, em amarelo.</summary>
        public static void Gold(Vector3 position, int amount)
        {
            if (amount <= 0) return;

            Sfx.Play(SoundId.Gold);

            VfxManager vfx = VfxManager.Instance;
            if (vfx == null) return;

            position.y += POPUP_HEIGHT + 0.5f;
            vfx.ShowNumber(position, amount, "+{0}", GOLD_COLOR, 1.15f);
        }

        /// <summary>Soldados perdidos: número vermelho sobre a tropa, tremor e vibração proporcionais.</summary>
        public static void SquadHurt(Vector3 position, int lost)
        {
            if (lost <= 0) return;

            Sfx.Play(SoundId.SquadHurt);

            VfxManager vfx = VfxManager.Instance;
            if (vfx != null)
            {
                position.y += 2.4f;
                vfx.ShowNumber(position, lost, "-{0}", LOSS_COLOR, 1.3f);
            }

            AddShake(Mathf.Clamp(0.12f + lost * 0.01f, 0f, 0.5f));
            Haptics.Pulse(lost >= 10 ? HapticStrength.Medium : HapticStrength.Light);
        }

        private static void AddShake(float amount)
        {
            CameraShake shake = CameraShake.Instance;
            if (shake != null) shake.AddTrauma(amount);
        }
    }
}
