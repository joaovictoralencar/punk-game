using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace HelloDev.Bootstrap
{
    /// <summary>
    /// Base for a scoped Unity service that may appear after bootstrap, such as a
    /// scene actor. The owner injects the context; this class owns initialization
    /// and contract registration for the component's enabled lifetime.
    /// </summary>
    public abstract class RegisteredServiceBehaviour<TContract> : MonoBehaviour
        where TContract : class
    {
        private BootstrapContext _context;
        private CancellationTokenSource _activation;
        private bool _starting;
        private bool _registered;

        protected abstract TContract Service { get; }
        protected BootstrapContext Context => _context;

        public async Task ConfigureAsync(BootstrapContext context, CancellationToken cancellationToken = default)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (!isActiveAndEnabled)
                throw new InvalidOperationException("Enable the component before configuring its service context.");
            if (_registered) return;
            if (_starting) throw new InvalidOperationException("Service initialization is already running.");
            _context = context;
            await InitializeAndRegisterAsync(cancellationToken);
        }

        protected virtual Task InitializeServiceAsync(CancellationToken cancellationToken)
            => Task.CompletedTask;

        protected virtual void OnRegistered() { }
        protected virtual void OnUnregistered() { }

        private async void OnEnable()
        {
            if (_context != null && !_registered && !_starting)
            {
                try { await InitializeAndRegisterAsync(CancellationToken.None); }
                catch (OperationCanceledException) { }
                catch (Exception exception) { Debug.LogException(exception, this); }
            }
        }

        private async Task InitializeAndRegisterAsync(CancellationToken outerToken)
        {
            if (_registered || _starting) return;
            _starting = true;
            var activation = CancellationTokenSource.CreateLinkedTokenSource(outerToken);
            _activation = activation;

            try
            {
                await InitializeServiceAsync(activation.Token);
                activation.Token.ThrowIfCancellationRequested();
                if (!isActiveAndEnabled || !ReferenceEquals(_activation, activation)) return;

                _context.Register<TContract>(Service);
                _registered = true;
                OnRegistered();
            }
            catch
            {
                if (_registered)
                {
                    _context.Unregister<TContract>(Service);
                    _registered = false;
                }
                try { ShutdownService(); }
                catch (Exception exception) { Debug.LogException(exception, this); }
                throw;
            }
            finally
            {
                _starting = false;
                if (ReferenceEquals(_activation, activation))
                {
                    _activation = null;
                    activation.Dispose();
                }
            }
        }

        protected virtual void ShutdownService() { }

        private void OnDisable()
        {
            _activation?.Cancel();
            _activation?.Dispose();
            _activation = null;

            if (!_registered) return;
            _registered = false;
            _context.Unregister<TContract>(Service);
            try { OnUnregistered(); }
            catch (Exception exception) { Debug.LogException(exception, this); }
            try { ShutdownService(); }
            catch (Exception exception) { Debug.LogException(exception, this); }
        }
    }
}
