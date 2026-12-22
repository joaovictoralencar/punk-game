using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using HelloDev.Loader;
using PunkGame.Core.Combat;
using PunkGame.Enemies;
using PunkGame.Player;
using PunkGame.UI;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

namespace PunkGame.Bootstrap
{
    /// <summary>
    /// Owns gameplay sequencing: UI (once per session), level scene, player, camera, enemies.
    /// The player lives in the essential scene, so it keeps its state between levels.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LevelManagerSystem : BootstrapServiceBehaviour<ILevelManager>, ILevelManager
    {
        [SerializeField] private AssetReference _firstLevel;
        [SerializeField] private AssetReference _uiScene;

        private ISceneLoader _sceneLoader;
        private ILoadingScreenService _loadingScreen;
        private IPlayerSpawner _playerSpawner;
        private IEnemySpawnService _enemies;
        private IGameplayCameraService _camera;
        private ICameraShakeService _cameraShake;

        private GameObject _player;
        private Scene _uiSceneHandle;
        private Scene _currentLevel;

        protected override ILevelManager Service => this;

        public bool IsLoading { get; private set; }

        protected override async UniTask InitializeServiceAsync(CancellationToken cancellationToken)
        {
            ValidateReference(_firstLevel, nameof(_firstLevel));
            ValidateReference(_uiScene, nameof(_uiScene));

            _sceneLoader = await Context.WaitForAsync<ISceneLoader>(cancellationToken);
            _playerSpawner = await Context.WaitForAsync<IPlayerSpawner>(cancellationToken);
            _enemies = await Context.WaitForAsync<IEnemySpawnService>(cancellationToken);
            _camera = await Context.WaitForAsync<IGameplayCameraService>(cancellationToken);
            _cameraShake = await Context.WaitForAsync<ICameraShakeService>(cancellationToken);
            Context.TryGet(out _loadingScreen);

            IsLoading = true;
            try
            {
                _loadingScreen?.ReportProgress(0.3f, "Loading interface...");
                _uiSceneHandle = await LoadSceneAsync(_uiScene, cancellationToken);

                IUIContext uiContext = await Context.WaitForAsync<IUIContext>(cancellationToken);
                uiContext.SetOutputCamera(_camera.Camera);

                // AppStartSystem owns the loading screen during the first load.
                await EnterLevelAsync(_firstLevel, cancellationToken);
            }
            catch
            {
                Cleanup();
                throw;
            }
            finally
            {
                IsLoading = false;
            }
        }

        public async UniTask TravelToAsync(AssetReference level, CancellationToken cancellationToken = default)
        {
            ValidateReference(level, nameof(level));
            if (IsLoading) return;
            IsLoading = true;

            // The caller may live in the level being unloaded, so fall back to this object's lifetime.
            if (!cancellationToken.CanBeCanceled) cancellationToken = destroyCancellationToken;

            try
            {
                if (_loadingScreen != null) await _loadingScreen.ShowAsync(cancellationToken);

                await ExitLevelAsync();
                await EnterLevelAsync(level, cancellationToken);
            }
            finally
            {
                IsLoading = false;
                if (_loadingScreen != null) await _loadingScreen.HideAsync(CancellationToken.None);
            }
        }

        private async UniTask EnterLevelAsync(AssetReference level, CancellationToken cancellationToken)
        {
            _loadingScreen?.ReportProgress(0.5f, "Loading world...");
            _currentLevel = await LoadSceneAsync(level, cancellationToken);

            IWorldReadinessService world = await Context.WaitForAsync<IWorldReadinessService>(cancellationToken);

            _loadingScreen?.ReportProgress(0.7f, "Spawning player...");
            await PlacePlayerAsync(world.PlayerSpawnPoint, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            _loadingScreen?.ReportProgress(0.85f, "Spawning enemies...");
            PopulateEnemies(world);
        }

        private async UniTask ExitLevelAsync()
        {
            _camera.ClearTarget();
            _enemies.DespawnAllEnemies();

            // Deactivated so it does not fall while there is no ground.
            if (_player != null) _player.SetActive(false);

            Scene level = _currentLevel;
            _currentLevel = default;
            if (level.IsValid() && level.isLoaded)
                await _sceneLoader.UnloadSceneAsync(level, showLoadingScreen: false, token: CancellationToken.None);
        }

        private async UniTask PlacePlayerAsync(Transform spawn, CancellationToken cancellationToken)
        {
            _player = await _playerSpawner.SpawnPlayer(spawn.position, spawn.rotation);

            // The level is the active scene, so move the player out of it to survive unloading.
            SceneManager.MoveGameObjectToScene(_player, gameObject.scene);
            _player.SetActive(true);
            Physics.SyncTransforms();

            if (_player.TryGetComponent(out PlayerController controller))
                controller.SetCameraTransform(_camera.GameplayCamera.transform);
            if (_player.TryGetComponent(out PlayerHitResponse hitResponse))
                hitResponse.Configure(_cameraShake);
            if (_player.TryGetComponent(out PlayerDeath death))
                death.SetRespawnPose(spawn.position, spawn.rotation);
            if (_player.TryGetComponent(out Health health))
            {
                IUIContext uiContext = await Context.WaitForAsync<IUIContext>(cancellationToken);
                uiContext.BindPlayer(health);
            }

            _camera.Follow(_player.transform);
        }

        private void PopulateEnemies(IWorldReadinessService world)
        {
            IReadOnlyList<Health> placed = world.PlacedEnemies;
            for (int i = 0; i < placed.Count; i++)
            {
                if (placed[i] != null) _enemies.RegisterEnemy(placed[i]);
            }

            if (world.InitialEnemyCount > 0)
                _enemies.SpawnEnemiesInRange(world.InitialEnemyCount, world.EnemySpawnCenter.position);

            // Placed enemies woke up before the player existed, so hand it to them now.
            foreach (Health enemy in _enemies.AliveEnemies)
            {
                if (enemy.TryGetComponent(out EnemyBrain brain))
                    brain.SetDefaultTarget(_player.transform);
            }
        }

        private UniTask<Scene> LoadSceneAsync(AssetReference reference, CancellationToken cancellationToken)
        {
            return _sceneLoader.LoadSceneAsync(
                reference,
                LoadSceneMode.Additive,
                showLoadingScreen: false,
                unloadAll: false,
                useMinLoadingTime: false,
                token: cancellationToken);
        }

        protected override void ShutdownService()
        {
            Cleanup();
        }

        private void Cleanup()
        {
            _camera?.ClearTarget();
            _enemies?.DespawnAllEnemies();
            _playerSpawner?.DespawnPlayer();
            _player = null;

            UnloadAsync(_sceneLoader, _uiSceneHandle, _currentLevel).Forget();
            _uiSceneHandle = default;
            _currentLevel = default;
        }

        private static async UniTaskVoid UnloadAsync(ISceneLoader loader, Scene ui, Scene level)
        {
            if (loader == null) return;

            if (ui.IsValid() && ui.isLoaded)
                await loader.UnloadSceneAsync(ui, showLoadingScreen: false, token: CancellationToken.None);
            if (level.IsValid() && level.isLoaded)
                await loader.UnloadSceneAsync(level, showLoadingScreen: false, token: CancellationToken.None);
        }

        private static void ValidateReference(AssetReference reference, string fieldName)
        {
            if (reference == null || !reference.RuntimeKeyIsValid())
            {
                throw new InvalidOperationException($"[{nameof(LevelManagerSystem)}] Assign a valid Addressable scene reference for '{fieldName}'.");
            }
        }
    }
}