using System.Collections.Generic;

namespace FrameWork
{
    /// <summary>
    /// Registry chỉ dùng cho ClearAll và diagnostics.
    /// Publish không đi qua registry này.
    /// </summary>
    internal static class EventBusRegistry
    {
        private static readonly List<IEventChannel> Channels = new List<IEventChannel>(32);

        public static int ChannelCount => Channels.Count;

        public static void Register(IEventChannel channel)
        {
            if (channel == null || Channels.Contains(channel))
            {
                return;
            }

            Channels.Add(channel);
        }

        public static void ClearAll()
        {
            for (int i = 0; i < Channels.Count; i++)
            {
                Channels[i].Clear();
            }
        }
    }
}