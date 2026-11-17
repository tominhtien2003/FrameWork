namespace FrameWork
{
    /// <summary>
    /// Interface nội bộ để registry có thể xóa mọi generic channel.
    /// </summary>
    internal interface IEventChannel
    {
        int SubscriberCount { get; }
        void Clear();
    }
}