using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Menu Vanguard/Setup/Feedback: cria os 7 efeitos de partículas (prefabs pooláveis, cubos low-poly), o prefab
    /// do número flutuante e instala VfxManager e FeedbackManager na MainScene. O tremor de câmera é adicionado
    /// ao prefab da câmera por Vanguard/Setup/Project, e o flash de acerto aos prefabs por seus Setups.
    /// Pré-requisitos: Core (eventos) e Models. Idempotente.
    /// </summary>
    public static class FeedbackSetup
    {
        private const string VFX_FOLDER = "Assets/_Project/Prefabs/Core/Vfx";
        public const string DAMAGE_TEXT_PATH = VFX_FOLDER + "/DamageText.prefab";
        private const string PARTICLE_MATERIAL_PATH = "Assets/_Project/Materials/Particle.mat";
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainScene.unity";
        private const string EVENTS = "Assets/_Project/ScriptableObjects/Events/";
        private const string MANAGERS_ROOT = "--- Managers ---";

        /// <summary>Definição de um efeito de partículas.</summary>
        private struct EffectSpec
        {
            public VfxType type;
            public int prewarm;
            public float minInterval;
            public int count;
            public float lifeMin, lifeMax;
            public float speedMin, speedMax;
            public float sizeMin, sizeMax;
            public float gravity;
            public ParticleSystemShapeType shape;
            public float radius;
            public float angle;
            public Color colorA, colorB;
        }

        private static readonly EffectSpec[] EFFECTS =
        {
            new EffectSpec
            {
                type = VfxType.Impact, prewarm = 8, minInterval = 0.04f, count = 5, lifeMin = 0.18f, lifeMax = 0.3f,
                speedMin = 3f, speedMax = 6f, sizeMin = 0.07f, sizeMax = 0.12f, gravity = 0.3f,
                shape = ParticleSystemShapeType.Cone, radius = 0.03f, angle = 45f,
                colorA = new Color(1f, 0.95f, 0.5f), colorB = new Color(1f, 1f, 1f)
            },
            new EffectSpec
            {
                type = VfxType.Explosion, prewarm = 6, minInterval = 0.12f, count = 22, lifeMin = 0.35f, lifeMax = 0.7f,
                speedMin = 4f, speedMax = 9f, sizeMin = 0.2f, sizeMax = 0.4f, gravity = 0.3f,
                shape = ParticleSystemShapeType.Sphere, radius = 0.3f, angle = 0f,
                colorA = new Color(1f, 0.5f, 0.1f), colorB = new Color(1f, 0.85f, 0.2f)
            },
            new EffectSpec
            {
                type = VfxType.Death, prewarm = 10, minInterval = 0.05f, count = 10, lifeMin = 0.4f, lifeMax = 0.7f,
                speedMin = 2f, speedMax = 5f, sizeMin = 0.1f, sizeMax = 0.2f, gravity = 1.5f,
                shape = ParticleSystemShapeType.Hemisphere, radius = 0.3f, angle = 0f,
                colorA = new Color(0.49f, 0.67f, 0.36f), colorB = new Color(0.35f, 0.48f, 0.25f)
            },
            new EffectSpec
            {
                type = VfxType.BossDeath, prewarm = 1, minInterval = 0.5f, count = 70, lifeMin = 0.8f, lifeMax = 1.4f,
                speedMin = 5f, speedMax = 12f, sizeMin = 0.35f, sizeMax = 0.7f, gravity = 0.6f,
                shape = ParticleSystemShapeType.Sphere, radius = 1.5f, angle = 0f,
                colorA = new Color(0.6f, 0.2f, 0.8f), colorB = new Color(1f, 0.55f, 0.15f)
            },
            new EffectSpec
            {
                type = VfxType.GateGood, prewarm = 3, minInterval = 0.1f, count = 14, lifeMin = 0.5f, lifeMax = 0.8f,
                speedMin = 1.5f, speedMax = 3.5f, sizeMin = 0.08f, sizeMax = 0.15f, gravity = -0.3f,
                shape = ParticleSystemShapeType.Circle, radius = 1.6f, angle = 0f,
                colorA = new Color(0f, 0.66f, 1f), colorB = new Color(0.7f, 0.95f, 1f)
            },
            new EffectSpec
            {
                type = VfxType.GateBad, prewarm = 3, minInterval = 0.1f, count = 14, lifeMin = 0.5f, lifeMax = 0.8f,
                speedMin = 1.5f, speedMax = 3.5f, sizeMin = 0.08f, sizeMax = 0.15f, gravity = -0.3f,
                shape = ParticleSystemShapeType.Circle, radius = 1.6f, angle = 0f,
                colorA = new Color(1f, 0.23f, 0.19f), colorB = new Color(1f, 0.55f, 0.3f)
            },
            new EffectSpec
            {
                type = VfxType.CrateBreak, prewarm = 2, minInterval = 0.2f, count = 12, lifeMin = 0.5f, lifeMax = 0.8f,
                speedMin = 2f, speedMax = 5f, sizeMin = 0.12f, sizeMax = 0.22f, gravity = 1.4f,
                shape = ParticleSystemShapeType.Hemisphere, radius = 0.4f, angle = 0f,
                colorA = new Color(0.6f, 0.42f, 0.24f), colorB = new Color(0.43f, 0.29f, 0.15f)
            }
        };

        public static string PrefabPath(VfxType type)
        {
            return $"{VFX_FOLDER}/Vfx_{type}.prefab";
        }

        [MenuItem("Vanguard/Setup/Feedback")]
        public static void Apply()
        {
            EnsureFolder();
            Material particleMaterial = CreateParticleMaterial();
            Mesh cube = GetCubeMesh();

            foreach (EffectSpec spec in EFFECTS) BuildEffect(spec, particleMaterial, cube);
            BuildDamageTextPrefab();
            InstallManagers();

            ModelSkins.EnsureFlashMaterial();
            AssetDatabase.SaveAssets();
            Debug.Log("[Vanguard] Setup de feedback concluído (7 efeitos, número flutuante, gerenciadores).");
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(VFX_FOLDER)) AssetDatabase.CreateFolder("Assets/_Project/Prefabs/Core", "Vfx");
        }

        private static Material CreateParticleMaterial()
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(PARTICLE_MATERIAL_PATH);
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");

            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, PARTICLE_MATERIAL_PATH);
            }

            material.shader = shader;
            material.SetColor("_BaseColor", Color.white);
            material.enableInstancing = true; // CLAUDE.md §3.6
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Mesh GetCubeMesh()
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh mesh = cube.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.DestroyImmediate(cube);
            return mesh;
        }

        // ---------------------------------------------------------------- Partículas

        private static void BuildEffect(EffectSpec spec, Material material, Mesh cube)
        {
            GameObject go = new GameObject($"Vfx_{spec.type}");
            ParticleSystem system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = system.main;
            main.duration = spec.lifeMax;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(spec.lifeMin, spec.lifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(spec.speedMin, spec.speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(spec.sizeMin, spec.sizeMax);
            main.startColor = new ParticleSystem.MinMaxGradient(spec.colorA, spec.colorB);
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = spec.gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = Mathf.Max(16, spec.count + 8);
            main.stopAction = ParticleSystemStopAction.Callback; // volta ao pool sozinho

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)spec.count) });

            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = spec.shape;
            shape.radius = spec.radius;
            if (spec.angle > 0f) shape.angle = spec.angle;
            shape.rotation = new Vector3(-90f, 0f, 0f); // emite para cima (+Y)

            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = cube;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            PooledEffect effect = go.AddComponent<PooledEffect>();
            SerializedObject so = new SerializedObject(effect);
            so.FindProperty("system").objectReferenceValue = system;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(go, PrefabPath(spec.type));
            UnityEngine.Object.DestroyImmediate(go);
        }

        // ---------------------------------------------------------------- Número flutuante

        private static void BuildDamageTextPrefab()
        {
            GameObject go = new GameObject("DamageText");
            go.transform.rotation = Quaternion.Euler(50f, 0f, 0f); // de frente para a câmera

            TextMeshPro label = go.AddComponent<TextMeshPro>();
            label.text = "0";
            label.fontSize = 5f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.sizeDelta = new Vector2(3f, 1f);

            FloatingText floating = go.AddComponent<FloatingText>();
            SerializedObject so = new SerializedObject(floating);
            so.FindProperty("label").objectReferenceValue = label;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(go, DAMAGE_TEXT_PATH);
            UnityEngine.Object.DestroyImmediate(go);
        }

        // ---------------------------------------------------------------- Cena

        private static void InstallManagers()
        {
            Scene scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);

            GameObject root = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == MANAGERS_ROOT) root = go;
            }

            if (root == null) root = new GameObject(MANAGERS_ROOT);

            VfxManager vfx = UnityEngine.Object.FindFirstObjectByType<VfxManager>();
            if (vfx == null)
            {
                GameObject go = new GameObject("VfxManager");
                go.transform.SetParent(root.transform, false);
                vfx = go.AddComponent<VfxManager>();
            }

            SerializedObject vfxSo = new SerializedObject(vfx);
            SerializedProperty entries = vfxSo.FindProperty("effects");
            entries.arraySize = EFFECTS.Length;
            for (int i = 0; i < EFFECTS.Length; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("type").enumValueIndex = (int)EFFECTS[i].type;
                entry.FindPropertyRelative("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(EFFECTS[i].type));
                entry.FindPropertyRelative("prewarm").intValue = EFFECTS[i].prewarm;
                entry.FindPropertyRelative("minInterval").floatValue = EFFECTS[i].minInterval;
            }

            vfxSo.FindProperty("floatingTextPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(DAMAGE_TEXT_PATH);
            vfxSo.ApplyModifiedPropertiesWithoutUndo();

            FeedbackManager feedback = UnityEngine.Object.FindFirstObjectByType<FeedbackManager>();
            if (feedback == null)
            {
                GameObject go = new GameObject("FeedbackManager");
                go.transform.SetParent(root.transform, false);
                feedback = go.AddComponent<FeedbackManager>();
            }

            SerializedObject feedbackSo = new SerializedObject(feedback);
            feedbackSo.FindProperty("squadDamaged").objectReferenceValue = AssetDatabase.LoadAssetAtPath<IntEventSO>(EVENTS + "SquadDamaged.asset");
            feedbackSo.FindProperty("gameOver").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameEventSO>(EVENTS + "GameOver.asset");
            feedbackSo.FindProperty("victory").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameEventSO>(EVENTS + "Victory.asset");
            feedbackSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
