using System;
using UnityEngine;
using UnityEngine.Events;

namespace FrameWork
{
    /// <summary>A reusable interaction, independent of its target and UI.</summary>
    public class IndicatorAction : MonoBehaviour
    {
        [SerializeField] private string displayText = "Interact";
        [SerializeField] private Sprite icon;
        [SerializeField] private bool showBadge;
        [SerializeField] private bool interactionEnabled = true;
        [SerializeField] private bool isHold;
        [SerializeField, Min(0.01f)] private float holdDuration = 1f;
        [SerializeField] private bool autoPlay;
        [SerializeField, Min(0.01f)] private float autoDuration = 1f;
        [SerializeField] private bool hideOnActivate;
        [SerializeField] private UnityEvent onActivated = new UnityEvent();

        private bool activating;

        public string DisplayText => displayText;
        public Sprite Icon => icon;
        public bool ShowBadge => showBadge;
        public bool IsHold => isHold;
        public float HoldDuration => Mathf.Max(0.01f, holdDuration);
        public bool AutoPlay => autoPlay;
        public float AutoDuration => Mathf.Max(0.01f, autoDuration);
        public bool HideOnActivate => hideOnActivate;
        public virtual bool IsAvailable => isActiveAndEnabled && interactionEnabled && EvaluateAvailability();
        public UnityEvent OnActivated => onActivated;

        public event Action Changed;
        private readonly IndicatorChangeListeners viewListeners = new IndicatorChangeListeners();
        internal void AddViewListener(Action listener) => viewListeners.Add(listener);
        internal void RemoveViewListener(Action listener) => viewListeners.Remove(listener);
        public event Action<IndicatorAction> Activated;

        /// <summary>Override for game-specific requirements such as currency or quest state.</summary>
        protected virtual bool EvaluateAvailability() => true;

        public virtual bool TryActivate()
        {
            if (activating || !IsAvailable)
            {
                return false;
            }

            activating = true;
            try
            {
                onActivated.Invoke();
                Activated?.Invoke(this);
                return true;
            }
            finally
            {
                activating = false;
            }
        }

        public void SetText(string value)
        {
            displayText = value;
            Refresh();
        }

        public void SetIcon(Sprite value)
        {
            icon = value;
            Refresh();
        }

        public void SetBadge(bool visible)
        {
            showBadge = visible;
            Refresh();
        }

        public void SetAvailable(bool available)
        {
            interactionEnabled = available;
            Refresh();
        }

        public void Refresh()
        {
            Changed?.Invoke();
            viewListeners.Invoke();
        }

        protected virtual void OnEnable() => Refresh();
        protected virtual void OnDisable() => Refresh();
        protected virtual void OnValidate() => Refresh();
    }
}
