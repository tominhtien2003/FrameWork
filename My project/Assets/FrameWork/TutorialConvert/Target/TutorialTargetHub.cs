using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    [DisallowMultipleComponent]
    public sealed class TutorialTargetHub : MonoBehaviour
    {
        [SerializeField] private List<TutorialTarget> targets = new List<TutorialTarget>();
        private readonly Dictionary<TutorialTargetID, TutorialTarget> _lookup = new Dictionary<TutorialTargetID, TutorialTarget>();

        private readonly HashSet<TutorialTarget> _registeredTargets = new HashSet<TutorialTarget>();
    
        private bool _isInitialized = false;

        private void OnEnable()
        {
            Init();
        }

        public void Init()
        {
            if (_isInitialized)
            {
                return;
            }
            _isInitialized = true;
            TutorialEvent.ActionRegisterTarget += HandleTargetRegister;
        
            _lookup.Clear();
            _registeredTargets.Clear();
            
            foreach (var target in targets)
            {
                TryRegisterTarget(target);
            }

            var activeTargets = TutorialEvent.EnumerateActiveTargets();
            while (activeTargets.MoveNext())
                TryRegisterTarget(activeTargets.Current);
        }
        public bool TryGet(TutorialTargetID id, out TutorialTarget target)
        {
            target = null;

            if (!_isInitialized || id == null) return false;

            if (!_lookup.TryGetValue(id, out target)) return false;

            if (target != null && target.isActiveAndEnabled) return true;
        
            return false;
        }
        private void HandleTargetRegister(TutorialTarget target, int delta)
        {
            if (delta == 1)
            {
                TryRegisterTarget(target);
            }
            else if (delta == -1)
            {
                NotifyTargetDisabled(target);
            }
        }
        private void NotifyTargetDisabled(TutorialTarget target)
        {
            _registeredTargets.Remove(target);
            if (target == null || target.TargetID == null)
            {
                return;
            }

            if (!_lookup.TryGetValue(target.TargetID, out var current) || !ReferenceEquals(current, target))
            {
                return;
            }

            _lookup.Remove(target.TargetID);

            // Nếu có Target khác cùng ID đang hoạt động, dùng nó thay thế.
            foreach (var candidate in _registeredTargets)
            {
                if (candidate != null && 
                    !ReferenceEquals(candidate, target) && 
                    candidate.isActiveAndEnabled && 
                    candidate.TargetID == target.TargetID)
                {
                    _lookup.Add(candidate.TargetID, candidate);
                    break;
                }
            }
        }
        private bool TryRegisterTarget(TutorialTarget target)
        {
            if (target == null || target.TargetID == null)
            {
#if UNITY_EDITOR
                Debug.LogError($"[TutorialTargetHub] TryRegisterTarget: Target ID is null");
#endif
                return false;
            }

            if (!target.isActiveAndEnabled)
            {
                return false;
            }
            if (!_registeredTargets.Add(target)) return true;
            return TryAddTargetToLookup(target);
        }
        private bool TryAddTargetToLookup(TutorialTarget target)
        {
            if (target == null || target.TargetID == null || !target.isActiveAndEnabled)
            {
                return false;
            }

            if (_lookup.TryGetValue(target.TargetID, out TutorialTarget existingTarget))
            {
                bool equal = ReferenceEquals(existingTarget, target);
#if UNITY_EDITOR
                if (!equal)
                {
                    Debug.LogWarning($"[TutorialTargetHub] Duplicate TargetId: {target.TargetID.name}", target);
                }
#endif
                return equal;
            }

            _lookup.Add(target.TargetID, target);
            return true;
        }
        public void Release()
        {
            TutorialEvent.ActionRegisterTarget -= HandleTargetRegister;
            _lookup.Clear();
            _registeredTargets.Clear();
            _isInitialized = false;
        }

        private void OnDestroy()
        {
            Release();
        }

        private void OnDisable() => Release();
    }
}
