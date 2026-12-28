using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using PunkGame.Core.Combat;
using UnityEngine;

namespace PunkGame.GlobalServices
{
    public interface IPlayer
    {
        GameObject GameObject { get; }
        Transform Transform { get; }
        Health Health { get; }
    }

    public class PlayerService : BootstrapServiceBehaviour<IPlayer>, IPlayer
    {
        [SerializeField] private Health _playerHealth;

        protected override IPlayer Service => this;

        public GameObject GameObject => gameObject;
        public Transform Transform => transform;
        public Health Health => _playerHealth;

        protected override UniTask InitializeServiceAsync(CancellationToken cancellationToken)
        {
            if (_playerHealth == null)
            {
                throw new InvalidOperationException($"[{nameof(PlayerService)}] Assign a valid Player Health component in the scene.");
            }

            return UniTask.CompletedTask;
        }

        protected override void ShutdownService()
        {
            _playerHealth = null;
        }
    }
}