using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace PunkGame.GlobalServices
{
    public interface IPlayerSpawner
    {
        UniTask<GameObject> SpawnPlayer(Vector3 position, Quaternion rotation, int id = 0);
        UniTask<GameObject> SpawnPlayer(Vector3 position, Quaternion rotation, Transform parent, int id = 0);
        UniTask<GameObject> SpawnPlayer(Transform parent, int id = 0);
        void DespawnPlayer(int id = 0);
        event Action<GameObject> PlayerSpawned;
    }

    /// <summary>
    /// Spawns and tracks player instances on demand. Does not spawn on initialize;
    /// the future LevelManager / spawn step calls this only after the level scene is ready.
    /// </summary>
    public sealed class PlayerSpawnerService : BootstrapServiceBehaviour<IPlayerSpawner>, IPlayerSpawner
    {
        [SerializeField] private AssetReferenceGameObject _playerPrefabRef;

        private readonly Dictionary<int, GameObject> _spawnedPlayers = new();

        protected override IPlayerSpawner Service => this;

        protected override void ShutdownService()
        {
            foreach (KeyValuePair<int, GameObject> entry in _spawnedPlayers)
            {
                if (entry.Value != null) Destroy(entry.Value);
            }

            PlayerSpawned -= RegisterPlayer;
            _spawnedPlayers.Clear();
        }

        protected override UniTask InitializeServiceAsync(CancellationToken cancellationToken)
        {
            PlayerSpawned += RegisterPlayer;
            return base.InitializeServiceAsync(cancellationToken);
        }

        private void RegisterPlayer(GameObject obj)
        {
            IPlayer player = obj.GetComponent<IPlayer>();
            if (Context.TryGet(out IPlayer existingPlayer) && existingPlayer != null)
            {
                HelloDev.Logging.Logger.LogWarning("PlayerSpawnService", $"[{nameof(PlayerSpawnerService)}] Player already registered in context.");
                return;
            }

            Context.Register(player);
        }

        public async UniTask<GameObject> SpawnPlayer(Vector3 position, Quaternion rotation, int id = 0)
        {
            if (!_spawnedPlayers.TryGetValue(id, out GameObject existing) || existing == null)
            {
                existing = await HelloDev.Loader.Loader.InstantiateAsync(
                    _playerPrefabRef,
                    null,
                    position,
                    rotation);
                _spawnedPlayers[id] = existing;
            }

            existing.transform.SetPositionAndRotation(position, rotation);
            PlayerSpawned?.Invoke(existing);
            return existing;
        }

        public async UniTask<GameObject> SpawnPlayer(Vector3 position, Quaternion rotation, Transform parent, int id = 0)
        {
            if (!_spawnedPlayers.TryGetValue(id, out GameObject existing) || existing == null)
            {
                existing = await HelloDev.Loader.Loader.InstantiateAsync(
                    _playerPrefabRef,
                    parent,
                    position,
                    rotation);
                _spawnedPlayers[id] = existing;
            }

            existing.transform.SetPositionAndRotation(position, rotation);
            PlayerSpawned?.Invoke(existing);
            return existing;
        }

        public async UniTask<GameObject> SpawnPlayer(Transform parent, int id = 0)
        {
            if (!_spawnedPlayers.TryGetValue(id, out GameObject existing) || existing == null)
            {
                existing = await HelloDev.Loader.Loader.InstantiateAsync(
                    _playerPrefabRef,
                    parent);
                _spawnedPlayers[id] = existing;
            }

            PlayerSpawned?.Invoke(existing);
            return existing;
        }

        public void DespawnPlayer(int id = 0)
        {
            if (!_spawnedPlayers.TryGetValue(id, out GameObject spawnedPlayer)) return;
            if (spawnedPlayer != null) Destroy(spawnedPlayer);
            _spawnedPlayers.Remove(id);
        }

        public event Action<GameObject> PlayerSpawned;
    }
}