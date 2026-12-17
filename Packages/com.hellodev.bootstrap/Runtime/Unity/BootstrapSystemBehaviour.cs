using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace HelloDev.Bootstrap
{
    /// <summary>
    /// Optional template for Unity systems: the scope owns when initialization and
    /// shutdown run; subclasses implement only their system-specific work.
    /// </summary>
    public abstract class BootstrapSystemBehaviour : MonoBehaviour, IBootstrapSystem
    {
        protected BootstrapContext Context { get; private set; }

        public async Task InitializeAsync(BootstrapContext context, CancellationToken cancellationToken)
        {
            Context = context;
            try
            {
                await OnInitializeAsync(cancellationToken);
            }
            catch
            {
                try { OnShutdown(); }
                finally { Context = null; }
                throw;
            }
        }

        public void Shutdown()
        {
            try { OnShutdown(); }
            finally { Context = null; }
        }

        protected abstract Task OnInitializeAsync(CancellationToken cancellationToken);
        protected virtual void OnShutdown() { }
    }
}
