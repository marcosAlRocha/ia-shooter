using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Vanguard.Tests
{
    public class CameraFramingTests
    {
        // Posição, inclinação e FOV de desenho do prefab da câmera (ProjectSetup).
        private static readonly Vector3 DESIGN = new Vector3(0f, 16.1f, -8.5f);
        private const float PITCH = 50f;
        private const float FOV = 45f;

        private const float REFERENCE = 9f / 16f;
        private const float REDMI = 1220f / 2712f;   // 20:9, o aparelho de teste
        private const float VERY_TALL = 9f / 21f;
        private const float TABLET = 3f / 4f;

        private static readonly float[] ASPECTS = { REFERENCE, REDMI, VERY_TALL, TABLET, 1f, 16f / 9f };

        private static float HalfWidthAtSquad(Vector3 camera, float aspect)
        {
            float depth = CameraFraming.DepthOfGroundPoint(camera, PITCH, 0f);
            return CameraFraming.HalfWidthAtDepth(depth, FOV, aspect);
        }

        // ---------------------------------------------------------------- Matemática

        [Test]
        public void DesignPosition_ClipsTheLane_EvenOnTheReferenceScreen()
        {
            // O defeito que motivou a issue: sem o ajuste, a pista (±4,5) não cabe nem em 9:16.
            Assert.Less(HalfWidthAtSquad(DESIGN, REFERENCE), CameraFraming.LANE_HALF_WIDTH);
            Assert.Less(HalfWidthAtSquad(DESIGN, REDMI), HalfWidthAtSquad(DESIGN, REFERENCE));
        }

        [Test]
        public void Fit_ShowsTheWholeLaneWithMargin_OnEveryAspect()
        {
            foreach (float aspect in ASPECTS)
            {
                Vector3 camera = CameraFraming.Fit(DESIGN, PITCH, FOV, aspect);

                Assert.GreaterOrEqual(HalfWidthAtSquad(camera, aspect) + 1e-3f, CameraFraming.LANE_HALF_WIDTH + CameraFraming.SIDE_MARGIN,
                    $"proporção {aspect:F3}: a pista não cabe na largura");
            }
        }

        [Test]
        public void Fit_ReachesTheWeaponRange_OnEveryAspect()
        {
            foreach (float aspect in ASPECTS)
            {
                Vector3 camera = CameraFraming.Fit(DESIGN, PITCH, FOV, aspect);

                Assert.GreaterOrEqual(CameraFraming.FarGroundZ(camera, PITCH, FOV) + 1e-3f, CameraFraming.MIN_VISIBLE_FAR_Z,
                    $"proporção {aspect:F3}: dá para acertar algo fora da tela");
            }
        }

        [Test]
        public void Fit_KeepsTheSquadRowOnScreen()
        {
            foreach (float aspect in ASPECTS)
            {
                Vector3 camera = CameraFraming.Fit(DESIGN, PITCH, FOV, aspect);

                Assert.Less(CameraFraming.NearGroundZ(camera, PITCH, FOV), -1f, $"proporção {aspect:F3}: a tropa (z = 0) sai da tela por baixo");
            }
        }

        [Test]
        public void Fit_TallerScreensMoveTheCameraFurtherBack()
        {
            float depthReference = CameraFraming.DepthOfGroundPoint(CameraFraming.Fit(DESIGN, PITCH, FOV, REFERENCE), PITCH, 0f);
            float depthRedmi = CameraFraming.DepthOfGroundPoint(CameraFraming.Fit(DESIGN, PITCH, FOV, REDMI), PITCH, 0f);
            float depthVeryTall = CameraFraming.DepthOfGroundPoint(CameraFraming.Fit(DESIGN, PITCH, FOV, VERY_TALL), PITCH, 0f);

            Assert.Less(depthReference, depthRedmi);
            Assert.Less(depthRedmi, depthVeryTall);
        }

        [Test]
        public void Fit_NeverMovesCloserThanTheDesignPosition()
        {
            foreach (float aspect in ASPECTS)
            {
                Vector3 camera = CameraFraming.Fit(DESIGN, PITCH, FOV, aspect);

                Assert.GreaterOrEqual(camera.y, DESIGN.y - 1e-4f);
                Assert.LessOrEqual(camera.z, DESIGN.z + 1e-4f);
            }
        }

        [Test]
        public void Fit_MovesOnlyAlongTheViewAxis_KeepingPitchAndX()
        {
            Vector3 camera = CameraFraming.Fit(DESIGN, PITCH, FOV, REDMI);
            Vector3 moved = camera - DESIGN;
            Vector3 axis = Quaternion.Euler(PITCH, 0f, 0f) * Vector3.forward;

            Assert.AreEqual(0f, moved.x, 1e-5f);
            Assert.Less(Vector3.Dot(moved.normalized, axis), -0.9999f, "deve recuar exatamente no sentido oposto ao eixo de visão");
        }

        [Test]
        public void Fit_ZeroMargin_AndNothingToFix_LeavesTheCameraAlone()
        {
            // Com uma pista estreita e sem exigência de alcance, a posição de desenho já basta.
            Vector3 camera = CameraFraming.Fit(DESIGN, PITCH, FOV, REFERENCE, 0f, 2f, 0f, 10f);

            Assert.AreEqual(DESIGN.y, camera.y, 1e-5f);
            Assert.AreEqual(DESIGN.z, camera.z, 1e-5f);
        }

        [Test]
        public void Redmi_NumbersMatchTheHandCalculation()
        {
            Vector3 camera = CameraFraming.Fit(DESIGN, PITCH, FOV, REDMI);

            // Meia-largura exigida = 4,5 + 0,4; a profundidade necessária vem de largura = profundidade × tan(22,5°) × proporção.
            Assert.AreEqual(4.9f, HalfWidthAtSquad(camera, REDMI), 5e-3f);
        }

        // ---------------------------------------------------------------- Prefab e cena

        [Test]
        public void CameraPrefab_HasTheAspectFitter()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Core/MainCamera.prefab");
            Assert.NotNull(prefab);
            Assert.NotNull(prefab.GetComponent<CameraAspectFitter>(), "rode Vanguard/Setup/Camera");
            Assert.AreEqual(PITCH, prefab.transform.eulerAngles.x, 1e-3f);
            Assert.AreEqual(FOV, prefab.GetComponent<Camera>().fieldOfView, 1e-3f);
            Assert.AreEqual(DESIGN, prefab.transform.position);
        }

        [Test]
        public void MainScene_CameraHasTheFitter_AndTheUiExpands()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainScene.unity", OpenSceneMode.Single);

            Camera camera = Camera.main;
            Assert.NotNull(camera);
            Assert.NotNull(camera.GetComponent<CameraAspectFitter>(), "a câmera da cena precisa do CameraAspectFitter");

            CanvasScaler scaler = Object.FindFirstObjectByType<CanvasScaler>();
            Assert.AreEqual(CanvasScaler.ScreenMatchMode.Expand, scaler.screenMatchMode, "Expand: nada cortado em telas altas");
            Assert.AreEqual(new Vector2(1080f, 1920f), scaler.referenceResolution);
        }

        [Test]
        public void MainScene_CenteredUiFitsTheReferenceWidth()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainScene.unity", OpenSceneMode.Single);
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            const float HALF = 540f; // metade de 1080: a largura mínima do canvas em Expand

            int checkedCount = 0;
            foreach (RectTransform rect in canvas.GetComponentsInChildren<RectTransform>(true))
            {
                // Só os elementos centralizados (âncora no meio) com tamanho fixo: os esticados e os presos às bordas acompanham a tela.
                if (rect.anchorMin != new Vector2(0.5f, 0.5f) || rect.anchorMax != new Vector2(0.5f, 0.5f)) continue;

                Vector3[] corners = new Vector3[4];
                float width = rect.sizeDelta.x;
                float centerX = rect.anchoredPosition.x;
                // Posição relativa ao canvas: soma os deslocamentos dos pais também centralizados.
                for (Transform parent = rect.parent; parent != null && parent.GetComponent<Canvas>() == null; parent = parent.parent)
                {
                    RectTransform parentRect = parent as RectTransform;
                    if (parentRect != null && parentRect.anchorMin == new Vector2(0.5f, 0.5f) && parentRect.anchorMax == new Vector2(0.5f, 0.5f))
                    {
                        centerX += parentRect.anchoredPosition.x;
                    }
                }

                Assert.LessOrEqual(Mathf.Abs(centerX) + width * 0.5f, HALF + 0.5f, $"{rect.name} passa da largura mínima de 1080");
                checkedCount++;
            }

            Assert.Greater(checkedCount, 20, "a varredura precisa cobrir os elementos da interface");
        }
    }
}
