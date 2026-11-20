using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    /// <summary>Reuses button instances for the selected target's actions.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public class IndicatorContainerView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private IndicatorButtonView buttonPrefab;
        [SerializeField] private RectTransform content;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField, Min(0)] private int prewarmButtons;

        private readonly List<IndicatorButtonView> buttons = new List<IndicatorButtonView>();
        private readonly List<int> buttonBindingVersions = new List<int>();
        private Action targetChanged;
        private readonly List<List<IndicatorAction>> actionSnapshots = new List<List<IndicatorAction>>();
        private int refreshDepth;
        private int bindingVersion;
        private int refreshVersion;
        private int activeButtonCount;
        private bool warnedMissingPrefab;
        private Canvas cachedParentCanvas;

        public IndicatorTarget Target { get; private set; }
        public bool IsVisible { get; private set; }
        public int ActiveButtonCount => activeButtonCount;
        public RectTransform RectTransform => (RectTransform)transform;
        public Canvas ParentCanvas
        {
            get
            {
                if (cachedParentCanvas == null) cachedParentCanvas = GetComponentInParent<Canvas>();
                return cachedParentCanvas;
            }
        }

        protected virtual void OnTransformParentChanged() => cachedParentCanvas = null;
        protected virtual void OnCanvasHierarchyChanged() => cachedParentCanvas = null;
        private bool CanDisplay => isActiveAndEnabled && Target != null &&
            Target.IsAvailable && !Target.IsDismissed;

        protected virtual void Awake()
        {
            ResolveReferences();
            ApplyCanvasVisibility();
            Prewarm(prewarmButtons);
        }

        /// <summary>Tạo sẵn số nút tối đa dự kiến trên một target. Gọi khi loading nếu cần.</summary>
        public void Prewarm(int count)
        {
            if (buttonPrefab == null || count <= buttons.Count) return;
            ResolveReferences();
            if (buttons.Capacity < count) buttons.Capacity = count;
            if (buttonBindingVersions.Capacity < count) buttonBindingVersions.Capacity = count;
            if (actionSnapshots.Count == 0) actionSnapshots.Add(new List<IndicatorAction>(count));
            else if (actionSnapshots[0].Capacity < count) actionSnapshots[0].Capacity = count;
            for (int i = buttons.Count; i < count; i++)
            {
                IndicatorButtonView button = GetOrCreateButton(i);
                if (i >= activeButtonCount) button.gameObject.SetActive(false);
            }
        }

        protected virtual void OnDisable()
        {
            SetVisible(false);
        }

        protected virtual void OnDestroy()
        {
            Unsubscribe();
            Target = null;
        }

        public virtual void Bind(IndicatorTarget target)
        {
            ResolveReferences();
            if (Target == target)
            {
                RefreshButtons();
                return;
            }

            Unsubscribe();
            bindingVersion++;
            Target = target;
            if (targetChanged == null) targetChanged = HandleTargetChanged;
            if (Target != null) Target.AddViewListener(targetChanged);

            IndicatorTarget boundTarget = Target;
            int version = bindingVersion;
            RefreshButtons();
            if (this != null && bindingVersion == version) OnBound(boundTarget);
        }

        public virtual void SetVisible(bool visible)
        {
            visible = visible && CanDisplay;
            if (IsVisible == visible) return;
            IsVisible = visible;
            ResolveReferences();
            ApplyCanvasVisibility();

            int version = bindingVersion;
            int count = activeButtonCount;
            for (int i = 0; i < count; i++)
            {
                if (this == null || version != bindingVersion || IsVisible != visible || i >= activeButtonCount) return;
                IndicatorButtonView button = buttons[i];
                if (button != null) button.SetVisible(visible);
            }

            if (this != null && version == bindingVersion && IsVisible == visible)
                OnVisibilityChanged(visible);
        }

        public virtual void Clear()
        {
            Unsubscribe();
            bindingVersion++;
            refreshVersion++;
            Target = null;
            IsVisible = false;
            activeButtonCount = 0;
            ApplyCanvasVisibility();

            int version = bindingVersion;
            for (int i = 0; i < buttons.Count; i++)
            {
                if (this == null || version != bindingVersion) return;
                IndicatorButtonView button = buttons[i];
                if (button == null) continue;
                button.Clear();
                if (this == null || version != bindingVersion) return;
                button.gameObject.SetActive(false);
            }

            OnCleared();
        }

        /// <summary>Rebuilds bindings without allocating more than the highest action count seen.</summary>
        public virtual void RefreshButtons()
        {
            ResolveReferences();
            int version = ++refreshVersion;
            int boundVersion = bindingVersion;
            // Nested gameplay hooks may refresh or rebind us. Each depth owns its snapshot.
            if (refreshDepth == actionSnapshots.Count) actionSnapshots.Add(new List<IndicatorAction>());
            List<IndicatorAction> actions = actionSnapshots[refreshDepth++];
            actions.Clear();
            try
            {
                if (Target != null)
                {
                    IReadOnlyList<IndicatorAction> source = Target.Actions;
                    for (int i = 0; i < source.Count; i++)
                    {
                        if (source[i] != null) actions.Add(source[i]);
                    }
                }

                if (buttonPrefab == null && actions.Count > 0)
                {
                    if (!warnedMissingPrefab)
                    {
                        Debug.LogWarning("IndicatorContainerView requires a button prefab to display actions.", this);
                        warnedMissingPrefab = true;
                    }
                    actions.Clear();
                }

                activeButtonCount = actions.Count;
                if (!CanDisplay) IsVisible = false;
                ApplyCanvasVisibility();

                for (int i = 0; i < actions.Count; i++)
                {
                    if (this == null || version != refreshVersion || boundVersion != bindingVersion) return;
                    IndicatorButtonView button = GetOrCreateButton(i);
                    if (button.Action != actions[i] || buttonBindingVersions[i] != boundVersion)
                    {
                        button.BindTarget(actions[i], this, Target, boundVersion);
                        if (this == null || version != refreshVersion || boundVersion != bindingVersion) return;
                        buttonBindingVersions[i] = boundVersion;
                    }
                    if (this == null || version != refreshVersion || boundVersion != bindingVersion) return;
                    if (!button.gameObject.activeSelf) button.gameObject.SetActive(true);
                    button.SetVisible(IsVisible);
                }

                for (int i = actions.Count; i < buttons.Count; i++)
                {
                    if (this == null || version != refreshVersion || boundVersion != bindingVersion) return;
                    IndicatorButtonView button = buttons[i];
                    if (button == null) continue;
                    button.Clear();
                    if (this == null || version != refreshVersion || boundVersion != bindingVersion) return;
                    button.gameObject.SetActive(false);
                }

                OnActionsRefreshed();
            }
            finally
            {
                actions.Clear();
                refreshDepth--;
            }
        }

        protected virtual void OnBound(IndicatorTarget target) { }
        protected virtual void OnCleared() { }
        protected virtual void OnVisibilityChanged(bool visible) { }
        protected virtual void OnActionsRefreshed() { }

        private IndicatorButtonView GetOrCreateButton(int index)
        {
            while (buttons.Count <= index)
            {
                buttons.Add(null);
                buttonBindingVersions.Add(-1);
            }
            if (buttons[index] != null) return buttons[index];

            IndicatorButtonView button = Instantiate(buttonPrefab, content, false);
            button.SetVisible(false);
            buttons[index] = button;
            return button;
        }

        internal void RequestClose(IndicatorTarget target, int version)
        {
            if (this == null || version != bindingVersion || target == null || Target != target) return;
            target.Dismiss();
            if (this != null && version == bindingVersion && Target == target) SetVisible(false);
        }

        private void HandleTargetChanged()
        {
            RefreshButtons();
        }

        private void ResolveReferences()
        {
            if (content == null) content = (RectTransform)transform;
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        }

        private void ApplyCanvasVisibility()
        {
            if (canvasGroup == null) return;
            bool visible = IsVisible && CanDisplay;
            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.interactable = visible;
            canvasGroup.blocksRaycasts = visible;
        }

        private void Unsubscribe()
        {
            if (!ReferenceEquals(Target, null)) Target.RemoveViewListener(targetChanged);
        }
    }
}
