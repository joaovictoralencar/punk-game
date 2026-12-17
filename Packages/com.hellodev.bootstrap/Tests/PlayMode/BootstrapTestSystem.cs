using System;
using System.Threading;
using System.Threading.Tasks;
using HelloDev.Bootstrap;

namespace HelloDev.Bootstrap.Tests
{
    public interface IBootstrapTestService { }

    public sealed class BootstrapTestSystem : RegisteredBootstrapServiceBehaviour<IBootstrapTestService>
    {
        public bool ShutdownCalled => ShutdownCount > 0;
        public int InitializationCount { get; private set; }
        public int ShutdownCount { get; private set; }
        public BootstrapContext LastContext { get; private set; }
        public IBootstrapTestService LastService { get; private set; }

        protected override IBootstrapTestService Service => LastService;

        protected override Task InitializeServiceAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            InitializationCount++;
            LastContext = Context;
            LastService = new TestService();
            return Task.CompletedTask;
        }

        protected override void ShutdownService()
        {
            ShutdownCount++;
        }

        private sealed class TestService : IBootstrapTestService { }
    }

    public sealed class BootstrapContextConsumerSystem : BootstrapSystemBehaviour
    {
        public IBootstrapTestService ObservedService { get; private set; }
        public int ShutdownCount { get; private set; }

        protected override Task OnInitializeAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ObservedService = Context.Get<IBootstrapTestService>();
            return Task.CompletedTask;
        }

        protected override void OnShutdown()
        {
            ShutdownCount++;
        }
    }

    public sealed class CancellationAwareBootstrapTestSystem : BootstrapSystemBehaviour
    {
        public int ShutdownCount { get; private set; }

        protected override Task OnInitializeAsync(CancellationToken cancellationToken)
            => Task.Delay(Timeout.Infinite, cancellationToken);

        protected override void OnShutdown()
        {
            ShutdownCount++;
        }
    }
}
