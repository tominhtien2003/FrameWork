using UnityEngine;

namespace FrameWork
{
    public interface ITutorialView : ITutorialContinueSource
    {
        void Show(string instruction, Transform target);
        void Hide();
    }
}