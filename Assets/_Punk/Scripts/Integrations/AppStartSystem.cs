using System;
using System.Threading;
using System.Threading.Tasks;
using HelloDev.Bootstrap;
using HelloDev.Loader;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;
using Cysharp.Threading.Tasks;

namespace PunkGame
{
    /// <summary>Loads Essential and initializes its scope with the app's shared context.</summary>
    public sealed class AppStartSystem : BootstrapSystemBehaviour
    {
        [SerializeField] private AssetReference sceneToLoad;
        [SerializeField] private string _essentialSceneName = "Scene_Essential";

        private ISceneLoader _sceneLoader;
        private Scene _previousActiveScene;
        private Scene _essentialScene;
        private BootstrapScope _essentialScope;

        protected override async Task OnInitializeAsync(CancellationToken cancellationToken)
        {
            if (sceneToLoad == null || !sceneToLoad.RuntimeKeyIsValid())
                throw new InvalidOperationException("Assign a valid Addressable Essential scene reference.");
            if (string.IsNullOrWhiteSpace(_essentialSceneName))
                throw new InvalidOperationException("Assign the Essential scene name.");

            _sceneLoader = Context.Get<ISceneLoader>();
            _previousActiveScene = SceneManager.GetActiveScene();
            Scene alreadyLoaded = SceneManager.GetSceneByName(_essentialSceneName);
            if (alreadyLoaded.IsValid() && alreadyLoaded.isLoaded)
                throw new InvalidOperationException(
                    $"Scene '{_essentialSceneName}' is already loaded; refusing to load a duplicate.");

            try
            {
                await _sceneLoader.LoadSceneAsync(
                    sceneToLoad,
                    LoadSceneMode.Additive,
                    showLoadingScreen: false,
                    unloadAll: false,
                    useMinLoadingTime: false,
                    token: cancellationToken);

                cancellationToken.ThrowIfCancellationRequested();
                _essentialScene = SceneManager.GetSceneByName(_essentialSceneName);
                if (!_essentialScene.IsValid() || !_essentialScene.isLoaded)
                    throw new InvalidOperationException(
                        $"Essential scene '{_essentialSceneName}' did not load.");
                if (!SceneManager.SetActiveScene(_essentialScene))
                    throw new InvalidOperationException(
                        $"Essential scene '{_essentialSceneName}' could not be made active.");

                _essentialScope = FindScope(_essentialScene);
                if (_essentialScope == null)
                    throw new InvalidOperationException(
                        $"Essential scene '{_essentialSceneName}' must contain one BootstrapScope entry point.");
                if (_essentialScope.IsReady)
                    throw new InvalidOperationException(
                        $"BootstrapScope in '{_essentialSceneName}' started automatically. Disable Start Automatically so it can use the shared app context.");

                await _essentialScope.InitializeAsync(Context, cancellationToken);
            }
            catch
            {
                if (_essentialScope != null)
                    _essentialScope.enabled = false;
                _essentialScope = null;

                if (_essentialScene.IsValid() && _essentialScene.isLoaded)
                {
                    RestorePreviousActiveScene();
                    try
                    {
                        await _sceneLoader.UnloadSceneAsync(_essentialScene, showLoadingScreen: false, token: CancellationToken.None);
                    }
                    catch (Exception cleanupException)
                    {
                        Debug.LogException(cleanupException, this);
                    }
                }

                _essentialScene = default;
                throw;
            }
        }

        protected override void OnShutdown()
        {
            if (_essentialScope != null)
            {
                _essentialScope.enabled = false;
                _essentialScope = null;
            }

            if (_essentialScene.IsValid() && _essentialScene.isLoaded && _sceneLoader != null)
            {
                RestorePreviousActiveScene();
                _sceneLoader.UnloadSceneAsync(_essentialScene, showLoadingScreen: false).Forget();
            }

            _previousActiveScene = default;
            _essentialScene = default;
            _sceneLoader = null;
        }

        private void RestorePreviousActiveScene()
        {
            if (_previousActiveScene.IsValid() && _previousActiveScene.isLoaded)
                SceneManager.SetActiveScene(_previousActiveScene);
        }

        private static BootstrapScope FindScope(Scene scene)
        {
            BootstrapScope result = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                BootstrapScope candidate = root.GetComponentInChildren<BootstrapScope>(true);
                if (candidate == null) continue;
                if (result != null)
                    throw new InvalidOperationException(
                        $"Scene '{scene.name}' has more than one BootstrapScope entry point.");
                result = candidate;
            }

            return result;
        }
    }
}
