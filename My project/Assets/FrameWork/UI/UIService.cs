using System;
using UnityEngine;

namespace FrameWork
{
    public static class UIService
    {
        public static bool IsReady => UIManager.Instance != null && UIManager.Instance.IsInitialized;

        public static UIPopup CurrentPopup => UIManager.Instance != null ? UIManager.Instance.CurrentPopup : null;
        
        public static bool TryGet<T>(out T view) where T : UIView
        {
            if (IsReady)
            {
                return UIManager.Instance.TryGet(out view);
            }

            view = null;
            return false;
        }
        
        public static T Get<T>() where T : UIView
        {
            if (!IsReady)
            {
                return null;
            }

            return UIManager.Instance.Get<T>();
        }
        
        public static bool Show<T>(PopupOpenMode mode = PopupOpenMode.Queue, bool immediately = false) where T : UIView
        {
            if (!IsReady)
            {
                return false;
            }

            return UIManager.Instance.Show<T>(mode, immediately);
        }
        
        public static bool Hide<T>(bool immediately = false) where T : UIView
        {
            if (!IsReady)
            {
                return false;
            }

            return UIManager.Instance.Hide<T>(immediately);
        }
    }
}
