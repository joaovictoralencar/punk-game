using System;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using HelloDev.Logging;
using UnityEngine;
using UnityEngine.SceneManagement;
using Logger = HelloDev.Logging.Logger;

namespace HelloDev.Bootstrap.Samples.PlayerInventory
{
    /// <summary>Requires the ready player, then loads the UI with this session's context.</summary>
    public sealed class SampleAdditiveUiSystem : BootstrapSystemBehaviour
    {
        [SerializeField] private string _uiSceneName = "Inventory_UI";

        private Scene _uiScene;
        private BootstrapScope _uiScope;

        protected override async UniTask OnInitializeAsync(CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(_uiSceneName))
                throw new InvalidOperationException("Assign the additive UI scene name.");
            if (!Application.CanStreamedLevelBeLoaded(_uiSceneName))
                throw new InvalidOperationException(
                    $"Add the '{_uiSceneName}' sample scene to the project's Build Settings or Build Profile.");

            // The inventory UI consumes this player. Resolve it before loading a scene so a
            // missing or incorrectly ordered dependency fails before creating UI objects.
            IExamplePlayer player = Context.Get<IExamplePlayer>();
            Logger.LogVerbose("Bootstrap.UI", $"Loading '{_uiSceneName}' for player {player.Id}.", this);

            AsyncOperation load = SceneManager.LoadSceneAsync(_uiSceneName, LoadSceneMode.Additive);
            if (load == null)
                throw new InvalidOperationException($"Unity could not start loading scene '{_uiSceneName}'.");

            await WaitForCompletionAsync(load);
            _uiScene = SceneManager.GetSceneByName(_uiSceneName);
            if (!_uiScene.IsValid() || !_uiScene.isLoaded)
                throw new InvalidOperationException($"Scene '{_uiSceneName}' did not load.");

            cancellationToken.ThrowIfCancellationRequested();
            _uiScope = FindScope(_uiScene);
            if (_uiScope == null)
                throw new InvalidOperationException($"Scene '{_uiSceneName}' must contain one BootstrapScope entry point.");

            Logger.LogVerbose("Bootstrap.UI",
                $"{nameof(SampleAdditiveUiSystem)} waiting for {_uiScope.name} initialization.", this);
            await _uiScope.InitializeAsync(Context, cancellationToken);
            Logger.LogVerbose("Bootstrap.UI",
                $"{nameof(SampleAdditiveUiSystem)} resumed | result={_uiScope.name} initialization complete.", this);
        }

        protected override void OnShutdown()
        {
            // Stop listeners synchronously while the session's player is still registered.
            if (_uiScope != null)
            {
                _uiScope.enabled = false;
                _uiScope = null;
            }

            if (_uiScene.IsValid() && _uiScene.isLoaded)
                SceneManager.UnloadSceneAsync(_uiScene);

            _uiScene = default;
        }

        private static BootstrapScope FindScope(Scene scene)
        {
            BootstrapScope result = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                BootstrapScope candidate = root.GetComponentInChildren<BootstrapScope>(true);
                if (candidate == null) continue;
                if (result != null)
                    throw new InvalidOperationException($"Scene '{scene.name}' has more than one BootstrapScope entry point.");
                result = candidate;
            }
            return result;
        }

        private static Task WaitForCompletionAsync(AsyncOperation operation)
        {
            var completion = new TaskCompletionSource<bool>();
            operation.completed += _ => completion.TrySetResult(true);
            if (operation.isDone) completion.TrySetResult(true);
            return completion.Task;
        }
    }
}
