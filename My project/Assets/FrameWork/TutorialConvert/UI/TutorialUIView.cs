using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrameWork
{
    public class TutorialUIView : MonoBehaviour, ITutorialView
    {
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TMP_Text instructionLabel;
        [SerializeField] private Button continueButton;

        private bool _isShown;
        private bool _continueVisible;
        public Transform CurrentTarget { get; private set; }
        public virtual void SetTarget(Transform target) => CurrentTarget = target;
        public event Action ContinuePressed;

        protected virtual void Awake()
        {
            if (continueButton != null) continueButton.onClick.AddListener(NotifyContinuePressed);
        
            if (!_isShown) Hide();
        }

        public virtual void Show(string instruction, Transform target)
        {
            _isShown = true;
            SetTarget(target);
            if (instructionLabel != null) instructionLabel.text = instruction;
            SetContinueVisible(false);
            SetPanelVisible(true);
        }

        public virtual void Hide()
        {
            _isShown = false;
            SetTarget(null);
            SetContinueVisible(false);
            SetPanelVisible(false);
        }

        public virtual void SetContinueVisible(bool visible)
        {
            _continueVisible = visible;
            if (continueButton != null) continueButton.gameObject.SetActive(visible);
        }
    
        public void NotifyContinuePressed()
        {
            if (_isShown && _continueVisible && isActiveAndEnabled)
            {
                ContinuePressed?.Invoke();
            }
        }

        private void SetPanelVisible(bool visible)
        {
            if (panel == null) return;
            panel.alpha = visible ? 1f : 0f;
            panel.interactable = visible;
            panel.blocksRaycasts = visible;
        }

        protected virtual void OnDestroy()
        {
            if (continueButton != null) continueButton.onClick.RemoveListener(NotifyContinuePressed);
        }
    }
}
