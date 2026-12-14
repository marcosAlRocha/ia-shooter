using UnityEngine;

namespace Vanguard
{
    /// <summary>Parâmetros do barril explosivo.</summary>
    [CreateAssetMenu(menuName = "Vanguard/Barrel Data", fileName = "BarrelData")]
    public class BarrelDataSO : ScriptableObject
    {
        [Tooltip("Vida do barril. Zerando, ele explode.")]
        [Min(1f)] public float health = 10f;

        [Tooltip("Raio da explosão (m), via OverlapSphereNonAlloc.")]
        [Min(0.5f)] public float explosionRadius = 3.5f;

        [Tooltip("Dano da explosão a inimigos, barris vizinhos e portões evolutivos.")]
        [Min(0f)] public float explosionDamage = 30f;

        [Tooltip("Soldados perdidos se a explosão pegar a tropa (contato ou dentro do raio).")]
        [Min(0)] public int squadDamage = 5;
    }
}
