using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Espiral de Fermat (filotaxia): posição n = (r, θ) com r = spacing·√n e θ = n·ângulo áureo.
    /// A posição de um índice não depende do total, então adicionar soldados não move os existentes.
    /// Plano XZ, y = 0.
    /// </summary>
    public static class FermatSpiral
    {
        /// <summary>Ângulo áureo em radianos (≈ 137,508°).</summary>
        public static readonly float GOLDEN_ANGLE = Mathf.PI * (3f - Mathf.Sqrt(5f));

        public static Vector3 GetPosition(int index, float spacing)
        {
            float radius = spacing * Mathf.Sqrt(index);
            float angle = index * GOLDEN_ANGLE;
            return new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        }

        /// <summary>Preenche o buffer (sem alocar) com as posições dos <paramref name="count"/> primeiros índices.</summary>
        public static void Fill(Vector3[] buffer, int count, float spacing)
        {
            int n = Mathf.Min(count, buffer.Length);
            for (int i = 0; i < n; i++) buffer[i] = GetPosition(i, spacing);
        }

        /// <summary>Raio ocupado por <paramref name="count"/> soldados.</summary>
        public static float Radius(int count, float spacing)
        {
            return count <= 1 ? 0f : spacing * Mathf.Sqrt(count - 1);
        }
    }
}
