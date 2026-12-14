using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vanguard
{
    /// <summary>Base genérica para canais de evento com um argumento.</summary>
    public abstract class EventChannelSO<T> : ScriptableObject
    {
        private readonly List<Action<T>> listeners = new List<Action<T>>(8);

        public int ListenerCount => listeners.Count;

        public void Raise(T value)
        {
            for (int i = listeners.Count - 1; i >= 0; i--)
            {
                if (i < listeners.Count) listeners[i]?.Invoke(value);
            }
        }

        public void RegisterListener(Action<T> listener)
        {
            if (listener == null || listeners.Contains(listener)) return;
            listeners.Add(listener);
        }

        public void UnregisterListener(Action<T> listener)
        {
            listeners.Remove(listener);
        }

        private void OnDisable()
        {
            listeners.Clear();
        }
    }
}
