using UnityEngine;

namespace Vanguard
{
    /// <summary>Regras puras do HUD de partida.</summary>
    public static class HudRules
    {
        /// <summary>Velocidade (fração por segundo) com que as barras alcançam o valor-alvo.</summary>
        public const float BAR_SPEED = 3f;

        /// <summary>Estados em que o HUD de partida aparece (jogando ou lutando contra o boss).</summary>
        public static bool IsVisible(GameState state)
        {
            return state == GameState.Playing || state == GameState.BossFight;
        }

        /// <summary>A barra de progresso até o boss vale só até o boss aparecer; depois entra a vida do boss.</summary>
        public static bool ShowsBossBar(GameState state)
        {
            return state == GameState.BossFight;
        }

        public static float ClampFill(float value)
        {
            return Mathf.Clamp01(value);
        }

        /// <summary>Move <paramref name="current"/> em direção a <paramref name="target"/> sem passar dele.</summary>
        public static float Smooth(float current, float target, float deltaTime)
        {
            return Mathf.MoveTowards(current, target, BAR_SPEED * deltaTime);
        }
    }
}
