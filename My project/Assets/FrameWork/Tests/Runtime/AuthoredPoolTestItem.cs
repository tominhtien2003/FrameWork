using System;
namespace FrameWork.Tests
{
    public sealed class AuthoredPoolTestItem : PoolItem
    {
        public bool ThrowOnInit;
        public int Initialized { get; private set; }
        public bool HasOwner => OwnerPool != null;
        public override void OnInit()
        {
            Initialized++;
            if (ThrowOnInit) throw new InvalidOperationException("Expected fixture failure");
        }
    }
}

