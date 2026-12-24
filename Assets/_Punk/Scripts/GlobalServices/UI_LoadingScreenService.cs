using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using HelloDev.Loader;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace PunkGame.GlobalServices
{
    public interface ILoadingScreenService
    {
        bool IsVisible { get; }
        float Progress { get; }
        UniTask ShowAsync(CancellationToken cancellationToken = default);
        void ReportProgress(float normalizedProgress, string status = null);
        UniTask HideAsync(CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Owns the lifetime of the Addressable loading screen prefab independently of
    /// SceneLoader's auto-hide behavior so it remains visible until level loading and
    /// gameplay spawning (enemies, and later player) are complete.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UI_LoadingScreenService : BootstrapServiceBehaviour<ILoadingScreenService>, ILoadingScreenService
    {
        [SerializeField] private AssetReferenceGameObject _loadingScreenPrefab;
        [SerializeField, Min(0f)] private float _minDisplaySeconds = 0.25f;

        private readonly SemaphoreSlim _gate = new(1, 1);
        private ISceneLoader _sceneLoader;
        private GameObject _instance;
        private LoadingScreen _view;
        private float _shownAtUnscaledTime;
        private float _progress;

        protected override ILoadingScreenService Service => this;

        public bool IsVisible => _instance != null && _instance.activeSelf;
        public float Progress => _progress;

        protected override UniTask InitializeServiceAsync(CancellationToken cancellationToken)
        {
            if (_loadingScreenPrefab == null || !_loadingScreenPrefab.RuntimeKeyIsValid())
            {
                throw new InvalidOperationException(
                    $"[{nameof(UI_LoadingScreenService)}] Assign a valid Addressable loading screen prefab.");
            }

            _sceneLoader = Context.Get<ISceneLoader>();
            return UniTask.CompletedTask;
        }

        protected override void ShutdownService()
        {
            ReleaseInstanceImmediate();
            _sceneLoader = null;
            _progress = 0f;
        }

        public async UniTask ShowAsync(CancellationToken cancellationToken = default)
        {
            await _gate.WaitAsync(cancellationToken);
            try
            {
                if (_instance == null)
                {
                    _instance = await Loader.InstantiateAsync(
                        _loadingScreenPrefab,
                        transform,
                        releaseOnDestroy: false);
                    _view = _instance.GetComponentInChildren<LoadingScreen>(true);
                }

                _progress = 0f;
                _shownAtUnscaledTime = Time.unscaledTime;
                _instance.SetActive(true);

                if (_view != null)
                {
                    _view.Bind(_sceneLoader);
                    _view.SetFallbackCameraActive(Camera.main == null);
                }
            }
            finally
            {
                _gate.Release();
            }
        }

        public void ReportProgress(float normalizedProgress, string status = null)
        {
            _progress = Mathf.Clamp01(Mathf.Max(_progress, normalizedProgress));
            if (_view != null)
            {
                _view.SetProgress(_progress, status);
            }
        }

        public async UniTask HideAsync(CancellationToken cancellationToken = default)
        {
            await _gate.WaitAsync(cancellationToken);
            try
            {
                if (_instance == null) return;

                if (_view != null)
                {
                    _view.SetProgress(1f);
                }

                float elapsed = Time.unscaledTime - _shownAtUnscaledTime;
                float remaining = _minDisplaySeconds - elapsed;
                if (remaining > 0f)
                {
                    await UniTask.Delay(
                        TimeSpan.FromSeconds(remaining),
                        ignoreTimeScale: true,
                        cancellationToken: cancellationToken);
                }

                ReleaseInstanceImmediate();
                _progress = 0f;
            }
            finally
            {
                _gate.Release();
            }
        }

        private void ReleaseInstanceImmediate()
        {
            if (_view != null)
            {
                _view.SetFallbackCameraActive(false);
                _view.Unbind();
                _view = null;
            }

            if (_instance != null)
            {
                Loader.ReleaseInstance(_instance);
                _instance = null;
            }
        }
    }
}