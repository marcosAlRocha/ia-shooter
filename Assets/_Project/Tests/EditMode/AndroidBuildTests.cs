using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using Vanguard.EditorTools;

namespace Vanguard.Tests
{
    public class AndroidBuildTests
    {
        private static string ProjectFile(string relative)
        {
            return Path.GetFullPath(relative);
        }

        // ---------------------------------------------------------------- Keystore

        [Test]
        public void Keystore_FromEnvironment_Works()
        {
            var env = new System.Collections.Generic.Dictionary<string, string>
            {
                [KeystoreConfig.ENV_PATH] = "C:/keys/vanguard.keystore",
                [KeystoreConfig.ENV_STORE_PASS] = "storepw",
                [KeystoreConfig.ENV_ALIAS] = "vanguard",
                [KeystoreConfig.ENV_KEY_PASS] = "keypw"
            };

            bool ok = KeystoreConfig.TryRead(name => env.TryGetValue(name, out string v) ? v : null, null, out KeystoreConfig config, out string error);

            Assert.IsTrue(ok, error);
            Assert.AreEqual("C:/keys/vanguard.keystore", config.path);
            Assert.AreEqual("storepw", config.storePass);
            Assert.AreEqual("vanguard", config.alias);
            Assert.AreEqual("keypw", config.keyPass);
        }

        [Test]
        public void Keystore_FromPropertiesFile_IgnoresCommentsBlankLinesAndCrLf()
        {
            string text = "# minha chave\r\n\r\npath = C:/keys/vanguard.keystore\r\nstorePass=abc123\r\nalias=vanguard\r\n";

            bool ok = KeystoreConfig.TryRead(name => null, text, out KeystoreConfig config, out string error);

            Assert.IsTrue(ok, error);
            Assert.AreEqual("C:/keys/vanguard.keystore", config.path);
            Assert.AreEqual("abc123", config.storePass);
            Assert.AreEqual("vanguard", config.alias);
            Assert.AreEqual("abc123", config.keyPass, "sem keyPass, usa a senha do keystore");
        }

        [Test]
        public void Keystore_EnvironmentOverridesFile()
        {
            string text = "path=file.keystore\nstorePass=fromfile\nalias=fromfile";
            string Env(string name) => name == KeystoreConfig.ENV_STORE_PASS ? "fromenv" : null;

            Assert.IsTrue(KeystoreConfig.TryRead(Env, text, out KeystoreConfig config, out _));

            Assert.AreEqual("fromenv", config.storePass);
            Assert.AreEqual("file.keystore", config.path);
        }

        [Test]
        public void Keystore_Nothing_ReportsNotConfigured()
        {
            Assert.IsFalse(KeystoreConfig.TryRead(name => null, null, out KeystoreConfig config, out string error));
            Assert.IsNull(config);
            Assert.AreEqual("nenhum keystore configurado", error);
        }

        [Test]
        public void Keystore_Partial_SaysWhatIsMissing()
        {
            Assert.IsFalse(KeystoreConfig.TryRead(name => null, "path=x.keystore", out _, out string error));
            StringAssert.Contains("storePass", error);
            StringAssert.Contains("alias", error);
            StringAssert.DoesNotContain("path", error.Replace("faltam", ""));
        }

        [Test]
        public void ReadProperty_MatchesWholeKeyOnly()
        {
            Assert.IsNull(KeystoreConfig.ReadProperty("storePassword=x", "storePass"));
            Assert.AreEqual("x", KeystoreConfig.ReadProperty("storePass=x", "storePass"));
            Assert.IsNull(KeystoreConfig.ReadProperty(null, "path"));
        }

        // ---------------------------------------------------------------- Plano de build

        [Test]
        public void Release_ShipsOnlyTheMainScene_NeverTheStressScene()
        {
            string[] scenes = AndroidBuildPlan.Scenes(BuildFlavor.Release);

            Assert.AreEqual(new[] { AndroidBuildPlan.MAIN_SCENE }, scenes);
            CollectionAssert.DoesNotContain(scenes, AndroidBuildPlan.STRESS_SCENE);
        }

