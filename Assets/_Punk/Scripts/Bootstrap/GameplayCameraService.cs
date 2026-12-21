using System;
using System.Threading;
using System.Threading.Tasks;
using HelloDev.Bootstrap;
using Unity.Cinemachine;
using UnityEngine;

namespace PunkGame.Bootstrap
{
    /// <summary>Points the gameplay CinemachineCamera at a target. It never searches for one.</summary>
    [DisallowMultipleComponent]
    public sealed class GameplayCameraService : BootstrapServiceBehaviour<IGameplayCameraService>, IGameplayCameraService
    {
        private CinemachineCamera _camera;

        protected override IGameplayCameraService Service => this;

        protected override Task InitializeServiceAsync(CancellationToken cancellationToken)
        {
            _camera = Context.Get<GameplayContextService>().GameplayCamera;
            if (_camera == null)
            {
                throw new InvalidOperationException(
                    $"[{nameof(GameplayCameraService)}] Assign the CinemachineCamera on GameplayContextService.");
            }

            return Task.CompletedTask;
        }

        public void Follow(Transform target, bool snapImmediately = true)
        {
            if (_camera == null) return;

            _camera.Follow = target;
            // Skips damping on the next update so the camera does not pan across the map.
            if (snapImmediately) _camera.PreviousStateIsValid = false;
        }

        public void ClearTarget()
        {
            if (_camera != null) _camera.Follow = null;
        }

        protected override void ShutdownService()
        {
            ClearTarget();
            _camera = null;
        }
    }
}