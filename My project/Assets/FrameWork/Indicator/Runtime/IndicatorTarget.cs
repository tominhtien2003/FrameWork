using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace FrameWork
{
    /// <summary>A world target with one or more interactions. Registers independently of manager startup order.</summary>
    public class IndicatorTarget : MonoBehaviour
    {
        private static readonly HashSet<IndicatorTarget> RegisteredTargets = new HashSet<IndicatorTarget>();

        [SerializeField] private List<IndicatorAction> actions = new List<IndicatorAction>();
        [SerializeField] private Transform anchor;
        [SerializeField] private Vector3 worldOffset;
        [SerializeField, Min(0f)] private float range = 3f;
        [Tooltip("Số lớn hơn được ưu tiên khi nhiều target cùng nằm trong tầm tương tác.")]
        [SerializeField] private int priority;
        [SerializeField] private bool interactionEnabled = true;
        [SerializeField] private bool autoRegister = true;
        [SerializeField] private UnityEvent onSelected = new UnityEvent();
        [SerializeField] private UnityEvent onDeselected = new UnityEvent();

        internal static IEnumerable<IndicatorTarget> ActiveTargets => RegisteredTargets;
        // Registration refreshes this even when scene/domain reload is disabled.
        internal Transform RegisteredTransform { get; private set; }
        public IReadOnlyList<IndicatorAction> Actions => actions;
        public Vector3 WorldPosition => (anchor != null ? anchor.position : transform.position) + worldOffset;
        public float Range => Mathf.Max(0f, range);
        public int Priority => priority;
        public bool IsAvailable => isActiveAndEnabled && interactionEnabled;
        public bool IsSelected { get; private set; }
        public bool IsDismissed { get; private set; }
        public event Action Changed;
        private IndicatorChangeListeners viewListeners;
        internal void AddViewListener(Action listener) => viewListeners.Add(listener);
        internal void RemoveViewListener(Action listener) => viewListeners.Remove(listener);

        public virtual bool CanInteract(Transform observer)
        {
            if (!IsAvailable)
            {
                return false;
            }

            for (int i = 0; i < actions.Count; i++)
            {
                if (actions[i] != null && actions[i].IsAvailable)
                {
                    return true;
                }
            }
            return false;
        }

        protected virtual void Awake()
        {
            if (actions.Count == 0)
            {
                CollectActions();
            }
        }

        protected virtual void OnEnable()
        {
            if (autoRegister)
            {
                Register();
            }
            Refresh();
        }

        protected virtual void OnDisable()
        {
            Unregister();
            Refresh();
        }

        public void Register()
        {
            if (isActiveAndEnabled)
            {
                RegisteredTransform = transform;
                RegisteredTargets.Add(this);
            }
        }

        public void Unregister() => RegisteredTargets.Remove(this);

        [FrameWork.Button]
        public void CollectActions()
        {
            actions.Clear();
            GetComponents(actions);
            Refresh();
        }

        public void AddAction(IndicatorAction action)
        {
            if (action != null && !actions.Contains(action))
            {
                actions.Add(action);
                Refresh();
            }
        }

        public void RemoveAction(IndicatorAction action)
        {
            if (actions.Remove(action))
            {
                Refresh();
            }
        }

        public void SetAvailable(bool available)
        {
            interactionEnabled = available;
            Refresh();
        }

        public void SetPriority(int value)
        {
            priority = value;
            Refresh();
        }

        /// <summary>Hide this interaction until it loses selection or Reopen is called.</summary>
        public void Dismiss()
        {
            IsDismissed = true;
            Refresh();
        }

        public void Reopen()
        {
            IsDismissed = false;
            Refresh();
        }

        public void Refresh()
        {
            Changed?.Invoke();
            viewListeners.Invoke();
        }

        internal void SetSelected(bool selected)
        {
            if (IsSelected == selected)
            {
                return;
            }
            IsSelected = selected;
            if (selected)
            {
                onSelected.Invoke();
            }
            else
            {
                IsDismissed = false;
                onDeselected.Invoke();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => RegisteredTargets.Clear();

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RestoreRegistry()
        {
            // Also supports Enter Play Mode with both Domain Reload and Scene Reload disabled.
            if (!UnityEditor.EditorSettings.enterPlayModeOptionsEnabled ||
                (UnityEditor.EditorSettings.enterPlayModeOptions & UnityEditor.EnterPlayModeOptions.DisableSceneReload) == 0)
                return;

            foreach (IndicatorTarget target in FindObjectsByType<IndicatorTarget>(FindObjectsSortMode.InstanceID))
            {
                target.IsSelected = false;
                target.IsDismissed = false;
                if (target.autoRegister)
                {
                    target.Register();
                }
            }
        }
#endif

        protected virtual void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, Range);
        }
    }
}
