using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using Unity.Cinemachine;
using UnityEngine;

namespace PunkGame.GlobalServices
{
    public interface IGameplayCameraService
    {
        public CinemachineCamera GameplayCamera { get; }
        public Camera Camera { get; }
        void Follow(Transform target, bool snapImmediately = true);
        void ClearTarget();
    }

    /// <summary>Points the gameplay CinemachineCamera at a target. It never searches for one.</summary>
    [DisallowMultipleComponent]
    public sealed class GameplayCameraService : BootstrapServiceBehaviour<IGameplayCameraService>, IGameplayCameraService
    {
        [SerializeField] private CinemachineCamera _gameplayCamera;
        [SerializeField] private Camera _camera;

        protected override IGameplayCameraService Service => this;
        public CinemachineCamera GameplayCamera => _gameplayCamera;
        public Camera Camera => _camera;

        protected override UniTask InitializeServiceAsync(CancellationToken cancellationToken)
        {
            if (_gameplayCamera == null)
            {
                throw new InvalidOperationException($"[{nameof(GameplayCameraService)}] Assign the CinemachineCamera on GameplayContextService.");
            }

            return UniTask.CompletedTask;
        }

        public void Follow(Transform target, bool snapImmediately = true)
        {
            if (_gameplayCamera == null) return;

            _gameplayCamera.Follow = target;
            // Skips damping on the next update so the camera does not pan across the map.
            if (snapImmediately) _gameplayCamera.PreviousStateIsValid = false;
        }

        public void ClearTarget()
        {
            if (_gameplayCamera != null) _gameplayCamera.Follow = null;
        }

        protected override void ShutdownService()
        {
            ClearTarget();
            _gameplayCamera = null;
        }
    }
}