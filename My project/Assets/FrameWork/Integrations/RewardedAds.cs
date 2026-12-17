using System;
using System.Threading;
using System.Threading.Tasks;

namespace FrameWork
{
    public interface IAdProvider
    {
        Task<bool> ShowAsync(string placement, CancellationToken token);
    }

    /// <summary>Khởi tạo và gọi trên main thread. Provider chỉ trả true sau xác nhận của SDK.</summary>
    public sealed class RewardedAds : IDisposable
    {
        private readonly IAdProvider provider;
        private CancellationTokenSource pending;
        private bool disposed;
        public RewardedAds(IAdProvider provider) => this.provider = provider ?? throw new ArgumentNullException(nameof(provider));
        public bool IsBusy => pending != null;

        public async Task<bool> ShowAsync(string placement, CancellationToken token = default)
        {
            if (disposed || IsBusy || token.IsCancellationRequested || string.IsNullOrWhiteSpace(placement)) return false;
            using var request = CancellationTokenSource.CreateLinkedTokenSource(token);
            pending = request;
            try
            {
                bool earned = await provider.ShowAsync(placement, request.Token);
                return earned && !disposed && !request.IsCancellationRequested;
            }
            catch (OperationCanceledException) { return false; }
            finally { pending = null; }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            pending?.Cancel();
        }
    }

    public sealed class WheelAdsBridge : IDisposable
    {
        private readonly PopupWheelLuckySimple wheel;
        private readonly RewardedAds ads;
        private readonly string placement;
        private readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        private int? request;
        private bool disposed;
        public WheelAdsBridge(PopupWheelLuckySimple wheel, RewardedAds ads, string placement)
        {
            this.wheel = wheel != null ? wheel : throw new ArgumentNullException(nameof(wheel));
            this.ads = ads ?? throw new ArgumentNullException(nameof(ads));
            this.placement = placement;
            wheel.AdRequested += Show;
        }

        private async void Show(int id)
        {
            if (disposed || wheel == null) return;
            request = id;
            bool earned = false;
            try { earned = await ads.ShowAsync(placement, lifetime.Token); }
            catch (Exception error) { UnityEngine.Debug.LogException(error); }
            if (disposed || wheel == null || request != id) return;
            request = null;
            wheel.ResolveAd(id, earned);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (wheel != null)
            {
                wheel.AdRequested -= Show;
                if (request.HasValue) wheel.ResolveAd(request.Value, false);
            }
            lifetime.Cancel();
            lifetime.Dispose();
        }
    }
}
