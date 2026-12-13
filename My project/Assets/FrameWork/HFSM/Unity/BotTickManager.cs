using UnityEngine.Scripting.APIUpdating;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    /// <summary>Shares a per-frame AI tick budget across active bots in round-robin order.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-1000)]
    [MovedFrom(true, sourceNamespace: "FrameWork", sourceAssembly: "FrameWork.Hfsm.Unity")]
    public sealed class BotTickManager : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maxTicksPerFrame = 12;
        [SerializeField] private bool useUnscaledTime;

        private readonly LinkedList<BotBrain> queue = new LinkedList<BotBrain>();
        private ulong dispatch;

        internal static event Action DefaultAvailable;
        public static BotTickManager Default { get; private set; }
        public int BotCount => queue.Count;
        public int LastFrameTickCount { get; private set; }

        private double Now => useUnscaledTime ? Time.unscaledTimeAsDouble : Time.timeAsDouble;

        private void OnEnable()
        {
            if (Default != null) return;
            Default = this;
            var waiting = DefaultAvailable;
            DefaultAvailable = null;
            waiting?.Invoke();
        }

        private void OnDisable()
        {
            if (Default == this) Default = null;
            dispatch++;
            LastFrameTickCount = 0;
        }

        private void OnDestroy() => queue.Clear();

        internal void Register(BotBrain bot)
        {
            LinkedListNode<BotBrain> node = bot.TickNode;
            if (node.List == queue) return;
            node.List?.Remove(node);
            bot.QueueDispatch = dispatch;
            bot.LastThinkTime = Now;
            bot.HasThought = false;
            queue.AddLast(node);
        }

        private void Update()
        {
            LastFrameTickCount = 0;
            if (queue.Count == 0 || (!useUnscaledTime && Time.deltaTime <= 0f)) return;

            ulong frame = ++dispatch;
            double now = Now;
            int budget = Mathf.Max(1, maxTicksPerFrame);
            while (LastFrameTickCount < budget && queue.First != null && frame == dispatch && isActiveAndEnabled)
            {
                LinkedListNode<BotBrain> node = queue.First;
                BotBrain bot = node.Value;

                // Bots already inspected or registered during dispatch are at the back of the queue.
                if (bot.QueueDispatch == frame) break;
                queue.RemoveFirst();
                if (bot == null || !bot.isActiveAndEnabled) continue;
                bot.QueueDispatch = frame;
                queue.AddLast(node);

                double elapsed = Math.Max(0d, now - bot.LastThinkTime);
                if (bot.HasThought && elapsed < bot.ThinkInterval) continue;
                bot.LastThinkTime = now;
                bot.HasThought = true;
                LastFrameTickCount++;
                try { bot.Think((float)elapsed); }
                catch (Exception exception) { Debug.LogException(exception, bot); }
            }
        }
    }
}
