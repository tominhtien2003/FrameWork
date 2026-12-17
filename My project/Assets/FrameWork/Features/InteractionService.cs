using System;
using UnityEngine;

namespace FrameWork
{
    public sealed class InteractionService
    {
        bool busy;

        static bool InRange(Vector3 actor, Vector3 target, float range) =>
            range >= 0 && !float.IsInfinity(range) && Vector3.Distance(actor, target) <= range;

        public bool TryInteract(Vector3 actor, Vector3 target, float range, Func<bool> condition, Func<bool> action)
        {
            if (busy || action == null || !InRange(actor, target, range)) return false;
            busy = true;
            try { return (condition == null || condition()) && action(); }
            finally { busy = false; }
        }

        public bool TryInteract(Transform actor, IndicatorTarget target, int index)
        {
            if (busy || !actor || !target || target.IsDismissed ||
                !InRange(actor.position, target.WorldPosition, target.Range)) return false;
            busy = true;
            try
            {
                return target.CanInteract(actor) && index >= 0 && index < target.Actions.Count &&
                    target.Actions[index]?.TryActivate() == true;
            }
            finally { busy = false; }
        }
    }
}
