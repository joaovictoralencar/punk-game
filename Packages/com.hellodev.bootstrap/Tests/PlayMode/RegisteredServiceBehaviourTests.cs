using System;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HelloDev.Bootstrap.Tests
{
    public sealed class RegisteredServiceBehaviourTests
    {
        [UnityTest]
        public IEnumerator SpawnedServiceResolvesDependencyBeforeItIsRegistered()
        {
            var go = new GameObject("Dependent runtime service test");
            var service = go.AddComponent<FakeDependentRegisteredService>();
            var context = new BootstrapContext();
            var dependency = new RuntimeDependency();
            context.Register<IRuntimeDependency>(dependency);

            Task setup = service.ConfigureAsync(context);
            yield return WaitFor(setup, 2f);

            Assert.That(setup.IsCompleted, Is.True);
            Assert.That(setup.IsFaulted, Is.False);
            Assert.That(setup.IsCanceled, Is.False);
            Assert.That(service.ResolvedDependency, Is.SameAs(dependency));
            Assert.That(context.Get<IDependentTestService>(), Is.SameAs(service));

            service.enabled = false;
            Assert.That(context.TryGet<IDependentTestService>(out _), Is.False);
            Assert.That(service.ShutdownCount, Is.EqualTo(1));
            Object.Destroy(go);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SpawnedServiceWithMissingDependencyFailsWithoutRegistration()
        {
            var go = new GameObject("Missing dependency runtime service test");
            var service = go.AddComponent<FakeDependentRegisteredService>();
            var context = new BootstrapContext();

            Task setup = service.ConfigureAsync(context);
            yield return WaitFor(setup, 2f);

            Assert.That(setup.IsFaulted, Is.True);
            Assert.That(setup.Exception.InnerException, Is.TypeOf<System.InvalidOperationException>());
            StringAssert.Contains(nameof(IRuntimeDependency), setup.Exception.InnerException.Message);
            Assert.That(context.TryGet<IDependentTestService>(out _), Is.False);
            Assert.That(service.ShutdownCount, Is.EqualTo(1), "Partial service setup must be cleaned up.");
            Object.Destroy(go);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ConfiguredServiceRegistersAndUnregistersWithComponent()
        {
            var go = new GameObject("Dynamic service test");
            var service = go.AddComponent<FakeRegisteredService>();
            service.HoldInitialization = true;
            var context = new BootstrapContext();
            Task setup = service.ConfigureAsync(context);

            Assert.That(context.TryGet<IBootstrapTestService>(out _), Is.False,
                "The service must not register while setup is still blocked.");
            service.ReleaseInitialization();
            yield return WaitFor(setup, 2f);
            Assert.That(context.TryGet<IBootstrapTestService>(out var registered), Is.True);
            Assert.That(registered, Is.SameAs(service));

            service.enabled = false;
            Assert.That(context.TryGet<IBootstrapTestService>(out _), Is.False);
            Assert.That(service.ShutdownCount, Is.EqualTo(1));

            service.enabled = true;
            yield return WaitForRegistration(context, 2f);
            Assert.That(context.TryGet<IBootstrapTestService>(out registered), Is.True);
            Assert.That(registered, Is.SameAs(service));
            Object.Destroy(go);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FailedInitializationDoesNotPublishService()
        {
            var go = new GameObject("Failed service test");
            var service = go.AddComponent<FakeRegisteredService>();
            service.FailInitialization = true;
            var context = new BootstrapContext();

            Task setup = service.ConfigureAsync(context);
            yield return WaitFor(setup, 2f);

            Assert.That(setup.IsFaulted, Is.True);
            Assert.That(context.TryGet<IBootstrapTestService>(out _), Is.False);
            Assert.That(service.ShutdownCount, Is.EqualTo(1));
            Object.Destroy(go);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CancellationDuringInitializationDoesNotPublishService()
        {
            var go = new GameObject("Cancelled service test");
            var service = go.AddComponent<FakeRegisteredService>();
            service.WaitForCancellation = true;
            var context = new BootstrapContext();
            using (var cancellation = new CancellationTokenSource())
            {
                Task setup = service.ConfigureAsync(context, cancellation.Token);
                yield return null;
                cancellation.Cancel();
                yield return WaitFor(setup, 2f);

                Assert.That(setup.IsCanceled, Is.True);
                Assert.That(context.TryGet<IBootstrapTestService>(out _), Is.False);
                Assert.That(service.ShutdownCount, Is.EqualTo(1));
            }
            Object.Destroy(go);
            yield return null;
        }

        [UnityTest]
        public IEnumerator DisablingComponentDuringInitializationCancelsAndCleansUp()
        {
            var go = new GameObject("Disabled service test");
            var service = go.AddComponent<FakeRegisteredService>();
            service.WaitForCancellation = true;
            var context = new BootstrapContext();
            Task setup = service.ConfigureAsync(context);

            yield return null;
            go.SetActive(false);
            yield return WaitFor(setup, 2f);

            Assert.That(setup.IsCanceled, Is.True);
            Assert.That(context.TryGet<IBootstrapTestService>(out _), Is.False);
            Assert.That(service.ShutdownCount, Is.EqualTo(1));
            Object.Destroy(go);
            yield return null;
        }

        private static IEnumerator WaitFor(Task task, float seconds)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!task.IsCompleted && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(task.IsCompleted, Is.True, "Async setup did not complete before the test deadline.");
        }

        private static IEnumerator WaitForRegistration(BootstrapContext context, float seconds)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!context.TryGet<IBootstrapTestService>(out _) && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(context.TryGet<IBootstrapTestService>(out _), Is.True,
                "The re-enabled service did not register before the test deadline.");
        }
    }
}
