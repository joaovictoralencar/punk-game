using System;
using PunkGame.Data;
using Sirenix.OdinInspector;
using UnityEngine;

namespace PunkGame.Characters
{
    /// <summary>
    /// Resolves the ground surface at each animation step for audio feedback and VFX.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterFootsteps : MonoBehaviour
    {
        public event Action<Vector3, SurfaceDefinition> FootstepEmitted;

        [FoldoutGroup("References")]
        [Tooltip("Optional CharacterMovement used to gate footsteps on grounded state and horizontal speed.")]
        [SerializeField]
        private CharacterMovement _movement;

        [FoldoutGroup("References")]
        [SerializeField]
        private AnimationEventRelay _animationEventRelay;

        [FoldoutGroup("References")]
        [Tooltip("Optional origin transform for the downward ground probe. Defaults to this transform.")]
        [SerializeField]
        private Transform _groundCheckOrigin;

        [FoldoutGroup("Ground Probe")]
        [Tooltip("Layers considered walkable ground when resolving SurfaceIdentifier.")]
        [SerializeField]
        private LayerMask _groundLayer = ~0;

        [FoldoutGroup("Ground Probe")]
        [Tooltip("Height above the probe origin where the downward ray starts.")]
        [SerializeField, MinValue(0f)]
        private float _rayStartHeight = 0.25f;

        [FoldoutGroup("Ground Probe")]
        [Tooltip("Distance below the probe origin to search for a ground collider.")]
        [SerializeField, MinValue(0.05f)]
        private float _rayDistance = 0.6f;

        [FoldoutGroup("Ground Probe")]
        [Tooltip("Optional fallback surface used when the ground collider has no SurfaceIdentifier.")]
        [SerializeField]
        private SurfaceDefinition _fallbackSurface;

        [FoldoutGroup("Filtering")]
        [Tooltip("Minimum horizontal speed required to emit footsteps when CharacterMovement is assigned.")]
        [SerializeField, MinValue(0f)]
        private float _minMoveSpeed = 0.25f;

        [FoldoutGroup("Filtering")]
        [Tooltip("Minimum time in seconds between footsteps to prevent duplicate triggers during blend-tree transitions.")]
        [SerializeField, MinValue(0f)]
        private float _minStepInterval = 0.1f;

        private float _lastStepTime = float.NegativeInfinity;

        private void Reset()
        {
            _movement = GetComponent<CharacterMovement>();
            _animationEventRelay = GetComponentInChildren<AnimationEventRelay>(true);
        }

        private void Awake()
        {
            if (_movement == null) _movement = GetComponent<CharacterMovement>();
            if (_animationEventRelay == null) _animationEventRelay = GetComponentInChildren<AnimationEventRelay>(true);
        }

        private void OnEnable()
        {
            if (_animationEventRelay != null) _animationEventRelay.FootstepRequested += EmitFootstep;
        }

        private void OnDisable()
        {
            if (_animationEventRelay != null) _animationEventRelay.FootstepRequested -= EmitFootstep;
        }

        /// <summary>
        /// Probes the ground beneath the character and spawns the resolved surface's footstep VFX.
        /// </summary>
        public void EmitFootstep()
        {
            if (!isActiveAndEnabled) return;

            if (_movement != null)
            {
                if (!_movement.IsGrounded) return;

                float minSqrSpeed = _minMoveSpeed * _minMoveSpeed;
                float currentSqrSpeed = Mathf.Max(
                    _movement.RealHorizontalVelocity.sqrMagnitude,
                    _movement.DesiredMoveSpeed.sqrMagnitude);
                if (currentSqrSpeed < minSqrSpeed) return;
            }

            if (_minStepInterval > 0f && Time.time - _lastStepTime < _minStepInterval) return;

            Transform origin = _groundCheckOrigin != null ? _groundCheckOrigin : transform;
            Vector3 rayOrigin = origin.position + Vector3.up * _rayStartHeight;
            float maxDistance = _rayStartHeight + _rayDistance;

            if (!Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, maxDistance, _groundLayer, QueryTriggerInteraction.Ignore))
            {
                return;
            }

            _lastStepTime = Time.time;
            SurfaceDefinition surface = SurfaceIdentifier.Resolve(hit.collider);
            if (surface == null) surface = _fallbackSurface;
            FootstepEmitted?.Invoke(hit.point, surface);

            if (surface == null || surface.FootstepVfxPrefab == null) return;

            Quaternion rotation = hit.normal.sqrMagnitude > 0.001f
                ? Quaternion.FromToRotation(Vector3.up, hit.normal)
                : Quaternion.identity;
            GameObject instance = Instantiate(surface.FootstepVfxPrefab, hit.point, rotation);
            if (surface.FootstepVfxLifetime > 0f) Destroy(instance, surface.FootstepVfxLifetime);
        }
    }
}
