using System.Collections.Generic;
using UnityEngine;

namespace Vanguard
{
    /// <summary>Lista ordenada de fases. O <c>currentStage</c> do save indexa aqui (0 = fase 1).</summary>
    [CreateAssetMenu(menuName = "Vanguard/Stage Catalog", fileName = "StageCatalog")]
    public class StageCatalogSO : ScriptableObject
    {
        [Tooltip("Fases na ordem de jogo.")]
        public List<StageConfigSO> stages = new List<StageConfigSO>();

        public int Count => stages.Count;

        /// <summary>Fase pelo índice (0 = primeira). Índices fora do intervalo são limitados.</summary>
        public StageConfigSO Get(int index)
        {
            if (stages.Count == 0) return null;
            return stages[Mathf.Clamp(index, 0, stages.Count - 1)];
        }

        public bool HasNext(int index)
        {
            return index + 1 < stages.Count;
        }
    }
}
