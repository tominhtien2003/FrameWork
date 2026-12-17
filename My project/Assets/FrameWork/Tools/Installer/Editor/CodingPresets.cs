using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace FrameWork.Installer
{
    public static partial class Hub
    {
        public static readonly string[] Presets =
            { "Default", "Mobile", "Hyper Casual", "Casual", "Survival", "RPG", "Custom" };

        public static string PresetGuide(string name)
        {
            switch (name)
            {
                case "Default": return "Giữ cấu trúc module và quy ước của game.";
                case "Mobile": return "Đo CPU, RAM và GC sau warm-up trên thiết bị cấu hình thấp. Kiểm tra thermal, safe area và pause/resume.";
                case "Hyper Casual": return "Giữ vòng chơi ngắn, ưu tiên component đơn giản. Đo thời gian tải và dọn state khi restart liên tục.";
                case "Casual": return "Dùng lại feedback và UI, kiểm tra localization, progression và khôi phục phiên.";
                case "Survival": return "Phân bổ truy vấn theo frame. Test tải lớn, kiểm tra giới hạn pool và xóa target khỏi lưới khi despawn.";
                case "RPG": return "Theo dõi modifier và nguồn buff. Test tháo trang bị, giao dịch lặp, save migration và rollback.";
                case "Custom": return "Áp dụng quy tắc riêng đã lưu cho project.";
                default: throw new ArgumentException("Unknown preset " + name);
            }
        }

        public static void SelectPreset(CodingConfig p, string name)
        {
            PresetGuide(name);
            p.preset = name;
            if (name == "Custom") return;
            p.performance = p.pool = p.asyncSafety = p.data = p.tests = p.workflow = p.reuse = true;
            p.regions = name != "Hyper Casual";
            p.privateUnderscore = true;
            p.serializedUnderscore = false;
        }
    }
}
