namespace FrameWork
{
    /// <summary>
    /// Delegate nhận event bằng in để tránh copy struct lớn không cần thiết.
    /// Nên dùng method group, hạn chế lambda capture.
    /// </summary>
    public delegate void GameEventHandler<TEvent>(in TEvent eventData) where TEvent : struct, IGameEvent;
}