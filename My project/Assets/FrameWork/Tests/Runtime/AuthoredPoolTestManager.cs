namespace FrameWork.Tests
{
    public sealed class AuthoredPoolTestManager : PoolManager
    {
        protected override void ReturnAll() => ReturnAllManagedPools();
    }
}

