using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using HelloDev.Loader;
using PunkGame.UI;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;

namespace PunkGame.Bootstrap
{
    /// <summary>
    /// Loads the world and gameplay UI scenes additively in dependency order, initializes their
    /// BootstrapScopes with the shared session context, and rolls back on failure/shutdown.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameplayWorldLoaderSystem : BootstrapSystemBehaviour
    {
        [SerializeField] private AssetReference _islandsScene;
        [SerializeField] private AssetReference _uiScene;
        [SerializeField] private bool _setIslandsAsActiveScene = true;

        private ISceneLoader _sceneLoader;
        private ILoadingScreenService _loadingScreen;
        private Scene _islandsSceneHandle;
        private Scene _uiSceneHandle;
        private BootstrapScope _islandsScope;
        private BootstrapScope _uiScope;

        protected override async Task OnInitializeAsync(CancellationToken cancellationToken)
        {
            ValidateReference(_islandsScene, nameof(_islandsScene));
            ValidateReference(_uiScene, nameof(_uiScene));

            _sceneLoader = Context.Get<ISceneLoader>();
            Context.TryGet(out _loadingScreen);

            try
            {
                _loadingScreen?.ReportProgress(0.35f, "Loading world...");
                (_islandsSceneHandle, _islandsScope) = await LoadAndInitializeSceneAsync(
                    _islandsScene,
                    _setIslandsAsActiveScene,
                    cancellationToken);

                _loadingScreen?.ReportProgress(0.7f, "Loading interface...");
                (_uiSceneHandle, _uiScope) = await LoadAndInitializeSceneAsync(
                    _uiScene,
                    makeActive: false,
                    cancellationToken);

                if (Context.TryGet(out IGameplayContext gameplayContext) &&
                    Context.TryGet(out IUIContext uiContext))
                {
                    uiContext.SetOutputCamera(gameplayContext.OutputCamera);
                }

                _loadingScreen?.ReportProgress(0.85f, "Preparing gameplay...");
            }
            catch
            {
                RollbackAndUnload();
                throw;
            }
        }

        protected override void OnShutdown()
        {
            RollbackAndUnload();
            _sceneLoader = null;
            _loadingScreen = null;
        }

        private async Task<(Scene scene, BootstrapScope scope)> LoadAndInitializeSceneAsync(
            AssetReference sceneReference,
            bool makeActive,
            CancellationToken cancellationToken)
        {
            HashSet<Scene> previousScenes = SceneScopeLocator.CaptureLoadedScenes();

            await _sceneLoader.LoadSceneAsync(
                sceneReference,
                LoadSceneMode.Additive,
                showLoadingScreen: false,
                unloadAll: false,
                useMinLoadingTime: false,
                token: cancellationToken);

            Scene loadedScene = SceneScopeLocator.FindNewlyLoadedScene(previousScenes);
            if (!loadedScene.IsValid() || !loadedScene.isLoaded)
            {
                throw new InvalidOperationException(
                    $"[{nameof(GameplayWorldLoaderSystem)}] Failed to locate loaded scene for '{sceneReference.RuntimeKey}'.");
            }

            if (makeActive)
            {
                SceneManager.SetActiveScene(loadedScene);
            }

            BootstrapScope scope = SceneScopeLocator.FindScopeInScene(loadedScene);
            if (scope == null)
            {
                await _sceneLoader.UnloadSceneAsync(loadedScene, showLoadingScreen: false, token: CancellationToken.None);
                throw new InvalidOperationException(
                    $"[{nameof(GameplayWorldLoaderSystem)}] Scene '{loadedScene.name}' has no BootstrapScope.");
            }

            try
            {
                await scope.InitializeAsync(Context, cancellationToken);
            }
            catch
            {
                if (scope != null && scope.gameObject != null)
                    scope.gameObject.SetActive(false);

                await _sceneLoader.UnloadSceneAsync(loadedScene, showLoadingScreen: false, token: CancellationToken.None);
                throw;
            }

            return (loadedScene, scope);
        }

        private void RollbackAndUnload()
        {
            DisableScope(ref _uiScope);
            DisableScope(ref _islandsScope);

            Scene uiToUnload = _uiSceneHandle;
            Scene islandsToUnload = _islandsSceneHandle;
            _uiSceneHandle = default;
            _islandsSceneHandle = default;

            if (_sceneLoader != null && (uiToUnload.IsValid() || islandsToUnload.IsValid()))
            {
                UnloadScenesReverseAsync(_sceneLoader, uiToUnload, islandsToUnload).Forget();
            }
        }

        private static void DisableScope(ref BootstrapScope scope)
        {
            if (scope != null && scope.gameObject != null)
                scope.gameObject.SetActive(false);

            scope = null;
        }

        private static async UniTaskVoid UnloadScenesReverseAsync(
            ISceneLoader sceneLoader,
            Scene uiScene,
            Scene islandsScene)
        {
            if (uiScene.IsValid() && uiScene.isLoaded)
                await sceneLoader.UnloadSceneAsync(uiScene, showLoadingScreen: false, token: CancellationToken.None);

            if (islandsScene.IsValid() && islandsScene.isLoaded)
                await sceneLoader.UnloadSceneAsync(islandsScene, showLoadingScreen: false, token: CancellationToken.None);
        }

        private static void ValidateReference(AssetReference reference, string fieldName)
        {
            if (reference == null || !reference.RuntimeKeyIsValid())
            {
                throw new InvalidOperationException(
                    $"[{nameof(GameplayWorldLoaderSystem)}] Assign a valid Addressable scene reference for '{fieldName}'.");
            }
        }
    }
}
