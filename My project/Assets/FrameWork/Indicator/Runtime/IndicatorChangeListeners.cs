using System;
using System.Collections.Generic;

namespace FrameWork
{
    /// <summary>Reusable internal view subscriptions, independent of public gameplay delegates.</summary>
    internal struct IndicatorChangeListeners
    {
        private Action first;
        private List<Action> additional;
        private int dispatchDepth;

        public void Add(Action listener)
        {
            if (listener == null || first == listener) return;
            if (first == null && dispatchDepth == 0)
            {
                first = listener;
                return;
            }

            additional ??= new List<Action>();
            if (!additional.Contains(listener)) additional.Add(listener);
        }

        public void Remove(Action listener)
        {
            if (listener == null) return;
            if (first == listener)
            {
                first = null;
                if (dispatchDepth == 0) Compact();
                return;
            }

            if (additional == null) return;
            int index = additional.IndexOf(listener);
            if (index < 0) return;
            if (dispatchDepth == 0) additional.RemoveAt(index);
            else additional[index] = null;
        }

        public void Invoke()
        {
            int count = additional?.Count ?? 0;
            if (first == null && count == 0) return;
            dispatchDepth++;
            try
            {
                // Removed listeners stop immediately; additions wait for the next notification.
                first?.Invoke();
                for (int i = 0; i < count; i++) additional[i]?.Invoke();
            }
            finally
            {
                if (--dispatchDepth == 0) Compact();
            }
        }

        private void Compact()
        {
            if (additional == null) return;
            for (int i = additional.Count - 1; i >= 0; i--)
                if (additional[i] == null) additional.RemoveAt(i);

            if (first != null || additional.Count == 0) return;
            first = additional[0];
            additional.RemoveAt(0);
        }
    }
}
