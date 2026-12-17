using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace HelloDev.Bootstrap
{
    /// <summary>Unity-independent sequential async runner with rollback and scoped services.</summary>
    public sealed class BootstrapRunner
    {
        private readonly IReadOnlyList<IBootstrapSystem> _systems;
        private readonly List<IBootstrapSystem> _initialized = new List<IBootstrapSystem>();
        private readonly TimeSpan _systemTimeout;
        private bool _running;

        public BootstrapContext Context { get; }
        public bool IsReady { get; private set; }
        public event Action<IBootstrapSystem> SystemStarted;
        public event Action<IBootstrapSystem> SystemCompleted;
        public event Action<IBootstrapSystem> SystemShutdown;
        public event Action<IBootstrapSystem, Exception> SystemFailed;
        public event Action Ready;

        public BootstrapRunner(IReadOnlyList<IBootstrapSystem> systems, BootstrapContext context = null,
            TimeSpan? systemTimeout = null)
        {
            _systems = systems ?? throw new ArgumentNullException(nameof(systems));
            Context = context ?? new BootstrapContext();
            _systemTimeout = systemTimeout ?? TimeSpan.FromSeconds(15);
            if (_systemTimeout < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(systemTimeout));
        }

        public async Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            if (_running) throw new InvalidOperationException("Initialization is already running.");
            if (IsReady) return;
            _running = true;
            IBootstrapSystem current = null;
            try
            {
                for (int i = 0; i < _systems.Count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    IBootstrapSystem system = _systems[i];
                    if (system == null) throw new InvalidOperationException($"Bootstrap system at index {i} is null.");

                    current = system;
                    Notify(SystemStarted, system);
                    using (var systemLifetime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                    {
                        Task initialization = system.InitializeAsync(Context, systemLifetime.Token);
                        if (_systemTimeout > TimeSpan.Zero)
                        {
                            Task timeout = Task.Delay(_systemTimeout, cancellationToken);
                            Task completed = await Task.WhenAny(initialization, timeout);
                            if (completed != initialization)
                            {
                                systemLifetime.Cancel();
                                _ = Observe(initialization);
                                cancellationToken.ThrowIfCancellationRequested();
                                throw new TimeoutException($"{system.GetType().Name} exceeded {_systemTimeout}.");
                            }
                        }
                        await initialization;
                    }

                    _initialized.Add(system);
                    cancellationToken.ThrowIfCancellationRequested();
                    Notify(SystemCompleted, system);
                    current = null;
                }

                cancellationToken.ThrowIfCancellationRequested();
                IsReady = true;
                Notify(Ready);
            }
            catch (Exception exception)
            {
                if (!(exception is OperationCanceledException && cancellationToken.IsCancellationRequested))
                {
                    if (current != null) Notify(SystemFailed, current, exception);
                }
                Shutdown();
                throw;
            }
            finally
            {
                _running = false;
            }
        }

        public void Shutdown()
        {
            IsReady = false;
            for (int i = _initialized.Count - 1; i >= 0; i--)
            {
                IBootstrapSystem system = _initialized[i];
                Notify(SystemShutdown, system);
                try { system.Shutdown(); }
                catch { /* Shutdown continues so every initialized system gets cleanup. */ }
            }
            _initialized.Clear();
        }

        private static async Task Observe(Task task)
        {
            try { await task; }
            catch { /* Observe late faults after timeout cancellation. */ }
        }

        private static void Notify<T>(Action<T> handlers, T value)
        {
            if (handlers == null) return;
            foreach (Action<T> handler in handlers.GetInvocationList())
            {
                try { handler(value); }
                catch { /* Observers must not change initialization outcome. */ }
            }
        }

        private static void Notify(Action handlers)
        {
            if (handlers == null) return;
            foreach (Action handler in handlers.GetInvocationList())
            {
                try { handler(); }
                catch { /* Observers must not change initialization outcome. */ }
            }
        }

        private static void Notify<T1, T2>(Action<T1, T2> handlers, T1 first, T2 second)
        {
            if (handlers == null) return;
            foreach (Action<T1, T2> handler in handlers.GetInvocationList())
            {
                try { handler(first, second); }
                catch { /* Observers must not change initialization outcome. */ }
            }
        }
    }
}
