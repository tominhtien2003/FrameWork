using System;

namespace FrameWork
{
    /// <summary>A single active branch of a hierarchical state machine.</summary>
    public sealed class Hfsm<TContext>
    {
        private const int MaxTransitionsPerDispatch = 32;

        private HfsmState<TContext>[] path;
        private HfsmState<TContext> pendingTarget;
        private string pendingReason;
        private int maxDepth;
        internal readonly System.Collections.Generic.List<(HfsmState<TContext> from, HfsmState<TContext> to,
            Func<TContext,bool> guard, string reason)> Rules = new();

        public void AddTransition(HfsmState<TContext> from, HfsmState<TContext> to, Func<TContext,bool> guard, string reason = null)
        {
            RequireRegistered(from, nameof(from));
            RequireRegistered(to, nameof(to));
            if (guard == null) throw new ArgumentNullException(nameof(guard));
            Rules.Add((from, to, guard, reason));
        }
        private bool hasPending;
        private bool dispatching;
        private bool stopping;

        public readonly struct Transition
        {
            public readonly HfsmState<TContext> From, To;
            public readonly string Reason;

            internal Transition(HfsmState<TContext> from, HfsmState<TContext> to, string reason)
            {
                From = from;
                To = to;
                Reason = reason;
            }
        }

        private Transition[] history;
        private int nextHistory;
        public int HistoryCount { get; private set; }

        public void EnableHistory(int capacity = 32)
        {
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            history = capacity == 0 ? null : new Transition[capacity];
            HistoryCount = nextHistory = 0;
#if UNITY_EDITOR
            HfsmMonitor.Track(this, capacity > 0);
#endif
        }

        public Transition GetHistory(int newestFirst)
        {
            if ((uint)newestFirst >= (uint)HistoryCount) throw new ArgumentOutOfRangeException(nameof(newestFirst));
            return history[(nextHistory + history.Length - 1 - newestFirst) % history.Length];
        }

        public Hfsm(TContext context) => Context = context;

        public TContext Context { get; }
        public HfsmState<TContext> CurrentState { get; private set; }
        public HfsmState<TContext> PreviousState { get; private set; }
        public string LastTransitionReason { get; private set; }
        public bool IsRunning => CurrentState != null;

        /// <summary>Runs after the whole transition. Arguments are previous leaf, new leaf, and reason.</summary>
        public event Action<HfsmState<TContext>, HfsmState<TContext>, string> Transitioned;

        /// <summary>Register parents before children. Complete registration before the first Start.</summary>
        public void AddState(HfsmState<TContext> state, HfsmState<TContext> parent = null, bool initial = false)
        {
            if (path != null) throw new InvalidOperationException("Register states before starting the HFSM.");
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (state.Owner != null) throw new InvalidOperationException("This state already belongs to a machine.");
            if (parent != null) RequireRegistered(parent, nameof(parent));
            if (initial && (parent == null || parent.InitialChild != null))
                throw new ArgumentException("An initial child needs a parent without another initial child.", nameof(initial));

            state.Owner = this;
            state.Parent = parent;
            state.Depth = parent != null ? parent.Depth + 1 : 0;
            if (initial) parent.InitialChild = state;
            if (state.Depth > maxDepth) maxDepth = state.Depth;
        }

        public void Start(HfsmState<TContext> state, string reason = null)
        {
            if (dispatching || IsRunning) throw new InvalidOperationException("The HFSM is already running or dispatching.");
            RequireRegistered(state, nameof(state));
            path ??= new HfsmState<TContext>[maxDepth + 1];
            Request(ResolveLeaf(state), reason);
        }

        /// <summary>Requests a transition. During callbacks, the last request wins at the next safe point.</summary>
        public bool ChangeState(HfsmState<TContext> state, string reason = null)
        {
            RequireRegistered(state, nameof(state));
            if (!IsRunning || stopping) return false;

            HfsmState<TContext> target = ResolveLeaf(state);
            if (!dispatching && ReferenceEquals(CurrentState, target)) return false;

            Request(target, reason);
            return true;
        }

        /// <summary>Exits the active branch from leaf to root.</summary>
        public void Stop(string reason = null)
        {
            if (IsRunning && !stopping) Request(null, reason);
        }

        public bool IsInState(HfsmState<TContext> state)
        {
            for (HfsmState<TContext> active = CurrentState; active != null; active = active.Parent)
                if (ReferenceEquals(active, state)) return true;
            return false;
        }

