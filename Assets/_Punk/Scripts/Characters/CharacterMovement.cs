using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace PunkGame.Characters
{
// Runs after controllers (order 0) and action drivers like Dodge/Attack/Knockback (order 5)
// so velocity overrides set this frame are applied on the exact same frame.
    [DefaultExecutionOrder(10)]
    [RequireComponent(typeof(CharacterController))]
    public class CharacterMovement : MonoBehaviour
    {
        #region Constants

        private const float GroundedStickForce = -2f;
        private const float MinDirectionSqrMagnitude = 0.0001f;
        private const float MinRotationSqrMagnitude = 0.01f;
        private const float MinTopContactNormalY = 0.65f;

        #endregion

        #region Inspector - References

        [FoldoutGroup("References")] [Tooltip("The CharacterController that actually moves this character.")] [SerializeField]
        private CharacterController _characterController;

        #endregion

        #region Inspector - Movement

        [FoldoutGroup("Movement")] [Tooltip("Maximum movement speed in units per second.")] [SerializeField, MinValue(0f)]
        private float _movementSpeed = 5f;

        [FoldoutGroup("Movement")] [Tooltip("How fast the character turns toward the movement direction. Higher = snappier.")] [SerializeField, MinValue(0f)]
        private float _rotationSpeed = 15f;

        #endregion

        #region Inspector - Jump

        [FoldoutGroup("Jump")] [Tooltip("Desired jump height in world units.")] [SerializeField, MinValue(0f)]
        private float _jumpHeight = 1.5f;

        [FoldoutGroup("Jump")] [Tooltip("Multiplies Physics.gravity for this character. Higher = snappier, less floaty jumps.")] [SerializeField, MinValue(0.1f)]
        private float _gravityMultiplier = 2f;

        [FoldoutGroup("Character Collision")] [Tooltip("Horizontal speed used to slide off another character when landing on its upper surface.")] [SerializeField, MinValue(0f)]
        private float _topContactSeparationSpeed = 3f;

        [FoldoutGroup("Character Collision")] [Tooltip("Slides this character off other CharacterMovement controllers when landing on top of them.")] [SerializeField]
        private bool _preventStandingOnCharacters;

        #endregion

        #region Inspector - Ground Check

        [FoldoutGroup("Ground Check")] [Tooltip("Layers that count as ground.")] [SerializeField]
        private LayerMask _groundLayer;

        [FoldoutGroup("Ground Check")] [Tooltip("Point (usually at the feet) where the ground check sphere is centered.")] [SerializeField]
        private Transform _groundedTransform;

        [FoldoutGroup("Ground Check")] [Tooltip("Radius of the ground check sphere.")] [SerializeField, MinValue(0.01f)]
        private float _groundedRadius = .3f;

        [FoldoutGroup("Ground Check")] [Tooltip("Minimum fall height required to emit landing effects.")] [SerializeField, MinValue(0f)]
        private float _landingEffectsFallHeightThreshold = 0.5f;

        #endregion

        #region Inspector - Debug

        [FoldoutGroup("Debug")] [Tooltip("Draws desired direction (red), velocity (cyan), root motion (magenta), and status overlay.")] [SerializeField]
        private bool _debugMovement;

        #endregion

        #region Runtime State

        private Vector3 _moveDirection;
        private Vector3 _velocity;
        private bool _isGrounded;
        private bool _hasInitializedGrounding;
        private float _airbornePeakY;
        private bool _isTrackingAirborneHeight;

        // Locks are counters so several systems (Dodge, Attack, Death) can lock without overriding each other.
        private int _moveLocks;
        private int _rotateLocks;
        private int _jumpLocks;

        // External horizontal velocity override (used by Dodge, Knockback, Attack lunges, etc.)
        private Vector3? _overrideHorizontalVelocity;
        private Vector3 _horizontalVelocityOverrideBlendStart;
        private float _horizontalVelocityOverrideBlendElapsed;
        private float _horizontalVelocityOverrideBlendDuration;
        private bool _isHorizontalVelocityOverrideBlending;

        // Per-frame vertical displacement override used by scripted motion such as a leap arc.
        private bool _isVerticalMotionOverrideActive;
        private float _verticalMotionOverrideDelta;

        // External horizontal root motion displacement (fed by AnimationEventRelay from OnAnimatorMove)
        private bool _isRootMotionActive;
        private Vector3 _pendingRootDelta;
        private Vector3 _lastAppliedRootDelta;
        private Vector3 _pendingTopContactSeparationDirection;

        #endregion

        #region Properties

        [FoldoutGroup("Runtime")]
        [ShowInInspector, ReadOnly]
        public Vector3 Velocity => _velocity;

        /// <summary>Actual horizontal velocity reported by the CharacterController after collisions.</summary>
        public Vector3 RealHorizontalVelocity
        {
            get
            {
                if (!_characterController) return Vector3.zero;
                Vector3 vel = _characterController.velocity;
                vel.y = 0f;
                return vel;
            }
        }

        [FoldoutGroup("Runtime")]
        [ShowInInspector, ReadOnly]
        public bool IsGrounded => _isGrounded;

        public float LandingEffectsFallHeightThreshold => _landingEffectsFallHeightThreshold;

        [FoldoutGroup("Runtime")]
        [ShowInInspector, ReadOnly]
        public bool IsRootMotionActive => _isRootMotionActive;

        public bool IsVerticalMotionOverrideActive => _isVerticalMotionOverrideActive;

        /// <summary>World-space velocity the character wants to walk at (before gravity). Zero while locked or driven by root motion.</summary>
        [FoldoutGroup("Runtime")]
        [ShowInInspector, ReadOnly]
        public Vector3 DesiredMoveSpeed { get; private set; }

        public bool CanMove => _moveLocks == 0;
        public bool CanRotate => _rotateLocks == 0;
        public bool CanJump => _jumpLocks == 0;

        #endregion

        #region Events

        public event Action<Vector3> SpeedChanged;
        public event Action<bool> IsGroundedChanged;
        /// <summary>Raised on landing with the vertical distance from the airborne peak to the landing point.</summary>
        public event Action<float> Landed;
        public event Action Jumped;

        #endregion

        #region Unity Lifecycle

        private void Reset()
        {
            _characterController = GetComponent<CharacterController>();
        }

        private void Awake()
        {
            if (!_characterController) _characterController = GetComponent<CharacterController>();
        }

        private void OnDisable()
        {
            // Full reset so a deactivated and reactivated character (reused enemy) starts clean:
            // no stale locks from death, no leftover downward velocity, no leftover override.
            _moveDirection = Vector3.zero;
            _velocity = Vector3.zero;
            ClearHorizontalVelocityOverride();
            ClearVerticalMotionOverride();
            _moveLocks = 0;
            _rotateLocks = 0;
            _jumpLocks = 0;
            DesiredMoveSpeed = Vector3.zero;

            // IsGroundedChanged only fires on change. Forcing false makes it fire again on the first frame
            // after re-enable, so the Animator Grounded parameter is refreshed.
            _isGrounded = false;
            _hasInitializedGrounding = false;
            _airbornePeakY = 0f;
            _isTrackingAirborneHeight = false;
            _pendingTopContactSeparationDirection = Vector3.zero;

            SetRootMotion(false);
        }

        private void Update()
        {
            // A disabled controller (dead character) cannot move. Skip everything so gravity does not pile up.
            if (_characterController && !_characterController.enabled) return;

            UpdateGrounded();
            UpdateDesiredMovement();
            ApplyHorizontalVelocity();
            ApplyGravity();
            Move();
            RotateToMovement();
        }

        #endregion

        #region Public API

        /// <summary>Sets the world-space direction to walk toward. Magnitude is clamped to 1. Zero = stop.</summary>
        public void SetMoveDirection(Vector3 worldDirection)
        {
            Vector3 flat = Vector3.ProjectOnPlane(worldDirection, Vector3.up);
            _moveDirection = Vector3.ClampMagnitude(flat, 1f);
        }

        /// <summary>Jumps if grounded and not locked.</summary>
        public void Jump()
        {
            if (!CanMove || !CanJump || !_isGrounded) return;

            float gravity = Physics.gravity.y * _gravityMultiplier;
            _velocity.y = Mathf.Sqrt(_jumpHeight * -2f * gravity);
            Jumped?.Invoke();
        }

        /// <summary>
        /// Overrides walking velocity with an external world-space horizontal velocity (e.g. Dodge, Knockback, Attack lunge).
        /// Gravity still applies normally.
        /// </summary>
        public void SetHorizontalVelocityOverride(Vector3 worldVelocity)
        {
            _overrideHorizontalVelocity = new Vector3(worldVelocity.x, 0f, worldVelocity.z);
            _isHorizontalVelocityOverrideBlending = false;
        }

        /// <summary>Clears any active horizontal velocity override, returning control to standard walking.</summary>
        public void ClearHorizontalVelocityOverride()
        {
            _overrideHorizontalVelocity = null;
            _isHorizontalVelocityOverrideBlending = false;
        }

        /// <summary>Blends an active horizontal velocity override back to normal movement.</summary>
        public void BlendOutHorizontalVelocityOverride(float duration)
        {
            if (!_overrideHorizontalVelocity.HasValue || duration <= 0f)
            {
                ClearHorizontalVelocityOverride();
                return;
            }

            _horizontalVelocityOverrideBlendStart = _overrideHorizontalVelocity.Value;
            _horizontalVelocityOverrideBlendElapsed = 0f;
            _horizontalVelocityOverrideBlendDuration = duration;
            _isHorizontalVelocityOverrideBlending = true;
        }

        /// <summary>
        /// Overrides vertical movement with a world-space displacement for the next Move().
        /// Gravity is suppressed until the override is cleared.
        /// </summary>
        public void SetVerticalMotionOverride(float worldDisplacement)
        {
            _isVerticalMotionOverrideActive = true;
            _verticalMotionOverrideDelta = worldDisplacement;
            _velocity.y = 0f;
        }

        /// <summary>Clears scripted vertical movement and resets vertical velocity so gravity resumes naturally.</summary>
        public void ClearVerticalMotionOverride()
        {
            _isVerticalMotionOverrideActive = false;
            _verticalMotionOverrideDelta = 0f;
            _velocity.y = 0f;
        }

        /// <summary>Enables or disables external root motion displacement and clears any accumulated delta.</summary>
        public void SetRootMotion(bool active)
        {
            _isRootMotionActive = active;
            _pendingRootDelta = Vector3.zero;
            _lastAppliedRootDelta = Vector3.zero;
        }

        /// <summary>Accumulates horizontal world-space root motion displacement to be applied on the next Move().</summary>
        public void AddRootMotionDelta(Vector3 worldDelta)
        {
            if (!_isRootMotionActive) return;

            Vector3 flat = Vector3.ProjectOnPlane(worldDelta, Vector3.up);
            _pendingRootDelta += flat;
        }

        /// <summary>Immediately snaps the character's Y-axis rotation to face a world-space direction.</summary>
        public void SetRotationImmediate(Vector3 worldDirection)
        {
            Vector3 flat = Vector3.ProjectOnPlane(worldDirection, Vector3.up);
            if (flat.sqrMagnitude > MinDirectionSqrMagnitude)
            {
                transform.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
            }
        }

        // Every Add must be paired with exactly one Remove by the same system.
        public void AddMoveLock() => _moveLocks++;
        public void RemoveMoveLock() => _moveLocks = Mathf.Max(0, _moveLocks - 1);

        public void AddRotateLock() => _rotateLocks++;
        public void RemoveRotateLock() => _rotateLocks = Mathf.Max(0, _rotateLocks - 1);

        public void AddJumpLock() => _jumpLocks++;
        public void RemoveJumpLock() => _jumpLocks = Mathf.Max(0, _jumpLocks - 1);

        #endregion

        #region Movement

        private void UpdateDesiredMovement()
        {
            Vector3 desired = Vector3.zero;

            if (CanMove && !_isRootMotionActive && _moveDirection.sqrMagnitude > MinDirectionSqrMagnitude)
            {
                desired = _moveDirection * _movementSpeed;
            }

            if (desired == DesiredMoveSpeed) return;

            DesiredMoveSpeed = desired;
            SpeedChanged?.Invoke(DesiredMoveSpeed);
        }

        private void ApplyHorizontalVelocity()
        {
            if (_overrideHorizontalVelocity.HasValue)
            {
                if (_isHorizontalVelocityOverrideBlending)
                {
                    _horizontalVelocityOverrideBlendElapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(_horizontalVelocityOverrideBlendElapsed / _horizontalVelocityOverrideBlendDuration);
                    Vector3 blendedVelocity = Vector3.Lerp(
                        _horizontalVelocityOverrideBlendStart,
                        DesiredMoveSpeed,
                        Mathf.SmoothStep(0f, 1f, t));
                    _velocity.x = blendedVelocity.x;
                    _velocity.z = blendedVelocity.z;

                    if (t >= 1f) ClearHorizontalVelocityOverride();
                }
                else
                {
                    _velocity.x = _overrideHorizontalVelocity.Value.x;
                    _velocity.z = _overrideHorizontalVelocity.Value.z;
                }
            }
            else
            {
                _velocity.x = DesiredMoveSpeed.x;
                _velocity.z = DesiredMoveSpeed.z;
            }
        }

        private void Move()
        {
            if (!_characterController) return;

            Vector3 displacement = _velocity * Time.deltaTime;

            if (_isRootMotionActive)
            {
                displacement += _pendingRootDelta;
                _lastAppliedRootDelta = _pendingRootDelta;
                _pendingRootDelta = Vector3.zero;
            }
            else
            {
                _lastAppliedRootDelta = Vector3.zero;
            }

            if (_isVerticalMotionOverrideActive)
            {
                displacement.y += _verticalMotionOverrideDelta;
                _verticalMotionOverrideDelta = 0f;
            }

            if (_pendingTopContactSeparationDirection.sqrMagnitude > MinDirectionSqrMagnitude)
            {
                displacement += _pendingTopContactSeparationDirection.normalized
                                * _topContactSeparationSpeed
                                * Time.deltaTime;
                _pendingTopContactSeparationDirection = Vector3.zero;
            }

            _characterController.Move(displacement);
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (!_preventStandingOnCharacters
                || hit.normal.y < MinTopContactNormalY
                || hit.moveDirection.y >= 0f) return;

            CharacterMovement otherMovement = hit.collider.GetComponentInParent<CharacterMovement>();
            if (otherMovement == null || otherMovement == this) return;

            Vector3 separationDirection = Vector3.ProjectOnPlane(
                transform.position - otherMovement.transform.position,
                Vector3.up);
            if (separationDirection.sqrMagnitude < MinDirectionSqrMagnitude)
            {
                separationDirection = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            }

            if (separationDirection.sqrMagnitude >= MinDirectionSqrMagnitude)
            {
                _pendingTopContactSeparationDirection = separationDirection.normalized;
            }
        }

        #endregion

        #region Rotation

        private void RotateToMovement()
        {
            if (!CanRotate) return;
            if (DesiredMoveSpeed.sqrMagnitude <= MinRotationSqrMagnitude) return;

            Quaternion targetRotation = Quaternion.LookRotation(DesiredMoveSpeed.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * _rotationSpeed);
        }

        #endregion

        #region Gravity

        private void ApplyGravity()
        {
            if (_isVerticalMotionOverrideActive)
            {
                _velocity.y = 0f;
                return;
            }

            if (_isGrounded && _velocity.y < 0f)
            {
                _velocity.y = GroundedStickForce;
            }

            _velocity.y += Physics.gravity.y * _gravityMultiplier * Time.deltaTime;
        }

        #endregion

        #region Grounding

        private void UpdateGrounded()
        {
            if (!_groundedTransform) return;

            bool wasGrounded = _isGrounded;
            bool isGrounded = Physics.CheckSphere(
                _groundedTransform.position,
                _groundedRadius,
                _groundLayer,
                QueryTriggerInteraction.Ignore);

            _isGrounded = isGrounded;

            if (_isGrounded != wasGrounded) IsGroundedChanged?.Invoke(_isGrounded);

            if (!isGrounded)
            {
                float currentY = _groundedTransform.position.y;
                if (!_isTrackingAirborneHeight)
                {
                    _airbornePeakY = currentY;
                    _isTrackingAirborneHeight = true;
                }
                else
                {
                    _airbornePeakY = Mathf.Max(_airbornePeakY, currentY);
                }
            }
            else
            {
                if (_hasInitializedGrounding && !wasGrounded && _isTrackingAirborneHeight)
                {
                    float fallHeight = Mathf.Max(0f, _airbornePeakY - _groundedTransform.position.y);
                    Landed?.Invoke(fallHeight);
                }

                _isTrackingAirborneHeight = false;
            }

            _hasInitializedGrounding = true;
        }

        #endregion

        #region Debug & Gizmos

        [FoldoutGroup("Debug")]
        [Button("Toggle Root Motion")]
        [EnableIf("@UnityEngine.Application.isPlaying")]
        private void DebugToggleRootMotion()
        {
            SetRootMotion(!_isRootMotionActive);
        }

        private void OnGUI()
        {
            if (!_debugMovement) return;

            GUI.Label(new Rect(12f, 12f, 220f, 24f), $"Root motion: {(_isRootMotionActive ? "on" : "off")}");
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!_groundedTransform) return;

            Gizmos.color = _isGrounded ? new Color(1f, 0.55f, 0f) : Color.yellow;
            Gizmos.DrawSphere(_groundedTransform.position, _groundedRadius);
        }

        private void OnDrawGizmos()
        {
            if (!_debugMovement) return;

            Gizmos.color = Color.red;
            Gizmos.DrawRay(transform.position, DesiredMoveSpeed);
            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(transform.position, _velocity);

            if (_isRootMotionActive && _lastAppliedRootDelta.sqrMagnitude > 0f)
            {
                Gizmos.color = Color.magenta;
                Vector3 rootVelocity = Time.deltaTime > 0f ? _lastAppliedRootDelta / Time.deltaTime : _lastAppliedRootDelta;
                Vector3 origin = transform.position + Vector3.up * 0.1f;
                Vector3 tip = origin + rootVelocity;

                Gizmos.DrawLine(origin, tip);

                Vector3 dir = rootVelocity.normalized;
                Vector3 right = Vector3.Cross(Vector3.up, dir) * 0.15f;
                Gizmos.DrawLine(tip, tip - dir * 0.25f + right);
                Gizmos.DrawLine(tip, tip - dir * 0.25f - right);
            }
        }
#endif

        #endregion
    }
}