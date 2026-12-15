using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Vanguard/Art/Generate Models (Blender): roda os scripts bpy em headless e reimporta os FBX.
    /// Vanguard/Setup/Models: cria o material de Vertex Colors, reimporta os FBX e relata medidas reais.
    /// </summary>
    public static class ModelSetup
    {
        private const string BLENDER_SCRIPT = "Assets/_Project/Art/Blender/generate_models.py";
        private const string BLENDER_PREF = "Vanguard.BlenderPath";

        public static readonly string[] MODEL_NAMES =
        {
            "Soldier", "Zombie", "ZombieArmored", "Boss_Brute", "Boss_Tank", "Boss_Colossus",
            "Barrel", "WeaponCrate", "ConcreteBlock", "TrackSegment", "Cone", "Barrier"
        };

        [MenuItem("Vanguard/Art/Generate Models (Blender)")]
        public static void GenerateModels()
        {
            string blender = FindBlender();
            if (blender == null)
            {
                Debug.LogError("[Vanguard] Blender não encontrado. Instale o Blender ou defina a variável BLENDER_PATH " +
                               "(ou EditorPrefs 'Vanguard.BlenderPath') com o caminho do blender.exe.");
                return;
            }

            string script = Path.GetFullPath(BLENDER_SCRIPT);
            string output = Path.GetFullPath("Assets/_Project/Art/Models");

            ProcessStartInfo info = new ProcessStartInfo(blender, $"-b --factory-startup -P \"{script}\" -- \"{output}\"")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using (Process process = Process.Start(info))
            {
                string log = process.StandardOutput.ReadToEnd();
                string errors = process.StandardError.ReadToEnd();
                process.WaitForExit();

                foreach (string line in log.Split('\n'))
                {
                    if (line.StartsWith("MODEL")) Debug.Log($"[Vanguard] {line.Trim()}");
                }

                if (process.ExitCode != 0 || !log.Contains("MODELS_DONE"))
                {
                    Debug.LogError($"[Vanguard] Blender falhou (código {process.ExitCode}):\n{errors}\n{log}");
                    return;
                }
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            Debug.Log("[Vanguard] Modelos gerados e importados.");
        }

        [MenuItem("Vanguard/Setup/Models")]
        public static void Apply()
        {
            Material material = ModelSkins.EnsureMaterial();
            if (material == null)
            {
                Debug.LogError("[Vanguard] Shader Vanguard/VertexColorLit não encontrado.");
                return;
            }

            foreach (string name in MODEL_NAMES)
            {
                string path = ModelSkins.ModelPath(name);
                if (!File.Exists(path))
                {
                    Debug.LogWarning($"[Vanguard] FBX ausente: {path}. Rode Vanguard/Art/Generate Models (Blender).");
                    continue;
                }

                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                ReportModel(name, path);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[Vanguard] Setup dos modelos concluído (material de Vertex Colors e importação).");
        }

        private static void ReportModel(string name, string path)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            MeshFilter filter = model != null ? model.GetComponentInChildren<MeshFilter>() : null;
            if (filter == null || filter.sharedMesh == null)
            {
                Debug.LogError($"[Vanguard] {name}: FBX sem mesh.");
                return;
            }

            Mesh mesh = filter.sharedMesh;
            Bounds b = mesh.bounds;
            Debug.Log($"[Vanguard] MODELINFO {name} tris={mesh.GetIndexCount(0) / 3} verts={mesh.vertexCount} " +
                      $"size=({b.size.x:0.00}, {b.size.y:0.00}, {b.size.z:0.00}) center=({b.center.x:0.00}, {b.center.y:0.00}, {b.center.z:0.00}) " +
                      $"nodeRot={filter.transform.localRotation.eulerAngles} nodeScale={filter.transform.localScale}");
        }

        private static string FindBlender()
        {
            string fromEnv = Environment.GetEnvironmentVariable("BLENDER_PATH");
            if (!string.IsNullOrEmpty(fromEnv) && File.Exists(fromEnv)) return fromEnv;

            string fromPrefs = EditorPrefs.GetString(BLENDER_PREF, "");
            if (!string.IsNullOrEmpty(fromPrefs) && File.Exists(fromPrefs)) return fromPrefs;

            string foundation = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Blender Foundation");
            if (!Directory.Exists(foundation)) return null;

            string[] versions = Directory.GetDirectories(foundation, "Blender *");
            Array.Sort(versions, StringComparer.Ordinal);
            for (int i = versions.Length - 1; i >= 0; i--)
            {
                string exe = Path.Combine(versions[i], "blender.exe");
                if (File.Exists(exe)) return exe;
            }

            return null;
        }
    }
}
