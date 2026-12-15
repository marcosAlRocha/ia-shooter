using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Build do APK Android por script (Issue 6.2). Menus: <c>Vanguard/Build/Android</c> (produção) e
    /// <c>Vanguard/Build/Android (Dev + Stress)</c> (Development Build na cena de stress, com o Profiler conectado,
    /// para medir 60 FPS e GC em aparelho). Em batch: <c>-executeMethod Vanguard.EditorTools.AndroidBuild.BuildReleaseBatch</c>
    /// (ou <c>BuildDevStressBatch</c>), que sai com código diferente de zero se o build falhar.
    /// O APK vai para <c>Builds/Android/</c> (fora do git). O keystore de release vem de variáveis de ambiente ou de
    /// <c>keystore.properties</c> (ver ANDROID_BUILD.md) e é aplicado só durante o build: nada de senha ou caminho
    /// fica salvo nos Project Settings.
    /// </summary>
    public static class AndroidBuild
    {
        private const string PROPERTIES_FILE = "keystore.properties";

        // Valores do Player Settings antes de aplicar o keystore: o build só mexe neles se houver keystore e os devolve no fim.
        private static bool keystoreApplied;
        private static bool originalUseCustom;
        private static string originalName;
        private static string originalStorePass;
        private static string originalAlias;
        private static string originalKeyPass;

        [MenuItem("Vanguard/Build/Android")]
        public static void BuildRelease()
        {
            Build(BuildFlavor.Release);
        }

        [MenuItem("Vanguard/Build/Android (Dev + Stress)")]
        public static void BuildDevStress()
        {
            Build(BuildFlavor.DevStress);
        }

        /// <summary>Entrada para batchmode (sem -quit).</summary>
        public static void BuildReleaseBatch()
        {
            EditorApplication.Exit(Build(BuildFlavor.Release) ? 0 : 1);
        }

        /// <summary>Entrada para batchmode (sem -quit).</summary>
        public static void BuildDevStressBatch()
        {
            EditorApplication.Exit(Build(BuildFlavor.DevStress) ? 0 : 1);
        }

        /// <summary>Gera o APK do sabor pedido. Retorna true se o build foi bem-sucedido.</summary>
        public static bool Build(BuildFlavor flavor)
        {
            string[] scenes = AndroidBuildPlan.Scenes(flavor);
            foreach (string scene in scenes)
            {
                if (!File.Exists(scene))
                {
                    string hint = flavor == BuildFlavor.DevStress ? "Vanguard/Setup/Stress" : "Vanguard/Setup/Project";
                    Debug.LogError($"[Vanguard] Cena ausente: {scene}. Rode {hint}.");
                    return false;
                }
            }

            // Garante retrato, IL2CPP, ARM64 e o alvo Android (idempotente).
            PlayerSettingsSetup.Apply();
            EditorUserBuildSettings.buildAppBundle = false;

            string output = AndroidBuildPlan.OutputPath(flavor, PlayerSettings.bundleVersion);
            Directory.CreateDirectory(AndroidBuildPlan.OUTPUT_FOLDER);

            bool signedWithKeystore = flavor == BuildFlavor.Release && TryApplyKeystore();
            if (flavor == BuildFlavor.Release && !signedWithKeystore)
            {
                Debug.LogWarning("[Vanguard] Sem keystore de release: o APK será assinado com a chave de debug (serve para instalar e testar, " +
                                 "não para a loja). Veja ANDROID_BUILD.md.");
            }

            try
            {
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = AndroidBuildPlan.Options(flavor)
                });

                BuildSummary summary = report.summary;
                if (summary.result != BuildResult.Succeeded)
                {
                    Debug.LogError($"[Vanguard] Build Android falhou ({summary.result}): {summary.totalErrors} erro(s). Veja o Console.");
                    return false;
                }

                // summary.totalSize soma tudo que o build produziu (inclui intermediários): o que importa é o tamanho do APK.
                double megabytes = new FileInfo(output).Length / (1024.0 * 1024.0);
                Debug.Log($"[Vanguard] APK gerado: {output} ({megabytes:F1} MB, {summary.totalTime.TotalSeconds:F0} s, " +
                          $"{(signedWithKeystore ? "keystore de release" : "chave de debug")}, {flavor}).");
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Vanguard] Build Android falhou: {exception.Message}");
                return false;
            }
            finally
            {
                ClearKeystore();
            }
        }

        /// <summary>Aplica o keystore de release (se configurado) ao Player Settings, só durante o build.</summary>
        private static bool TryApplyKeystore()
        {
            string properties = File.Exists(PROPERTIES_FILE) ? File.ReadAllText(PROPERTIES_FILE) : null;
            if (!KeystoreConfig.TryRead(Environment.GetEnvironmentVariable, properties, out KeystoreConfig config, out string error))
            {
                if (error != "nenhum keystore configurado") Debug.LogError($"[Vanguard] {error}.");
                return false;
            }

            if (!File.Exists(config.path))
            {
                Debug.LogError($"[Vanguard] Arquivo de keystore não encontrado: {config.path}");
                return false;
            }

            originalUseCustom = PlayerSettings.Android.useCustomKeystore;
            originalName = PlayerSettings.Android.keystoreName;
            originalStorePass = PlayerSettings.Android.keystorePass;
            originalAlias = PlayerSettings.Android.keyaliasName;
            originalKeyPass = PlayerSettings.Android.keyaliasPass;
            keystoreApplied = true;

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = config.path;
            PlayerSettings.Android.keystorePass = config.storePass;
            PlayerSettings.Android.keyaliasName = config.alias;
            PlayerSettings.Android.keyaliasPass = config.keyPass;
            return true;
        }

        /// <summary>Devolve o Player Settings ao que era antes do build. Sem keystore aplicado, não toca em nada (não suja o ProjectSettings).</summary>
        private static void ClearKeystore()
        {
            if (!keystoreApplied) return;

            PlayerSettings.Android.useCustomKeystore = originalUseCustom;
            PlayerSettings.Android.keystoreName = originalName;
            PlayerSettings.Android.keystorePass = originalStorePass;
            PlayerSettings.Android.keyaliasName = originalAlias;
            PlayerSettings.Android.keyaliasPass = originalKeyPass;
            keystoreApplied = false;
        }
    }
}
