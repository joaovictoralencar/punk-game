using System;
using System.Threading;
using System.Threading.Tasks;
using HelloDev.Bootstrap;
using Unity.Cinemachine;
using UnityEngine;

namespace PunkGame.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class GameplayContextService : BootstrapServiceBehaviour<IGameplayContext>, IGameplayContext
    {
        [SerializeField] private CinemachineBrain _cameraBrain;
        [SerializeField] private CinemachineCamera _gameplayCamera;

        private Transform _activePlayer;

        protected override IGameplayContext Service => this;

        public CinemachineBrain CameraBrain => _cameraBrain;
        public CinemachineCamera GameplayCamera => _gameplayCamera;
        public Camera OutputCamera => _cameraBrain != null ? _cameraBrain.OutputCamera : null;
        public Transform ActivePlayer => _activePlayer;

        public void SetActivePlayer(Transform player)
        {
            _activePlayer = player;
        }

        protected override Task InitializeServiceAsync(CancellationToken cancellationToken)
        {
            if (_cameraBrain == null)
            {
                throw new InvalidOperationException(
                    $"[{nameof(GameplayContextService)}] Assign the CinemachineBrain on the gameplay camera.");
            }

            if (_cameraBrain.OutputCamera == null)
            {
                throw new InvalidOperationException(
                    $"[{nameof(GameplayContextService)}] The assigned CinemachineBrain has no OutputCamera.");
            }

            return Task.CompletedTask;
        }

        protected override void ShutdownService()
        {
            _activePlayer = null;
        }
    }
}
