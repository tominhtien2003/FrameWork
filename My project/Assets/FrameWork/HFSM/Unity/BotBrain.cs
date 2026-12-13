using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    /// <summary>Opt-in AI ticking for an active bot. Movement can run on its own component.</summary>
    public abstract class BotBrain : MonoBehaviour
    {
        [SerializeField] private BotTickManager tickManager;
        [SerializeField, Min(0f)] private float thinkInterval = 0.1f;

        private LinkedListNode<BotBrain> tickNode;
        private bool running;
        private bool invoking;
        private bool restartRequested;
        private bool warnedMissingManager;

        internal LinkedListNode<BotBrain> TickNode => tickNode ??= new LinkedListNode<BotBrain>(this);
        internal ulong QueueDispatch { get; set; }
        internal double LastThinkTime { get; set; }
        internal bool HasThought { get; set; }

        /// <summary>Minimum time between AI ticks. Zero means the frame budget alone controls the rate.</summary>
        public float ThinkInterval
        {
            get => Mathf.Max(0f, thinkInterval);
            set => thinkInterval = Mathf.Max(0f, value);
        }

        /// <summary>Override the scheduler, for example in an additive scene. Null uses the default.</summary>
        public void SetTickManager(BotTickManager manager)
        {
            tickManager = manager;
            if (isActiveAndEnabled) Register();
        }

        protected virtual void OnEnable()
        {
            SynchronizeLifecycle();
            if (isActiveAndEnabled && running) Register();
        }

        protected virtual void OnDisable()
        {
            Unregister();
            restartRequested = true;
            SynchronizeLifecycle();
        }

        protected virtual void OnBrainStarted() { }
        protected virtual void OnBrainStopped() { }
        protected abstract void OnThink(float deltaTime);

        internal void Think(float deltaTime)
        {
            if (!running || invoking) return;
            invoking = true;
            try { OnThink(deltaTime); }
            finally
            {
                invoking = false;
                SynchronizeLifecycle();
            }
        }

        private void Register()
        {
            BotTickManager manager = tickManager != null ? tickManager : BotTickManager.Default;
            if (manager != null)
            {
                if (warnedMissingManager) BotTickManager.DefaultAvailable -= Register;
                manager.Register(this);
                warnedMissingManager = false;
                return;
            }

            if (warnedMissingManager) return;
            Unregister();
            BotTickManager.DefaultAvailable += Register;
            warnedMissingManager = true;
            Debug.LogWarning("BotBrain needs an active default BotTickManager or an assigned manager.", this);
        }

        private void Unregister()
        {
            if (warnedMissingManager)
            {
                BotTickManager.DefaultAvailable -= Register;
                warnedMissingManager = false;
            }
            if (tickNode != null) tickNode.List?.Remove(tickNode);
        }

        private void SynchronizeLifecycle()
        {
            if (invoking) return;
            invoking = true;
            try
            {
                // A pool callback can disable and re-enable the bot while its state logic is active.
                for (int transition = 0; transition < 16; transition++)
                {
                    if (running && (restartRequested || !isActiveAndEnabled))
                    {
                        running = false;
                        restartRequested = false;
                        OnBrainStopped();
                    }
                    else if (!running && isActiveAndEnabled)
                    {
                        restartRequested = false;
                        running = true;
                        OnBrainStarted();
                    }
                    else return;
                }

                throw new InvalidOperationException("BotBrain exceeded its lifecycle transition limit.");
            }
            finally { invoking = false; }
        }
    }

    /// <summary>Creates one HFSM per bot and reuses its states across pool cycles.</summary>
    public abstract class BotBrain<TContext> : BotBrain
    {
        private HfsmState<TContext> initialState;

        protected Hfsm<TContext> Machine { get; private set; }

        protected abstract TContext CreateContext();
        protected abstract HfsmState<TContext> ConfigureStates(Hfsm<TContext> machine);

        protected override void OnBrainStarted()
        {
            if (Machine == null)
            {
                var machine = new Hfsm<TContext>(CreateContext());
                initialState = ConfigureStates(machine);
                Machine = machine;
            }

            Machine.Start(initialState);
        }

        protected override void OnBrainStopped() => Machine?.Stop();
        protected override void OnThink(float deltaTime) => Machine.Update(deltaTime);
    }
}
