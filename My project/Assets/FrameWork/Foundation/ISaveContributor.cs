namespace FrameWork
{
    /// <summary>
    /// Hợp đồng cho các module economy/meta/gameplay muốn lưu và khôi phục dữ liệu
    /// qua một SaveService hoặc IKeyValueStore thống nhất.
    /// </summary>
    public interface ISaveContributor
    {
        string SaveKey { get; }
        int SaveVersion { get; }
        string CaptureState();
        void RestoreState(string payload, int version);
        void ResetState();
    }
}
