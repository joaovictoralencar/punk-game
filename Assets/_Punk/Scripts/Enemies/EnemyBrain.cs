using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using PunkGame.Combat;
using PunkGame.Core.Combat;
using PunkGame.Player;

namespace PunkGame.Enemies
{
    // Unity-facing command API and composition root. Keep game-specific orchestration here;
    // the state machine and target-sense implementations remain replaceable plain C# objects.
    [DefaultExecutionOrder(0)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyAIMovement), typeof(CharacterAttack))]
    public class EnemyBrain : MonoBehaviour, IEnemyCommandReceiver
    {
        [FoldoutGroup("References")]
        [SerializeField]
        private EnemyAIMovement _movement;

        [FoldoutGroup("References")]
        [SerializeField]
        private CharacterAttack _attack;

        [FoldoutGroup("References")]
        [Tooltip("Optional. The brain stops making decisions when this enemy dies.")]
        [SerializeField]
        private Health _health;

        [FoldoutGroup("Targeting")]
        [Tooltip("Optional initial target. When empty, the scene PlayerController is used.")]
        [SerializeField]
        private Health _initialTarget;

        [FoldoutGroup("Targeting")]
        [SerializeField, MinValue(0f)]
        private float _sightRange = 12f;

        [FoldoutGroup("Targeting")]
        [SerializeField, MinValue(0f)]
        private float _loseRange = 18f;

        [FoldoutGroup("Attack")]
        [SerializeField, MinValue(0f)]
        private float _attackRange = 2f;

        [FoldoutGroup("Attack")]
        [SerializeField, MinValue(0f)]
        private float _leashRange = 3f;

        [FoldoutGroup("Attack")]
        [SerializeField, Range(1f, 180f)]
        private float _facingAngle = 30f;

        [FoldoutGroup("Attack")]
        [SerializeField, MinValue(-1)]
        private int _maxComboSteps = 1;

        [FoldoutGroup("Attack")]
        [SerializeField, MinValue(0f)]
        private float _attackCooldown = 1f;

        [FoldoutGroup("Attack")]
        [SerializeField, MinValue(0f)]
        private float _cooldownVariance = 0.5f;

        [FoldoutGroup("Debug")]
        [SerializeField]
        private bool _debugLogs;

        [FoldoutGroup("Runtime")]
        [ShowInInspector, ReadOnly]
        public EnemyState State => _stateMachine != null ? _stateMachine.State : EnemyState.Patrol;

        [FoldoutGroup("Runtime")]
        [ShowInInspector, ReadOnly]
        public Transform Target => _stateMachine != null ? _stateMachine.Target : null;

        [FoldoutGroup("Runtime")]
        [ShowInInspector, ReadOnly]
        public float TargetDistance => _stateMachine != null
            ? _stateMachine.TargetDistance
            : float.PositiveInfinity;

        [FoldoutGroup("Runtime")]
        [ShowInInspector, ReadOnly]
        public float PlayerDistance { get; private set; } = float.PositiveInfinity;

        private EnemyStateMachine _stateMachine;
        private IEnemyTargetSense _targetSense;
        private IEnemyAttackCondition[] _attackConditions = Array.Empty<IEnemyAttackCondition>();
        private Transform _distanceTarget;
        private Transform _lastObservedTarget;
        private bool _behaviorPaused;

        public event Action<Transform> TargetSpotted;

        private void Reset()
        {
            CacheReferences();
        }

        private void Awake()
        {
            CacheReferences();
            CacheAttackConditions();
            _distanceTarget = ResolveDefaultTarget();
            CreateStateMachine();
        }

        private void OnEnable()
        {
            if (_stateMachine != null) return;
            if (_distanceTarget == null) _distanceTarget = ResolveDefaultTarget();
            CreateStateMachine();
        }

        private void OnDisable()
        {
            if (_stateMachine != null)
            {
                _stateMachine.Dispose();
                _stateMachine = null;
            }

            _lastObservedTarget = null;
            _behaviorPaused = false;
        }

        private void Update()
        {
            if (_health != null && !_health.IsAlive)
            {
                PlayerDistance = float.PositiveInfinity;
                return;
            }

            if (!_behaviorPaused) _stateMachine?.Tick();
            UpdatePlayerDistance();

            if (_behaviorPaused) return;

            Transform target = _stateMachine != null ? _stateMachine.Target : null;
            if (target != null && target != _lastObservedTarget)
            {
                TargetSpotted?.Invoke(target);
            }

            _lastObservedTarget = target;
        }
        
        /// <summary>Injects the player after it spawns and rebuilds the default sense.</summary>
        public void SetDefaultTarget(Transform target)
        {
            _distanceTarget = target;
            if (_targetSense == null) _stateMachine?.SetSense(CreateDefaultSense());
        }

        public void SetBehaviorPaused(bool paused) => _behaviorPaused = paused;

        /// <summary>Assigns a target directly, bypassing autonomous sensing until cleared.</summary>
        public void Engage(Transform target)
        {
            EnsureStateMachine();
            _stateMachine.SetTarget(target);
        }

        /// <summary>Clears the command target and resumes autonomous sensing.</summary>
        public void ClearTarget()
        {
            EnsureStateMachine();
            _stateMachine.ClearTarget();
        }

        /// <summary>Clears any command target and resumes patrol.</summary>
        public void ReturnToPatrol()
        {
            EnsureStateMachine();
            _stateMachine.ReturnToPatrol();
        }

        /// <summary>Replaces the default sense with another implementation or a package adapter.</summary>
        public void SetTargetSense(IEnemyTargetSense sense)
        {
            _targetSense = sense;
            EnsureStateMachine();
            _stateMachine.SetSense(sense);
        }

        private void CacheReferences()
        {
            if (_movement == null) _movement = GetComponent<EnemyAIMovement>();
            if (_attack == null) _attack = GetComponent<CharacterAttack>();
            if (_health == null) _health = GetComponent<Health>();
        }

        private void EnsureStateMachine()
        {
            if (_stateMachine != null) return;
            CacheReferences();
            CreateStateMachine();
        }

        private void CreateStateMachine()
        {
            if (_stateMachine != null || _movement == null || _attack == null) return;

            IEnemyTargetSense sense = _targetSense ?? CreateDefaultSense();
            _stateMachine = new EnemyStateMachine(
                transform,
                _movement,
                _attack,
                _attackConditions,
                _health,
                sense,
                _attackRange,
                _leashRange,
                _facingAngle,
                _maxComboSteps,
                _attackCooldown,
                _cooldownVariance,
                _debugLogs);
        }

        private void CacheAttackConditions()
        {
            MonoBehaviour[] components = GetComponents<MonoBehaviour>();
            List<IEnemyAttackCondition> conditions = new List<IEnemyAttackCondition>();
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] is IEnemyAttackCondition condition)
                {
                    conditions.Add(condition);
                }
            }

            _attackConditions = conditions.ToArray();
        }

        private IEnemyTargetSense CreateDefaultSense()
        {
            if (_distanceTarget == null) _distanceTarget = ResolveDefaultTarget();
            return new EnemyVisionSense(transform, _distanceTarget, _sightRange, _loseRange);
        }

        private Transform ResolveDefaultTarget()
        {
            Health target = _initialTarget;
            if (target == null)
            {
                PlayerController player = FindAnyObjectByType<PlayerController>();
                if (player != null) target = player.GetComponent<Health>();
            }

            return target != null ? target.transform : null;
        }

        private void UpdatePlayerDistance()
        {
            Transform target = _stateMachine != null && _stateMachine.Target != null
                ? _stateMachine.Target
                : _distanceTarget;
            PlayerDistance = target != null && target.gameObject.activeInHierarchy
                ? FlatDistance(transform.position, target.position)
                : float.PositiveInfinity;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            Vector3 difference = b - a;
            difference.y = 0f;
            return difference.magnitude;
        }

        private void OnValidate()
        {
            _loseRange = Mathf.Max(_loseRange, _sightRange);
            _leashRange = Mathf.Max(_leashRange, _attackRange);
        }
    }
}