        [Test]
        public void DevStress_OpensStraightOnTheStressScene_WithProfiler()
        {
            Assert.AreEqual(new[] { AndroidBuildPlan.STRESS_SCENE }, AndroidBuildPlan.Scenes(BuildFlavor.DevStress));

            BuildOptions options = AndroidBuildPlan.Options(BuildFlavor.DevStress);
            Assert.IsTrue((options & BuildOptions.Development) != 0);
            Assert.IsTrue((options & BuildOptions.ConnectWithProfiler) != 0);
            Assert.AreEqual(BuildOptions.None, AndroidBuildPlan.Options(BuildFlavor.Release), "o release não é Development Build");
        }

        [Test]
        public void OutputPaths_AreUnderBuildsAndDistinguishTheFlavors()
        {
            string release = AndroidBuildPlan.OutputPath(BuildFlavor.Release, "0.1.0");
            string stress = AndroidBuildPlan.OutputPath(BuildFlavor.DevStress, "0.1.0");

            Assert.AreEqual("Builds/Android/ProjectVanguard-0.1.0.apk", release);
            Assert.AreEqual("Builds/Android/ProjectVanguard-0.1.0-stress-dev.apk", stress);
            Assert.AreNotEqual(release, stress);
        }

        [Test]
        public void BuildSettings_ListOnlyTheMainScene()
        {
            string[] enabled = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

            Assert.AreEqual(new[] { AndroidBuildPlan.MAIN_SCENE }, enabled, "a StressScene não pode entrar no APK de produção");
        }

        // ---------------------------------------------------------------- Player Settings

        [Test]
        public void PlayerSettings_AreSetForTheReferenceDevice()
        {
            NamedBuildTarget android = NamedBuildTarget.Android;

            Assert.AreEqual(UIOrientation.Portrait, PlayerSettings.defaultInterfaceOrientation);
            Assert.AreEqual(ScriptingImplementation.IL2CPP, PlayerSettings.GetScriptingBackend(android));
            Assert.AreEqual(AndroidArchitecture.ARM64, PlayerSettings.Android.targetArchitectures);
            Assert.AreEqual(AndroidSdkVersions.AndroidApiLevel26, PlayerSettings.Android.minSdkVersion);
            Assert.AreEqual("com.vanguard.projectvanguard", PlayerSettings.GetApplicationIdentifier(android));
            Assert.IsTrue(PlayerSettings.Android.optimizedFramePacing, "frame pacing otimizado para estabilizar 60 FPS");
            Assert.IsFalse(string.IsNullOrEmpty(PlayerSettings.bundleVersion));
            Assert.GreaterOrEqual(PlayerSettings.Android.bundleVersionCode, 1);
        }

