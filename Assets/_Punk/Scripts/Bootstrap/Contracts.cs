using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using PunkGame.Core.Combat;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;

namespace PunkGame.Bootstrap
{
    public interface IGameplayCameraService
    {
        public CinemachineCamera GameplayCamera { get; }
        public Camera Camera { get; }
        void Follow(Transform target, bool snapImmediately = true);
        void ClearTarget();
    }

    public interface ILevelManager
    {
        bool IsLoading { get; }

        /// <summary>Unloads the current level, loads the given one and moves the same player into it.</summary>
        UniTask TravelToAsync(AssetReference level, CancellationToken cancellationToken = default);
    }

    public interface ICameraShakeService
    {
        void RequestShake(float strength, Vector3 worldPosition);
        void RequestShake(float strength);
    }

    public interface IPlayerSpawner
    {
        UniTask<GameObject> SpawnPlayer(Vector3 position, Quaternion rotation, int id = 0);
        UniTask<GameObject> SpawnPlayer(Vector3 position, Quaternion rotation, Transform parent, int id = 0);
        UniTask<GameObject> SpawnPlayer(Transform parent, int id = 0);
        void DespawnPlayer(int id = 0);
    }

    public interface IEnemySpawnService
    {
        int AliveEnemyCount { get; }
        IReadOnlyCollection<Health> AliveEnemies { get; }

        event Action<Health> EnemyRegistered;
        event Action<Health> EnemyUnregistered;

        Health SpawnEnemy(GameObject prefab, Vector3 position, Quaternion rotation);
        int SpawnEnemiesInRange(int count);
        int SpawnEnemiesInRange(int count, Vector3 center);
        void DespawnEnemy(Health enemy);
        void DespawnAllEnemies();
        bool RegisterEnemy(Health enemy);
    }

    public interface IWorldReadinessService
    {
        Transform PlayerSpawnPoint { get; }
        Transform EnemySpawnCenter { get; }
        int InitialEnemyCount { get; }
        IReadOnlyList<Health> PlacedEnemies { get; }
        bool IsNavMeshReady { get; }
    }

    public interface ILoadingScreenService
    {
        bool IsVisible { get; }
        float Progress { get; }
        UniTask ShowAsync(CancellationToken cancellationToken = default);
        void ReportProgress(float normalizedProgress, string status = null);
        UniTask HideAsync(CancellationToken cancellationToken = default);
    }
}