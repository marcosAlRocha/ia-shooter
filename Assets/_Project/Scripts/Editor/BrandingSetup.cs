using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Menu Vanguard/Setup/Branding: gera o ícone e a logo do splash por código (<see cref="BrandingArt"/>), importa
    /// os PNGs e aplica ao Player Settings (ícone padrão e splash com a logo do jogo, sem o logo da Unity quando a
    /// licença permite). Idempotente.
    /// </summary>
    public static class BrandingSetup
    {
        public const string FOLDER = "Assets/_Project/Art/Branding";
        public const string ICON_PATH = FOLDER + "/AppIcon.png";
        public const string SPLASH_PATH = FOLDER + "/SplashLogo.png";
        public const int ICON_SIZE = 512;
        private static readonly Color SPLASH_BACKGROUND = new Color(0.03f, 0.06f, 0.14f, 1f);

        [MenuItem("Vanguard/Setup/Branding")]
        public static void Apply()
        {
            EnsureFolder();

            Write(ICON_PATH, BrandingArt.Render(ICON_SIZE, false));
            Write(SPLASH_PATH, BrandingArt.Render(ICON_SIZE, true));
            AssetDatabase.Refresh();

            ConfigureImporter(ICON_PATH, TextureImporterType.Default);
            ConfigureImporter(SPLASH_PATH, TextureImporterType.Sprite);

            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(ICON_PATH);
            Sprite logo = AssetDatabase.LoadAssetAtPath<Sprite>(SPLASH_PATH);

            // Ícone padrão: a Unity gera os tamanhos do Android (inclusive o redondo e o adaptativo) a partir dele.
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Application);

            // Splash do jogo: logo sobre o azul-marinho, sem o logo da Unity.
            PlayerSettings.SplashScreen.show = true;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = SPLASH_BACKGROUND;
            PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.AllSequential;
            PlayerSettings.SplashScreen.logos = new[] { PlayerSettings.SplashScreenLogo.Create(2f, logo) };

            AssetDatabase.SaveAssets();
            Debug.Log("[Vanguard] Ícone e splash aplicados (Art/Branding).");
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(FOLDER)) AssetDatabase.CreateFolder("Assets/_Project/Art", "Branding");
        }

        private static void Write(string assetPath, Texture2D texture)
        {
            string full = Path.GetFullPath(assetPath);
            File.WriteAllBytes(full, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        private static void ConfigureImporter(string assetPath, TextureImporterType type)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            importer.textureType = type;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = ICON_SIZE;
            if (type == TextureImporterType.Sprite) importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }
    }
}
