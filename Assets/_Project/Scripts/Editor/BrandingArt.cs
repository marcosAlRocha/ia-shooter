using UnityEngine;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Arte do ícone e do splash desenhada por código (sem arquivos de terceiros): duas divisas (a azul grande e a
    /// laranja pequena, como insígnia de patente) sobre um fundo azul-marinho. Determinística: o mesmo tamanho gera
    /// sempre os mesmos pixels.
    /// </summary>
    public static class BrandingArt
    {
        private static readonly Color TOP = new Color(0.07f, 0.13f, 0.27f, 1f);
        private static readonly Color BOTTOM = new Color(0.02f, 0.05f, 0.13f, 1f);
        private static readonly Color GLOW = new Color(0f, 0.66f, 1f, 1f);
        private static readonly Color CYAN = new Color(0f, 0.66f, 1f, 1f);
        private static readonly Color ORANGE = new Color(1f, 0.62f, 0.11f, 1f);

        // Coordenadas normalizadas (0..1, y para cima).
        private static readonly Vector2 BIG_A = new Vector2(0.22f, 0.80f);
        private static readonly Vector2 BIG_B = new Vector2(0.50f, 0.34f);
        private static readonly Vector2 BIG_C = new Vector2(0.78f, 0.80f);
        private const float BIG_RADIUS = 0.065f;

        private static readonly Vector2 SMALL_A = new Vector2(0.39f, 0.76f);
        private static readonly Vector2 SMALL_B = new Vector2(0.50f, 0.585f);
        private static readonly Vector2 SMALL_C = new Vector2(0.61f, 0.76f);
        private const float SMALL_RADIUS = 0.034f;

        /// <summary>Ícone quadrado com fundo. Com <paramref name="transparentBackground"/> só as divisas (logo do splash).</summary>
        public static Texture2D Render(int size, bool transparentBackground)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            float aa = 1.5f / size; // largura da suavização de borda

            for (int y = 0; y < size; y++)
            {
                float v = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    Vector2 p = new Vector2(u, v);

                    Color color = transparentBackground ? new Color(0f, 0f, 0f, 0f) : Background(p);

                    // Divisa azul, com um leve brilho mais claro na aresta de cima.
                    float dBig = DistanceToChevron(p, BIG_A, BIG_B, BIG_C) - BIG_RADIUS;
                    color = Over(color, Color.Lerp(CYAN, Color.white, Mathf.Clamp01((p.y - 0.5f) * 0.25f)), Coverage(dBig, aa));

                    // Divisa laranja dentro da abertura.
                    float dSmall = DistanceToChevron(p, SMALL_A, SMALL_B, SMALL_C) - SMALL_RADIUS;
                    color = Over(color, ORANGE, Coverage(dSmall, aa));

                    pixels[y * size + x] = color;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private static Color Background(Vector2 p)
        {
            Color color = Color.Lerp(BOTTOM, TOP, p.y);

            // Brilho suave azul atrás da divisa.
            float dx = p.x - 0.5f;
            float dy = p.y - 0.58f;
            float glow = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / 0.55f);
            color = Color.Lerp(color, GLOW, glow * glow * 0.22f);
            color.a = 1f;
            return color;
        }

        private static float Coverage(float signedDistance, float aa)
        {
            return Mathf.Clamp01(0.5f - signedDistance / aa);
        }

        private static Color Over(Color under, Color over, float coverage)
        {
            if (coverage <= 0f) return under;

            float alpha = coverage * over.a;
            float outAlpha = alpha + under.a * (1f - alpha);
            if (outAlpha <= 0f) return new Color(0f, 0f, 0f, 0f);

            Color rgb = (over * alpha + under * under.a * (1f - alpha)) / outAlpha;
            rgb.a = outAlpha;
            return rgb;
        }

        private static float DistanceToChevron(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            return Mathf.Min(DistanceToSegment(p, a, b), DistanceToSegment(p, b, c));
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Vector2.Dot(ab, ab));
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
