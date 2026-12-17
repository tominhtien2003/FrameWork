using System;

namespace FrameWork
{
    /// <summary>Ví dùng số dư, lịch sử và biên nhận cùng snapshot Inventory.</summary>
    public sealed class WalletService
    {
        private readonly InventoryService inventory;
        public WalletService(InventoryService inventory) => this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        public int GetBalance(string currency) => inventory.GetAmount(currency);
        public bool TrySpend(string currency, int amount) => inventory.TrySpend(currency, amount);
        public int HistoryCount => inventory.HistoryCount;
        public InventoryService.LedgerEntry GetHistory(int newestFirst) => inventory.GetHistory(newestFirst);
        public GrantResult Credit(string transactionId, string currency, int amount) =>
            CreditOnce("credit", transactionId, currency, amount);

        internal GrantResult CreditPurchase(string transaction, string sku, string currency, int amount)
        {
            using var rewards = new RewardService(inventory);
            return rewards.TryGrant("fw.iap/" + transaction, new PendingReward
            {
                Id = 1, Source = sku, Rewards = new[] { new TaskReward { Key = currency, Amount = amount } }
            });
        }

        internal bool Received(string kind, string id) => inventory.HasReceipt("fw." + kind + "/" + id);

        internal GrantResult CreditOnce(string kind, string id, string currency, int amount)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(currency) || amount <= 0) return GrantResult.Rejected;
            using var rewards = new RewardService(inventory);
            return rewards.TryGrant("fw." + kind + "/" + id, new PendingReward
            {
                Id = 1, Source = kind, Rewards = new[] { new TaskReward { Key = currency, Amount = amount } }
            });
        }
    }

    public sealed class AchievementService
    {
        private readonly WalletService wallet;
        public AchievementService(WalletService wallet) => this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
        public bool IsClaimed(string id) => wallet.Received("achievement", id);
        public GrantResult Claim(string id, ConditionSet condition, ConditionContext context, string currency, int amount)
        {
            if (!IsClaimed(id) && (condition == null || context == null || !condition.Evaluate(context))) return GrantResult.Rejected;
            return wallet.CreditOnce("achievement", id, currency, amount);
        }
    }
}
