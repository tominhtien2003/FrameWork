using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace FrameWork
{
    public interface IAnalyticsProvider
    {
        void Track(string name, IReadOnlyDictionary<string,string> fields);
    }

    public sealed class AnalyticsService
    {
        private readonly IAnalyticsProvider provider;
        public bool Consent { get; set; }
        public AnalyticsService(IAnalyticsProvider provider) => this.provider = provider ?? throw new ArgumentNullException(nameof(provider));
        public bool Track(string name, IReadOnlyDictionary<string,string> fields = null)
        {
            if (!Consent || string.IsNullOrWhiteSpace(name)) return false;
            var copy = new Dictionary<string,string>();
            if (fields != null)
                foreach (var pair in fields)
                {
                    if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value == null) return false;
                    copy.Add(pair.Key,pair.Value);
                }
            provider.Track(name, copy);
            return true;
        }
    }

    public interface IRemoteConfigProvider
    {
        Task<string> FetchAsync(CancellationToken token);
    }

    public sealed class RemoteConfigService
    {
        private readonly ConfigStore config;
        private readonly IRemoteConfigProvider provider;
        private readonly Func<string,string,bool> validate;
        private long version;
        public Exception LastError { get; private set; }
        public RemoteConfigService(ConfigStore config, IRemoteConfigProvider provider, Func<string,string,bool> validate)
        {
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.provider = provider ?? throw new ArgumentNullException(nameof(provider));
            this.validate = validate ?? throw new ArgumentNullException(nameof(validate));
        }

        public async Task<bool> RefreshAsync(CancellationToken token = default)
        {
            long id = ++version;
            LastError = null;
            try
            {
                var json = await provider.FetchAsync(token);
                return id == version && !token.IsCancellationRequested && config.Apply(json, validate);
            }
            catch (Exception error)
            {
                if (id == version) LastError = error;
                return false;
            }
        }
    }
}
