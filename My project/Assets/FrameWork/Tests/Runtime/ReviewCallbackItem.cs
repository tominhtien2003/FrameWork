using System;

namespace FrameWork.Tests
{
    public sealed class ReviewCallbackItem : PoolItem
    {
        public Action Returned;
        public Action Disabled;

        public override void OnReturn() => Returned?.Invoke();
        private void OnDisable() => Disabled?.Invoke();
    }
}
