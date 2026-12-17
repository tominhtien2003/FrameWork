using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    public enum BootstrapState
    {
        Idle,
        Initializing,
        Initialized,
        Starting,
        Running,
        Releasing,
        Faulted
    }

    [DisallowMultipleComponent]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private bool initializeOnStart = true;
        [Tooltip("One component per concrete service type, in dependency order.")]
        [SerializeField] private List<MonoBehaviour> services = new List<MonoBehaviour>();

        private readonly List<IGameService> _gameServices = new List<IGameService>();
        private readonly Dictionary<Type, IGameService> _serviceMap = new Dictionary<Type, IGameService>();

        public ServiceScope Context { get; private set; } = new ServiceScope();

        public BootstrapState State { get; private set; }
        public bool IsReady => State == BootstrapState.Initialized ||
                               State == BootstrapState.Starting || State == BootstrapState.Running;
        public bool IsStarted => State == BootstrapState.Running;

        private void Awake()
        {
            if (initializeOnStart) Initialize();
        }

        private void Start()
        {
            if (initializeOnStart) StartServices();
        }

        /// <summary>Resolve an initialized service by its exact concrete type.</summary>
        public T Get<T>() where T : class, IGameService
        {
            if (TryGet<T>(out var service)) return service;
            throw new KeyNotFoundException($"Service {typeof(T).FullName} is not initialized or has been destroyed.");
        }

        /// <summary>One dictionary lookup. Does not initialize services or search base types/interfaces.</summary>
        public bool TryGet<T>(out T service) where T : class, IGameService
        {
            if (_serviceMap.TryGetValue(typeof(T), out var registered) &&
                registered is MonoBehaviour component && component != null)
            {
                service = (T)registered;
                return true;
            }

            service = null;
            return false;
        }

        public void Initialize()
        {
            RequireStableState();
            if (IsReady) return;
            if (State == BootstrapState.Faulted)
                throw new InvalidOperationException("Resolve the lifecycle failure and call Release before initializing again.");

            // Snapshot and validate every entry before any service receives Init.
            var ordered = ValidateServices();
            if (!Context.IsAlive) Context = new ServiceScope();
            State = BootstrapState.Initializing;
            try
            {
                foreach (var service in ordered)
                {
                    // A partially initialized service must also participate in rollback.
                    _gameServices.Add(service);
                    if ((MonoBehaviour)service == null) throw new InvalidOperationException("Service destroyed before Init.");
                    service.Init();
                    _serviceMap.Add(service.GetType(), service);
                    Context.Bind(service.GetType(), service);
                }
                State = BootstrapState.Initialized;
            }
            catch (Exception failure)
            {
                Rollback(failure);
                throw;
            }
        }

        public void StartServices()
        {
            RequireStableState();
            if (IsStarted) return;
            if (!IsReady) Initialize();

            State = BootstrapState.Starting;
            try
            {
                foreach (var service in _gameServices)
                {
                    if ((MonoBehaviour)service == null) throw new InvalidOperationException("Service destroyed before StartService.");
                    service.StartService();
                }
                State = BootstrapState.Running;
            }
            catch (Exception failure)
            {
                Rollback(failure);
                throw;
            }
        }

        public void Release()
        {
            RequireStableState();
            var failures = ReleaseServices();
            if (failures != null)
                throw new AggregateException("One or more services failed to release.", failures);
        }

        private List<IGameService> ValidateServices()
        {
            if (services == null) throw new InvalidOperationException("Service list is null.");
            var ordered = new List<IGameService>(services.Count);
            var types = new HashSet<Type>();
            for (int i = 0; i < services.Count; i++)
            {
                var component = services[i];
                if (component == null || !(component is IGameService service))
                    throw new InvalidOperationException($"Service entry {i} must reference a component implementing IGameService.");
                if (!types.Add(component.GetType()))
                    throw new InvalidOperationException($"Service type {component.GetType().FullName} is registered more than once.");
                ordered.Add(service);
            }
            return ordered;
        }

        private void RequireStableState()
        {
            if (State == BootstrapState.Initializing || State == BootstrapState.Starting ||
                State == BootstrapState.Releasing)
                throw new InvalidOperationException($"Cannot change service lifecycle while Bootstrap is {State}.");
        }

        private void Rollback(Exception failure)
        {
            var cleanupFailures = ReleaseServices();
            State = BootstrapState.Faulted;
            if (cleanupFailures == null) return;
            cleanupFailures.Insert(0, failure);
            throw new AggregateException("Service lifecycle failed and rollback encountered additional errors.", cleanupFailures);
        }

        private List<Exception> ReleaseServices()
        {
            State = BootstrapState.Releasing;
            List<Exception> failures = null;
            for (int i = _gameServices.Count - 1; i >= 0; i--)
            {
                var service = _gameServices[i];
                try { if ((MonoBehaviour)service != null) service.Release(); }
                catch (Exception failure)
                {
                    if (failures == null) failures = new List<Exception>();
                    failures.Add(failure);
                }
                // Earlier dependencies remain available during each Release callback.
                _serviceMap.Remove(service.GetType());
                Context.Remove(service.GetType());
            }
            _gameServices.Clear();
            _serviceMap.Clear();
            Context.Dispose();
            State = failures == null ? BootstrapState.Idle : BootstrapState.Faulted;
            return failures;
        }

        private void OnDestroy()
        {
            Release();
        }
    }
}
