using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HelloDev.Bootstrap
{
    public abstract class BootstrapSystemBehaviour : MonoBehaviour, IBootstrapSystem
    {
        protected BootstrapContext Context { get; private set; }

        public async UniTask InitializeAsync(BootstrapContext context, CancellationToken cancellationToken)
        {
            Context = context;
            try
            {
                await OnInitializeAsync(cancellationToken);
            }
            catch
            {
                try
                {
                    Context?.ClearWaiters();
                    OnShutdown();
                }
                finally { Context = null; }
                throw;
            }
        }

        public void Shutdown()
        {
            try
            {
                Context?.ClearWaiters();
                OnShutdown();
            }
            finally { Context = null; }
        }

        protected abstract UniTask OnInitializeAsync(CancellationToken cancellationToken);
        protected virtual void OnShutdown() { }
    }
}
