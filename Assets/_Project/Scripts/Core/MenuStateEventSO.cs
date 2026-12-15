using UnityEngine;

namespace Vanguard
{
    /// <summary>Canal de evento com o estado da tela inicial.</summary>
    [CreateAssetMenu(menuName = "Vanguard/Events/Menu State Event", fileName = "MenuStateEvent")]
    public class MenuStateEventSO : EventChannelSO<MenuState> { }
}
