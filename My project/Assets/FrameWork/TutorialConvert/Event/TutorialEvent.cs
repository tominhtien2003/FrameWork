using System;
using System.Collections.Generic;

namespace FrameWork
{
    public static class TutorialEvent
    {
        private static readonly HashSet<TutorialTarget> ActiveTargets = new HashSet<TutorialTarget>();

        public static event Action<TutorialTarget, int> ActionRegisterTarget;

        internal static HashSet<TutorialTarget>.Enumerator EnumerateActiveTargets() => ActiveTargets.GetEnumerator();

        public static void OnActionRegisterTarget(TutorialTarget target, int delta)
        {
            if (ReferenceEquals(target, null)) return;

            if (delta == 1)
            {
                if (target == null || !target.isActiveAndEnabled || !ActiveTargets.Add(target)) return;
            }
            else if (delta == -1)
            {
                if (!ActiveTargets.Remove(target)) return;
            }
            else return;

            ActionRegisterTarget?.Invoke(target, delta);
        }
    
        public static void Release()
        {
            ActionRegisterTarget = null;
            ActiveTargets.Clear();
        }
    }
}
