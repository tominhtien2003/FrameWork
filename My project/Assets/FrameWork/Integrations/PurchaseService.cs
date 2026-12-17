using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace FrameWork
{
    public readonly struct Purchase
    {
        public string Store { get; }
        public string Id { get; }
        public string Sku { get; }
        public string Receipt { get; }
        public Purchase(string store, string id, string sku, string receipt)
        {
            Store = store; Id = id; Sku = sku; Receipt = receipt;
        }
    }

    public interface IStoreProvider
    {
        Task<bool> VerifyAsync(Purchase purchase, CancellationToken token);
        Task ConfirmAsync(Purchase purchase, CancellationToken token);
    }

    public interface IPurchaseLauncher
    {
        Task<Purchase> BuyAsync(string sku, CancellationToken token);
    }

    /// <summary>Gọi lại ProcessAsync với giao dịch chưa được cửa hàng xác nhận sau khi tải ví.</summary>
    public sealed class PurchaseService : IDisposable
    {
        private readonly WalletService wallet;
        private readonly IStoreProvider store;
        private readonly Dictionary<string,(string currency,int amount)> catalog = new();
        private readonly HashSet<string> pending = new();
        private readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        private bool disposed;
        public PurchaseService(WalletService wallet, IStoreProvider store, IReadOnlyDictionary<string,TaskReward> products)
        {
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            if (products == null) throw new ArgumentNullException(nameof(products));
            foreach (var pair in products)
            {
                if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value == null || pair.Value.Amount <= 0 ||
                    string.IsNullOrWhiteSpace(pair.Value.Key)) throw new ArgumentException(nameof(products));
                catalog.Add(pair.Key, (pair.Value.Key, pair.Value.Amount));
            }
        }

        public async Task<GrantResult> BuyAsync(string sku, CancellationToken token = default)
        {
            if (disposed || token.IsCancellationRequested || string.IsNullOrWhiteSpace(sku) ||
                !catalog.ContainsKey(sku) || !(store is IPurchaseLauncher launcher))
                return GrantResult.Rejected;
            using var scope = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token, token);
            var purchase = await launcher.BuyAsync(sku, scope.Token);
            if (purchase.Sku != sku) return GrantResult.Rejected;
            return await ProcessAsync(purchase, scope.Token);
        }

        public async Task<GrantResult> ProcessAsync(Purchase purchase, CancellationToken token = default)
        {
            if (disposed || token.IsCancellationRequested || string.IsNullOrWhiteSpace(purchase.Store) ||
                string.IsNullOrWhiteSpace(purchase.Id) || string.IsNullOrWhiteSpace(purchase.Receipt) ||
                string.IsNullOrWhiteSpace(purchase.Sku) || !catalog.TryGetValue(purchase.Sku, out var product))
                return GrantResult.Rejected;
            string key = purchase.Store.Length + "/" + purchase.Store + "/" + purchase.Id;
            if (!pending.Add(key)) return GrantResult.Rejected;
            using var scope = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token, token);
            try
            {
                if (!await store.VerifyAsync(purchase, scope.Token) || disposed || scope.IsCancellationRequested)
                    return GrantResult.Rejected;
                var result = wallet.CreditPurchase(key, purchase.Sku, product.currency, product.amount);
                if (result != GrantResult.Rejected && !disposed && !scope.IsCancellationRequested)
                    await store.ConfirmAsync(purchase, scope.Token);
                return result;
            }
            finally { pending.Remove(key); }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            lifetime.Cancel();
            lifetime.Dispose();
        }
    }
}
