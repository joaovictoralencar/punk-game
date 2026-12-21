using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using HelloDev.Loader;
using PunkGame.Bootstrap;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;

namespace PunkGame
{
    /// <summary>
    /// Loads Scene_Essential additively (keeping the persistent GameStart app root alive),
    /// initializes Essential's BootstrapScope with the shared context, and keeps the loading
    /// screen visible until Essential (and its child world, UI, and spawn systems) completes.
    /// </summary>
    public sealed class AppStartSystem : BootstrapSystemBehaviour
    {
        [SerializeField] private AssetReference _essentialScene;

        private ISceneLoader _sceneLoader;
        private ILoadingScreenService _loadingScreen;
        private Scene _essentialSceneHandle;
        private BootstrapScope _essentialScope;

        protected override async Task OnInitializeAsync(CancellationToken cancellationToken)
        {
            if (_essentialScene == null || !_essentialScene.RuntimeKeyIsValid())
            {
                throw new InvalidOperationException(
                    $"[{nameof(AppStartSystem)}] Assign a valid Addressable reference for Scene_Essential.");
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

                HashSet<Scene> previousScenes = SceneScopeLocator.CaptureLoadedScenes();

                await _sceneLoader.LoadSceneAsync(
                    _essentialScene,
                    LoadSceneMode.Additive,
                    showLoadingScreen: false,
                    unloadAll: false,
                    useMinLoadingTime: false,
                    token: cancellationToken);

                _essentialSceneHandle = SceneScopeLocator.FindNewlyLoadedScene(previousScenes);
                if (!_essentialSceneHandle.IsValid() || !_essentialSceneHandle.isLoaded)
                {
                    throw new InvalidOperationException(
                        $"[{nameof(AppStartSystem)}] Failed to locate loaded Scene_Essential.");
                }

                _essentialScope = SceneScopeLocator.FindScopeInScene(_essentialSceneHandle);
                if (_essentialScope == null)
                {
                    throw new InvalidOperationException(
                        $"[{nameof(AppStartSystem)}] Scene_Essential has no BootstrapScope.");
                }

                _loadingScreen?.ReportProgress(0.2f, "Starting session...");
                await _essentialScope.InitializeAsync(Context, cancellationToken);

                // Keep loading screen visible until the full startup chain (including world load,
                // UI init, enemy spawning, and future level/player spawning) completes.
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

                CleanupEssential();
                throw;
            }
        }

        protected override void OnShutdown()
        {
            CleanupEssential();
            _sceneLoader = null;
            _loadingScreen = null;
        }

        private void CleanupEssential()
        {
            if (_essentialScope != null && _essentialScope.gameObject != null)
                _essentialScope.gameObject.SetActive(false);
            _essentialScope = null;

            Scene sceneToUnload = _essentialSceneHandle;
            _essentialSceneHandle = default;

            if (_sceneLoader != null && sceneToUnload.IsValid() && sceneToUnload.isLoaded)
            {
                _sceneLoader.UnloadSceneAsync(sceneToUnload, showLoadingScreen: false, token: CancellationToken.None).Forget();
            }
        }
    }
}
