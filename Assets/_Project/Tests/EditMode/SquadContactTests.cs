using NUnit.Framework;
using UnityEngine;

namespace Vanguard.Tests
{
    /// <summary>Contato preciso da tropa (Issue 6.16): círculo da formação contra a caixa do alvo, sem os cantos do quadrado.</summary>
    public class SquadContactTests
    {
        private const float SPACING = 0.28f;
        private const float ENEMY = 0.9f;

        private static Bounds Enemy(float x, float z, float size = ENEMY)
        {
            return new Bounds(new Vector3(x, size * 0.5f, z), new Vector3(size, size, size));
        }

        [Test]
        public void ContactRadius_SegueARaioDaEspiralMaisOSoldado()
        {
            Assert.AreEqual(0.2f, SquadContact.ContactRadius(1, SPACING), 0.0001f);
            Assert.AreEqual(0.2f, SquadContact.ContactRadius(0, SPACING), 0.0001f); // sem soldados vale como 1
            Assert.AreEqual(SPACING * Mathf.Sqrt(99f) + 0.2f, SquadContact.ContactRadius(100, SPACING), 0.0001f);
        }

        [Test]
        public void Triggers_GrosseiroSempreContemOCirculoDeContato()
        {
            foreach (int count in new[] { 1, 10, 50, 100 })
            {
                Assert.Greater(SquadContact.TriggerHalfSize(count, SPACING), SquadContact.ContactRadius(count, SPACING),
                    $"{count} soldados: a caixa precisa conter o círculo, senão o Stay nunca chega");
            }
        }

        [Test]
        public void Touches_CantoDoQuadrado_NaoCausaDano()
        {
            // 100 soldados: círculo de ~2,99 m. A caixa antiga ia a 3,14 m em X e Z, então um inimigo de 0,9 m
            // centrado em (3,0; 3,0) já estava "dentro" dela, mas o ponto mais próximo dele fica a ~3,6 m do centro.
            float radius = SquadContact.ContactRadius(100, SPACING);
            Bounds diagonal = Enemy(3.0f, 3.0f);
            float oldHalf = radius + 0.15f;

            Assert.Less(diagonal.min.x, oldHalf, "o caso só vale se o trigger antigo (quadrado) tocasse o inimigo");
            Assert.IsFalse(SquadContact.Touches(Vector3.zero, radius, diagonal));
        }

        [Test]
        public void Touches_AFrenteEOLadoDaFormacao_CausamDano()
        {
            float radius = SquadContact.ContactRadius(100, SPACING);

            Assert.IsTrue(SquadContact.Touches(Vector3.zero, radius, Enemy(0f, 3.0f)), "à frente");
            Assert.IsTrue(SquadContact.Touches(Vector3.zero, radius, Enemy(3.2f, 0f)), "no lado");
            Assert.IsTrue(SquadContact.Touches(Vector3.zero, radius, Enemy(0f, 0f)), "em cima da tropa");
        }

        [Test]
        public void Touches_LongeNaoCausaDano()
        {
            float radius = SquadContact.ContactRadius(100, SPACING);

            Assert.IsFalse(SquadContact.Touches(Vector3.zero, radius, Enemy(0f, 4.0f)));
            Assert.IsFalse(SquadContact.Touches(Vector3.zero, radius, Enemy(4.0f, 0f)));
        }

        [Test]
        public void Touches_TropaPequena_ExigeEncostarNoSoldado()
        {
            // 1 soldado: raio de contato 0,2 m. Um inimigo de 0,9 m (meia-largura 0,45) a 0,6 m de distância
            // tem a borda a 0,15 m do centro (toca); a 0,8 m a borda fica a 0,35 m (não toca).
            float radius = SquadContact.ContactRadius(1, SPACING);

            Assert.IsTrue(SquadContact.Touches(Vector3.zero, radius, Enemy(0f, 0.6f)));
            Assert.IsFalse(SquadContact.Touches(Vector3.zero, radius, Enemy(0f, 0.8f)));
        }

        [Test]
        public void Touches_IgnoraAAltura()
        {
            float radius = SquadContact.ContactRadius(10, SPACING);
            Bounds high = new Bounds(new Vector3(0f, 50f, 1.0f), new Vector3(ENEMY, ENEMY, ENEMY));

            Assert.IsTrue(SquadContact.Touches(Vector3.zero, radius, high));
        }

        [Test]
        public void Touches_BossQueCobreAPista_ToqueNaFrente()
        {
            // Boss: caixa de 9 m de largura. Só a frente (Z) decide.
            float radius = SquadContact.ContactRadius(40, SPACING);
            Bounds boss = new Bounds(new Vector3(0f, 1.25f, 5.0f), new Vector3(9f, 2.5f, 2.0f)); // frente em z = 4

            Assert.IsFalse(SquadContact.Touches(Vector3.zero, radius, boss), "frente a 4 m, raio ~1,9 m");
            boss.center = new Vector3(0f, 1.25f, 2.5f); // frente em z = 1,5
            Assert.IsTrue(SquadContact.Touches(Vector3.zero, radius, boss));
        }
    }
}
