using System;
using System.Collections.Generic;

namespace FrameWork
{
    public enum GrantResult { Rejected, Applied, AlreadyApplied }

    public interface IRewardSource
    {
        string SaveKey { get; }
        PendingReward Pending { get; }
        bool CanRecover { get; }
        bool Acknowledge(int id);
    }

    /// <summary>Bind once per source. Dispose before unloading the wallet or switching profiles.</summary>
    public sealed class RewardService : IDisposable
    {
        private readonly InventoryService inventory;
        private readonly Dictionary<IRewardSource, Action> bindings = new Dictionary<IRewardSource, Action>();

        public RewardService(InventoryService inventory) =>
            this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));

        public GrantResult TryGrant(string saveKey, PendingReward pending) => inventory.Grant(saveKey, pending);

        public bool Recover(IRewardSource source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (!source.CanRecover) return false;
            var pending = source.Pending;
            if (pending == null) return true;
            return TryGrant(source.SaveKey, pending) != GrantResult.Rejected && source.Acknowledge(pending.Id);
        }

        private void Deliver(IRewardSource source)
        {
            if (TryGrant(source.SaveKey, source.Pending) == GrantResult.Rejected)
                throw new InvalidOperationException("Reward pending. Check inventory capacity, keys and receipt before retry.");
        }

        public void Bind(DailyLoginManager login)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            if (bindings.ContainsKey(login)) return;
            void Grant(int index, IReadOnlyList<TaskReward> items) => Deliver(login);
            login.RewardsClaimed += Grant;
            bindings.Add(login, () => login.RewardsClaimed -= Grant);
        }

        public void Bind(DailyTaskManager tasks)
        {
            if (tasks == null) throw new ArgumentNullException(nameof(tasks));
            if (bindings.ContainsKey(tasks)) return;
            void GrantTask(string key, IReadOnlyList<TaskReward> items) => Deliver(tasks);
            void GrantStars(string key, int amount) => Deliver(tasks);
            tasks.TaskRewardsClaimed += GrantTask;
            tasks.RewardClaimed += GrantStars;
            bindings.Add(tasks, () =>
            {
                tasks.TaskRewardsClaimed -= GrantTask;
                tasks.RewardClaimed -= GrantStars;
            });
        }

        public void Bind(PopupWheelLuckySimple wheel)
        {
            if (wheel == null) throw new ArgumentNullException(nameof(wheel));
            if (bindings.ContainsKey(wheel)) return;
            bool attached = true;
            void Grant(int index, ReadOnlySpan<WheelReward> items)
            {
                if (!attached) throw new InvalidOperationException("Wallet disconnected. Reward remains pending.");
                Deliver(wheel);
            }
            wheel.RewardsReady += Grant;
            bindings.Add(wheel, () => { attached = false; if (wheel != null) wheel.RewardsReady -= Grant; });
        }

        public void Unbind(IRewardSource source)
        {
            if (!bindings.TryGetValue(source, out var detach)) return;
            bindings.Remove(source);
            detach();
        }

        public void Dispose()
        {
            foreach (var detach in bindings.Values) detach();
            bindings.Clear();
        }
    }
}
