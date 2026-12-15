using UnityEditor;
using UnityEngine;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Menu Vanguard/Setup/Quality: ajusta o URP Mobile (o nível que o Android usa) para o alvo de 60 FPS em
    /// aparelho de faixa média. Os valores abaixo são o ponto de partida conservador, antes de medir em aparelho
    /// (PROFILER_CHECKLIST.md): HDR desligado (buffer de cor de 16 bits custa banda de memória), sombras só do que
    /// aparece na pista e sem sombra suave, resolução interna a 80%. Idempotente.
    /// </summary>
    public static class QualitySetup
    {
        public const string MOBILE_ASSET = "Assets/Settings/Mobile_RPAsset.asset";

        /// <summary>Fração da resolução nativa em que a cena é desenhada (a interface continua nítida).</summary>
        public const float RENDER_SCALE = 0.8f;

        /// <summary>Distância das sombras (m). A pista visível tem ~40 m, mas a ação fica perto da tropa.</summary>
        public const float SHADOW_DISTANCE = 35f;

        public const int SHADOW_RESOLUTION = 1024;

        [MenuItem("Vanguard/Setup/Quality")]
        public static void Apply()
        {
            ScriptableObject asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(MOBILE_ASSET); // o assembly do Editor não referencia o URP
            if (asset == null)
            {
                Debug.LogError($"[Vanguard] {MOBILE_ASSET} ausente: rode Vanguard/Setup/Project antes.");
                return;
            }

            // Pelo SerializedObject, sem depender do tipo do URP.
            SerializedObject so = new SerializedObject(asset);
            so.FindProperty("m_SupportsHDR").boolValue = false;
            so.FindProperty("m_MSAA").intValue = 1; // 1 = sem MSAA
            so.FindProperty("m_RenderScale").floatValue = RENDER_SCALE;
            so.FindProperty("m_ShadowDistance").floatValue = SHADOW_DISTANCE;
            so.FindProperty("m_ShadowCascadeCount").intValue = 1;
            so.FindProperty("m_MainLightShadowmapResolution").intValue = SHADOW_RESOLUTION;
            so.FindProperty("m_SoftShadowsSupported").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log("[Vanguard] Qualidade Mobile ajustada (HDR off, MSAA off, escala 0,8, sombras 35 m / 1024 / 1 cascata / sem sombra suave).");
        }
    }
}
