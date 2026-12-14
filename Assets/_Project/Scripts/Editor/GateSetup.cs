using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Menu Vanguard/Setup/Gates: materiais (azul/vermelho) e prefab MathGate. Idempotente.
    /// Os portões são criados pelo StageDirector a partir do pool.
    /// </summary>
    public static class GateSetup
    {
        private const string BLUE_MATERIAL_PATH = "Assets/_Project/Materials/Gate_Blue.mat";
        private const string RED_MATERIAL_PATH = "Assets/_Project/Materials/Gate_Red.mat";
        private const string GATE_PREFAB_PATH = "Assets/_Project/Prefabs/Gates/MathGate.prefab";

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
            CreateGatePrefab(blue, red);

            AssetDatabase.SaveAssets();
            Debug.Log("[Vanguard] Setup dos portões concluído (materiais, MathGate).");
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

            gate.AddComponent<LaneMover>(); // acompanha a rolagem do mundo e volta ao pool ao passar da tropa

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
    }
}
