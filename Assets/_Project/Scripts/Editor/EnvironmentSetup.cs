using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Menu Vanguard/Setup/Environment: monta o prefab do segmento de pista (modelo do Blender + cones e barreiras)
    /// e a esteira infinita na MainScene. Pré-requisitos: Vanguard/Setup/Project e Vanguard/Setup/Models. Idempotente.
    /// </summary>
    public static class EnvironmentSetup
    {
        public const string SEGMENT_PREFAB_PATH = "Assets/_Project/Prefabs/Environment/TrackSegment.prefab";
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainScene.unity";
        private const string ENVIRONMENT_ROOT = "--- Environment ---";
        private const string TRACK_NAME = "Track";
        private const int SEGMENT_COUNT = 6;
        private const float SEGMENT_LENGTH = 12f;
        private const float FIRST_CENTER_Z = -6f;

        [MenuItem("Vanguard/Setup/Environment")]
        public static void Apply()
        {
            if (!ModelSkins.Available("TrackSegment"))
            {
                Debug.LogError("[Vanguard] Modelo TrackSegment ausente. Rode Vanguard/Art/Generate Models (Blender) e Vanguard/Setup/Models.");
                return;
            }

            GameObject prefab = CreateSegmentPrefab();
            InstallTreadmill(prefab);

            AssetDatabase.SaveAssets();
            Debug.Log("[Vanguard] Setup do cenário concluído (segmento de pista, cones, barreiras e esteira).");
        }

        private static GameObject CreateSegmentPrefab()
        {
            GameObject segment = new GameObject("TrackSegment");
            ModelSkins.Apply(segment, "TrackSegment");

            // Barreiras de concreto ao longo das duas bordas (fora da pista jogável) e cones sobre o meio-fio.
            for (int side = -1; side <= 1; side += 2)
            {
                ModelSkins.AddProp(segment, "Barrier", new Vector3(side * 6.1f, 0f, -3.2f), 90f, $"Barrier_{(side < 0 ? "L" : "R")}1");
                ModelSkins.AddProp(segment, "Barrier", new Vector3(side * 6.1f, 0f, 3.6f), 90f, $"Barrier_{(side < 0 ? "L" : "R")}2");
                for (int i = 0; i < 3; i++)
                {
                    ModelSkins.AddProp(segment, "Cone", new Vector3(side * 5.25f, 0.1f, -1.0f + i * 1.3f), 0f,
                        $"Cone_{(side < 0 ? "L" : "R")}{i + 1}");
                }
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(segment, SEGMENT_PREFAB_PATH);
            Object.DestroyImmediate(segment);
            return prefab;
        }

        private static void InstallTreadmill(GameObject segmentPrefab)
        {
            Scene scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);

            GameObject environment = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == ENVIRONMENT_ROOT) environment = go;
            }

            if (environment == null) environment = new GameObject(ENVIRONMENT_ROOT);

            Transform existing = environment.transform.Find(TRACK_NAME);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            GameObject track = new GameObject(TRACK_NAME);
            track.transform.SetParent(environment.transform, false);
            TrackTreadmill treadmill = track.AddComponent<TrackTreadmill>();

            SerializedObject so = new SerializedObject(treadmill);
            SerializedProperty list = so.FindProperty("segments");
            list.arraySize = SEGMENT_COUNT;
            for (int i = 0; i < SEGMENT_COUNT; i++)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(segmentPrefab, scene);
                instance.name = $"TrackSegment_{i + 1}";
                instance.transform.SetParent(track.transform, false);
                instance.transform.position = new Vector3(0f, 0f, FIRST_CENTER_Z + i * SEGMENT_LENGTH);
                list.GetArrayElementAtIndex(i).objectReferenceValue = instance.transform;
            }

            so.FindProperty("segmentLength").floatValue = SEGMENT_LENGTH;
            so.FindProperty("firstCenterZ").floatValue = FIRST_CENTER_Z;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
