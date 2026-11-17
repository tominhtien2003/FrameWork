using System;
using UnityEngine;

namespace FrameWork
{
    [CreateAssetMenu(fileName = "TutorialSignal_", menuName = "FrameWork/Tutorial Convert/Signal")]
    public sealed class TutorialSignal : ScriptableObject
    {
        public event Action OnNotified;

        public void Notify()
        {
            //Ve con ban no la OnNotified?.Invoke();
            //OnNotified?.Invoke();
        
            Action listeners = OnNotified;
            if (listeners == null)
            {
                return;
            }
            Delegate[] invocationList = listeners.GetInvocationList();

            for (int i = 0; i < invocationList.Length; i++)
            {
                try
                {
                    ((Action)invocationList[i]).Invoke();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }
            }
        }
    }
}
