using UnityEngine;

namespace Vanguard
{
    /// <summary>Ajusta o RectTransform à área segura da tela (notch e cantos arredondados). Aplica ao ativar, sem Update.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private void OnEnable()
        {
            Apply();
        }

        /// <summary>Converte a área segura (pixels) em âncoras normalizadas.</summary>
        public static void ToAnchors(Rect safe, int screenWidth, int screenHeight, out Vector2 min, out Vector2 max)
        {
            if (screenWidth <= 0 || screenHeight <= 0)
            {
                min = Vector2.zero;
                max = Vector2.one;
                return;
            }

            min = new Vector2(safe.xMin / screenWidth, safe.yMin / screenHeight);
            max = new Vector2(safe.xMax / screenWidth, safe.yMax / screenHeight);
        }

        public void Apply()
        {
            RectTransform rect = (RectTransform)transform;
            ToAnchors(Screen.safeArea, Screen.width, Screen.height, out Vector2 min, out Vector2 max);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
