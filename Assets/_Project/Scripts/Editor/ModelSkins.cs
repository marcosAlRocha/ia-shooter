using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Troca as primitivas placeholder dos prefabs pelos modelos low-poly do Blender (FBX com Vertex Colors).
    /// Usado pelos scripts de Setup (Squad, Enemies, Weapons, Boss, Environment): se o FBX ainda não existe,
    /// o prefab mantém a primitiva e continua funcionando.
    /// </summary>
    public static class ModelSkins
    {
        public const string MATERIAL_PATH = "Assets/_Project/Materials/VertexColor.mat";
        public const string FLASH_MATERIAL_PATH = "Assets/_Project/Materials/VertexColorFlash.mat";
        public const string SHADER_NAME = "Vanguard/VertexColorLit";

        public static string ModelPath(string modelName)
        {
            return $"{ModelPostprocessor.MODELS_FOLDER}{modelName}.fbx";
        }

        public static GameObject LoadModel(string modelName)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(modelName));
        }

        /// <summary>Material único dos modelos (Vertex Colors, GPU Instancing). Cria se não existir.</summary>
        public static Material EnsureMaterial()
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MATERIAL_PATH);
            Shader shader = Shader.Find(SHADER_NAME);
            if (shader == null) return material;

            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, MATERIAL_PATH);
            }

            material.shader = shader;
            material.enableInstancing = true; // CLAUDE.md §3.6
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Material claro do flash de acerto: o mesmo shader com o tint multiplicado. Cria se não existir.</summary>
        public static Material EnsureFlashMaterial()
        {
            Material flash = AssetDatabase.LoadAssetAtPath<Material>(FLASH_MATERIAL_PATH);
            Shader shader = Shader.Find(SHADER_NAME);
            if (shader == null) return flash;

            if (flash == null)
            {
                flash = new Material(shader);
                AssetDatabase.CreateAsset(flash, FLASH_MATERIAL_PATH);
            }

            flash.shader = shader;
            flash.SetColor("_Tint", new Color(3f, 3f, 3f, 1f)); // estoura o albedo para quase branco
            flash.enableInstancing = true; // CLAUDE.md §3.6
            EditorUtility.SetDirty(flash);
            return flash;
        }

        /// <summary>Adiciona (ou reaproveita) o HitFlash no objeto raiz, apontando para o filho Visual.</summary>
        public static HitFlash AddHitFlash(GameObject root)
        {
            Material flash = EnsureFlashMaterial();
            if (flash == null) return null;

            HitFlash component = root.GetComponent<HitFlash>();
            if (component == null) component = root.AddComponent<HitFlash>();

            SerializedObject so = new SerializedObject(component);
            so.FindProperty("visualRoot").objectReferenceValue = root.transform.Find("Visual");
            so.FindProperty("flashMaterial").objectReferenceValue = flash;
            so.ApplyModifiedPropertiesWithoutUndo();
            return component;
        }

        /// <summary>Adiciona um modelo decorativo (cone, barreira) como filho de <paramref name="parent"/>. Sem colisor.</summary>
        public static GameObject AddProp(GameObject parent, string modelName, Vector3 localPosition, float rotationY, string propName)
        {
            GameObject model = LoadModel(modelName);
            Material material = EnsureMaterial();
            if (model == null || material == null) return null;

            GameObject prop = (GameObject)PrefabUtility.InstantiatePrefab(model, parent.transform);
            prop.name = propName;
            prop.layer = parent.layer;
            prop.transform.localPosition = localPosition;
            prop.transform.localRotation = Quaternion.Euler(0f, rotationY, 0f);

            foreach (MeshRenderer renderer in prop.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.gameObject.layer = parent.layer;
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            return prop;
        }

        public static bool Available(string modelName)
        {
            return LoadModel(modelName) != null && EnsureMaterial() != null;
        }

        /// <summary>
        /// Coloca o modelo como filho "Visual" de <paramref name="root"/>, no lugar da primitiva anterior.
        /// <paramref name="rotationY"/> gira o modelo (o Blender o modela olhando para +Z; inimigos, bosses e objetos
        /// com detalhes na frente precisam olhar para a câmera/tropa, ou seja, 180°). Retorna false se o FBX não existe.
        /// </summary>
        public static bool Apply(GameObject root, string modelName, float rotationY = 0f)
        {
            GameObject model = LoadModel(modelName);
            Material material = EnsureMaterial();
            if (model == null || material == null) return false;

            Transform previous = root.transform.Find("Visual");
            if (previous != null) Object.DestroyImmediate(previous.gameObject);

            // Soldado placeholder: a primitiva era o próprio objeto raiz.
            MeshRenderer rootRenderer = root.GetComponent<MeshRenderer>();
            if (rootRenderer != null) Object.DestroyImmediate(rootRenderer);
            MeshFilter rootFilter = root.GetComponent<MeshFilter>();
            if (rootFilter != null) Object.DestroyImmediate(rootFilter);
            root.transform.localScale = Vector3.one;

            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            visual.name = "Visual";
            visual.layer = root.layer;
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.Euler(0f, rotationY, 0f);
            visual.transform.localScale = Vector3.one;

            foreach (MeshRenderer renderer in visual.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.gameObject.layer = root.layer;
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            return true;
        }
    }
}
