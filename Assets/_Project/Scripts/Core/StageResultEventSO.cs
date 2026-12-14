using UnityEngine;

namespace Vanguard
{
    /// <summary>Canal de evento com o resultado da fase (vitória ou derrota).</summary>
    [CreateAssetMenu(menuName = "Vanguard/Events/Stage Result Event", fileName = "StageResultEvent")]
    public class StageResultEventSO : EventChannelSO<StageResult> { }
}
