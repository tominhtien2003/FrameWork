namespace FrameWork
{
    public class MT_PoolManager : PoolManager
    {
        protected override void ReturnAll()
        {
            ReturnAllManagedPools();
        }
    }
}
