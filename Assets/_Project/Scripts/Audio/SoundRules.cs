using UnityEngine;

namespace Vanguard
{
    /// <summary>Regras puras do áudio: faixa de pitch e qual som de tiro cada arma usa.</summary>
    public static class SoundRules
    {
        /// <summary>Faixa de pitch aleatório (backlog 4.3): tira a sensação de repetição dos sons.</summary>
        public const float PITCH_MIN = 0.95f;

        public const float PITCH_MAX = 1.05f;

        /// <summary>Converte um sorteio em [0,1] para o pitch dentro da faixa.</summary>
        public static float PitchFromUnit(float unit)
        {
            return Mathf.Lerp(PITCH_MIN, PITCH_MAX, Mathf.Clamp01(unit));
        }

        /// <summary>Pitch final: sorteio na faixa mais um deslocamento opcional, sempre entre 0,5 e 2.</summary>
        public static float Pitch(float unit, float offset)
        {
            return Mathf.Clamp(PitchFromUnit(unit) + offset, 0.5f, 2f);
        }

        /// <summary>
        /// Som de tiro da arma, deduzido dos dados: área = foguete, dispersão aleatória = minigun,
        /// vários projéteis = shotgun, senão rifle. Assim um preset novo já sai com som sem tocar em asset.
        /// </summary>
        public static SoundId ShotFor(WeaponDataSO weapon)
        {
            if (weapon == null) return SoundId.ShotRifle;
            if (weapon.splashRadius > 0f) return SoundId.ShotRocket;
            if (weapon.spreadMode == SpreadMode.Random && weapon.spreadAngle > 0f) return SoundId.ShotMinigun;
            if (weapon.projectileCount > 1) return SoundId.ShotShotgun;
            return SoundId.ShotRifle;
        }
    }
}
