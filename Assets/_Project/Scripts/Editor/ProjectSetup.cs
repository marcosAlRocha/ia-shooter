using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Menu Vanguard/Setup/Project: cria layers, tags, matriz de colisão, prefab da câmera
    /// e a MainScene. Idempotente: pode rodar várias vezes sem duplicar nada.
    /// </summary>
    public static class ProjectSetup
    {
        public const string LAYER_SQUAD = ProjectLayers.SQUAD;
        public const string LAYER_GATES = ProjectLayers.GATES;
        public const string LAYER_ENEMIES = ProjectLayers.ENEMIES;
        public const string LAYER_OBSTACLES = ProjectLayers.OBSTACLES;
        public const string LAYER_PICKUPS = ProjectLayers.PICKUPS;
        public const string LAYER_PROJECTILES = ProjectLayers.PROJECTILES;

        // Barris e caixotes usam a layer Obstacles e se diferenciam por tag.
        public const string TAG_BARREL = "Barrel";
        public const string TAG_CRATE = "Crate";

        private const string SCENE_PATH = "Assets/_Project/Scenes/MainScene.unity";
        private const string CAMERA_PREFAB_PATH = "Assets/_Project/Prefabs/Core/MainCamera.prefab";
        private const string TEMPLATE_SCENE_PATH = "Assets/Scenes/SampleScene.unity";

        // Câmera top-down angulada: pitch 50°, FOV vertical 45°, visão da pista X = -4.5..+4.5 em retrato.
        private const float CAMERA_PITCH = 50f;
        private const float CAMERA_FOV = 45f;
        private static readonly Vector3 CAMERA_POSITION = new Vector3(0f, 16.1f, -8.5f);

        private static readonly string[] CUSTOM_LAYERS =
        {
            LAYER_SQUAD, LAYER_GATES, LAYER_ENEMIES, LAYER_OBSTACLES, LAYER_PICKUPS, LAYER_PROJECTILES
        };

        // Pares que DEVEM colidir (CLAUDE.md §4.C). Todo o resto é ignorado.
        private static readonly string[][] COLLIDING_PAIRS =
        {
            new[] { LAYER_SQUAD, LAYER_GATES },
            new[] { LAYER_SQUAD, LAYER_ENEMIES },
            new[] { LAYER_SQUAD, LAYER_OBSTACLES },
            new[] { LAYER_SQUAD, LAYER_PICKUPS },
            new[] { LAYER_PROJECTILES, LAYER_ENEMIES },
            new[] { LAYER_PROJECTILES, LAYER_GATES },
            new[] { LAYER_PROJECTILES, LAYER_OBSTACLES },
        };

        [MenuItem("Vanguard/Setup/Project")]
        public static void Apply()
        {
            EnsureLayers();
            EnsureTags();
            ConfigureCollisionMatrix();
            EnsureFolder("Assets/_Project/Prefabs/Core");
            EnsureFolder("Assets/_Project/Scenes");
            CreateCameraPrefab();
            CreateMainScene();
            TrySetGameViewSize(1080, 1920);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Vanguard] Setup do projeto concluído (layers, matriz, câmera, MainScene).");
        }

        // ---------------------------------------------------------------- Layers & Tags

        private static SerializedObject LoadTagManager()
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            return new SerializedObject(assets[0]);
        }

        private static void EnsureLayers()
        {
            SerializedObject tagManager = LoadTagManager();
            SerializedProperty layers = tagManager.FindProperty("layers");

            foreach (string layerName in CUSTOM_LAYERS)
            {
                if (LayerMask.NameToLayer(layerName) >= 0) continue;

                bool placed = false;
                for (int i = 8; i < layers.arraySize; i++)
                {
                    SerializedProperty slot = layers.GetArrayElementAtIndex(i);
                    if (string.IsNullOrEmpty(slot.stringValue))
                    {
                        slot.stringValue = layerName;
                        placed = true;
                        break;
                    }
                }

                if (!placed) Debug.LogError($"[Vanguard] Sem slot livre para a layer '{layerName}'.");
            }

            tagManager.ApplyModifiedProperties();
        }

        private static void EnsureTags()
        {
            SerializedObject tagManager = LoadTagManager();
            SerializedProperty tags = tagManager.FindProperty("tags");

            foreach (string tag in new[] { TAG_BARREL, TAG_CRATE })
            {
                bool exists = false;
                for (int i = 0; i < tags.arraySize; i++)
                {
                    if (tags.GetArrayElementAtIndex(i).stringValue == tag) { exists = true; break; }
                }

                if (exists) continue;
                tags.InsertArrayElementAtIndex(tags.arraySize);
                tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
            }

            tagManager.ApplyModifiedProperties();
        }

        // ---------------------------------------------------------------- Matriz de colisão

        private static void ConfigureCollisionMatrix()
        {
            // Começa ignorando tudo entre as 32 layers e reabilita só os pares permitidos.
            uint[] matrix = new uint[32];

            foreach (string[] pair in COLLIDING_PAIRS)
            {
                int a = LayerMask.NameToLayer(pair[0]);
                int b = LayerMask.NameToLayer(pair[1]);
                if (a < 0 || b < 0)
                {
                    Debug.LogError($"[Vanguard] Layer ausente para o par {pair[0]}/{pair[1]}.");
                    continue;
                }

                matrix[a] |= 1u << b;
                matrix[b] |= 1u << a;
            }

            // Default continua colidindo com Default (útil para o chão/cenário simples e testes).
            matrix[0] |= 1u;

            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/DynamicsManager.asset");
            SerializedObject dynamics = new SerializedObject(assets[0]);
            SerializedProperty matrixProp = dynamics.FindProperty("m_LayerCollisionMatrix");

            for (int i = 0; i < 32 && i < matrixProp.arraySize; i++)
            {
                matrixProp.GetArrayElementAtIndex(i).longValue = matrix[i];
            }

            dynamics.ApplyModifiedProperties();
        }

        // ---------------------------------------------------------------- Prefab da câmera

        private static void CreateCameraPrefab()
        {
            GameObject cameraObject = new GameObject("MainCamera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetPositionAndRotation(CAMERA_POSITION, Quaternion.Euler(CAMERA_PITCH, 0f, 0f));

            Camera cam = cameraObject.AddComponent<Camera>();
            cam.orthographic = false;
            cam.fieldOfView = CAMERA_FOV;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 80f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.08f, 0.12f);
            cam.allowHDR = false;
            cam.allowMSAA = false;

            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<CameraFollowZ>(); // sem alvo = câmera fixa (treadmill)
            cameraObject.AddComponent<CameraShake>();   // tremor leve (Issue 4.2)
            cameraObject.AddComponent<CameraAspectFitter>(); // pista inteira visível em qualquer proporção (Issue 6.5)

            PrefabUtility.SaveAsPrefabAsset(cameraObject, CAMERA_PREFAB_PATH);
            UnityEngine.Object.DestroyImmediate(cameraObject);
        }

        // ---------------------------------------------------------------- Cena

        private static void CreateMainScene()
        {
            // Idempotência: não recria a cena se ela já existe (preserva managers e ajustes feitos depois).
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SCENE_PATH) != null)
            {
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SCENE_PATH, true) };
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject cameraPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CAMERA_PREFAB_PATH);
            GameObject cameraInstance = (GameObject)PrefabUtility.InstantiatePrefab(cameraPrefab, scene);
            cameraInstance.name = "MainCamera";

            GameObject lightObject = new GameObject("Directional Light");
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            Light directional = lightObject.AddComponent<Light>();
            directional.type = LightType.Directional;
            directional.intensity = 1.1f;
            directional.shadows = LightShadows.None; // Mobile 60 FPS: sem sombras em tempo real.

            // Raízes organizacionais. Os managers (GameManager, PoolManager...) entram aqui nas próximas issues.
            new GameObject("--- Managers ---");
            new GameObject("--- Environment ---");
            new GameObject("--- Gameplay ---");

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.65f);

            EditorSceneManager.SaveScene(scene, SCENE_PATH);

            // Build Settings: só a MainScene; a SampleScene do template é removida.
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SCENE_PATH, true) };
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TEMPLATE_SCENE_PATH) != null)
            {
                AssetDatabase.DeleteAsset(TEMPLATE_SCENE_PATH);
            }
        }

        // ---------------------------------------------------------------- Utilidades

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string name = System.IO.Path.GetFileName(path);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        /// <summary>
        /// Seleciona uma resolução fixa na Game View via reflexão (API interna).
        /// Falha silenciosa: é apenas conveniência de Editor.
        /// </summary>
        private static void TrySetGameViewSize(int width, int height)
        {
            try
            {
                Type sizesType = Type.GetType("UnityEditor.GameViewSizes,UnityEditor");
                Type singleType = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
                object instance = singleType.GetProperty("instance").GetValue(null, null);
                object group = sizesType.GetMethod("GetGroup").Invoke(instance, new object[] { 0 }); // 0 = Standalone

                Type groupType = group.GetType();
                string label = $"Vanguard {width}x{height}";

                int index = FindSizeIndex(group, groupType, label);
                if (index < 0)
                {
                    Type gameViewSizeType = Type.GetType("UnityEditor.GameViewSize,UnityEditor");
                    Type sizeTypeEnum = Type.GetType("UnityEditor.GameViewSizeType,UnityEditor");
                    object fixedResolution = Enum.ToObject(sizeTypeEnum, 1);
                    object size = Activator.CreateInstance(gameViewSizeType, fixedResolution, width, height, label);
                    groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
                    index = FindSizeIndex(group, groupType, label);
                }

                if (index < 0) return;

                Type gameViewType = Type.GetType("UnityEditor.GameView,UnityEditor");
                EditorWindow gameView = EditorWindow.GetWindow(gameViewType);
                gameViewType.GetProperty("selectedSizeIndex",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.SetValue(gameView, index, null);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Vanguard] Não foi possível ajustar a Game View ({e.Message}). Ajuste manualmente para 1080x1920.");
            }
        }

        private static int FindSizeIndex(object group, Type groupType, string label)
        {
            string[] names = (string[])groupType.GetMethod("GetDisplayTexts").Invoke(group, null);
            for (int i = 0; i < names.Length; i++)
            {
                if (names[i].Contains(label)) return i;
            }

            return -1;
        }
    }
}
