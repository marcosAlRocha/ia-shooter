using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Configura Player Settings para Android (retrato fixo, IL2CPP, ARM64).
    /// Idempotente: pode ser executado várias vezes.
    /// </summary>
    public static class PlayerSettingsSetup
    {
        private const string COMPANY_NAME = "Vanguard";
        private const string PRODUCT_NAME = "Project Vanguard";
        private const string BUNDLE_ID = "com.vanguard.projectvanguard";
        private const AndroidSdkVersions MIN_SDK = AndroidSdkVersions.AndroidApiLevel26;

        [MenuItem("Vanguard/Setup/Player Settings")]
        public static void Apply()
        {
            PlayerSettings.companyName = COMPANY_NAME;
            PlayerSettings.productName = PRODUCT_NAME;

            NamedBuildTarget android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, BUNDLE_ID);

            // Retrato fixo.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // Android: IL2CPP + ARM64.
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = MIN_SDK;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            // Frame pacing otimizado para estabilizar 60 FPS no Android.
            PlayerSettings.Android.optimizedFramePacing = true;

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[Vanguard] Player Settings aplicados (Android, retrato, IL2CPP, ARM64).");
        }
    }
}
