using System;
using UnityEngine;
using UnityEngine.Events;

namespace FrameWork
{
    /// <summary>
    /// Vùng kích hoạt/tương tác dùng chung 2D và 3D, hỗ trợ ConditionSet, cooldown và oneShot.
    /// Cắm trực tiếp với IInteractable và không cấp phát GC khi kiểm tra.
    /// </summary>
    [AddComponentMenu("FrameWork/Features/Trigger Volume")]
    public sealed class TriggerVolume : MonoBehaviour, IInteractable
    {
        [SerializeField] private bool use2D;
        [SerializeField] private bool triggerOnEnter = true;
        [SerializeField] private LayerMask activatorLayers = -1;
        [SerializeField] private string requiredTag;
        [SerializeField] private ConditionSet conditionSet;
        [SerializeField, Min(0f)] private float cooldown;
        [SerializeField] private bool oneShot;
        [SerializeField] private UnityEvent onTriggered;

        private ConditionContext _conditionContext;
        private float _nextReadyTime;
        private bool _consumed;

        public event Action<InteractionContext> Triggered;
        public int TriggerCount { get; private set; }
        public bool IsConsumed => _consumed;

        public void SetConditionContext(ConditionContext context) => _conditionContext = context;

        public void ResetVolume()
        {
            _consumed = false;
            _nextReadyTime = 0f;
            TriggerCount = 0;
        }

        public bool CanInteract(in InteractionContext context)
        {
            if (!isActiveAndEnabled || _consumed) return false;
            if (Time.time < _nextReadyTime) return false;
            if (conditionSet != null && (_conditionContext == null || !conditionSet.Evaluate(_conditionContext)))
                return false;
            return true;
        }

        public bool TryInteract(in InteractionContext context)
        {
            if (!CanInteract(in context)) return false;

            if (oneShot) _consumed = true;
            else if (cooldown > 0f) _nextReadyTime = Time.time + cooldown;

            TriggerCount++;
            Triggered?.Invoke(context);
            onTriggered?.Invoke();
            return true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (use2D || !triggerOnEnter || other == null) return;
            HandleEnter(other.gameObject, other.transform.position);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!use2D || !triggerOnEnter || other == null) return;
            HandleEnter(other.gameObject, other.transform.position);
        }

        private void HandleEnter(GameObject activator, Vector3 position)
        {
            if ((activatorLayers.value & (1 << activator.layer)) == 0) return;
            if (!string.IsNullOrEmpty(requiredTag) && !activator.CompareTag(requiredTag)) return;

            var ctx = new InteractionContext(activator.GetHashCode(), position, 0);
            TryInteract(in ctx);
        }
    }
}
