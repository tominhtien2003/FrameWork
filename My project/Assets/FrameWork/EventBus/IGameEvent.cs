namespace FrameWork
{
    /// <summary>
    /// Marker interface cho mọi event được truyền qua EventBus.
    /// Event nên là readonly struct để Publish không tạo managed allocation.
    /// </summary>
    public interface IGameEvent
    {
    }
}