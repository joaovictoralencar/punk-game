using Sirenix.OdinInspector;
using UnityEngine;
using PunkGame.Characters;
using PunkGame.Combat;
using PunkGame.Core.Combat;

namespace PunkGame.Enemies
{
    // Chomp-only code-driven lunge. The JumpStart/JumpEnd animation events are routed
    // exclusively to this component by AnimationEventRelay.
    [DefaultExecutionOrder(5)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterMovement))]
    public sealed class ChompLeap : MonoBehaviour, IEnemyAttackCondition
    {
        private const float MinDirectionSqrMagnitude = 0.0001f;
        private const float BlockedMinIntendedSpeed = 1f;
        private const float BlockedSpeedRatio = 0.2f;
        private const float BlockedTimeout = 0.1f;
        private const float LandingClearance = 0.05f;
        private const int LandingOverlapBufferSize = 64;

        private readonly Collider[] _landingOverlapBuffer = new Collider[LandingOverlapBufferSize];

        [FoldoutGroup("References")]
        [Required, SerializeField]
        private CharacterMovement _movement;

        [FoldoutGroup("References")]
        [SerializeField]
        private CharacterAttack _attack;

        [FoldoutGroup("References")]
        [SerializeField]
        private Health _health;

        [FoldoutGroup("References")]
        [SerializeField]
        private EnemyBrain _brain;

        [FoldoutGroup("References")]
        [SerializeField]
        private CharacterKnockback _knockback;

        [FoldoutGroup("References")]
        [SerializeField]
        private CharacterController _characterController;

        [FoldoutGroup("References")]
        [SerializeField]
        private AnimationEventRelay _animationEventRelay;

        [FoldoutGroup("Leap")]
        [SerializeField, MinValue(0f)]
        private float _lungeDistance = 2.5f;

        [FoldoutGroup("Leap")]
        [SerializeField, MinValue(0.05f)]
        private float _lungeDuration = 0.5f;

        [FoldoutGroup("Leap")]
        [Tooltip("Maximum angle, in degrees, that the leap can turn from its current forward direction.")]
        [SerializeField, MinValue(0f)]
        private float _maxTurnAngle = 60f;

        [FoldoutGroup("Leap")]
        [SerializeField]
        private AnimationCurve _lungeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [FoldoutGroup("Leap")]
        [Tooltip("Maximum height of the scripted vertical arc, in world units.")]
        [SerializeField, MinValue(0f)]
        private float _verticalHeight = 1.5f;

        [FoldoutGroup("Leap")]
        [Tooltip("Normalized height over the leap duration. Use a smooth up-then-down curve.")]
        [SerializeField]
        private AnimationCurve _verticalCurve = CreateDefaultVerticalCurve();

        [FoldoutGroup("Debug")]
        [SerializeField]
        private bool _debugLogs;

        [FoldoutGroup("Runtime")]
        [ShowInInspector, ReadOnly]
        public bool IsLeaping { get; private set; }

        private bool _locksHeld;
        private bool _hasBeenAirborne;
        private bool _endAfterMovement;
        private float _elapsed;
        private float _lastProgress;
        private float _lastVerticalOffset;
        private float _verticalCurveStart;
        private float _verticalStartY;
        private float _blockedTime;
        private float _currentIntendedSpeed;
        private Vector3 _direction;

        private void Reset()
        {
            CacheReferences();
        }

        private void Awake()
        {
            CacheReferences();
        }

        private void OnEnable()
        {
            if (_animationEventRelay != null)
            {
                _animationEventRelay.JumpStartRequested += JumpStart;
                _animationEventRelay.JumpEndRequested += JumpEnd;
            }

            if (_attack != null)
            {
                _attack.AttackEnded += OnAttackEnded;
            }

            if (_health != null)
            {
                _health.Damaged += OnDamaged;
                _health.Died += OnDied;
            }
        }

        private void OnDisable()
        {
            if (_animationEventRelay != null)
            {
                _animationEventRelay.JumpStartRequested -= JumpStart;
                _animationEventRelay.JumpEndRequested -= JumpEnd;
            }

            if (_attack != null)
            {
                _attack.AttackEnded -= OnAttackEnded;
            }

            if (_health != null)
            {
                _health.Damaged -= OnDamaged;
                _health.Died -= OnDied;
            }

            EndLeap(false);
        }

        private void OnDestroy()
        {
            EndLeap(false);
        }

        private void Update()
        {
            if (!IsLeaping) return;
            if (_endAfterMovement) return;

            CheckBlocked();
            if (!IsLeaping) return;

            if (Time.deltaTime <= 0f) return;

            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _lungeDuration);
            float progress = _lungeCurve != null ? _lungeCurve.Evaluate(t) : Mathf.Clamp01(t);
            float step = (progress - _lastProgress) * _lungeDistance;
            _lastProgress = progress;

            _currentIntendedSpeed = step / Time.deltaTime;
            _movement.SetHorizontalVelocityOverride(_direction * _currentIntendedSpeed);

            float verticalOffset = GetVerticalOffset(t);
            float currentVerticalOffset = transform.position.y - _verticalStartY;
            float verticalStep = verticalOffset - currentVerticalOffset;
            if (!_movement.IsGrounded)
            {
                _hasBeenAirborne = true;
            }
            else if (_hasBeenAirborne && verticalOffset < _lastVerticalOffset)
            {
                EndLeap(true);
                return;
            }

            _lastVerticalOffset = verticalOffset;
            _movement.SetVerticalMotionOverride(verticalStep);

            if (t >= 1f)
            {
                _endAfterMovement = true;
            }
        }

        private void LateUpdate()
        {
            if (!_endAfterMovement) return;

            _endAfterMovement = false;
            EndLeap(true);
        }

        /// <summary>Called by the Chomp-only JumpStart animation event.</summary>
        public void JumpStart()
        {
            if (!isActiveAndEnabled || _movement == null) return;
            if (_attack != null && !_attack.IsAttacking) return;
            if (IsLeaping) return;

            Transform target = _brain != null ? _brain.Target : null;
            if (!CanAttack(target))
            {
                if (_attack != null) _attack.Cancel();
                return;
            }

            _direction = GetLungeDirection(target);

            _movement.AddMoveLock();
            _movement.AddRotateLock();
            _locksHeld = true;

            _movement.SetRotationImmediate(_direction);
            _elapsed = 0f;
            _lastProgress = 0f;
            _lastVerticalOffset = 0f;
            _hasBeenAirborne = !_movement.IsGrounded;
            _endAfterMovement = false;
            _verticalStartY = transform.position.y;
            _verticalCurveStart = _verticalCurve != null ? _verticalCurve.Evaluate(0f) : 0f;
            _movement.SetVerticalMotionOverride(0f);
            IsLeaping = true;
            _blockedTime = 0f;
            _currentIntendedSpeed = 0f;

            if (_debugLogs)
            {
                Debug.Log($"[ChompLeap] {name} leap started toward {_direction}.", this);
            }
        }

        /// <summary>Called by the Chomp-only JumpEnd animation event.</summary>
        public void JumpEnd()
        {
            if (IsLeaping)
            {
                EndLeap(true);
            }
        }

        private void CacheReferences()
        {
            if (_movement == null) _movement = GetComponent<CharacterMovement>();
            if (_attack == null) _attack = GetComponent<CharacterAttack>();
            if (_health == null) _health = GetComponent<Health>();
            if (_brain == null) _brain = GetComponent<EnemyBrain>();
            if (_knockback == null) _knockback = GetComponent<CharacterKnockback>();
            if (_characterController == null) _characterController = GetComponent<CharacterController>();
            if (_animationEventRelay == null) _animationEventRelay = GetComponentInChildren<AnimationEventRelay>(true);
        }

        public bool CanAttack(Transform target)
        {
            if (!isActiveAndEnabled || _characterController == null) return false;

            Vector3 direction = GetLungeDirection(target);
            return direction.sqrMagnitude >= MinDirectionSqrMagnitude
                   && HasClearLandingSpot(direction);
        }

        private static AnimationCurve CreateDefaultVerticalCurve()
        {
            return new AnimationCurve(
                new Keyframe(0f, 0f, 0f, 4f),
                new Keyframe(0.5f, 1f, 0f, 0f),
                new Keyframe(1f, 0f, -4f, 0f));
        }

        private float GetVerticalOffset(float normalizedProgress)
        {
            float normalizedHeight = _verticalCurve != null
                ? _verticalCurve.Evaluate(normalizedProgress) - _verticalCurveStart
                : Mathf.Sin(Mathf.PI * normalizedProgress);

            return normalizedHeight * _verticalHeight;
        }

        private Vector3 GetLungeDirection(Transform target)
        {
            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            if (forward.sqrMagnitude < MinDirectionSqrMagnitude)
            {
                return Vector3.zero;
            }

            forward.Normalize();
            if (target != null)
            {
                Vector3 toTarget = Vector3.ProjectOnPlane(target.position - transform.position, Vector3.up);
                if (toTarget.sqrMagnitude >= MinDirectionSqrMagnitude)
                {
                    Vector3 targetDirection = toTarget.normalized;
                    float maxTurnRadians = Mathf.Deg2Rad * Mathf.Max(0f, _maxTurnAngle);
                    return Vector3.RotateTowards(forward, targetDirection, maxTurnRadians, 0f).normalized;
                }
            }

            return forward;
        }

        private bool HasClearLandingSpot(Vector3 direction)
        {
            Transform controllerTransform = _characterController.transform;
            Vector3 scale = controllerTransform.lossyScale;
            float horizontalScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            float radius = (_characterController.radius + _characterController.skinWidth) * horizontalScale
                           + LandingClearance;
            float height = Mathf.Max(_characterController.height * Mathf.Abs(scale.y), radius * 2f);
            float halfSegment = Mathf.Max(0f, height * 0.5f - radius);
            Vector3 center = controllerTransform.TransformPoint(_characterController.center)
                             + direction * _lungeDistance;
            Vector3 bottom = center - Vector3.up * halfSegment;
            Vector3 top = center + Vector3.up * halfSegment;

            int overlapCount = Physics.OverlapCapsuleNonAlloc(
                bottom,
                top,
                radius,
                _landingOverlapBuffer,
                ~0,
                QueryTriggerInteraction.Ignore);

            if (overlapCount == _landingOverlapBuffer.Length) return false;

            for (int i = 0; i < overlapCount; i++)
            {
                Collider collider = _landingOverlapBuffer[i];
                if (collider == null) continue;

                EnemyBrain otherBrain = collider.GetComponentInParent<EnemyBrain>();
                if (otherBrain != null && otherBrain != _brain) return false;
            }

            return true;
        }

        private void CheckBlocked()
        {
            if (_movement == null) return;

            float actualSpeed = _movement.RealHorizontalVelocity.magnitude;
            bool blocked = _currentIntendedSpeed > BlockedMinIntendedSpeed
                           && actualSpeed < _currentIntendedSpeed * BlockedSpeedRatio;

            _blockedTime = blocked ? _blockedTime + Time.deltaTime : 0f;
            if (_blockedTime >= BlockedTimeout)
            {
                EndLeap(true);
            }
        }

        private void OnDamaged(DamageInfo info)
        {
            if (!IsLeaping) return;

            bool preservingKnockback = info.Knockback > 0f
                                       && info.HitDirection.sqrMagnitude >= MinDirectionSqrMagnitude
                                       && (_attack == null
                                           || !_attack.IsAttacking
                                           || _attack.CanBeInterruptedBy(info.Strength));

            EndLeap(false, preservingKnockback);
        }

        private void OnDied()
        {
            bool preservingKnockback = _knockback != null && _knockback.IsKnockedBack;
            EndLeap(false, preservingKnockback);
        }

        private void OnAttackEnded(bool _)
        {
            EndLeap(false);
        }

        private void EndLeap(bool clearVelocity, bool preserveKnockback = false)
        {
            if (!IsLeaping)
            {
                if (_locksHeld)
                {
                    RemoveLocks();
                }

                if (_movement != null)
                {
                    _movement.ClearVerticalMotionOverride();
                }

                return;
            }

            IsLeaping = false;
            _endAfterMovement = false;
            _elapsed = 0f;
            _lastProgress = 0f;
            _blockedTime = 0f;
            _currentIntendedSpeed = 0f;

            if (_movement != null)
            {
                _movement.ClearVerticalMotionOverride();
            }

            if (_locksHeld)
            {
                RemoveLocks();
            }

            if (clearVelocity && _movement != null)
            {
                if (preserveKnockback)
                {
                    // Keep CharacterKnockback's override in control.
                }
                else
                {
                    _movement.ClearHorizontalVelocityOverride();
                }
            }
            else if (_movement != null && !preserveKnockback)
            {
                _movement.ClearHorizontalVelocityOverride();
            }
        }

        private void RemoveLocks()
        {
            if (!_locksHeld) return;

            _locksHeld = false;
            if (_movement != null)
            {
                _movement.RemoveMoveLock();
                _movement.RemoveRotateLock();
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!IsLeaping) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(transform.position, _direction * _lungeDistance);
        }
#endif
    }
}
