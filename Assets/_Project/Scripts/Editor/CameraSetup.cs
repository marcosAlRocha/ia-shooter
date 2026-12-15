using UnityEditor;
using UnityEngine;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Menu Vanguard/Setup/Camera: acrescenta o <see cref="CameraAspectFitter"/> ao prefab da câmera principal
    /// (Issue 6.5). Idempotente. As cenas que usam o prefab (MainScene e StressScene) herdam a mudança.
    /// </summary>
    public static class CameraSetup
    {
        public const string CAMERA_PREFAB_PATH = "Assets/_Project/Prefabs/Core/MainCamera.prefab";

        [MenuItem("Vanguard/Setup/Camera")]
        public static void Apply()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(CAMERA_PREFAB_PATH) == null)
            {
                Debug.LogError("[Vanguard] MainCamera.prefab ausente: rode Vanguard/Setup/Project antes.");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(CAMERA_PREFAB_PATH);
            try
            {
                if (root.GetComponent<CameraAspectFitter>() == null) root.AddComponent<CameraAspectFitter>();
                PrefabUtility.SaveAsPrefabAsset(root, CAMERA_PREFAB_PATH);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            Debug.Log("[Vanguard] Câmera com enquadramento automático (CameraAspectFitter).");
        }
    }
}
