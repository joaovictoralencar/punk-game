using System;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using HelloDev.Logging;
using UnityEngine;
using Logger = HelloDev.Logging.Logger;

namespace HelloDev.Bootstrap.Samples.PlayerInventory
{
    /// <summary>Spawns and awaits the dynamic player before later bootstrap systems run.</summary>
    public sealed class SamplePlayerSpawner : BootstrapSystemBehaviour
    {
        [SerializeField] private SamplePlayer _playerPrefab;
        [SerializeField, Min(0f)] private float _spawnDelaySeconds = 0.2f;
        [SerializeField] private Transform _spawnPoint;
        private SamplePlayer _player;

        protected override async UniTask OnInitializeAsync(CancellationToken cancellationToken)
        {
            if (_playerPrefab == null) throw new InvalidOperationException("Assign the SamplePlayer prefab.");
            if (_spawnDelaySeconds > 0f)
                await Task.Delay(TimeSpan.FromSeconds(_spawnDelaySeconds), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            Vector3 position = _spawnPoint != null ? _spawnPoint.position : Vector3.zero;
            Quaternion rotation = _spawnPoint != null ? _spawnPoint.rotation : Quaternion.identity;
            _player = Instantiate(_playerPrefab, position, rotation);
            // The player registers with the same context after its own async setup completes.
            await _player.ConfigureAsync(Context, cancellationToken);
            Logger.LogVerbose("Bootstrap.UI",
                $"Player initialized and registered | player={_player.Id}.", this);
        }

        protected override void OnShutdown()
        {
            if (_player != null) Destroy(_player.gameObject);
            _player = null;
        }
    }
}
