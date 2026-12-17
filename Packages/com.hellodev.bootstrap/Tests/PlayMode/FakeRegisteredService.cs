using System;
using System.Threading;
using System.Threading.Tasks;
using HelloDev.Bootstrap;

namespace HelloDev.Bootstrap.Tests
{
    public interface IRuntimeDependency { }
    public interface IDependentTestService { }

    public sealed class RuntimeDependency : IRuntimeDependency { }

    public sealed class FakeDependentRegisteredService : RegisteredServiceBehaviour<IDependentTestService>, IDependentTestService
    {
        public IRuntimeDependency ResolvedDependency { get; private set; }
        public int ShutdownCount { get; private set; }

        protected override IDependentTestService Service => this;

        protected override Task InitializeServiceAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ResolvedDependency = Context.Get<IRuntimeDependency>();
            return Task.CompletedTask;
        }

        protected override void ShutdownService()
        {
            ResolvedDependency = null;
            ShutdownCount++;
        }
    }

    public sealed class FakeRegisteredService : RegisteredServiceBehaviour<IBootstrapTestService>, IBootstrapTestService
    {
        public bool FailInitialization { get; set; }
        public bool WaitForCancellation { get; set; }
        public bool HoldInitialization { get; set; }
        public int ShutdownCount { get; private set; }
        private readonly TaskCompletionSource<bool> _initializationGate = new TaskCompletionSource<bool>();

        protected override IBootstrapTestService Service => this;

        protected override async Task InitializeServiceAsync(CancellationToken cancellationToken)
        {
            if (HoldInitialization)
            {
                using (cancellationToken.Register(() => _initializationGate.TrySetCanceled()))
                    await _initializationGate.Task;
            }
            if (WaitForCancellation)
                await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (FailInitialization) throw new InvalidOperationException("Expected initialization failure.");
        }

        public void ReleaseInitialization() => _initializationGate.TrySetResult(true);

        protected override void ShutdownService() => ShutdownCount++;
    }
}
