using Sirenix.OdinInspector;
using UnityEngine;
using PunkGame.Characters;
using PunkGame.Core.Combat;

namespace PunkGame.Enemies
{
    [DisallowMultipleComponent]
    public sealed class ChompAlert : MonoBehaviour
    {
        private static readonly int AlertHash = Animator.StringToHash("Alert");
        private const float MinDirectionSqrMagnitude = 0.0001f;

        [FoldoutGroup("References")]
        [SerializeField]
        private EnemyBrain _brain;

        [FoldoutGroup("References")]
        [SerializeField]
        private CharacterMovement _movement;

        [FoldoutGroup("References")]
        [SerializeField]
        private Animator _animator;

        [FoldoutGroup("References")]
        [SerializeField]
        private Health _health;

        [FoldoutGroup("References")]
        [SerializeField]
        private AnimationEventRelay _animationEventRelay;

        [FoldoutGroup("Alert")]
        [Tooltip("Failsafe in case the AlertEnd animation event is not reached.")]
        [SerializeField, MinValue(0.1f)]
        private float _alertEndTimeout = 2f;

        private bool _isAlerting;
        private bool _movementLocksHeld;
        private float _alertEndDeadline;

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
            if (_animationEventRelay != null) _animationEventRelay.AlertEndRequested += OnAlertAnimationEnd;
            if (_brain != null) _brain.TargetSpotted += OnTargetSpotted;
            if (_health != null)
            {
                _health.Damaged += OnDamaged;
                _health.Died += OnDied;
            }
        }

        private void OnDisable()
        {
            if (_animationEventRelay != null) _animationEventRelay.AlertEndRequested -= OnAlertAnimationEnd;
            if (_brain != null) _brain.TargetSpotted -= OnTargetSpotted;
            if (_health != null)
            {
                _health.Damaged -= OnDamaged;
                _health.Died -= OnDied;
            }

            EndAlert();
        }

        private void Update()
        {
            if (!_isAlerting || Time.time < _alertEndDeadline) return;

            Debug.LogWarning($"[{nameof(ChompAlert)}] {name} released its alert lock because the AlertEnd event did not arrive.", this);
            EndAlert();
        }

        public void OnAlertAnimationEnd()
        {
            EndAlert();
        }

        private void CacheReferences()
        {
            if (_brain == null) _brain = GetComponent<EnemyBrain>();
            if (_movement == null) _movement = GetComponent<CharacterMovement>();
            if (_animator == null) _animator = GetComponentInChildren<Animator>(true);
            if (_health == null) _health = GetComponent<Health>();
            if (_animationEventRelay == null) _animationEventRelay = GetComponentInChildren<AnimationEventRelay>(true);
        }

        private void OnTargetSpotted(Transform target)
        {
            if (_isAlerting || _brain == null || _movement == null || _animator == null) return;

            _isAlerting = true;
            _alertEndDeadline = Time.time + _alertEndTimeout;
            _movement.AddMoveLock();
            _movement.AddRotateLock();
            _movementLocksHeld = true;
            _movement.SetMoveDirection(Vector3.zero);

            Vector3 direction = Vector3.ProjectOnPlane(target.position - transform.position, Vector3.up);
            if (direction.sqrMagnitude > MinDirectionSqrMagnitude)
            {
                _movement.SetRotationImmediate(direction);
            }

            _brain.SetBehaviorPaused(true);
            _animator.ResetTrigger(AlertHash);
            _animator.SetTrigger(AlertHash);
        }

        private void OnDamaged(DamageInfo _) => EndAlert();
        private void OnDied() => EndAlert();

        private void EndAlert()
        {
            if (!_isAlerting && !_movementLocksHeld) return;

            _isAlerting = false;
            if (_brain != null) _brain.SetBehaviorPaused(false);

            if (!_movementLocksHeld) return;
            _movementLocksHeld = false;

            if (_movement != null)
            {
                _movement.RemoveMoveLock();
                _movement.RemoveRotateLock();
            }
        }
    }
}
