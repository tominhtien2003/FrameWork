using System;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork.Examples
{
    public sealed class IntegrationPlayground : MonoBehaviour
    {
        private sealed class DemoProvider : IAdProvider, IStoreProvider, IAnalyticsProvider, IRemoteConfigProvider
        {
            public bool Success;
            public int Events, Confirmed;
            public Task<bool> ShowAsync(string placement, CancellationToken token) => Task.FromResult(Success);
            public Task<bool> VerifyAsync(Purchase purchase, CancellationToken token) => Task.FromResult(Success && purchase.Receipt == "demo");
            public Task ConfirmAsync(Purchase purchase, CancellationToken token) { Confirmed++; return Task.CompletedTask; }
            public void Track(string name, IReadOnlyDictionary<string,string> fields) => Events++;
            public Task<string> FetchAsync(CancellationToken token) => Task.FromResult(Success ?
                "{\"items\":[{\"key\":\"limit\",\"value\":\"5\"}]}" : "{}");
        }

        private readonly DemoProvider provider = new DemoProvider();
        private readonly ConfigStore config = new ConfigStore();
        private AnalyticsService analytics;
        private RemoteConfigService remote;
        private PurchaseService store;
        private RewardedAds ads;
        private WalletService wallet;
        private string message = "Chỉ dùng dữ liệu mô phỏng";
        private void Awake()
        {
            ads = new RewardedAds(provider);
            wallet = new WalletService(new InventoryService("fw.integration.demo", 1, new Dictionary<string,int> { ["coin"] = 100 }));
            store = new PurchaseService(wallet, provider, new Dictionary<string,TaskReward>
                { ["pack"] = new TaskReward { Key = "coin", Amount = 10 } });
            analytics = new AnalyticsService(provider);
            remote = new RemoteConfigService(config,provider,(k,v) => k == "limit" && int.TryParse(v,out var n) && n > 0);
        }
        private void OnDestroy() { ads?.Dispose(); store?.Dispose(); }
        private async void Run(int action)
        {
            try
            {
                if (action == 0) message = await ads.ShowAsync("test") ? "Đã xem" : "Đã hủy";
                if (action == 1) message = (await store.ProcessAsync(new Purchase("demo","fixed","pack","demo"))).ToString();
                if (action == 2) message = analytics.Track("demo") ? "Đã ghi" : "Chưa đồng ý";
                if (action == 3) message = await remote.RefreshAsync() ? "Đã cập nhật" : "Giữ cấu hình cũ";
            }
            catch (Exception error) { message = error.Message; }
        }
        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(18,18,520,350),GUI.skin.box);
            GUILayout.Label("Mô phỏng SDK • không thanh toán thật");
            provider.Success = GUILayout.Toggle(provider.Success, "Giả lập thành công");
            analytics.Consent = GUILayout.Toggle(analytics.Consent, "Đồng ý ghi sự kiện");
            if (GUILayout.Button("Xem quảng cáo")) Run(0);
            if (GUILayout.Button("Xử lý cùng giao dịch 10 xu")) Run(1);
            if (GUILayout.Button("Gửi sự kiện")) Run(2);
            if (GUILayout.Button("Tải cấu hình")) Run(3);
            GUILayout.Label($"Xu {wallet.GetBalance("coin")}    Xác nhận {provider.Confirmed}    Sự kiện {provider.Events}    Giới hạn {config.Get("limit","1")}");
            GUILayout.Label(message);
            GUILayout.EndArea();
        }
    }
}
