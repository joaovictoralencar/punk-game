using System;
using System.Threading;
using System.Threading.Tasks;
using HelloDev.Bootstrap;
using Unity.Cinemachine;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PunkGame.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class CameraShakeBootstrapService : BootstrapServiceBehaviour<ICameraShakeService>, ICameraShakeService
    {
        private const int ImpulseChannel = 1;

        [SerializeField, Min(0.01f)]
        private float _impulseDuration = 0.2f;

        private CinemachineImpulseSource _impulseSource;
        private GameplayContextService _gameplayContext;
        private bool _warnedNoCamera;

        protected override ICameraShakeService Service => this;

        protected override Task InitializeServiceAsync(CancellationToken cancellationToken)
        {
            _gameplayContext = Context.Get<GameplayContextService>();

            _impulseSource = GetComponent<CinemachineImpulseSource>();
            if (_impulseSource == null)
            {
                _impulseSource = gameObject.AddComponent<CinemachineImpulseSource>();
            }

            ConfigureImpulseSource();
            EnsureCameraListeners();
            return Task.CompletedTask;
        }

        protected override void ShutdownService()
        {
            _gameplayContext = null;
            _warnedNoCamera = false;
        }

        public void RequestShake(float strength, Vector3 worldPosition)
        {
            if (strength <= 0f || _impulseSource == null) return;

            EnsureCameraListeners();
            _impulseSource.GenerateImpulseAtPositionWithVelocity(
                worldPosition,
                Random.onUnitSphere * strength);
        }

        public void RequestShake(float strength)
        {
            RequestShake(strength, transform.position);
        }

        private void ConfigureImpulseSource()
        {
            CinemachineImpulseDefinition definition = _impulseSource.ImpulseDefinition;
            if (definition == null)
            {
                throw new InvalidOperationException(
                    $"[{nameof(CameraShakeBootstrapService)}] The CinemachineImpulseSource has no ImpulseDefinition.");
            }

            definition.ImpulseChannel = ImpulseChannel;
            definition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            definition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            definition.ImpulseDuration = _impulseDuration;
        }

        private void EnsureCameraListeners()
        {
            if (_gameplayContext != null && _gameplayContext.GameplayCamera != null)
            {
                AttachListener(_gameplayContext.GameplayCamera);
                _warnedNoCamera = false;
                return;
            }

            CinemachineVirtualCameraBase[] cameras =
                FindObjectsByType<CinemachineVirtualCameraBase>(FindObjectsInactive.Include);

            if (cameras.Length == 0)
            {
                if (!_warnedNoCamera)
                {
                    Debug.LogWarning($"[{nameof(CameraShakeBootstrapService)}] No Cinemachine camera found for shake.", this);
                    _warnedNoCamera = true;
                }

                return;
            }

            _warnedNoCamera = false;
            for (int i = 0; i < cameras.Length; i++)
            {
                AttachListener(cameras[i]);
            }
        }

        private static void AttachListener(CinemachineVirtualCameraBase camera)
        {
            CinemachineImpulseListener listener = camera.GetComponent<CinemachineImpulseListener>();
            if (listener == null)
            {
                listener = camera.gameObject.AddComponent<CinemachineImpulseListener>();
                listener.Gain = 1f;
            }

            listener.ChannelMask |= ImpulseChannel;
        }
    }
}
