using System;

namespace FrameWork
{
    public interface ITutorialContinueSource
    {
        event Action ContinuePressed;

        void SetContinueVisible(bool visible);
    }
}