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

        [SerializeField] private bool holdRepeat;
        [SerializeField, Min(0.01f)] private float repeatInterval = 0.5f;
        [SerializeField, Min(0f)] private float cooldown;
        [SerializeField] private bool unscaledCooldown;
        private double readyAt;
        private bool activating;

        private double Now => unscaledCooldown ? Time.unscaledTimeAsDouble : Time.timeAsDouble;
        public bool HoldRepeat => isHold && holdRepeat;
        public float RepeatInterval => Mathf.Max(0.01f, repeatInterval);
        public float Cooldown => Mathf.Max(0f, cooldown);
        public float CooldownRemaining => cooldown > 0f ? Mathf.Max(0f, (float)(readyAt - Now)) : 0f;
        public bool IsCoolingDown => CooldownRemaining > 0f;
        public bool CanActivate => !activating && !IsCoolingDown && IsAvailable;

        public event Action<IndicatorAction> HoldStarted;
        public event Action<IndicatorAction, float> HoldProgress;
        public event Action<IndicatorAction> HoldCompleted;
        public event Action<IndicatorAction> HoldCanceled;

        internal void BeginHold() => HoldStarted?.Invoke(this);
        internal void ReportHold(float progress) => HoldProgress?.Invoke(this, progress);
        internal void EndHold(bool success)
        {
            if (success) HoldCompleted?.Invoke(this);
            else HoldCanceled?.Invoke(this);
        }

        public void SetHoldRepeat(bool enabled, float interval)
        {
            holdRepeat = enabled;
            repeatInterval = Mathf.Max(0.01f, interval);
            Refresh();
        }

        public void SetCooldown(float seconds)
        {
            cooldown = Mathf.Max(0f, seconds);
            if (cooldown == 0f) readyAt = 0;
            Refresh();
        }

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
        private IndicatorChangeListeners viewListeners;
        internal void AddViewListener(Action listener) => viewListeners.Add(listener);
        internal void RemoveViewListener(Action listener) => viewListeners.Remove(listener);
        public event Action<IndicatorAction> Activated;

        /// <summary>Override for game-specific requirements such as currency or quest state.</summary>
        protected virtual bool EvaluateAvailability() => true;

        public virtual bool TryActivate()
        {
            if (!CanActivate)
            {
                return false;
            }

            activating = true;
            try
            {
                onActivated.Invoke();
                Activated?.Invoke(this);
                if (cooldown > 0f) readyAt = Now + cooldown;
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
