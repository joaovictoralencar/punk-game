using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;

namespace HelloDev.Bootstrap.Tests
{
    public sealed class BootstrapRunnerTests
    {
        [Test]
        public async UniTask InitializesInListOrder_AndShutsDownInReverseOrder()
        {
            var order = new List<string>();
            var runner = new BootstrapRunner(new IBootstrapSystem[]
            {
                new FakeSystem("one", order),
                new FakeSystem("two", order)
            });

            await runner.InitializeAsync();
            Assert.That(runner.IsReady, Is.True);
            runner.Shutdown();

            CollectionAssert.AreEqual(new[] { "init-one", "init-two", "stop-two", "stop-one" }, order);
            Assert.That(runner.IsReady, Is.False);
        }

        [Test]
        public async Task InitializationFailure_RollsBackEarlierSystems()
        {
            var order = new List<string>();
            var runner = new BootstrapRunner(new IBootstrapSystem[]
            {
                new FakeSystem("ready", order),
                new FakeSystem("broken", order, fail: true),
                new FakeSystem("never", order)
            });

            InvalidOperationException error = null;
            try { await runner.InitializeAsync(); }
            catch (InvalidOperationException exception) { error = exception; }
            Assert.That(error, Is.Not.Null);
            CollectionAssert.AreEqual(new[] { "init-ready", "init-broken", "stop-ready" }, order);
        }

        [Test]
        public async UniTask Timeout_CancelsSystemAndRollsBack()
        {
            var order = new List<string>();
            var slow = new FakeSystem("slow", order, waitForCancellation: true);
            var runner = new BootstrapRunner(new IBootstrapSystem[]
            {
                slow
            }, systemTimeout: TimeSpan.FromMilliseconds(30));

            TimeoutException error = null;
            try { await runner.InitializeAsync(); }
            catch (TimeoutException exception) { error = exception; }
            Assert.That(error, Is.Not.Null);
            Task completed = await Task.WhenAny(slow.CancellationObserved.Task, Task.Delay(1000));
            Assert.That(completed, Is.SameAs(slow.CancellationObserved.Task));
            CollectionAssert.AreEqual(new[] { "init-slow", "cancel-slow" }, order);
        }

        private sealed class FakeSystem : IBootstrapSystem
        {
            private readonly string _name;
            private readonly List<string> _order;
            private readonly bool _fail;
            private readonly bool _waitForCancellation;
            public TaskCompletionSource<bool> CancellationObserved { get; } = new TaskCompletionSource<bool>();

            public FakeSystem(string name, List<string> order, bool fail = false, bool waitForCancellation = false)
            {
                _name = name;
                _order = order;
                _fail = fail;
                _waitForCancellation = waitForCancellation;
            }

            public async UniTask InitializeAsync(BootstrapContext context, CancellationToken cancellationToken)
            {
                _order.Add("init-" + _name);
                if (_waitForCancellation)
                {
                    // Bound the fake operation too: a broken timeout must fail the test,
                    // never leave the Editor Test Runner waiting forever.
                    try { await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken); }
                    catch (OperationCanceledException)
                    {
                        _order.Add("cancel-" + _name);
                        CancellationObserved.TrySetResult(true);
                        throw;
                    }
                }
                if (_fail) throw new InvalidOperationException("expected failure");
            }

            public void Shutdown() => _order.Add("stop-" + _name);
        }
    }
}
