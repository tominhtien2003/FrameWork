using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace FrameWork.Installer
{
    public static partial class Hub
    {
        static partial void AddRecipes(Dictionary<string,string> docs, string[] installed)
        {
            var lines = new List<string> { "# Gameplay recipes" };
            var paths = Catalog();
            void Recipe(string title, string group, string flow, string game, params string[] sources)
            {
                if (!Resolve(group).All(installed.Contains)) return;
                lines.Add("\n## " + title + "\n" + flow + "\n\nGame triển khai " + game + "\n");
                foreach (string file in sources)
                {
                    var path = paths.FirstOrDefault(p => p.EndsWith("/" + file + ".cs"));
                    if (path != null) lines.Add("- " + path);
                }
            }
            Recipe("Enemy","Features","Thuê PoolItem, khởi tạo StatService và BuffService riêng. HFSM chọn mục tiêu bằng TargetScanner rồi điều khiển MovementController. Khi chết, dọn buff và trả object.",
                "state, sát thương, dữ liệu quái và quy tắc rơi đồ.", "FeaturesPlayground","GameplayPlayground","Hfsm","TargetScanner");
            Recipe("Gun / Bullet","Base","Kiểm tra Cooldown trước khi thuê đạn từ ComponentPool. Phát Feedback, trả đạn khi trúng hoặc hết thời gian.",
                "hướng bắn, va chạm và công thức damage.","Cooldown","PoolManager","Feedback");
            Recipe("Shop","Integrations","Dùng WalletService trên cùng InventoryService. PurchaseService xác minh giao dịch qua provider và chỉ xác nhận sau khi ghi ví.",
                "catalog, backend xác minh, giá và giao diện.","IntegrationPlayground","PurchaseService","WalletService");
            Recipe("Survival","Features","WaveSpawner dùng pool. Cập nhật SpatialGrid khi quái đi lại và xóa khi despawn. Dọn modifier trước khi thuê lại.",
                "lịch wave, độ khó và điều kiện thắng.","FeaturesPlayground","GameplayPlayground","WaveSpawner");
            Recipe("Building","Base","PlacementController kiểm tra footprint trước khi đặt. Lưu ID, ô và hướng xoay qua PlacementLayout. Kiểm tra lại ô khi tải.",
                "giá, hoàn tiền và lưu layout.","ObjectPlacementPlayground","PlacementController","PlacementLayout");
            Recipe("Daily Reward","Base","DailyLoginManager cung cấp IRewardSource. RewardService xử lý journal vào InventoryService. Khôi phục phần thưởng dở dang trước khi nhận tiếp.",
                "lịch quà, khóa lưu riêng và UI.","RewardPlayground","RewardService","DailyLoginManager");
            docs["GAMEPLAY_RECIPES.md"] = string.Join("\n", lines);
        }
    }
}
