using Unity.Cinemachine;
using UnityEngine;

namespace PunkGame
{
    [DisallowMultipleComponent]
    public sealed class CameraShakeService : MonoBehaviour
    {
        private const int ImpulseChannel = 1;

        [SerializeField, Min(0.01f)]
        private float _impulseDuration = 0.2f;

        private static CameraShakeService _instance;
        private CinemachineImpulseSource _impulseSource;
        private bool _warnedNoCamera;

        public static CameraShakeService Instance => _instance;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Debug.LogError("Only one CameraShakeService may be active at a time.", this);
                enabled = false;
                return;
            }

            _instance = this;
            _impulseSource = GetComponent<CinemachineImpulseSource>();
            if (_impulseSource == null)
            {
                _impulseSource = gameObject.AddComponent<CinemachineImpulseSource>();
            }

            ConfigureImpulseSource();
            EnsureCameraListeners();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        public static void RequestShake(float strength, Vector3 worldPosition)
        {
            if (strength <= 0f) return;

            if (_instance == null)
            {
                Debug.LogWarning("Camera shake requested, but no CameraShakeService is active.");
                return;
            }

            _instance.EmitImpulse(strength, worldPosition);
        }

        public static void RequestShake(float strength)
        {
            if (_instance == null)
            {
                Debug.LogWarning("Camera shake requested, but no CameraShakeService is active.");
                return;
            }

            RequestShake(strength, _instance.transform.position);
        }

        private void ConfigureImpulseSource()
        {
            CinemachineImpulseDefinition definition = _impulseSource.ImpulseDefinition;
            if (definition == null)
            {
                Debug.LogError("The Cinemachine impulse source has no impulse definition.", this);
                enabled = false;
                return;
            }

            definition.ImpulseChannel = ImpulseChannel;
            definition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            definition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            definition.ImpulseDuration = _impulseDuration;
        }

        private void EmitImpulse(float strength, Vector3 worldPosition)
        {
            EnsureCameraListeners();
            _impulseSource.GenerateImpulseAtPositionWithVelocity(
                worldPosition,
                Random.onUnitSphere * strength);
        }

        private void EnsureCameraListeners()
        {
            CinemachineVirtualCameraBase[] cameras =
                FindObjectsByType<CinemachineVirtualCameraBase>(FindObjectsInactive.Include);

            if (cameras.Length == 0)
            {
                if (!_warnedNoCamera)
                {
                    Debug.LogWarning("No Cinemachine camera was found for camera shake.", this);
                    _warnedNoCamera = true;
                }

                return;
            }

            _warnedNoCamera = false;
            for (int i = 0; i < cameras.Length; i++)
            {
                CinemachineImpulseListener listener = cameras[i].GetComponent<CinemachineImpulseListener>();
                if (listener == null)
                {
                    listener = cameras[i].gameObject.AddComponent<CinemachineImpulseListener>();
                    listener.Gain = 1f;
                }

                listener.ChannelMask |= ImpulseChannel;
            }
        }
    }
}
