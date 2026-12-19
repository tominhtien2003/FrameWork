using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace FrameWork.Installer
{
    // Shared by Hub and offline agents. The Lead may raise the level after reading the diff.
    public static class ProductionWorkflow
    {
        const string Risk = @"save\w*|autosave\w*|migration|migrate|profile|playerprefs|prefdata|cửa hàng|phát quà|nhận quà|tặng quà|mua gói|quảng cáo|vàng|kim cương|ví tiền|túi đồ|túi đầy|hồ sơ|tệp lưu|thoát game|lưu lại|lưu trạng thái|sao lưu|lưu tiến trình|lưu game|lưu dữ liệu|mất dữ liệu|dữ liệu người chơi|khôi phục dữ liệu|chuyển đổi dữ liệu|reward\w*|pendingreward|thưởng|shop\w*|wallet\w*|inventory\w*|giao dịch|thanh toán|purchase\w*|iap|dailylogin\w*|dailytask\w*|(?:popup)?luckywheel\w*|(?:popup)?wheellucky\w*|điểm danh|vòng quay|mua hàng|callback|release\w*|phát hành|build|production|refactor lớn";
        const string Small = @"hỏi|api|tài liệu|documentation|docs|readme|typo|chính tả|đổi nhãn|giải thích|cấu hình|sửa nhỏ|tooltip|comment";
        const string Work = @"triển khai|tạo|thêm|viết code|sửa logic|implement|create|add|refactor|sửa lỗi|fix bug|tối ưu|gameplay|tính năng|feature|kiểm thử|test|thay đổi api";

        static bool Matches(string text, string pattern) =>
            Regex.IsMatch(text, @"\b(?:" + pattern + @")\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static string Select(string task, params string[] paths)
        {
            if (string.IsNullOrWhiteSpace(task)) throw new ArgumentException(nameof(task));
            string scope = string.Join(" ", paths ?? Array.Empty<string>()).Replace('_', ' ');
            if (Matches(task, Risk) || Matches(scope, Risk)) return "Production";
            if (Matches(task, Small) && !Matches(task, Work)) return "Quick";
            return "Standard";
        }

        public static string[] Gates(string level)
        {
            switch (level)
            {
                case "Quick": return new[] { "Check" };
                case "Standard": return new[] { "Acceptance", "Review", "Test" };
                case "Production": return new[] { "Acceptance", "Review", "Test", "Risk", "Regression" };
                default: throw new ArgumentException(nameof(level));
            }
        }

        public static string Evaluate(string level, IDictionary<string,string> evidence)
        {
            bool missing = false;
            foreach (string key in Gates(level))
            {
                if (evidence == null || !evidence.TryGetValue(key, out string value) || string.IsNullOrWhiteSpace(value))
                {
                    missing = true;
                    continue;
                }
                value = value.Trim();
                if (value == "FAIL" || value.StartsWith("FAIL:", StringComparison.Ordinal)) return "FAIL";
                if (!value.StartsWith("PASS:", StringComparison.Ordinal) || value.Substring(5).Trim().Length == 0)
                    missing = true;
            }
            return missing ? "WAIT" : "PASS";
        }

        public static string Report(string level, IDictionary<string,string> evidence = null)
        {
            string Detail(string key) => evidence != null && evidence.TryGetValue(key, out string value)
                && !string.IsNullOrWhiteSpace(value) ? value.Trim() : "WAIT";
            return level + " · " + Evaluate(level, evidence) + "\n" +
                string.Join("\n", Gates(level).Select(key => "- " + key + " = " + Detail(key)));
        }
    }
}
