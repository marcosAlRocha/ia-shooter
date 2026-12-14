using NUnit.Framework;
using UnityEngine;

namespace Vanguard.Tests
{
    public class FermatSpiralTests
    {
        private const float SPACING = 0.3f;

        [Test]
        public void FirstSoldier_IsAtCenter()
        {
            Assert.AreEqual(Vector3.zero, FermatSpiral.GetPosition(0, SPACING));
        }

        [Test]
        public void Radius_FollowsSpacingTimesSqrtOfIndex()
        {
            for (int n = 1; n <= 100; n += 11)
            {
                Vector3 p = FermatSpiral.GetPosition(n, SPACING);
                Assert.AreEqual(SPACING * Mathf.Sqrt(n), p.magnitude, 1e-4f, $"índice {n}");
            }
        }

        [Test]
        public void AllPositions_LieOnGroundPlane()
        {
            for (int n = 0; n < 100; n++)
            {
                Assert.AreEqual(0f, FermatSpiral.GetPosition(n, SPACING).y);
            }
        }

        [Test]
        public void Positions_NeverOverlap_AtVisualCap()
        {
            // Propriedade da espiral áurea: nenhum par fica mais perto que ~0,5·spacing.
            float minAllowed = SPACING * 0.5f;
            for (int i = 0; i < SquadRules.VISUAL_CAP; i++)
            {
                for (int j = i + 1; j < SquadRules.VISUAL_CAP; j++)
                {
                    float d = Vector3.Distance(FermatSpiral.GetPosition(i, SPACING), FermatSpiral.GetPosition(j, SPACING));
                    Assert.GreaterOrEqual(d, minAllowed, $"pares {i}/{j}");
                }
            }
        }

        [Test]
        public void Position_DoesNotDependOnTotalCount()
        {
            Vector3[] small = new Vector3[10];
            Vector3[] large = new Vector3[100];
            FermatSpiral.Fill(small, 10, SPACING);
            FermatSpiral.Fill(large, 100, SPACING);

            for (int i = 0; i < small.Length; i++) Assert.AreEqual(small[i], large[i]);
        }

        [Test]
        public void Radius_GrowsWithCount()
        {
            Assert.AreEqual(0f, FermatSpiral.Radius(1, SPACING));
            Assert.Greater(FermatSpiral.Radius(100, SPACING), FermatSpiral.Radius(10, SPACING));
        }
    }
}
