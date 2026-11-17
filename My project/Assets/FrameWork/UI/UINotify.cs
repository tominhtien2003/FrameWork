using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FrameWork
{
    public class UINotify : UIView
    {
        private static readonly List<UINotify> instances = new List<UINotify>();

        [SerializeField] private UINotifyMess[] notifyMessages;
        [SerializeField, Min(0.1f)] private float displayDuration = 3f;
        [SerializeField, Min(0f)] private float topOffset = 24f;
        [SerializeField, Min(0f)] private float spacing = 8f;
        [SerializeField, Min(0f)] private float animationDuration = 0.2f;
        [SerializeField, Min(0f)] private float enterOffset = 12f;

        private readonly List<UINotifyMess> available = new List<UINotifyMess>();
        private readonly List<UINotifyMess> visible = new List<UINotifyMess>();
        private bool slotsInitialized;

#if UNITY_EDITOR
        [FrameWork.Button("Test")]
        private void TestNotify()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("Enter Play Mode to test notifications.", this);
                return;
            }

            if (!Enqueue("Thông báo thử nghiệm"))
                Debug.LogWarning("Could not show a test notification. Check the Notify Messages slots and whether UINotify is active.", this);
        }
#endif

        public static bool Notify(string message, Color? textColor = null, float? duration = null)
        {
            var activeScene = SceneManager.GetActiveScene();
            UINotify fallback = null;
            foreach (var instance in instances)
            {
                if (instance == null || !instance.enabled) continue;
                var parent = instance.transform.parent;
                if (parent != null && !parent.gameObject.activeInHierarchy) continue;
                if (instance.gameObject.scene == activeScene)
                    return instance.Enqueue(message, textColor, duration);

                if (fallback == null) fallback = instance;
            }

            return fallback != null && fallback.Enqueue(message, textColor, duration);
        }

        public bool Enqueue(string message, Color? textColor = null, float? duration = null)
        {
            InitializeSlots();
            if (string.IsNullOrEmpty(message) || (available.Count == 0 && visible.Count == 0)) return false;

            if (IsInitialized) Show(immediately: true);
            if (!isActiveAndEnabled) return false;

            // Reuse the oldest visible slot when the pool is full.
            var pool = available.Count > 0 ? available : visible;
            int last = pool.Count - 1;
            var slot = pool[last];
            pool.RemoveAt(last);

            float lifetime = Mathf.Max(0.1f, duration ?? displayDuration);
            slot.Present(this, message, textColor, new Vector2(0f, -topOffset + enterOffset),
                Time.unscaledTime + lifetime, Mathf.Min(animationDuration, lifetime * 0.5f));
            visible.Insert(0, slot);
            Arrange();
            return true;
        }

        protected override void OnInitialize() => RegisterInstance();

        private void Awake() => RegisterInstance();

        private void RegisterInstance()
        {
            InitializeSlots();
            if (!instances.Contains(this)) instances.Add(this);
        }

        protected override void OnDestroy()
        {
            instances.Remove(this);
            base.OnDestroy();
        }

        private void InitializeSlots()
        {
            if (slotsInitialized) return;
            slotsInitialized = true;

            if (notifyMessages == null || notifyMessages.Length == 0)
            {
                for (int i = 0; i < transform.childCount; i++)
                    if (transform.GetChild(i).TryGetComponent<UINotifyMess>(out var slot)) AddSlot(slot);
                return;
            }

            foreach (var slot in notifyMessages) AddSlot(slot);
        }

        private void AddSlot(UINotifyMess slot)
        {
            if (slot == null || slot.transform.parent != transform || available.Contains(slot) || !slot.Prepare()) return;
            available.Add(slot);
        }

        internal void Expire(UINotifyMess slot)
        {
            if (!visible.Remove(slot)) return;

            slot.Release();
            available.Add(slot);
            Arrange();
        }

        private void Arrange()
        {
            float offset = topOffset;
            foreach (var slot in visible)
            {
                var rect = slot.Rect;
                slot.MoveTo(new Vector2(0f, -offset), animationDuration);
                offset += rect.rect.height + spacing;
            }
        }
    }
}
