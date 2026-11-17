using System;

namespace FrameWork
{
    public interface ITickSystem
    {
        IDisposable Register(TickGroup group, ITickable tickable);
    }
}