        [Test]
        public void ProjectSettings_NeverStoreKeystoreSecrets()
        {
            string text = File.ReadAllText(ProjectFile("ProjectSettings/ProjectSettings.asset"));

            Assert.IsFalse(PlayerSettings.Android.useCustomKeystore, "o keystore só vale durante o build");
            StringAssert.IsMatch(@"androidUseCustomKeystore: 0", text);

            // Caminho e alias do keystore ficam vazios no arquivo versionado (as senhas nem são gravadas ali).
            StringAssert.IsMatch(@"AndroidKeystoreName:[ 	]*?
", text, "AndroidKeystoreName deve ficar vazio");
            StringAssert.IsMatch(@"AndroidKeyaliasName:[ 	]*?
", text, "AndroidKeyaliasName deve ficar vazio");
        }

        [Test]
        public void GitIgnore_ProtectsKeystoresAndBuilds()
        {
            string ignore = File.ReadAllText(ProjectFile(".gitignore"));

            StringAssert.Contains("*.keystore", ignore);
            StringAssert.Contains("keystore.properties", ignore);
            StringAssert.Contains("*.apk", ignore);
            StringAssert.Contains("/Builds/", ignore);
        }

        // ---------------------------------------------------------------- Ícone e splash

        [Test]
        public void BrandingArt_IsDeterministic_AndHasTheChevron()
        {
            Texture2D a = BrandingArt.Render(64, false);
            Texture2D b = BrandingArt.Render(64, false);
            Texture2D transparent = BrandingArt.Render(64, true);
            try
            {
                CollectionAssert.AreEqual(a.GetPixels32(), b.GetPixels32());

                // Cantos: opaco no ícone, transparente na logo do splash.
                Assert.AreEqual(255, a.GetPixel(1, 1).a * 255f, 1f);
                Assert.AreEqual(0f, transparent.GetPixel(1, 1).a, 1e-3f);

                // Ponto sobre o braço da divisa azul (0,46 / 0,40): opaco nos dois.
                int x = Mathf.RoundToInt(0.4635f * 64);
                int y = Mathf.RoundToInt(0.40f * 64);
                Assert.Greater(transparent.GetPixel(x, y).a, 0.9f);
            }
            finally
            {
                Object.DestroyImmediate(a);
                Object.DestroyImmediate(b);
                Object.DestroyImmediate(transparent);
            }
        }

        [Test]
        public void Icon_AndSplashLogo_AreImportedAndApplied()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(BrandingSetup.ICON_PATH);
            var logo = AssetDatabase.LoadAssetAtPath<Sprite>(BrandingSetup.SPLASH_PATH);
            Assert.NotNull(icon, "rode Vanguard/Setup/Branding");
            Assert.NotNull(logo, "a logo do splash deve ser um Sprite");
            Assert.AreEqual(BrandingSetup.ICON_SIZE, icon.width);
            Assert.AreEqual(BrandingSetup.ICON_SIZE, icon.height);

            Texture2D[] icons = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Application);
            Assert.IsTrue(icons.Length > 0 && icons[0] == icon, "o ícone padrão do jogo deve ser o AppIcon");

            Assert.IsFalse(PlayerSettings.SplashScreen.showUnityLogo);
            Assert.AreEqual(1, PlayerSettings.SplashScreen.logos.Length);
            Assert.AreEqual(logo, PlayerSettings.SplashScreen.logos[0].logo);
        }

        // ---------------------------------------------------------------- Qualidade

        [Test]
        public void MobileQuality_IsTunedForSixtyFps()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(QualitySetup.MOBILE_ASSET);
            Assert.NotNull(asset);
            SerializedObject so = new SerializedObject(asset);

            Assert.IsFalse(so.FindProperty("m_SupportsHDR").boolValue, "HDR custa banda de memória em celular");
            Assert.AreEqual(1, so.FindProperty("m_MSAA").intValue, "sem MSAA");
            Assert.AreEqual(QualitySetup.RENDER_SCALE, so.FindProperty("m_RenderScale").floatValue, 1e-4f);
            Assert.AreEqual(QualitySetup.SHADOW_DISTANCE, so.FindProperty("m_ShadowDistance").floatValue, 1e-4f);
            Assert.AreEqual(1, so.FindProperty("m_ShadowCascadeCount").intValue);
            Assert.AreEqual(QualitySetup.SHADOW_RESOLUTION, so.FindProperty("m_MainLightShadowmapResolution").intValue);
            Assert.IsFalse(so.FindProperty("m_SoftShadowsSupported").boolValue);
        }

        [Test]
        public void Android_UsesTheMobileQualityLevel_WithoutVSync()
        {
            string[] names = QualitySettings.names;
            Assert.AreEqual("Mobile", names[0], "o nível 0 é o Mobile");

            // O nível padrão do Android (ProjectSettings) é o 0: o Mobile.
            string settings = File.ReadAllText(ProjectFile("ProjectSettings/QualitySettings.asset"));
            StringAssert.Contains("Android: 0", settings);

            int previous = QualitySettings.GetQualityLevel();
            try
            {
                QualitySettings.SetQualityLevel(0, false);
                Assert.AreEqual(0, QualitySettings.vSyncCount, "o ritmo vem de Application.targetFrameRate, sem VSync");
            }
            finally
            {
                QualitySettings.SetQualityLevel(previous, false);
            }
        }
    }
}
