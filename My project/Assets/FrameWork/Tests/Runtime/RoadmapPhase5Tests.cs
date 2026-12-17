using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

namespace FrameWork.Tests
{
    public sealed class RoadmapPhase5Tests
    {
        private sealed class Ads : IAdProvider
        {
            public int Calls;
            public string Placement;
            public TaskCompletionSource<bool> Result = new TaskCompletionSource<bool>();

            public Task<bool> ShowAsync(string placement, CancellationToken token)
            {
                Calls++;
                Placement = placement;
                // Simulate a provider that cannot retract a callback once the ad has started.
                return Result.Task;
            }
        }

        [Test]
        public async Task BusyAdRejectsSecondRequestThenAcceptsNewPlacement()
        {
            var provider = new Ads();
            using (var ads = new RewardedAds(provider))
            {
                var first = ads.ShowAsync("wheel");
                var second = ads.ShowAsync("revive");
                provider.Result.SetResult(true);
                Assert.IsTrue(await first);
                Assert.IsFalse(await second);
                Assert.AreEqual(1, provider.Calls);
                Assert.AreEqual("wheel", provider.Placement);
                provider.Result = new TaskCompletionSource<bool>();
                var third = ads.ShowAsync("revive");
                provider.Result.SetResult(false);
                Assert.IsFalse(await third);
                Assert.AreEqual(2, provider.Calls);
                Assert.AreEqual("revive", provider.Placement);
            }
        }

        [Test]
        public async Task LateSuccessfulAdAfterDisposeDoesNotReward()
        {
            var provider = new Ads();
            var ads = new RewardedAds(provider);
            var pending = ads.ShowAsync("wheel");
            ads.Dispose();
            provider.Result.SetResult(true);
            Assert.AreEqual(1, provider.Calls);
            Assert.IsFalse(await pending);
        }

        [Test]
        public async Task CancelledAdIgnoresLateSuccessAndReleasesBusyState()
        {
            var provider = new Ads();
            using (var ads = new RewardedAds(provider))
            using (var cancellation = new CancellationTokenSource())
            {
                var pending = ads.ShowAsync("wheel", cancellation.Token);
                cancellation.Cancel();
                provider.Result.SetResult(true);
                Assert.IsFalse(await pending);
                provider.Result = new TaskCompletionSource<bool>();
                var retry = ads.ShowAsync("wheel");
                provider.Result.SetResult(true);
                Assert.IsTrue(await retry);
                Assert.AreEqual(2, provider.Calls);
            }
        }

        private sealed class Store : IStoreProvider, IPurchaseLauncher
        {
            public int Launches;
            public Task<Purchase> BuyAsync(string sku, CancellationToken token)
            {
                Launches++;
                return Task.FromResult(new Purchase("test", "p1", sku, "receipt"));
            }

            public bool Verified = true;
            public bool FailConfirm;
            public int Verifications, Confirmations;
            public Purchase LastVerified, LastConfirmed;

            public Task<bool> VerifyAsync(Purchase purchase, CancellationToken token)
            {
                LastVerified = purchase;
                Verifications++;
                return Task.FromResult(Verified);
            }

            public Task ConfirmAsync(Purchase purchase, CancellationToken token)
            {
                LastConfirmed = purchase;
                Confirmations++;
                return FailConfirm
                    ? Task.FromException(new InvalidOperationException("confirmation unavailable"))
                    : Task.CompletedTask;
            }
        }

        private string key;

        [Test]
        public async Task PreCancelledBuyDoesNotLaunchStore()
        {
            var store = new Store();
            using var service = new PurchaseService(Wallet(), store, products);
            Assert.AreEqual(GrantResult.Rejected, await service.BuyAsync("pack", new CancellationToken(true)));
            Assert.AreEqual(0, store.Launches);
        }

        [Test]
        public async Task DisposalInsideCreditDefersConfirmationUntilReplay()
        {
            var store = new Store();
            var inventory = new InventoryService(key, 1, new Dictionary<string, int> { ["coin"] = 100 });
            using var service = new PurchaseService(new WalletService(inventory), store, products);
            inventory.Changed += service.Dispose;
            var purchase = new Purchase("test", "p1", "pack", "receipt");
            Assert.AreEqual(GrantResult.Applied, await service.ProcessAsync(purchase));
            Assert.AreEqual(0, store.Confirmations);
            var wallet = Wallet();
            using var retry = new PurchaseService(wallet, store, products);
            Assert.AreEqual(GrantResult.AlreadyApplied, await retry.ProcessAsync(purchase));
            Assert.AreEqual(1, store.Confirmations);
            Assert.AreEqual(20, wallet.GetBalance("coin"));
        }
        private readonly Dictionary<string, TaskReward> products = new Dictionary<string, TaskReward>
        {
            ["pack"] = new TaskReward { Key = "coin", Amount = 20 }
        };

        [SetUp]
        public void SetUp() => key = "fw.test.store." + Guid.NewGuid().ToString("N");

        [TearDown]
        public void TearDown() => PlayerPrefs.DeleteKey(key);

        private WalletService Wallet() => new WalletService(new InventoryService(key, 1,
            new Dictionary<string, int> { ["coin"] = 100, ["gem"] = 10 }));

