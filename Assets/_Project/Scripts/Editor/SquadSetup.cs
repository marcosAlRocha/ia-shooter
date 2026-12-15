using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Menu Vanguard/Setup/Squad: cria material do soldado, prefabs Soldier e Squad
    /// e instancia a tropa na MainScene. Idempotente.
    /// Os modelos definitivos (Blender) substituem a cápsula placeholder na Issue 4.x.
    /// </summary>
    public static class SquadSetup
    {
        private const string MATERIAL_PATH = "Assets/_Project/Materials/Soldier.mat";
        private const string SOLDIER_PREFAB_PATH = "Assets/_Project/Prefabs/Squad/Soldier.prefab";
        private const string SQUAD_PREFAB_PATH = "Assets/_Project/Prefabs/Squad/Squad.prefab";
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainScene.unity";
        private const string TMP_SETTINGS_PATH = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const string COUNT_EVENT_PATH = "Assets/_Project/ScriptableObjects/Events/SquadCountChanged.asset";
        private const string GAMEPLAY_ROOT = "--- Gameplay ---";

        [MenuItem("Vanguard/Setup/Squad")]
        public static void Apply()
        {
            if (!EnsureTmpResources()) return;

            Material material = CreateMaterial();
            GameObject soldierPrefab = CreateSoldierPrefab(material);
            GameObject squadPrefab = CreateSquadPrefab(soldierPrefab);
            PlaceSquadInScene(squadPrefab);

            AssetDatabase.SaveAssets();
            Debug.Log("[Vanguard] Setup da tropa concluído (material, Soldier, Squad, cena).");
        }

        /// <summary>
        /// Entrada para batchmode (sem -quit): importa os TMP Essential Resources, espera o
        /// import assíncrono terminar e encerra o Editor.
        /// </summary>
        public static void ImportTmpEssentialsAndExit()
        {
            if (File.Exists(TMP_SETTINGS_PATH)) { EditorApplication.Exit(0); return; }

            AssetDatabase.importPackageCompleted += _ => EditorApplication.Exit(0);
            AssetDatabase.importPackageFailed += (_, error) =>
            {
                Debug.LogError($"[Vanguard] Falha ao importar TMP Essentials: {error}");
                EditorApplication.Exit(1);
            };
            AssetDatabase.importPackageCancelled += _ => EditorApplication.Exit(1);

            TMP_PackageResourceImporter.ImportResources(true, false, false);
        }

        private static bool EnsureTmpResources()
        {
            if (File.Exists(TMP_SETTINGS_PATH)) return true;

            TMP_PackageResourceImporter.ImportResources(true, false, false);
            AssetDatabase.Refresh();

            if (File.Exists(TMP_SETTINGS_PATH)) return true;

            Debug.LogWarning("[Vanguard] TMP Essential Resources importados agora. Execute Vanguard/Setup/Squad novamente.");
            return false;
        }

        private static Material CreateMaterial()
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MATERIAL_PATH);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, MATERIAL_PATH);
            }

            material.SetColor("_BaseColor", new Color(0.23f, 0.48f, 1f));
            material.SetFloat("_Smoothness", 0.1f);
            material.enableInstancing = true; // CLAUDE.md §3.6
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject CreateSoldierPrefab(Material material)
        {
            GameObject soldier = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            soldier.name = "Soldier";
            soldier.layer = LayerMask.NameToLayer(ProjectSetup.LAYER_SQUAD);
            soldier.transform.localScale = new Vector3(0.22f, 0.25f, 0.22f);

            // Soldados individuais não têm collider nem física (CLAUDE.md §3.2).
            Object.DestroyImmediate(soldier.GetComponent<CapsuleCollider>());

            MeshRenderer meshRenderer = soldier.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;

            // Modelo low-poly do Blender (180 triângulos, Vertex Colors) no lugar da cápsula placeholder.
            ModelSkins.Apply(soldier, "Soldier");

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(soldier, SOLDIER_PREFAB_PATH);
            Object.DestroyImmediate(soldier);
            return prefab;
        }

        private static GameObject CreateSquadPrefab(GameObject soldierPrefab)
        {
            GameObject squad = new GameObject("Squad");
            squad.layer = LayerMask.NameToLayer(ProjectSetup.LAYER_SQUAD);

            Rigidbody body = squad.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            BoxCollider box = squad.AddComponent<BoxCollider>();
            box.isTrigger = true;

            GameObject labelObject = new GameObject("CounterLabel");
            labelObject.layer = squad.layer;
            labelObject.transform.SetParent(squad.transform, false);
            labelObject.transform.localPosition = new Vector3(0f, 2.4f, 0f);
            labelObject.transform.localRotation = Quaternion.Euler(50f, 0f, 0f); // de frente para a câmera
            TextMeshPro label = labelObject.AddComponent<TextMeshPro>();
            label.text = "0";
            label.fontSize = 7f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.sizeDelta = new Vector2(6f, 1.5f);

            // Nome da arma atual (o HUD da Issue 5.1 ainda não existe): o jogador precisa saber o que está usando.
            GameObject weaponLabelObject = new GameObject("WeaponLabel");
            weaponLabelObject.layer = squad.layer;
            weaponLabelObject.transform.SetParent(squad.transform, false);
            weaponLabelObject.transform.localPosition = new Vector3(0f, 1.75f, 0f);
            weaponLabelObject.transform.localRotation = Quaternion.Euler(50f, 0f, 0f);
            TextMeshPro weaponLabel = weaponLabelObject.AddComponent<TextMeshPro>();
            weaponLabel.text = "Rifle";
            weaponLabel.fontSize = 4.2f;
            weaponLabel.fontStyle = FontStyles.Bold;
            weaponLabel.alignment = TextAlignmentOptions.Center;
            weaponLabel.color = new Color(0.7f, 0.9f, 1f);
            weaponLabel.textWrappingMode = TextWrappingModes.NoWrap;
            weaponLabel.rectTransform.sizeDelta = new Vector2(6f, 1f);

            SquadManager manager = squad.AddComponent<SquadManager>();
            SerializedObject so = new SerializedObject(manager);
            so.FindProperty("soldierPrefab").objectReferenceValue = soldierPrefab;
            so.FindProperty("triggerCollider").objectReferenceValue = box;
            so.FindProperty("counterLabel").objectReferenceValue = label;

            // Rótulos que somem junto com os soldados no menu.
            SerializedProperty hidden = so.FindProperty("hiddenWithSquad");
            hidden.arraySize = 2;
            hidden.GetArrayElementAtIndex(0).objectReferenceValue = labelObject;
            hidden.GetArrayElementAtIndex(1).objectReferenceValue = weaponLabelObject;
            so.FindProperty("squadCountChanged").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<IntEventSO>(COUNT_EVENT_PATH);
            so.FindProperty("squadDamaged").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<IntEventSO>("Assets/_Project/ScriptableObjects/Events/SquadDamaged.asset");
            so.FindProperty("squadEliminated").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameEventSO>("Assets/_Project/ScriptableObjects/Events/SquadEliminated.asset");
            so.ApplyModifiedPropertiesWithoutUndo();

            WeaponSetup.ConfigureShooter(squad);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(squad, SQUAD_PREFAB_PATH);
            Object.DestroyImmediate(squad);
            return prefab;
        }

        private static void PlaceSquadInScene(GameObject squadPrefab)
        {
            Scene scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);

            if (Object.FindFirstObjectByType<SquadManager>() == null)
            {
                GameObject root = null;
                foreach (GameObject go in scene.GetRootGameObjects())
                {
                    if (go.name == GAMEPLAY_ROOT) { root = go; break; }
                }

                if (root == null) root = new GameObject(GAMEPLAY_ROOT);

                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(squadPrefab, scene);
                instance.transform.SetParent(root.transform, false);
                instance.transform.position = Vector3.zero;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
