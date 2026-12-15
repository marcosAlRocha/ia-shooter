using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Vanguard.Tests
{
    /// <summary>Valida os assets de feedback (Issue 4.2): partículas pooláveis, número flutuante, flash e câmera.</summary>
    public class FeedbackAssetTests
    {
        private const string VFX = "Assets/_Project/Prefabs/Core/Vfx/";

        private static readonly VfxType[] ALL_TYPES =
        {
            VfxType.Impact, VfxType.Explosion, VfxType.Death, VfxType.BossDeath,
            VfxType.GateGood, VfxType.GateBad, VfxType.CrateBreak
        };

        private static GameObject LoadEffect(VfxType type)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{VFX}Vfx_{type}.prefab");
            Assert.NotNull(prefab, $"Vfx_{type} ausente: rode Vanguard/Setup/Feedback.");
            return prefab;
        }

        // ---------------------------------------------------------------- Partículas

        [Test]
        public void AllSevenEffects_ExistAndArePoolReady()
        {
            foreach (VfxType type in ALL_TYPES)
            {
                GameObject prefab = LoadEffect(type);
                ParticleSystem system = prefab.GetComponent<ParticleSystem>();
                ParticleSystem.MainModule main = system.main;

                Assert.NotNull(prefab.GetComponent<PooledEffect>(), $"{type}: PooledEffect");
                Assert.IsFalse(main.playOnAwake, $"{type}: não toca ao ser criado");
                Assert.IsFalse(main.loop, $"{type}: toca uma vez");
                Assert.AreEqual(ParticleSystemStopAction.Callback, main.stopAction, $"{type}: volta ao pool sozinho");
                Assert.AreEqual(ParticleSystemSimulationSpace.World, main.simulationSpace, type.ToString());
                Assert.LessOrEqual(main.startLifetime.constantMax, 1.5f, $"{type}: efeito curto");
                Assert.LessOrEqual(main.maxParticles, 100, $"{type}: orçamento de partículas");
            }
        }

        [Test]
        public void Effects_UseLowPolyCubes_WithAnInstancedMaterial_AndNoShadowsOrColliders()
        {
            foreach (VfxType type in ALL_TYPES)
            {
                GameObject prefab = LoadEffect(type);
                ParticleSystemRenderer renderer = prefab.GetComponent<ParticleSystemRenderer>();

                Assert.AreEqual(ParticleSystemRenderMode.Mesh, renderer.renderMode, $"{type}: cubos low-poly");
                Assert.NotNull(renderer.mesh, type.ToString());
                Assert.IsTrue(renderer.sharedMaterial.enableInstancing, $"{type}: GPU Instancing (CLAUDE.md §3.6)");
                Assert.AreEqual(ShadowCastingMode.Off, renderer.shadowCastingMode, type.ToString());
                Assert.IsNull(prefab.GetComponent<Collider>(), type.ToString());
                Assert.IsNull(prefab.GetComponent<Rigidbody>(), type.ToString());
            }
        }

        [Test]
        public void EveryBurst_FitsInTheParticleBudget()
        {
            foreach (VfxType type in ALL_TYPES)
            {
                ParticleSystem system = LoadEffect(type).GetComponent<ParticleSystem>();
                ParticleSystem.Burst burst = system.emission.GetBurst(0);

                Assert.Greater(burst.maxCount, 0, type.ToString());
                Assert.LessOrEqual(burst.maxCount, system.main.maxParticles, $"{type}: o burst cabe em maxParticles");
            }
        }

        [Test]
        public void BossDeath_IsTheBiggest_AndImpactTheSmallest()
        {
            int Count(VfxType t) => LoadEffect(t).GetComponent<ParticleSystem>().emission.GetBurst(0).maxCount;

            Assert.Greater(Count(VfxType.BossDeath), Count(VfxType.Explosion));
            Assert.Greater(Count(VfxType.Explosion), Count(VfxType.Death));
            Assert.LessOrEqual(Count(VfxType.Impact), Count(VfxType.Death), "O acerto de tiro é o mais barato: acontece dezenas de vezes por segundo.");
        }

        // ---------------------------------------------------------------- Número flutuante

        [Test]
        public void DamageText_IsA3DTextWithAFloatingScript_FacingTheCamera()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(VFX + "DamageText.prefab");
            Assert.NotNull(prefab, "Rode Vanguard/Setup/Feedback.");

            Assert.NotNull(prefab.GetComponent<TMPro.TextMeshPro>());
            Assert.NotNull(prefab.GetComponent<FloatingText>());
            Assert.AreEqual(50f, prefab.transform.eulerAngles.x, 0.01f, "inclinado como a câmera do jogo");
            SerializedObject so = new SerializedObject(prefab.GetComponent<FloatingText>());
            Assert.NotNull(so.FindProperty("label").objectReferenceValue);
        }

        // ---------------------------------------------------------------- Flash e câmera

        [Test]
        public void FlashMaterial_IsBrighterThanTheNormalOne_AndInstanced()
        {
            Material flash = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/VertexColorFlash.mat");
            Material normal = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/VertexColor.mat");

            Assert.NotNull(flash);
            Assert.AreEqual(normal.shader, flash.shader, "mesmo shader: só o tint muda");
            Assert.Greater(flash.GetColor("_Tint").r, 1.5f);
            Assert.IsTrue(flash.enableInstancing);
        }

        [TestCase("Assets/_Project/Prefabs/Enemies/Enemy_Common.prefab")]
        [TestCase("Assets/_Project/Prefabs/Enemies/Enemy_Armored.prefab")]
        [TestCase("Assets/_Project/Prefabs/Enemies/ExplosiveBarrel.prefab")]
        [TestCase("Assets/_Project/Prefabs/Enemies/Boss.prefab")]
        [TestCase("Assets/_Project/Prefabs/Enemies/Boss_Tank.prefab")]
        [TestCase("Assets/_Project/Prefabs/Enemies/Boss_Colossus.prefab")]
        [TestCase("Assets/_Project/Prefabs/Gates/WeaponCrate.prefab")]
        public void HittablePrefabs_HaveAWiredHitFlash(string path)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            HitFlash flash = prefab.GetComponent<HitFlash>();
            Assert.NotNull(flash, path);

            SerializedObject flashSo = new SerializedObject(flash);
            Assert.NotNull(flashSo.FindProperty("flashMaterial").objectReferenceValue, path);
            Assert.AreEqual(prefab.transform.Find("Visual"), flashSo.FindProperty("visualRoot").objectReferenceValue,
                $"{path}: o flash só atinge o Visual (não os textos 3D)");

            foreach (MonoBehaviour component in prefab.GetComponents<MonoBehaviour>())
            {
                if (component is HitFlash) continue;

                SerializedProperty property = new SerializedObject(component).FindProperty("hitFlash");
                if (property == null) continue;

                Assert.AreSame(flash, property.objectReferenceValue, $"{path}: {component.GetType().Name}.hitFlash ligado");
                return;
            }

            Assert.Fail($"{path}: nenhum componente com o campo hitFlash");
        }

        [Test]
        public void CameraPrefab_HasTheShake()
        {
            GameObject camera = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Core/MainCamera.prefab");

            Assert.NotNull(camera.GetComponent<CameraShake>());
            Assert.NotNull(camera.GetComponent<CameraFollowZ>());
        }

        // ---------------------------------------------------------------- Cena

        [Test]
        public void Scene_HasBothManagers_WithAllEffectsAndEventsWired()
        {
            string scene = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Scenes/MainScene.unity"));

            StringAssert.Contains("m_Name: VfxManager", scene);
            StringAssert.Contains("m_Name: FeedbackManager", scene);

            int start = scene.IndexOf("floatingTextPrefab:", System.StringComparison.Ordinal);
            Assert.GreaterOrEqual(start, 0);
            StringAssert.DoesNotContain("floatingTextPrefab: {fileID: 0}", scene.Substring(start, 80));

            int effects = scene.IndexOf("effects:", System.StringComparison.Ordinal);
            string block = scene.Substring(effects, 2200);
            Assert.AreEqual(7, Regex.Matches(block, @"prefab: \{fileID: \d+, guid: ").Count, "7 efeitos com prefab");
            StringAssert.DoesNotContain("prefab: {fileID: 0}", block);

            int feedback = scene.IndexOf("squadDamaged:", System.StringComparison.Ordinal);
            string eventsBlock = scene.Substring(feedback, 300);
            StringAssert.DoesNotContain("{fileID: 0}", eventsBlock, "eventos do FeedbackManager ligados");
        }

        // ---------------------------------------------------------------- Regras de código

        [Test]
        public void FeedbackScripts_NeverInstantiateOrDestroy()
        {
            Regex forbidden = new Regex(@"\b(Instantiate|Destroy|DestroyImmediate)\s*\(");
            string root = Path.Combine(Application.dataPath, "_Project", "Scripts", "Core");

            foreach (string name in new[]
                     { "VfxManager", "PooledEffect", "FloatingText", "CameraShake", "HitFlash", "Feedback", "FeedbackManager", "Haptics", "FeedbackSettings" })
            {
                string code = File.ReadAllText(Path.Combine(root, name + ".cs"));
                Assert.IsFalse(forbidden.IsMatch(code), $"{name}.cs chama Instantiate/Destroy fora do pool.");
            }
        }

        // ---------------------------------------------------------------- Opções e vibração

        [Test]
        public void Settings_AreAllOnByDefault()
        {
            FeedbackSettings.ResetDefaults();

            Assert.IsTrue(FeedbackSettings.Vfx);
            Assert.IsTrue(FeedbackSettings.ScreenShake);
            Assert.IsTrue(FeedbackSettings.Haptics);
            Assert.IsTrue(FeedbackSettings.DamageNumbers);
        }

        [Test]
        public void HapticStrengths_GrowInDurationAndAmplitude()
        {
            Assert.Less(Haptics.DurationOf(HapticStrength.Light), Haptics.DurationOf(HapticStrength.Medium));
            Assert.Less(Haptics.DurationOf(HapticStrength.Medium), Haptics.DurationOf(HapticStrength.Heavy));
            Assert.Less(Haptics.AmplitudeOf(HapticStrength.Light), Haptics.AmplitudeOf(HapticStrength.Medium));
            Assert.Less(Haptics.AmplitudeOf(HapticStrength.Medium), Haptics.AmplitudeOf(HapticStrength.Heavy));
            Assert.LessOrEqual(Haptics.AmplitudeOf(HapticStrength.Heavy), 255, "limite da API do Android");
        }
    }
}
