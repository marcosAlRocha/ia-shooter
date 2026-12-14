using NUnit.Framework;
using UnityEngine;

namespace Vanguard.Tests
{
    public class SquadDamageRulesTests
    {
        // ---- Contato com inimigo (dano fixo, piso em 0)
        [TestCase(10, 3, 3)]
        [TestCase(10, 10, 10)]
        [TestCase(10, 25, 10)]
        [TestCase(0, 5, 0)]
        [TestCase(10, 0, 0)]
        [TestCase(10, -4, 0)]
        public void ContactLoss_NeverExceedsActiveCount(int count, int damage, int expected)
        {
            Assert.AreEqual(expected, SquadDamageRules.ContactLoss(count, damage));
        }

        // ---- Esmagamento (fração, arredonda para cima, mínimo 1)
        [TestCase(10, 0.3f, 3)]
        [TestCase(10, 0.25f, 3)]
        [TestCase(7, 0.3f, 3)]
        [TestCase(100, 0.5f, 50)]
        [TestCase(3, 0.01f, 1)]
        [TestCase(1, 0.3f, 1)]
        [TestCase(10, 1f, 10)]
        [TestCase(10, 5f, 10)]
        [TestCase(10, 0f, 0)]
        [TestCase(10, -1f, 0)]
        [TestCase(0, 0.5f, 0)]
        [TestCase(9999, 0.3f, 3000)]
        [TestCase(100, 0.3f, 30)]   // 100 * 0.3f = 30.000002 em float: não pode virar 31
        [TestCase(1000, 0.1f, 100)]
        [TestCase(50, 0.2f, 10)]
        [TestCase(70, 0.3f, 21)]
        public void CrushLoss_CeilsFraction_WithMinimumOne(int count, float fraction, int expected)
        {
            Assert.AreEqual(expected, SquadDamageRules.CrushLoss(count, fraction));
        }

        [Test]
        public void Loss_NeverLeavesCounterNegative()
        {
            for (int count = 0; count <= 50; count++)
            {
                Assert.GreaterOrEqual(count - SquadDamageRules.ContactLoss(count, 20), 0);
                Assert.GreaterOrEqual(count - SquadDamageRules.CrushLoss(count, 0.9f), 0);
            }
        }

        // ---- Dados configuráveis em ScriptableObject (não hardcoded)
        [Test]
        public void EnemyData_HasSaneDefaults()
        {
            EnemyDataSO data = ScriptableObject.CreateInstance<EnemyDataSO>();

            Assert.GreaterOrEqual(data.contactDamage, 0);
            Assert.Greater(data.maxHealth, 0f);
            Assert.GreaterOrEqual(data.moveSpeed, 0f);
            Object.DestroyImmediate(data);
        }

        [Test]
        public void ObstacleData_DefaultFraction_IsWithinZeroAndOne()
        {
            ObstacleDataSO data = ScriptableObject.CreateInstance<ObstacleDataSO>();

            Assert.That(data.crushFraction, Is.InRange(0f, 1f));
            Object.DestroyImmediate(data);
        }
    }
}
