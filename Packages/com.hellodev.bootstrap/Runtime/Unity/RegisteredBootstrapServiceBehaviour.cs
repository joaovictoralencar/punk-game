using System.Threading;
using System.Threading.Tasks;

namespace HelloDev.Bootstrap
{
    /// <summary>
    /// A service owned by a BootstrapScope's ordered startup list. The base registers its
    /// contract after initialization succeeds and removes it when the scope shuts down.
    /// </summary>
    public abstract class RegisteredBootstrapServiceBehaviour<TContract> : BootstrapSystemBehaviour
        where TContract : class
    {
        private bool _registered;

        protected abstract TContract Service { get; }

        protected sealed override async Task OnInitializeAsync(CancellationToken cancellationToken)
        {
            await InitializeServiceAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            Context.Register<TContract>(Service);
            _registered = true;
            OnRegistered();
        }

        protected virtual Task InitializeServiceAsync(CancellationToken cancellationToken)
            => Task.CompletedTask;

        protected virtual void OnRegistered() { }
        protected virtual void OnUnregistered() { }
        protected virtual void ShutdownService() { }

        protected sealed override void OnShutdown()
        {
            try
            {
                if (_registered)
                {
                    _registered = false;
                    Context?.Unregister<TContract>(Service);
                    OnUnregistered();
                }
            }
            finally
            {
                ShutdownService();
            }
        }
    }
}