        [Test]
        public async Task InvalidReceiptOrUnknownProductCannotCreditOrConfirm()
        {
            var store = new Store { Verified = false };
            var wallet = Wallet();
            var service = new PurchaseService(wallet, store, products);
            var purchase = new Purchase("test", "p1", "pack", "receipt");
            Assert.AreEqual(GrantResult.Rejected, await service.ProcessAsync(purchase));
            Assert.AreEqual(1, store.Verifications);
            Assert.AreEqual("receipt", store.LastVerified.Receipt);
            store.Verified = true;
            Assert.AreEqual(GrantResult.Rejected,
                await service.ProcessAsync(new Purchase("test", "p2", "unknown", "other")));
            Assert.AreEqual(0, store.Confirmations);
            Assert.AreEqual(0, wallet.GetBalance("coin"));
            Assert.AreEqual(0, wallet.HistoryCount);
        }

        [Test]
        public async Task FullWalletLeavesVerifiedPurchaseUnconfirmedUntilRetry()
        {
            var store = new Store();
            var wallet = Wallet();
            Assert.AreEqual(GrantResult.Applied, wallet.Credit("starter", "gem", 1));
            var service = new PurchaseService(wallet, store, products);
            var purchase = new Purchase("test", "p3", "pack", "receipt");
            Assert.AreEqual(GrantResult.Rejected, await service.ProcessAsync(purchase));
            Assert.AreEqual(0, store.Confirmations);
            Assert.AreEqual(0, wallet.GetBalance("coin"));
            Assert.IsTrue(wallet.TrySpend("gem", 1));
            Assert.AreEqual(GrantResult.Applied, await service.ProcessAsync(purchase));
            Assert.AreEqual(1, store.Confirmations);
            Assert.AreEqual(20, wallet.GetBalance("coin"));
        }

        [Test]
        public async Task ConfirmationFailureSurvivesReloadAndRetryOnlyConfirms()
        {
            var store = new Store { FailConfirm = true };
            var service = new PurchaseService(Wallet(), store, products);
            var purchase = new Purchase("test", "p4", "pack", "receipt");
            try
            {
                await service.ProcessAsync(purchase);
                Assert.Fail("Failed confirmation must be visible to the caller.");
            }
            catch (InvalidOperationException error)
            {
                Assert.AreEqual("confirmation unavailable", error.Message);
            }
            Assert.AreEqual(1, store.Confirmations);
            var restored = Wallet();
            Assert.AreEqual(20, restored.GetBalance("coin"));
            Assert.AreEqual(1, restored.HistoryCount);
            store.FailConfirm = false;
            var retry = new PurchaseService(restored, store, products);
            Assert.AreEqual(GrantResult.AlreadyApplied, await retry.ProcessAsync(purchase));
            Assert.AreEqual(2, store.Confirmations);
            Assert.AreEqual("test", store.LastConfirmed.Store);
            Assert.AreEqual("p4", store.LastConfirmed.Id);
            Assert.AreEqual("pack", store.LastConfirmed.Sku);
            Assert.AreEqual(20, Wallet().GetBalance("coin"));
            Assert.AreEqual(1, restored.HistoryCount);
        }

        private sealed class Analytics : IAnalyticsProvider
        {
            public int Calls;
            public string Name;
            public IReadOnlyDictionary<string, string> Fields;

            public void Track(string name, IReadOnlyDictionary<string, string> fields)
            {
                Calls++;
                Name = name;
                Fields = fields;
            }
        }

        [Test]
        public void AnalyticsRequiresConsentAndStopsImmediatelyOnRevocation()
        {
            var provider = new Analytics();
            var service = new AnalyticsService(provider);
            Assert.IsFalse(service.Consent);
            Assert.IsFalse(service.Track("start"));
            Assert.AreEqual(0, provider.Calls);
            service.Consent = true;
            Assert.IsTrue(service.Track("level_end", new Dictionary<string, string> { ["level"] = "4" }));
            Assert.AreEqual("level_end", provider.Name);
            Assert.AreEqual("4", provider.Fields["level"]);
            service.Consent = false;
            Assert.IsFalse(service.Track("stop"));
            Assert.AreEqual(1, provider.Calls);
        }

        private sealed class Remote : IRemoteConfigProvider
        {
            public string Payload;
            public Task<string> FetchAsync(CancellationToken token) => Task.FromResult(Payload);
        }

        [Test]
        public async Task RemoteRejectsMalformedOrInvalidBatchWithoutPartialChanges()
        {
            var store = new ConfigStore();
            var remote = new Remote { Payload = "{\"items\":[{\"key\":\"limit\",\"value\":\"5\"}]}" };
            var service = new RemoteConfigService(store, remote,
                (name, value) => name == "limit" && int.TryParse(value, out var amount) && amount > 0);
            Assert.IsTrue(await service.RefreshAsync());
            Assert.AreEqual("5", store.Get("limit"));
            remote.Payload = "{";
            Assert.IsFalse(await service.RefreshAsync());
            Assert.AreEqual("5", store.Get("limit"));
            remote.Payload = "{\"items\":[{\"key\":\"limit\",\"value\":\"8\"},{\"key\":\"unexpected\",\"value\":\"2\"}]}";
            Assert.IsFalse(await service.RefreshAsync());
            Assert.AreEqual("5", store.Get("limit"));
            Assert.IsNull(store.Get("unexpected"));
            remote.Payload = "{\"items\":[{\"key\":\"limit\",\"value\":\"-1\"}]}";
            Assert.IsFalse(await service.RefreshAsync());
            Assert.AreEqual("5", store.Get("limit"));
            remote.Payload = "{\"items\":[{\"key\":\"limit\",\"value\":\"9\"}]}";
            Assert.IsTrue(await service.RefreshAsync());
            Assert.AreEqual("9", store.Get("limit"));
        }
    }
}
