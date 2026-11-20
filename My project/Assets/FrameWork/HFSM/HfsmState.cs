namespace FrameWork
{
    /// <summary>A state instance belongs to one machine and is reused across transitions.</summary>
    public abstract class HfsmState<TContext>
    {
        protected HfsmState(string name = null)
        {
            Name = string.IsNullOrEmpty(name) ? GetType().Name : name;
        }

        public string Name { get; }
        public HfsmState<TContext> Parent { get; internal set; }

        internal Hfsm<TContext> Owner { get; set; }
        internal HfsmState<TContext> InitialChild { get; set; }
        internal int Depth { get; set; }

        protected internal virtual void Enter(Hfsm<TContext> machine) { }
        protected internal virtual void Update(Hfsm<TContext> machine, float deltaTime) { }
        protected internal virtual void Exit(Hfsm<TContext> machine) { }
    }
}
