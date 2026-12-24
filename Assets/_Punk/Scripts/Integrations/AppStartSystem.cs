using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using HelloDev.Loader;
using PunkGame.GlobalServices;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;

namespace PunkGame
{
    /// <summary>
    /// Loads First Scene additively (keeping the persistent GameStart app root alive)
    /// and keeps the loading screen visible during startup.
    /// </summary>
    public sealed class AppStartSystem : BootstrapSystemBehaviour
    {
        [SerializeField] private AssetReference _firstScene;

        private ISceneLoader _sceneLoader;
        private ILoadingScreenService _loadingScreen;
        private Scene _firstSceneHandle;

        protected override async UniTask OnInitializeAsync(CancellationToken cancellationToken)
        {
            if (_firstScene == null || !_firstScene.RuntimeKeyIsValid())
            {
                throw new InvalidOperationException($"[{nameof(AppStartSystem)}] Assign a valid Addressable reference for First Scene.");
            }

            _sceneLoader = Context.Get<ISceneLoader>();
            Context.TryGet(out _loadingScreen);

            try
            {
                if (_loadingScreen != null)
                {
                    await _loadingScreen.ShowAsync(cancellationToken);
                    _loadingScreen.ReportProgress(0.1f, "Loading session...");
                }
                
                _firstSceneHandle = await _sceneLoader.LoadSceneAsync(
                    _firstScene,
                    LoadSceneMode.Additive,
                    showLoadingScreen: true,
                    unloadAll: true,
                    useMinLoadingTime: false,
                    token: cancellationToken);

                _loadingScreen?.ReportProgress(1f, "Ready");
                if (_loadingScreen != null)
                {
                    await _loadingScreen.HideAsync(cancellationToken);
                }
            }
            catch
            {
                if (_loadingScreen != null)
                {
                    await _loadingScreen.HideAsync(CancellationToken.None);
                }

                CleanupScene();
                throw;
            }
        }

        protected override void OnShutdown()
        {
            CleanupScene();
            _sceneLoader = null;
            _loadingScreen = null;
        }

        private void CleanupScene()
        {
            Scene sceneToUnload = _firstSceneHandle;
            _firstSceneHandle = default;

            if (_sceneLoader != null && sceneToUnload.IsValid() && sceneToUnload.isLoaded)
            {
                _sceneLoader.UnloadSceneAsync(sceneToUnload, showLoadingScreen: false, token: CancellationToken.None).Forget();
            }
        }
    }
}