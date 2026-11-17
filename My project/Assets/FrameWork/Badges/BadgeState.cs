namespace FrameWork.Badges
{
    /// <summary>Trạng thái badge tại thời điểm đọc. TotalCount bao gồm tất cả node con.</summary>
    public readonly struct BadgeState
    {
        public string Key { get; }
        public int SelfCount { get; }
        public int TotalCount { get; }
        public bool IsActive => TotalCount > 0;

        internal BadgeState(string key, int selfCount, int totalCount)
        {
            Key = key;
            SelfCount = selfCount;
            TotalCount = totalCount;
        }
    }
}
