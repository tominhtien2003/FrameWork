using System;

namespace FrameWork
{
    /// <summary>
    /// Mỗi nhiệm vụ có ID ổn định và một biên nhận trong ví. Game truyền cấu hình cố định
    /// cho mỗi ID. Với hai nhánh loại trừ nhau, khai báo exclusiveWith ở cả hai nhánh.
    /// </summary>
    public sealed class QuestService
    {
        readonly WalletService wallet;
        bool evaluating;

        public QuestService(WalletService wallet) =>
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));

        public bool IsComplete(string id) =>
            !string.IsNullOrWhiteSpace(id) && wallet.Received("quest", id);

        public bool TryComplete(string id, string prerequisite, Func<bool> condition,
            string currency, int amount, string exclusiveWith = null)
        {
            if (evaluating || string.IsNullOrWhiteSpace(id) || condition == null ||
                string.IsNullOrWhiteSpace(currency) || amount <= 0 || IsComplete(id) ||
                (prerequisite != null && !IsComplete(prerequisite)) ||
                (exclusiveWith != null && (string.IsNullOrWhiteSpace(exclusiveWith) ||
                    exclusiveWith == id || IsComplete(exclusiveWith)))) return false;

            evaluating = true;
            try
            {
                if (!condition() || IsComplete(exclusiveWith)) return false;
                return wallet.CreditOnce("quest", id, currency, amount) == GrantResult.Applied;
            }
            finally { evaluating = false; }
        }
    }

    /// <summary>
    /// Dùng giây Unix từ nguồn tin cậy. Lần đầu chỉ ghi mốc. Sau đó nhận tối đa capSeconds
    /// và chuyển mốc tới hiện tại trong cùng snapshot, kể cả khi vượt trần.
    /// </summary>
    public sealed class OfflineRewardService
    {
        readonly InventoryService inventory;
        readonly string source, currency;
        readonly int perSecond, capSeconds;

        public OfflineRewardService(InventoryService inventory, string source, string currency,
            int perSecond, int capSeconds)
        {
            this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(currency))
                throw new ArgumentException("Missing offline source or currency.");
            if (perSecond <= 0 || capSeconds <= 0 || (long)perSecond * capSeconds > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(perSecond));
            this.source = source;
            this.currency = currency;
            this.perSecond = perSecond;
            this.capSeconds = capSeconds;
        }

        public bool MarkDeparture(long utcSeconds)
        {
            long last = inventory.LastOfflineUtc(source);
            return last > 0 && utcSeconds > last && utcSeconds <= 253402300799L &&
                inventory.TryCreditOffline(source, last, utcSeconds, currency, 0);
        }

        public bool TryClaim(long utcSeconds)
        {
            long last = inventory.LastOfflineUtc(source);
            if (utcSeconds <= last || utcSeconds > 253402300799L) return false;
            int amount = last == 0 ? 0 : (int)Math.Min(utcSeconds - last, capSeconds) * perSecond;
            return inventory.TryCreditOffline(source, last, utcSeconds, currency, amount);
        }
    }
}
