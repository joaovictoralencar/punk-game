using NUnit.Framework;

namespace HelloDev.Bootstrap.Tests
{
    public sealed class BootstrapContextTests
    {
        private interface IClock { }
        private sealed class Clock : IClock { }

        [Test]
        public void RegisterAndGet_UsesContractType()
        {
            var context = new BootstrapContext();
            IClock clock = new Clock();

            context.Register<IClock>(clock);

            Assert.That(context.Get<IClock>(), Is.SameAs(clock));
        }

        [Test]
        public void Register_DifferentInstanceForSameContract_Throws()
        {
            var context = new BootstrapContext();
            context.Register<IClock>(new Clock());

            Assert.Throws<System.InvalidOperationException>(() => context.Register<IClock>(new Clock()));
        }

        [Test]
        public void Unregister_OnlyRemovesMatchingInstance()
        {
            var context = new BootstrapContext();
            IClock registered = new Clock();
            context.Register<IClock>(registered);

            Assert.That(context.Unregister<IClock>(new Clock()), Is.False);
            Assert.That(context.Unregister<IClock>(registered), Is.True);
            Assert.That(context.TryGet<IClock>(out _), Is.False);
        }
    }
}
