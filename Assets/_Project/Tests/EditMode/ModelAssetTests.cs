using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Vanguard.Tests
{
    /// <summary>Valida os modelos do Blender (FBX com Vertex Colors) e os prefabs que os usam (Issue 4.1).</summary>
    public class ModelAssetTests
    {
        private const string MODELS = "Assets/_Project/Art/Models/";
        private const string PREFABS = "Assets/_Project/Prefabs/";

        private static Mesh MeshOf(string modelName)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>($"{MODELS}{modelName}.fbx");
            Assert.NotNull(model, $"FBX '{modelName}' ausente: rode Vanguard/Art/Generate Models (Blender).");
            MeshFilter filter = model.GetComponentInChildren<MeshFilter>();
            Assert.NotNull(filter, $"{modelName}: sem MeshFilter");
            return filter.sharedMesh;
        }

        private static int Triangles(Mesh mesh)
        {
            return (int)mesh.GetIndexCount(0) / 3;
        }

        // ---------------------------------------------------------------- Orçamento de triângulos

        [Test]
        public void Soldier_HasAtMost300Triangles()
        {
            Assert.LessOrEqual(Triangles(MeshOf("Soldier")), 300, "Critério de aceite da 4.1: soldado <= 300 triângulos.");
        }

        [TestCase("Soldier", 300)]
        [TestCase("Zombie", 400)]
        [TestCase("ZombieArmored", 500)]
        [TestCase("Boss_Brute", 700)]
        [TestCase("Boss_Tank", 700)]
        [TestCase("Boss_Colossus", 700)]
        [TestCase("Barrel", 150)]
        [TestCase("WeaponCrate", 150)]
        [TestCase("ConcreteBlock", 200)]
        [TestCase("TrackSegment", 400)]
        [TestCase("Cone", 100)]
        [TestCase("Barrier", 100)]
        public void EveryModel_RespectsItsTriangleBudget(string name, int budget)
        {
            int triangles = Triangles(MeshOf(name));

            Assert.Greater(triangles, 0);
            Assert.LessOrEqual(triangles, budget, $"{name}: {triangles} triângulos");
        }

        // ---------------------------------------------------------------- Vertex Colors e importação

        [Test]
        public void EveryModel_CarriesVertexColors_AndNormals_ButNoUvs()
        {
            foreach (string name in ModelNames())
            {
                Mesh mesh = MeshOf(name);

                Assert.IsTrue(mesh.HasVertexAttribute(VertexAttribute.Color), $"{name}: sem Vertex Colors");
                Assert.IsTrue(mesh.HasVertexAttribute(VertexAttribute.Normal), $"{name}: sem normais");
                Assert.IsFalse(mesh.HasVertexAttribute(VertexAttribute.TexCoord0), $"{name}: não deveria ter UV (sem textura)");
            }
        }

        [Test]
        public void ImportSettings_AreAppliedAutomatically()
        {
            foreach (string name in ModelNames())
            {
                ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath($"{MODELS}{name}.fbx");

                Assert.AreEqual(ModelImporterMaterialImportMode.None, importer.materialImportMode, name);
                Assert.IsFalse(importer.importAnimation, name);
                Assert.IsFalse(importer.importCameras, name);
                Assert.IsFalse(importer.importLights, name);
                Assert.IsFalse(importer.isReadable, name);
                Assert.IsTrue(importer.bakeAxisConversion, name);
                Assert.AreEqual(ModelImporterMeshCompression.Off, importer.meshCompression, name);
            }
        }

        private static string[] ModelNames()
        {
            return new[]
            {
                "Soldier", "Zombie", "ZombieArmored", "Boss_Brute", "Boss_Tank", "Boss_Colossus",
                "Barrel", "WeaponCrate", "ConcreteBlock", "TrackSegment", "Cone", "Barrier"
            };
        }

        // ---------------------------------------------------------------- Escala, orientação e pivô

        [Test]
        public void Soldier_IsHumanSized_StandsOnTheGround_AndFacesForward()
        {
            Bounds b = MeshOf("Soldier").bounds;

            Assert.That(b.size.y, Is.InRange(0.5f, 0.75f), "altura em metros");
            Assert.That(b.min.y, Is.InRange(-0.01f, 0.01f), "pés no chão (pivô na base)");
            Assert.Greater(b.center.z, 0.05f, "a arma aponta para +Z (a frente do jogo)");
        }

        [Test]
        public void Zombies_AreSizedForTheirHitboxes()
        {
            Bounds common = MeshOf("Zombie").bounds;
            Bounds armored = MeshOf("ZombieArmored").bounds;

            Assert.That(common.size.y, Is.InRange(0.9f, 1.3f));
            Assert.That(armored.size.y, Is.InRange(1.3f, 1.9f));
            Assert.Greater(armored.size.y, common.size.y * 1.3f, "o blindado é visivelmente maior");
            Assert.That(common.min.y, Is.InRange(-0.01f, 0.01f));
            Assert.That(armored.min.y, Is.InRange(-0.01f, 0.01f));
        }

        [TestCase("Boss_Brute")]
        [TestCase("Boss_Tank")]
        [TestCase("Boss_Colossus")]
        public void Bosses_FillTheLane_WithoutPokingOutOfIt(string name)
        {
            Bounds b = MeshOf(name).bounds;

            Assert.That(b.size.x, Is.InRange(7.5f, 9.0f), $"{name}: ocupa a pista de -4,5 a +4,5");
            Assert.That(b.min.y, Is.GreaterThanOrEqualTo(-0.02f), $"{name}: sem partes enterradas");
            Assert.LessOrEqual(b.size.z, 3.3f, $"{name}: profundidade compatível com o trigger de 2 m");
            Assert.That(b.center.x, Is.InRange(-0.05f, 0.05f), "centralizado");
        }

        [Test]
        public void Props_MatchTheirColliders()
        {
            Bounds barrel = MeshOf("Barrel").bounds;
            Bounds crate = MeshOf("WeaponCrate").bounds;
            Bounds concrete = MeshOf("ConcreteBlock").bounds;

            Assert.That(barrel.size.y, Is.InRange(1.1f, 1.3f));
            Assert.That(barrel.size.x, Is.InRange(0.8f, 0.95f));
            Assert.That(crate.size.x, Is.InRange(1.3f, 1.6f));
            Assert.That(concrete.size.x, Is.InRange(2.9f, 3.2f), "o bloco de concreto cobre 3 m da pista");
            foreach (Bounds b in new[] { barrel, crate, concrete }) Assert.That(b.min.y, Is.InRange(-0.02f, 0.02f));
        }

        [Test]
        public void TrackSegment_IsExactly12MetersLong_AndCoversTheLane()
        {
            Bounds b = MeshOf("TrackSegment").bounds;

            Assert.AreEqual(12f, b.size.z, 0.001f, "comprimento do segmento (deve ser igual ao TrackTreadmill)");
            Assert.AreEqual(0f, b.center.z, 0.001f, "origem no centro do segmento");
            Assert.GreaterOrEqual(b.size.x, 20f, "cobre a pista e as laterais visíveis");
            Assert.Less(b.size.y, 0.5f, "chão baixo");
        }

        // ---------------------------------------------------------------- Material único

        [Test]
        public void VertexColorMaterial_IsSharedInstancedAndValid()
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(ModelSkinsMaterial);

            Assert.NotNull(material);
            Assert.AreEqual("Vanguard/VertexColorLit", material.shader.name);
            Assert.IsTrue(material.shader.isSupported, "shader compila nesta plataforma");
            Assert.IsTrue(material.enableInstancing, "GPU Instancing (CLAUDE.md §3.6)");
        }

        private const string ModelsMaterial = "Assets/_Project/Materials/VertexColor.mat";
        private static string ModelSkinsMaterial => ModelsMaterial;

        [Test]
        public void ShaderHasNoCompilationErrors()
        {
            Shader shader = Shader.Find("Vanguard/VertexColorLit");

            Assert.NotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "erros de compilação do shader");
        }

        // ---------------------------------------------------------------- Prefabs usam os modelos

        private static void AssertSkinned(string prefabPath, string modelName, bool expectsCollider)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.NotNull(prefab, prefabPath);

            Transform visual = prefab.transform.Find("Visual");
            Assert.NotNull(visual, $"{prefabPath}: sem filho Visual");

            MeshFilter filter = visual.GetComponentInChildren<MeshFilter>();
            Assert.NotNull(filter);
            Assert.AreEqual(MeshOf(modelName), filter.sharedMesh, $"{prefabPath} usa o modelo {modelName}");

            foreach (MeshRenderer renderer in visual.GetComponentsInChildren<MeshRenderer>())
            {
                Assert.AreEqual(ModelsMaterial, AssetDatabase.GetAssetPath(renderer.sharedMaterial), "material único de Vertex Colors");
                Assert.AreEqual(ShadowCastingMode.Off, renderer.shadowCastingMode);
            }

            Assert.AreEqual(expectsCollider, prefab.GetComponent<Collider>() != null, $"{prefabPath}: collider");
            Assert.IsNull(visual.GetComponentInChildren<Collider>(), "o visual nunca tem collider");
        }

        [Test]
        public void Soldier_IsAModelWithoutPhysicsOrAnimator()
        {
            string path = PREFABS + "Squad/Soldier.prefab";
            AssertSkinned(path, "Soldier", expectsCollider: false);

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNull(prefab.GetComponent<Rigidbody>());
            Assert.IsNull(prefab.GetComponentInChildren<Animator>(), "sem Animator (CLAUDE.md §3)");
            Assert.IsNull(prefab.GetComponentInChildren<SkinnedMeshRenderer>(), "sem SkinnedMeshRenderer");
            Assert.IsNull(prefab.GetComponent<MeshRenderer>(), "a cápsula placeholder saiu");
        }

        [Test]
        public void Enemies_AndObstacles_UseTheirModels()
        {
            AssertSkinned(PREFABS + "Enemies/Enemy_Common.prefab", "Zombie", true);
            AssertSkinned(PREFABS + "Enemies/Enemy_Armored.prefab", "ZombieArmored", true);
            AssertSkinned(PREFABS + "Enemies/ConcreteObstacle.prefab", "ConcreteBlock", true);
            AssertSkinned(PREFABS + "Enemies/ExplosiveBarrel.prefab", "Barrel", true);
            AssertSkinned(PREFABS + "Gates/WeaponCrate.prefab", "WeaponCrate", true);
        }

        [Test]
        public void EnemiesAndBosses_FaceTheSquad()
        {
            foreach (string path in new[] { PREFABS + "Enemies/Enemy_Common.prefab", PREFABS + "Enemies/Boss.prefab" })
            {
                Transform visual = AssetDatabase.LoadAssetAtPath<GameObject>(path).transform.Find("Visual");
                Assert.AreEqual(180f, Mathf.Abs(visual.localEulerAngles.y), 0.01f, $"{path}: vira para -Z, em direção à tropa");
            }
        }

        [Test]
        public void ThreeBossVariants_AllWiredAndUsingTheirOwnModels()
        {
            string[] paths = { PREFABS + "Enemies/Boss.prefab", PREFABS + "Enemies/Boss_Tank.prefab", PREFABS + "Enemies/Boss_Colossus.prefab" };
            string[] models = { "Boss_Brute", "Boss_Tank", "Boss_Colossus" };

            for (int i = 0; i < 3; i++)
            {
                AssertSkinned(paths[i], models[i], true);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
                Assert.NotNull(prefab.GetComponent<BossController>(), paths[i]);
                Assert.GreaterOrEqual(prefab.GetComponent<BoxCollider>().size.x, BossController.LANE_HALF_WIDTH * 2f);
            }
        }

        [Test]
        public void TrackSegmentPrefab_HasCones_AndBarriers_AndNoColliders()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFABS + "Environment/TrackSegment.prefab");
            Assert.NotNull(prefab, "Rode Vanguard/Setup/Environment.");

            int cones = 0, barriers = 0;
            foreach (Transform child in prefab.transform)
            {
                if (child.name.StartsWith("Cone")) cones++;
                if (child.name.StartsWith("Barrier")) barriers++;
            }

            Assert.AreEqual(6, cones);
            Assert.AreEqual(4, barriers);
            Assert.IsNull(prefab.GetComponentInChildren<Collider>(), "cenário não tem física");
        }

        // ---------------------------------------------------------------- Scripts do Blender e fases

        [Test]
        public void BlenderScripts_AreInTheProject()
        {
            string folder = Path.Combine(Application.dataPath, "_Project", "Art", "Blender");

            Assert.IsTrue(File.Exists(Path.Combine(folder, "vanguard_lib.py")));
            Assert.IsTrue(File.Exists(Path.Combine(folder, "generate_models.py")));
            StringAssert.Contains("blender -b", File.ReadAllText(Path.Combine(folder, "generate_models.py")), "comando headless documentado");
        }

        [Test]
        public void Stages_UseAllThreeBossVariants_AndMilestonesGetTheColossus()
        {
            StageCatalogSO catalog = AssetDatabase.LoadAssetAtPath<StageCatalogSO>("Assets/_Project/ScriptableObjects/Stages/StageCatalog.asset");
            bool[] seen = new bool[3];

            foreach (StageConfigSO stage in catalog.stages)
            {
                Assert.That(stage.bossVariant, Is.InRange(0, 2), $"fase {stage.stageNumber}");
                seen[stage.bossVariant] = true;
                if (stage.isMilestone) Assert.AreEqual(2, stage.bossVariant, $"fase-marco {stage.stageNumber}: Colossus");
            }

            Assert.IsTrue(seen[0] && seen[1] && seen[2], "as três variações aparecem ao longo das 30 fases");
            Assert.AreEqual(0, catalog.stages[0].bossVariant, "a fase 1 começa com o Brute");
        }

        [Test]
        public void MainScene_HasTheTreadmillWired()
        {
            string scene = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Scenes/MainScene.unity"));

            StringAssert.Contains("m_Name: Track", scene);
            StringAssert.Contains("value: TrackSegment_6", scene, "6 segmentos de pista (instâncias do prefab)");
            StringAssert.Contains("segmentLength: 12", scene);
        }
    }
}
