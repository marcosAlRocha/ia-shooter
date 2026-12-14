using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Canal de evento sem parâmetro. Desacopla Gameplay de UI (CLAUDE.md §4.A).
    /// Raise() não aloca: itera a lista por índice, de trás para frente.
    /// </summary>
    [CreateAssetMenu(menuName = "Vanguard/Events/Game Event", fileName = "GameEvent")]
    public class GameEventSO : ScriptableObject
    {
        private readonly List<Action> listeners = new List<Action>(8);

        public int ListenerCount => listeners.Count;

        public void Raise()
        {
            for (int i = listeners.Count - 1; i >= 0; i--)
            {
                if (i < listeners.Count) listeners[i]?.Invoke();
            }
        }

        public void RegisterListener(Action listener)
        {
            if (listener == null || listeners.Contains(listener)) return;
            listeners.Add(listener);
        }

        public void UnregisterListener(Action listener)
        {
            listeners.Remove(listener);
        }

        private void OnDisable()
        {
            // Evita listeners órfãos ao recarregar domínio / sair do Play Mode no Editor.
            listeners.Clear();
        }
    }
}
