using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace FrameWork
{
    public class UIPopup : UIView
    {
        [Header("Popup")]
        [SerializeField] private Button closeButton;
        private UnityAction closeAction;

        protected override void OnBeforeShow()
        {
            transform.SetAsLastSibling(); 
            base.OnBeforeShow();
        }

        protected override void OnInitialize()
        {
            base.OnInitialize();

            if (closeButton != null)
            {
                closeAction = RequestClose;
                closeButton.onClick.AddListener(closeAction);
            }
        }
        
        public virtual void RequestClose()
        {
            if (Manager != null)
            {
                Manager.Hide(this);
                return;
            }

            Hide();
        }

        protected override void OnDestroy()
        {
            if (closeButton != null && closeAction != null)
            {
                closeButton.onClick.RemoveListener(closeAction);
            }

            closeAction = null;
            base.OnDestroy();
        }
    }
}
