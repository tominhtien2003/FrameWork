using System;

namespace FrameWork
{
    public static class RuntimeId
    {
        public static string Create()
        {
            return Guid.NewGuid().ToString("N");
        }
    }
}