using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HelloDev.Bootstrap.Tests
{
    public sealed class BootstrapScopeTests
    {
        [UnityTest]
        public IEnumerator AdditiveScopeUsesSessionContextAndOnlyShutsDownItsSystems()
        {
            Scene sessionScene = SceneManager.CreateScene($"BootstrapSession_{Time.frameCount}");
            var sessionRoot = new GameObject("Session scope root");
            sessionRoot.SetActive(false);
            SceneManager.MoveGameObjectToScene(sessionRoot, sessionScene);
            var sessionSystem = sessionRoot.AddComponent<BootstrapTestSystem>();
            var sessionScope = sessionRoot.AddComponent<BootstrapScope>();
            SetSystems(sessionScope, sessionSystem);
            sessionRoot.SetActive(true);
            yield return WaitForReady(sessionScope, 2f);

            BootstrapContext sessionContext = sessionScope.Context;
            IBootstrapTestService sessionService = sessionContext.Get<IBootstrapTestService>();

            Scene uiScene = SceneManager.CreateScene($"BootstrapUi_{Time.frameCount}");
            var uiRoot = new GameObject("Additive UI scope root");
            uiRoot.SetActive(false);
            SceneManager.MoveGameObjectToScene(uiRoot, uiScene);
            var uiSystem = uiRoot.AddComponent<BootstrapContextConsumerSystem>();
            var uiScope = uiRoot.AddComponent<BootstrapScope>();
            SetSystems(uiScope, uiSystem);
            SetAutomaticStart(uiScope, false);
            uiRoot.SetActive(true);

            Task initializeUi = uiScope.InitializeAsync(sessionContext, sessionScope.LifetimeToken);
            yield return WaitForReady(uiScope, 2f);
            yield return WaitForTask(initializeUi, 2f);

            Assert.That(uiScope.Context, Is.SameAs(sessionContext));
            Assert.That(uiSystem.ObservedService, Is.SameAs(sessionService));
            Assert.That(uiScope.Context.Get<IBootstrapTestService>(), Is.SameAs(sessionService));
            Assert.That(initializeUi.IsCompleted, Is.True);

            CancellationToken uiLifetime = uiScope.LifetimeToken;
            AsyncOperation unloadUi = SceneManager.UnloadSceneAsync(uiScene);
            Assert.That(unloadUi, Is.Not.Null);
            yield return unloadUi;
            Assert.That(uiLifetime.IsCancellationRequested, Is.True);
            Assert.That(uiSystem.ShutdownCount, Is.EqualTo(1));
            Assert.That(uiScope.IsReady, Is.False);
            Assert.That(sessionScope.IsReady, Is.True);
            Assert.That(sessionContext.Get<IBootstrapTestService>(), Is.SameAs(sessionService),
                "Unloading the additive scene must not clear session services.");

            AsyncOperation unloadSession = SceneManager.UnloadSceneAsync(sessionScene);
            Assert.That(unloadSession, Is.Not.Null);
            yield return unloadSession;
        }

        [UnityTest]
        public IEnumerator UnloadingAdditiveScopeCancelsItsInitializationWithoutShuttingSessionDown()
        {
            Scene sessionScene = SceneManager.CreateScene($"BootstrapSessionCancel_{Time.frameCount}");
            var sessionRoot = new GameObject("Session cancellation root");
            sessionRoot.SetActive(false);
            SceneManager.MoveGameObjectToScene(sessionRoot, sessionScene);
            var sessionSystem = sessionRoot.AddComponent<BootstrapTestSystem>();
            var sessionScope = sessionRoot.AddComponent<BootstrapScope>();
            SetSystems(sessionScope, sessionSystem);
            sessionRoot.SetActive(true);
            yield return WaitForReady(sessionScope, 2f);
            BootstrapContext sessionContext = sessionScope.Context;
            IBootstrapTestService sessionService = sessionContext.Get<IBootstrapTestService>();

            Scene uiScene = SceneManager.CreateScene($"BootstrapUiCancel_{Time.frameCount}");
            var uiRoot = new GameObject("Additive UI cancellation root");
            uiRoot.SetActive(false);
            SceneManager.MoveGameObjectToScene(uiRoot, uiScene);
            var uiSystem = uiRoot.AddComponent<CancellationAwareBootstrapTestSystem>();
            var uiScope = uiRoot.AddComponent<BootstrapScope>();
            SetSystems(uiScope, uiSystem);
            SetAutomaticStart(uiScope, false);
            uiRoot.SetActive(true);

            Task initializeUi = uiScope.InitializeAsync(sessionContext, sessionScope.LifetimeToken);
            yield return null;
            CancellationToken uiLifetime = uiScope.LifetimeToken;
            AsyncOperation unloadUi = SceneManager.UnloadSceneAsync(uiScene);
            Assert.That(unloadUi, Is.Not.Null);
            yield return unloadUi;
            yield return WaitForTask(initializeUi, 2f);

            Assert.That(initializeUi.IsCanceled, Is.True);
            Assert.That(uiLifetime.IsCancellationRequested, Is.True);
            Assert.That(uiSystem.ShutdownCount, Is.EqualTo(1));
            Assert.That(sessionScope.IsReady, Is.True);
            Assert.That(sessionContext.Get<IBootstrapTestService>(), Is.SameAs(sessionService));

            AsyncOperation unloadSession = SceneManager.UnloadSceneAsync(sessionScene);
            Assert.That(unloadSession, Is.Not.Null);
            yield return unloadSession;
        }

        [UnityTest]
        public IEnumerator ScopeInjectsContextAndShutsSystemsDown()
        {
            var root = new GameObject("Bootstrap test root");
            root.SetActive(false);
            var system = root.AddComponent<BootstrapTestSystem>();
            var scope = root.AddComponent<BootstrapScope>();
            SetSystems(scope, system);

            root.SetActive(true);
            float deadline = Time.realtimeSinceStartup + 10f;
            while (!scope.IsReady && Time.realtimeSinceStartup < deadline)
                yield return null;

            Assert.That(scope.IsReady, Is.True, "BootstrapScope did not finish before the test deadline.");

            Assert.That(scope.Context.TryGet<IBootstrapTestService>(out _), Is.True);
            root.SetActive(false);
            Assert.That(system.ShutdownCalled, Is.True);
            Assert.That(scope.IsReady, Is.False);
            Object.Destroy(root);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ReenabledScopeCreatesFreshContextAndReinitializesSystems()
        {
            var root = new GameObject("Bootstrap re-enable test root");
            root.SetActive(false);
            var system = root.AddComponent<BootstrapTestSystem>();
            var scope = root.AddComponent<BootstrapScope>();
            SetSystems(scope, system);

            root.SetActive(true);
            yield return WaitForReady(scope, 2f);
            BootstrapContext firstContext = scope.Context;
            IBootstrapTestService firstService = system.LastService;
            Assert.That(firstContext.TryGet<IBootstrapTestService>(out var registered), Is.True);
            Assert.That(registered, Is.SameAs(firstService));

            root.SetActive(false);
            Assert.That(scope.IsReady, Is.False);
            Assert.That(firstContext.TryGet<IBootstrapTestService>(out _), Is.False);

            root.SetActive(true);
            yield return WaitForReady(scope, 2f);
            Assert.That(scope.Context, Is.Not.SameAs(firstContext));
            Assert.That(system.InitializationCount, Is.EqualTo(2));
            Assert.That(system.ShutdownCount, Is.EqualTo(1));
            Assert.That(scope.Context.TryGet<IBootstrapTestService>(out registered), Is.True);
            Assert.That(registered, Is.SameAs(system.LastService));
            Assert.That(system.LastService, Is.Not.SameAs(firstService));

            root.SetActive(false);
            Object.Destroy(root);
            yield return null;
        }

        private static IEnumerator WaitForReady(BootstrapScope scope, float seconds)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!scope.IsReady && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(scope.IsReady, Is.True, "BootstrapScope did not finish before the test deadline.");
        }

        private static IEnumerator WaitForTask(Task task, float seconds)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!task.IsCompleted && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(task.IsCompleted, Is.True, "Bootstrap initialization did not stop before the deadline.");
        }

        private static void SetSystems(BootstrapScope scope, params MonoBehaviour[] systems)
        {
            typeof(BootstrapScope).GetField("_systems", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(scope, new System.Collections.Generic.List<MonoBehaviour>(systems));
        }

        private static void SetAutomaticStart(BootstrapScope scope, bool enabled)
        {
            typeof(BootstrapScope).GetField("_startAutomatically", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(scope, enabled);
        }
    }
}
