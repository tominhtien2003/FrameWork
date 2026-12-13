namespace FrameWork.Tests
{
    public sealed class ReturnOnceOnGetItem : PoolItem
    {
        private bool returned;

        public override void OnGet()
        {
            if (returned) return;
            returned = true;
            ReturnToPool();
        }
    }
}