        /// <summary>Updates the active branch root to leaf. Call once from the host's update loop.</summary>
        public void Update(float deltaTime)
        {
            if (dispatching) throw new InvalidOperationException("HFSM.Update cannot run inside a callback.");
            HfsmState<TContext> leaf = CurrentState;
            if (leaf == null) return;

            dispatching = true;
            try
            {
                // First matching guard wins before the state update.
                for (int i = 0; i < Rules.Count; i++)
                {
                    var rule = Rules[i];
                    if (IsInState(rule.from) && rule.guard(Context) && !hasPending) ChangeState(rule.to, rule.reason);
                    if (hasPending) { Drain(); return; }
                }
                for (HfsmState<TContext> state = leaf; state != null; state = state.Parent)
                    path[state.Depth] = state;

                for (int i = 0; i <= leaf.Depth; i++)
                {
                    path[i].Update(this, deltaTime);
                    if (!hasPending) continue;
                    if (!ReferenceEquals(pendingTarget, CurrentState)) break;

                    // A request for the same leaf does not interrupt the active branch.
                    ClearPending();
                }

                Drain();
            }
            finally
            {
                EndDispatch();
            }
        }

        private void RequireRegistered(HfsmState<TContext> state, string parameter)
        {
            if (state == null) throw new ArgumentNullException(parameter);
            if (state.Owner != this) throw new ArgumentException("Register the state on this HFSM first.", parameter);
        }

        private static HfsmState<TContext> ResolveLeaf(HfsmState<TContext> state)
        {
            while (state.InitialChild != null) state = state.InitialChild;
            return state;
        }

        private void Request(HfsmState<TContext> target, string reason)
        {
            pendingTarget = target;
            pendingReason = reason;
            hasPending = true;
            if (dispatching) return;

            dispatching = true;
            try
            {
                Drain();
            }
            finally
            {
                EndDispatch();
            }
        }

        private void Drain()
        {
            for (int i = 0; hasPending; i++)
            {
                if (i == MaxTransitionsPerDispatch)
                    throw new InvalidOperationException("HFSM exceeded its transition limit. Check callbacks for a transition loop.");

                HfsmState<TContext> target = pendingTarget;
                string reason = pendingReason;
                ClearPending();
                if (!ReferenceEquals(CurrentState, target)) ApplyTransition(target, reason);
            }
        }

        private void ApplyTransition(HfsmState<TContext> target, string reason)
        {
            HfsmState<TContext> previous = CurrentState;
            HfsmState<TContext> shared = FindCommonAncestor(previous, target);

            stopping = target == null;
            try
            {
                while (!ReferenceEquals(CurrentState, shared))
                {
                    HfsmState<TContext> state = CurrentState;
                    try { state.Exit(this); }
                    finally { CurrentState = state.Parent; }
                }

                int firstDepth = shared != null ? shared.Depth + 1 : 0;
                for (HfsmState<TContext> state = target; !ReferenceEquals(state, shared); state = state.Parent)
                    path[state.Depth] = state;

                if (target != null)
                {
                    for (int i = firstDepth; i <= target.Depth; i++)
                    {
                        CurrentState = path[i];
                        try { CurrentState.Enter(this); }
                        catch
                        {
                            // Only states whose Enter completed may receive updates.
                            CurrentState = path[i].Parent;
                            throw;
                        }
                    }
                }

                PreviousState = previous;
                LastTransitionReason = reason;
                if (history != null)
                {
                    history[nextHistory] = new Transition(previous, target, reason);
                    nextHistory = (nextHistory + 1) % history.Length;
                    if (HistoryCount < history.Length) HistoryCount++;
                }
                Transitioned?.Invoke(previous, target, reason);
            }
            finally
            {
                stopping = false;
            }
        }

        private static HfsmState<TContext> FindCommonAncestor(HfsmState<TContext> a, HfsmState<TContext> b)
        {
            while (a != null && b != null)
            {
                if (ReferenceEquals(a, b)) return a;
                if (a.Depth >= b.Depth) a = a.Parent;
                else b = b.Parent;
            }

            return null;
        }

        private void EndDispatch()
        {
            ClearPending();
            dispatching = false;
        }

        private void ClearPending()
        {
            pendingTarget = null;
            pendingReason = null;
            hasPending = false;
        }
    }
}
