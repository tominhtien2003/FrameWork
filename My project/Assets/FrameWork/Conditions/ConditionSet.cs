using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    public enum ConditionMode
    {
        [InspectorName("Tất cả đúng (AND)")] All,
        [InspectorName("Ít nhất một đúng (OR)")] Any,
        [InspectorName("Đảo một điều kiện (NOT)")] Not
    }

    public enum ConditionSource
    {
        [InspectorName("Biến của game")] Value,
        [InspectorName("Chỉ số nhân vật")] Stat,
        [InspectorName("Số lượng vật phẩm")] Item,
        [InspectorName("Nhóm điều kiện con")] Group,
        [InspectorName("Giờ hiện tại (0–23)")] Hour,
        [InspectorName("Thứ trong tuần (1–7)")] Weekday,
        [InspectorName("Nhiệm vụ đã nhận (0 hoặc 1)")] ClaimedTask
    }

    public enum ConditionComparison
    {
        [InspectorName("Lớn hơn hoặc bằng")] AtLeast,
        [InspectorName("Nhỏ hơn hoặc bằng")] AtMost,
        [InspectorName("Bằng")] Equal,
        [InspectorName("Khác")] NotEqual,
        [InspectorName("Lớn hơn")] Above,
        [InspectorName("Nhỏ hơn")] Below
    }

    [Serializable]
    public sealed class ConditionRule
    {
        [Tooltip("Chọn nơi lấy dữ liệu để kiểm tra. Dùng nhóm con để kết hợp nhiều phép AND, OR và NOT.")]
        public ConditionSource Source;
        [Tooltip("Mã biến, chỉ số, vật phẩm hoặc nhiệm vụ. Phân biệt chữ hoa và chữ thường. Ví dụ level, speed hoặc coin.")]
        public string Key;
        [Tooltip("Cách so sánh giá trị thực tế với ngưỡng. Chọn Lớn hơn hoặc bằng nếu cần tối thiểu một số lượng.")]
        public ConditionComparison Comparison;
        [Tooltip("Ngưỡng cần đạt. Ví dụ 5 cho điều kiện cấp độ tối thiểu 5. Với nhiệm vụ đã nhận, dùng 1.")]
        public double Value = 1;
        [Tooltip("Kéo asset Condition Set khác vào đây. Không tham chiếu ngược lại chính nhóm hiện tại.")]
        public ConditionSet Group;
    }

    public sealed class ConditionContext
    {
        private readonly Dictionary<string, double> values = new Dictionary<string, double>(StringComparer.Ordinal);
        public InventoryService Inventory { get; set; }
        public StatService Stats { get; set; }
        public DailyTaskService Tasks { get; set; }
        public GameClock Clock { get; set; }

        public void Set(string key, double value)
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException(nameof(key));
            if (double.IsNaN(value) || double.IsInfinity(value)) throw new ArgumentOutOfRangeException(nameof(value));
            values[key] = value;
        }

        public bool Remove(string key) => values.Remove(key);

        internal bool Read(ConditionRule rule, out double result)
        {
            result = 0;
            string key = rule.Key;
            switch (rule.Source)
            {
                case ConditionSource.Hour: result = (Clock ?? GameTime.Clock).Now.Hour; return true;
                case ConditionSource.Weekday: result = ((int)(Clock ?? GameTime.Clock).Today.DayOfWeek + 6) % 7 + 1; return true;
            }
            if (string.IsNullOrWhiteSpace(key)) return false;
            switch (rule.Source)
            {
                case ConditionSource.Value: return values.TryGetValue(key, out result);
                case ConditionSource.Stat:
                    if (Stats == null || !Stats.TryGet(key, out float stat)) return false;
                    result = stat;
                    return true;
                case ConditionSource.Item:
                    if (Inventory == null || !Inventory.ContainsDefinition(key)) return false;
                    result = Inventory.GetAmount(key);
                    return true;
                case ConditionSource.ClaimedTask:
                    if (Tasks == null || !Tasks.ContainsDefinition(key)) return false;
                    result = Tasks.IsClaimed(key) ? 1 : 0;
                    return true;
                default: return false;
            }
        }
    }

    [CreateAssetMenu(menuName = "FrameWork/Condition Set", fileName = "Conditions")]
    public sealed class ConditionSet : ScriptableObject
    {
        [Tooltip("AND yêu cầu tất cả đúng. OR cần ít nhất một đúng. NOT chỉ nhận đúng một dòng để đảo kết quả.")]
        public ConditionMode Mode;
        [Tooltip("Thêm từng yêu cầu tại đây. Nhóm rỗng, dữ liệu thiếu hoặc tham chiếu vòng không mở khóa tính năng.")]
        public List<ConditionRule> Rules = new List<ConditionRule>();

        public bool Evaluate(ConditionContext context)
        {
            int budget = 4096;
            return context != null && Check(context, 0, ref budget) == true;
        }

        // null phân biệt cấu hình không hợp lệ với kết quả sai khi áp dụng NOT.
        private bool? Check(ConditionContext context, int depth, ref int budget)
        {
            if (depth >= 32 || Rules == null || Rules.Count == 0 || (uint)Mode > (uint)ConditionMode.Not ||
                Mode == ConditionMode.Not && Rules.Count != 1) return null;
            bool result = Mode == ConditionMode.All;
            foreach (var rule in Rules)
            {
                if (--budget < 0 || rule == null) return null;
                bool? pass;
                if (rule.Source == ConditionSource.Group)
                    pass = rule.Group != null ? rule.Group.Check(context, depth + 1, ref budget) : null;
                else
                {
                    if (!context.Read(rule, out double actual) || double.IsNaN(rule.Value) || double.IsInfinity(rule.Value)) return null;
                    double threshold = rule.Source == ConditionSource.Stat ? (float)rule.Value : rule.Value;
                    pass = rule.Comparison switch
                    {
                        ConditionComparison.AtLeast => actual >= threshold,
                        ConditionComparison.AtMost => actual <= threshold,
                        ConditionComparison.Equal => actual == threshold,
                        ConditionComparison.NotEqual => actual != threshold,
                        ConditionComparison.Above => actual > threshold,
                        ConditionComparison.Below => actual < threshold,
                        _ => null
                    };
                }
                if (!pass.HasValue) return null;
                if (Mode == ConditionMode.Not) return !pass.Value;
                if (Mode == ConditionMode.All) result &= pass.Value;
                else result |= pass.Value;
            }
            return result;
        }
    }
}
