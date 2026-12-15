using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    /// <summary>Confere, com a câmera de verdade da MainScene, que a pista inteira cabe na tela em várias proporções.</summary>
    public class CameraFramingPlayTests : SceneTestBase
    {
        private static readonly float[] ASPECTS = { 9f / 16f, 1220f / 2712f, 9f / 21f, 3f / 4f };

        private static Camera MainCamera => Camera.main;

        [UnityTest]
        public IEnumerator Lane_FitsTheScreen_OnEveryAspect()
        {
            Camera camera = MainCamera;
            CameraAspectFitter fitter = camera.GetComponent<CameraAspectFitter>();
            Assert.NotNull(fitter, "rode Vanguard/Setup/Camera");

            foreach (float aspect in ASPECTS)
            {
                camera.aspect = aspect;
                fitter.Apply(aspect);
                yield return null;

                // Bordas da pista na linha da tropa e na linha do boss ao nascer: dentro da tela, com folga.
                foreach (float z in new[] { 0f, 12f, 25f })
                {
                    Vector3 left = camera.WorldToViewportPoint(new Vector3(-CameraFraming.LANE_HALF_WIDTH, 0f, z));
                    Vector3 right = camera.WorldToViewportPoint(new Vector3(CameraFraming.LANE_HALF_WIDTH, 0f, z));
                    Assert.Greater(left.x, 0.01f, $"proporção {aspect:F3}, z={z}: a borda esquerda da pista sai da tela");
                    Assert.Less(right.x, 0.99f, $"proporção {aspect:F3}, z={z}: a borda direita da pista sai da tela");
                }

                // A tropa (z = 0) e o alcance máximo das armas (z = 25) aparecem na tela.
                Vector3 squad = camera.WorldToViewportPoint(new Vector3(0f, 0f, 0f));
                Vector3 range = camera.WorldToViewportPoint(new Vector3(0f, 0f, 25f));
                Assert.That(squad.y, Is.InRange(0.01f, 0.99f), $"proporção {aspect:F3}: a tropa sai da tela");
                Assert.That(range.y, Is.InRange(0.0f, 1.0f), $"proporção {aspect:F3}: o alcance das armas passa do topo da tela");
            }
        }

        [UnityTest]
        public IEnumerator Fitter_FollowsAspectChanges_WithoutDrifting()
        {
            Camera camera = MainCamera;
            CameraAspectFitter fitter = camera.GetComponent<CameraAspectFitter>();

            camera.aspect = 9f / 21f;
            yield return null; // o Update do fitter percebe a mudança
            Vector3 tall = camera.transform.position;

            camera.aspect = 9f / 16f;
            yield return null;
            camera.aspect = 9f / 21f;
            yield return null;

            Assert.AreEqual(tall.y, camera.transform.position.y, 1e-4f, "voltar à mesma proporção deve dar a mesma posição");
            Assert.AreEqual(tall.z, camera.transform.position.z, 1e-4f);
            Assert.AreEqual(50f, camera.transform.eulerAngles.x, 1e-3f, "a inclinação não muda");
            Assert.AreEqual(45f, camera.fieldOfView, 1e-3f, "o FOV não muda");
            Assert.AreEqual(Vector3.zero.x, camera.transform.position.x, 1e-5f);
            Assert.AreEqual(9f / 21f, fitter.AppliedAspect, 1e-4f);
        }
    }
}
