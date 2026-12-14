using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Menu Vanguard/Setup/Gates: materiais (azul/vermelho), prefab MathGate e um par de demonstração
    /// na MainScene (raiz "--- Demo ---", removida quando o StageDirector assumir). Idempotente.
    /// </summary>
    public static class GateSetup
    {
        private const string BLUE_MATERIAL_PATH = "Assets/_Project/Materials/Gate_Blue.mat";
        private const string RED_MATERIAL_PATH = "Assets/_Project/Materials/Gate_Red.mat";
        private const string GATE_PREFAB_PATH = "Assets/_Project/Prefabs/Gates/MathGate.prefab";
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainScene.unity";
        private const string DEMO_ROOT = "--- Demo ---";

        // Largura de meia pista (pista = 9 m). Dois portões lado a lado com pequena folga.
        private const float GATE_WIDTH = 4.3f;
        private const float GATE_HEIGHT = 1.8f;

        private static readonly Color BLUE = new Color32(0x00, 0xA8, 0xFF, 160);
        private static readonly Color RED = new Color32(0xFF, 0x3B, 0x30, 160);

        [MenuItem("Vanguard/Setup/Gates")]
        public static void Apply()
        {
            Material blue = CreateGateMaterial(BLUE_MATERIAL_PATH, BLUE);
            Material red = CreateGateMaterial(RED_MATERIAL_PATH, RED);
            GameObject prefab = CreateGatePrefab(blue, red);
            PlaceDemoGates(prefab);

            AssetDatabase.SaveAssets();
            Debug.Log("[Vanguard] Setup dos portões concluído (materiais, MathGate, par de demonstração).");
        }

        private static Material CreateGateMaterial(string path, Color color)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }

            // Unlit transparente (alpha blend), sem ZWrite.
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetColor("_BaseColor", color);
            material.enableInstancing = true; // CLAUDE.md §3.6
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject CreateGatePrefab(Material blue, Material red)
        {
            GameObject gate = new GameObject("MathGate");
            gate.layer = LayerMask.NameToLayer(ProjectSetup.LAYER_GATES);

            BoxCollider box = gate.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, GATE_HEIGHT * 0.5f, 0f);
            box.size = new Vector3(GATE_WIDTH, GATE_HEIGHT, 0.6f);

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Quad);
            visual.name = "Visual";
            visual.layer = gate.layer;
            Object.DestroyImmediate(visual.GetComponent<MeshCollider>());
            visual.transform.SetParent(gate.transform, false);
            visual.transform.localPosition = new Vector3(0f, GATE_HEIGHT * 0.5f, 0f);
            visual.transform.localScale = new Vector3(GATE_WIDTH, GATE_HEIGHT, 1f);
            MeshRenderer renderer = visual.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = blue;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            GameObject labelObject = new GameObject("ValueLabel");
            labelObject.layer = gate.layer;
            labelObject.transform.SetParent(gate.transform, false);
            labelObject.transform.localPosition = new Vector3(0f, GATE_HEIGHT * 0.5f, -0.05f);
            TextMeshPro label = labelObject.AddComponent<TextMeshPro>();
            label.text = "+0";
            label.fontSize = 9f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.sizeDelta = new Vector2(GATE_WIDTH, GATE_HEIGHT);

            MathGate mathGate = gate.AddComponent<MathGate>();
            SerializedObject so = new SerializedObject(mathGate);
            so.FindProperty("triggerCollider").objectReferenceValue = box;
            so.FindProperty("visual").objectReferenceValue = renderer;
            so.FindProperty("favorableMaterial").objectReferenceValue = blue;
            so.FindProperty("unfavorableMaterial").objectReferenceValue = red;
            so.FindProperty("label").objectReferenceValue = label;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(gate, GATE_PREFAB_PATH);
            Object.DestroyImmediate(gate);
            return prefab;
        }

        private static void PlaceDemoGates(GameObject prefab)
        {
            Scene scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);

            if (Object.FindFirstObjectByType<MathGate>() == null)
            {
                GameObject root = new GameObject(DEMO_ROOT);
                MathGate left = SpawnGate(prefab, scene, root.transform, "Gate_Left", -2.25f, 14f,
                    GateOperation.Add, -10, true, 5);
                MathGate right = SpawnGate(prefab, scene, root.transform, "Gate_Right", 2.25f, 14f,
                    GateOperation.Multiply, 2, false, 0);
                left.PairedGate = right;
                right.PairedGate = left;
                EditorUtility.SetDirty(left);
                EditorUtility.SetDirty(right);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static MathGate SpawnGate(GameObject prefab, Scene scene, Transform parent, string name,
            float x, float z, GateOperation operation, int value, bool evolvable, int step)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = name;
            instance.transform.SetParent(parent, false);
            instance.transform.position = new Vector3(x, 0f, z);

            MathGate gate = instance.GetComponent<MathGate>();
            SerializedObject so = new SerializedObject(gate);
            so.FindProperty("operation").enumValueIndex = (int)operation;
            so.FindProperty("value").intValue = value;
            so.FindProperty("isEvolvable").boolValue = evolvable;
            so.FindProperty("stepPerHit").intValue = step;
            so.ApplyModifiedPropertiesWithoutUndo();
            return gate;
        }
    }
}
