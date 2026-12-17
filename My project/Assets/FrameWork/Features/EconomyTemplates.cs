using System;
using System.Collections.Generic;

namespace FrameWork
{
    // Mỗi phiên dùng một saveKey mới. Chủ phiên chịu trách nhiệm dọn khóa demo.
    public sealed class EconomyTemplates : ITemplateGame
    {
        readonly string preset;
        readonly InventoryService bag;
        readonly ProductionQueue queue;
        readonly CraftRecipe merge, polish;
        readonly Progression progress;
        readonly QuestService quests;
        long seconds;

        public string Status { get; private set; }
        public string[] Actions { get; }
        public bool Won { get; private set; }

        static Dictionary<string,int> Items(string id, int count) =>
            new Dictionary<string,int> { [id] = count };

        public EconomyTemplates(string preset, string saveKey)
        {
            this.preset = preset;
            bag = new InventoryService(saveKey, 6, new Dictionary<string,int>
            {
                ["stock"] = 100, ["goods"] = 100, ["coin"] = 100,
                ["level"] = 1, ["crown"] = 1
            });
            switch (preset)
            {
                case "Idle Tycoon":
                case "Farming":
                    bool farm = preset == "Farming";
                    Actions = farm ? new[] { "Gieo hạt", "Thu hoạch", "Bán lúa" }
                        : new[] { "Chạy máy", "Thu tiền", "Nâng cấp" };
                    queue = new ProductionQueue(bag, preset, 1, new CraftRecipe("batch",
                        farm ? 3 : 2, Items("stock", 1), Items(farm ? "goods" : "coin", farm ? 3 : 5)));
                    bag.TryAdd("stock", farm ? 1 : 2);
                    break;
                case "Merge":
                    Actions = new[] { "Nhặt đá", "Ghép ngọc", "Đúc vương miện" };
                    merge = new CraftRecipe("gem", 0, Items("stock", 2), Items("goods", 1));
                    polish = new CraftRecipe("crown", 0, Items("goods", 1), Items("crown", 1));
                    break;
                case "RPG":
                    Actions = new[] { "Luyện tập", "Nhận ấn", "Mở kho báu" };
                    progress = new Progression(new[] { 20 });
                    quests = new QuestService(new WalletService(bag));
                    break;
                default: throw new ArgumentException(nameof(preset));
            }
            Refresh();
        }

        public void Tick(float now)
        {
            if (queue == null || Won || !(now >= 0 && now < long.MaxValue) || (long)now <= seconds) return;
            seconds = (long)now;
            if (queue.Count > 0) Refresh();
        }

        public void Act(int index, float now)
        {
            if (Won || index < 0 || index >= Actions.Length || !(now >= seconds && now < long.MaxValue)) return;
            Tick(now);
            if (queue != null)
            {
                if (index == 0 && bag.GetAmount("stock") > 0) queue.TryEnqueue("batch", seconds);
                if (index == 1) queue.TryCollect(seconds);
                if (index == 2)
                    Won = preset == "Farming"
                        ? new ShopService(bag).TrySell("rice", "coin", "goods", 12, 3, 1, 1, 1)
                        : new UpgradeService(bag).TryUpgrade("level", 0, "coin", 10, 1);
            }
            else if (preset == "RPG")
            {
                if (index == 0 && progress.Level == 1) progress.AddXp(10);
                if (index == 1) quests.TryComplete("seal", null, () => progress.IsUnlocked(2), "goods", 1);
                if (index == 2) Won = quests.TryComplete("vault", "seal", () => true, "coin", 50);
            }
            else
            {
                if (index == 0 && bag.GetAmount("stock") < 2) bag.TryAdd("stock", 1);
                if (index == 1) merge.TryCraft(bag);
                if (index == 2) Won = polish.TryCraft(bag);
            }
            Refresh();
        }

        void Refresh()
        {
            int goods = bag.GetAmount("goods"), coins = bag.GetAmount("coin");
            string timer = queue == null || queue.Count == 0 ? "" :
                queue.ReadyAt <= seconds ? " · Sẵn sàng thu" : $" · Còn {queue.ReadyAt - seconds}s";
            switch (preset)
            {
                case "Farming": Status = $"Bán 3 lúa lấy 12 xu · Lúa {goods} · Xu {coins}" + timer; break;
                case "Idle Tycoon": Status = $"Chạy 2 mẻ rồi nâng cấp · Xu {coins} · Cấp {bag.GetAmount("level")}" + timer; break;
                case "RPG": Status = $"Đạt cấp 2 để nhận ấn và mở kho · XP {progress.Xp}/20 · Ấn {goods} · Xu {coins}"; break;
                default: Status = $"Ghép 2 đá thành ngọc để đúc vương miện · Đá {bag.GetAmount("stock")} · Ngọc {goods}"; break;
            }
        }
    }
}
