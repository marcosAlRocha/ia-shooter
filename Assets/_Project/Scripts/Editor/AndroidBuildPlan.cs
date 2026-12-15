using System;
using UnityEditor;

namespace Vanguard.EditorTools
{
    /// <summary>Os dois sabores de build Android.</summary>
    public enum BuildFlavor
    {
        /// <summary>O jogo (só a MainScene), build de produção.</summary>
        Release = 0,

        /// <summary>Development Build que abre direto na StressScene, com o Profiler conectado (teste de 60 FPS em aparelho).</summary>
        DevStress = 1
    }

    /// <summary>Credenciais do keystore de release. Nunca vão para o git: vêm de variáveis de ambiente ou de <c>keystore.properties</c>.</summary>
    public sealed class KeystoreConfig
    {
        public const string ENV_PATH = "VANGUARD_KEYSTORE_PATH";
        public const string ENV_STORE_PASS = "VANGUARD_KEYSTORE_PASS";
        public const string ENV_ALIAS = "VANGUARD_KEY_ALIAS";
        public const string ENV_KEY_PASS = "VANGUARD_KEY_PASS";

        public string path;
        public string storePass;
        public string alias;
        public string keyPass;

        /// <summary>
        /// Lê a configuração: cada campo vem da variável de ambiente (se definida) ou do texto de
        /// <c>keystore.properties</c> (<c>path=</c>, <c>storePass=</c>, <c>alias=</c>, <c>keyPass=</c>). Se faltar a senha
        /// da chave, usa a do keystore. Retorna false e explica o que falta em <paramref name="error"/>.
        /// </summary>
        public static bool TryRead(Func<string, string> environment, string propertiesText, out KeystoreConfig config, out string error)
        {
            config = null;
            error = null;

            string Pick(string envName, string propName)
            {
                string fromEnv = environment?.Invoke(envName);
                if (!string.IsNullOrEmpty(fromEnv)) return fromEnv;
                return ReadProperty(propertiesText, propName);
            }

            string path = Pick(ENV_PATH, "path");
            string storePass = Pick(ENV_STORE_PASS, "storePass");
            string alias = Pick(ENV_ALIAS, "alias");
            string keyPass = Pick(ENV_KEY_PASS, "keyPass");

            if (string.IsNullOrEmpty(path) && string.IsNullOrEmpty(storePass) && string.IsNullOrEmpty(alias))
            {
                error = "nenhum keystore configurado";
                return false;
            }

            string missing = "";
            if (string.IsNullOrEmpty(path)) missing += " path";
            if (string.IsNullOrEmpty(storePass)) missing += " storePass";
            if (string.IsNullOrEmpty(alias)) missing += " alias";
            if (missing.Length > 0)
            {
                error = "keystore incompleto, faltam:" + missing;
                return false;
            }

            config = new KeystoreConfig
            {
                path = path,
                storePass = storePass,
                alias = alias,
                keyPass = string.IsNullOrEmpty(keyPass) ? storePass : keyPass
            };
            return true;
        }

        /// <summary>Valor de uma chave <c>nome=valor</c> (ignora linhas em branco e comentários <c>#</c>).</summary>
        public static string ReadProperty(string text, string key)
        {
            if (string.IsNullOrEmpty(text)) return null;

            foreach (string rawLine in text.Split('\n'))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line[0] == '#') continue;

                int equals = line.IndexOf('=');
                if (equals <= 0) continue;
                if (!string.Equals(line.Substring(0, equals).Trim(), key, StringComparison.Ordinal)) continue;

                return line.Substring(equals + 1).Trim();
            }

            return null;
        }
    }

    /// <summary>Decisões puras do build Android (cenas, saída, opções), separadas do uso da API de build para serem testáveis.</summary>
    public static class AndroidBuildPlan
    {
        public const string OUTPUT_FOLDER = "Builds/Android";
        public const string MAIN_SCENE = "Assets/_Project/Scenes/MainScene.unity";
        public const string STRESS_SCENE = "Assets/_Project/Scenes/StressScene.unity";

        /// <summary>Cenas do build. O release leva só a MainScene: a cena de stress nunca vai para o APK de produção.</summary>
        public static string[] Scenes(BuildFlavor flavor)
        {
            return flavor == BuildFlavor.DevStress ? new[] { STRESS_SCENE } : new[] { MAIN_SCENE };
        }

        public static string OutputPath(BuildFlavor flavor, string version)
        {
            string suffix = flavor == BuildFlavor.DevStress ? "-stress-dev" : "";
            return $"{OUTPUT_FOLDER}/ProjectVanguard-{version}{suffix}.apk";
        }

        public static BuildOptions Options(BuildFlavor flavor)
        {
            return flavor == BuildFlavor.DevStress
                ? BuildOptions.Development | BuildOptions.ConnectWithProfiler
                : BuildOptions.None;
        }
    }
}
