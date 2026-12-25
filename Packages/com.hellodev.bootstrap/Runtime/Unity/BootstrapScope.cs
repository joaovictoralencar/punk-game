using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Sirenix.OdinInspector;
using UnityEngine;
using Logger = HelloDev.Logging.Logger;

namespace HelloDev.Bootstrap
{
    /// <summary>
    /// Unity adapter for an explicitly ordered BootstrapRunner. A scope can create its own
    /// context or initialize against a context supplied by a session owner.
    /// </summary>
    public sealed class BootstrapScope : MonoBehaviour
    {
        private const string LogSystemId = "Bootstrap";

        [SerializeField] private bool _startAutomatically = true;

        [SerializeField] private List<BootstrapSystemBehaviour> _systems = new();
        [SerializeField, Min(0f)] private float _systemTimeoutSeconds = 15f;

        private CancellationTokenSource _enabledLifetime;
        private CancellationTokenSource _initializationLifetime;
        private BootstrapRunner _runner;
        [SerializeField, ReadOnly] private string[] _systemNames = Array.Empty<string>();

        public BootstrapContext Context => _runner?.Context;
        public bool IsReady => _runner != null && _runner.IsReady;

        /// <summary>Cancelled when this scope is disabled or its scene unloads.</summary>
        public CancellationToken LifetimeToken => _enabledLifetime?.Token ?? CancellationToken.None;

        public event Action<IBootstrapSystem> SystemStarted;
        public event Action<IBootstrapSystem> SystemCompleted;
        public event Action<IBootstrapSystem> SystemShutdown;
        public event Action<IBootstrapSystem, Exception> SystemFailed;
        public event Action Ready;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetGlobalContext() => BootstrapContext.ResetGlobal();

        private void OnEnable()
        {
            _enabledLifetime = new CancellationTokenSource();
            LogLifecycle(_startAutomatically ? "Enabled; starting automatically." : "Enabled; waiting for an explicit context.");
            if (_startAutomatically)
                StartAutomaticallyAsync().Forget();
        }

        public UniTask InitializeAsync(BootstrapContext context, CancellationToken cancellationToken = default)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (!isActiveAndEnabled || _enabledLifetime == null)
                throw new InvalidOperationException("Enable the scope before initializing it.");
            if (_runner != null)
                throw new InvalidOperationException("This scope has already started or is starting.");

            var systems = new List<IBootstrapSystem>();
            foreach (BootstrapSystemBehaviour component in _systems ?? new List<BootstrapSystemBehaviour>())
            {
                if (!(component is IBootstrapSystem system))
                    throw new InvalidOperationException(
                        $"{component?.GetType().Name ?? "Missing component"} does not implement {nameof(IBootstrapSystem)}.");
                systems.Add(system);
            }

            _systemNames = systems.ConvertAll(system => system.GetType().Name).ToArray();

            var runner = new BootstrapRunner(systems, context, TimeSpan.FromSeconds(_systemTimeoutSeconds));
            var lifetime = CancellationTokenSource.CreateLinkedTokenSource(_enabledLifetime.Token, cancellationToken);
            _initializationLifetime = lifetime;
            _runner = runner;
            Subscribe(runner);
            return InitializeRunnerAsync(runner, lifetime);
        }

        private async UniTaskVoid StartAutomaticallyAsync()
        {
            try
            {
                await InitializeAsync(BootstrapContext.Global, LifetimeToken);
            }
            catch (OperationCanceledException) when (_enabledLifetime == null || _enabledLifetime.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        private async UniTask InitializeRunnerAsync(BootstrapRunner runner, CancellationTokenSource lifetime)
        {
            try
            {
                await runner.InitializeAsync(lifetime.Token);
            }
            catch
            {
                if (ReferenceEquals(_runner, runner))
                    ReleaseRunner(runner);
                throw;
            }
            finally
            {
                if (ReferenceEquals(_initializationLifetime, lifetime))
                    _initializationLifetime = null;
                lifetime.Dispose();
            }
        }

        private void OnDisable()
        {
            LogLifecycle("Disabled; canceling work and shutting down.");
            _enabledLifetime?.Cancel();
            _initializationLifetime?.Cancel();
            _enabledLifetime?.Dispose();
            _enabledLifetime = null;

            if (_runner != null)
                ReleaseRunner(_runner);
        }

        private void Subscribe(BootstrapRunner runner)
        {
            runner.SystemStarted += ForwardStarted;
            runner.SystemCompleted += ForwardCompleted;
            runner.SystemShutdown += ForwardShutdown;
            runner.SystemFailed += ForwardFailed;
            runner.Ready += ForwardReady;
        }

        private void ReleaseRunner(BootstrapRunner runner)
        {
            runner.Shutdown();
            runner.SystemStarted -= ForwardStarted;
            runner.SystemCompleted -= ForwardCompleted;
            runner.SystemShutdown -= ForwardShutdown;
            runner.SystemFailed -= ForwardFailed;
            runner.Ready -= ForwardReady;
            if (ReferenceEquals(_runner, runner)) _runner = null;
        }

        private void ForwardStarted(IBootstrapSystem system)
        {
            LogLifecycle($"Starting {system.GetType().Name}.");
            SystemStarted?.Invoke(system);
        }

        private void ForwardCompleted(IBootstrapSystem system)
        {
            LogLifecycle($"Completed: {system.GetType().Name}.");
            SystemCompleted?.Invoke(system);
        }

        private void ForwardShutdown(IBootstrapSystem system)
        {
            LogLifecycle($"Shutting down {system.GetType().Name}.");
            SystemShutdown?.Invoke(system);
        }

        private void ForwardFailed(IBootstrapSystem system, Exception error)
        {
            LogLifecycle($"Failed: {system.GetType().Name}: {error.Message}");
            SystemFailed?.Invoke(system, error);
        }

        private void ForwardReady()
        {
            LogLifecycle($"Initialization complete | systems={string.Join(", ", _systemNames)}.");
            Ready?.Invoke();
        }

        private void LogLifecycle(string message)
        {
            if (!Logger.IsSystemRegistered(LogSystemId))
                Logger.RegisterSystem(LogSystemId, "#4ECDC4", "Bootstrap");

            Logger.LogVerbose(LogSystemId, $"[{name}] {message}", this);
        }
    }
}