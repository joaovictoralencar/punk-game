using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace PunkGame.Core
{
    public interface IPlayerSpawner
    {
        UniTask<GameObject> SpawnPlayer(Vector3 position, Quaternion rotation, int id = 0);
        UniTask<GameObject> SpawnPlayer(Vector3 position, Quaternion rotation, Transform parent, int id = 0);
        UniTask<GameObject> SpawnPlayer(Transform parent, int id = 0);

        void DespawnPlayer(int id = 0);
    }

    public class PlayerSpawner : BootstrapServiceBehaviour<IPlayerSpawner>, IPlayerSpawner
    {
        [SerializeField] private AssetReferenceGameObject _playerPrefabRef;
        protected override IPlayerSpawner Service => this;

        private readonly Dictionary<int, GameObject> _spawnedPlayers = new();

        #region IPlayerSpawner

        public async UniTask<GameObject> SpawnPlayer(Vector3 position, Quaternion rotation, int id = 0)
        {
            if (!_spawnedPlayers.ContainsKey(id))
            {
                _spawnedPlayers[id] = await HelloDev.Loader.Loader.InstantiateAsync(
                    _playerPrefabRef,
                    null,
                    position,
                    rotation);
            }

            _spawnedPlayers[id].transform.SetPositionAndRotation(position, rotation);

            return _spawnedPlayers[id];
        }

        public async UniTask<GameObject> SpawnPlayer(Vector3 position, Quaternion rotation, Transform parent, int id = 0)
        {
            if (!_spawnedPlayers.ContainsKey(id))
            {
                _spawnedPlayers[id] = await HelloDev.Loader.Loader.InstantiateAsync(
                    _playerPrefabRef,
                    parent,
                    position,
                    rotation);
            }

            _spawnedPlayers[id].transform.SetPositionAndRotation(position, rotation);

            return _spawnedPlayers[id];
        }

        public async UniTask<GameObject> SpawnPlayer(Transform parent, int id = 0)
        {
            if (!_spawnedPlayers.ContainsKey(id))
            {
                _spawnedPlayers[id] = await HelloDev.Loader.Loader.InstantiateAsync(
                    _playerPrefabRef,
                    parent);
            }
            
            return _spawnedPlayers[id];
        }

        public void DespawnPlayer(int id = 0)
        {
            if (!_spawnedPlayers.TryGetValue(id, out var spawnedPlayer)) return;
            Destroy(spawnedPlayer);
            _spawnedPlayers.Remove(id);
        }

        #endregion
    }
}