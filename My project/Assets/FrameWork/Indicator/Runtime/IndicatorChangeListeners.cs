using System;
using System.Collections.Generic;

namespace FrameWork
{
    /// <summary>Reusable internal view subscriptions, independent of public gameplay delegates.</summary>
    internal sealed class IndicatorChangeListeners
    {
        private readonly List<Action> listeners = new List<Action>();
        private int dispatchDepth;

        public void Add(Action listener)
        {
            if (!listeners.Contains(listener)) listeners.Add(listener);
        }

        public void Remove(Action listener)
        {
            int index = listeners.IndexOf(listener);
            if (index < 0) return;
            if (dispatchDepth == 0) listeners.RemoveAt(index);
            else listeners[index] = null;
        }

        public void Invoke()
        {
            int count = listeners.Count;
            dispatchDepth++;
            try
            {
                // Removed listeners stop immediately; additions wait for the next notification.
                for (int i = 0; i < count; i++) listeners[i]?.Invoke();
            }
            finally
            {
                if (--dispatchDepth == 0)
                    for (int i = listeners.Count - 1; i >= 0; i--)
                        if (listeners[i] == null) listeners.RemoveAt(i);
            }
        }
    }
}
