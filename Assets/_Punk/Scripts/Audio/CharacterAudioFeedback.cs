using System.Collections;
using Ami.BroAudio;
using Sirenix.OdinInspector;
using UnityEngine;
using PunkGame.Characters;
using PunkGame.Combat;
using PunkGame.Core.Combat;
using PunkGame.Enemies;

namespace PunkGame.Audio
{
    [DisallowMultipleComponent]
    public sealed class CharacterAudioFeedback : MonoBehaviour
    {
        [FoldoutGroup("References")]
        [SerializeField]
        private Health _health;

        [FoldoutGroup("References")]
        [SerializeField]
        private CharacterMovement _movement;

        [FoldoutGroup("References")]
        [SerializeField]
        private CharacterFootsteps _footsteps;

        [FoldoutGroup("References")]
        [SerializeField]
        private CharacterDodge _dodge;

        [FoldoutGroup("References")]
        [SerializeField]
        private CharacterAttack _attack;

        [FoldoutGroup("References")]
        [SerializeField]
        private EnemyDeath _enemyDeath;

        [FoldoutGroup("References")]
        [SerializeField]
        private EnemyBrain _enemyBrain;

        [FoldoutGroup("Sounds")]
        [SerializeField]
        private SoundID _hitReaction;

        [FoldoutGroup("Sounds")]
        [SerializeField]
        private SoundID _jump;

        [FoldoutGroup("Sounds")]
        [SerializeField]
        private SoundID _landing;

        [FoldoutGroup("Sounds")]
        [SerializeField]
        private SoundID _dodgeSound;

        [FoldoutGroup("Sounds")]
        [SerializeField]
        private SoundID _attackVoice;

        [FoldoutGroup("Sounds")]
        [SerializeField]
        private SoundID _attackSwing;

        [FoldoutGroup("Sounds")]
        [SerializeField]
        private SoundID _deathSpark;

        [FoldoutGroup("Sounds")]
        [SerializeField]
        private SoundID _deathExplosion;

        [FoldoutGroup("Enemy Sounds")]
        [SerializeField]
        private SoundID _alertSound;

        [FoldoutGroup("Enemy Sounds")]
        [SerializeField, MinValue(0f)]
        private float _alertSoundDelay = 0.2f;

        [FoldoutGroup("Enemy Sounds")]
        [SerializeField]
        private SoundID _idleSound;

        [FoldoutGroup("Enemy Sounds")]
        [SerializeField, MinMaxSlider(0f, 60f)]
        private Vector2 _idleSoundInterval = new Vector2(8f, 14f);

        [FoldoutGroup("Enemy Sounds")]
        [SerializeField]
        private SoundID _enemyAttackSound;

        [FoldoutGroup("Enemy Sounds")]
        [SerializeField]
        private SoundID _footstepSound;

        private Coroutine _alertSoundRoutine;
        private bool _wasPatrolling;
        private float _nextIdleSoundTime;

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
            if (_health != null)
            {
                _health.Damaged += OnDamaged;
                _health.Died += OnDied;
            }

            if (_movement != null)
            {
                _movement.Jumped += OnJumped;
                _movement.Landed += OnLanded;
            }

            if (_footsteps != null) _footsteps.FootstepEmitted += OnFootstepEmitted;
            if (_dodge != null) _dodge.Dodged += OnDodged;
            if (_attack != null)
            {
                _attack.AttackVoiceRequested += OnAttackVoice;
                _attack.SwordWhooshRequested += OnSwordWhoosh;
                _attack.AttackSoundRequested += OnEnemyAttackSound;
            }
            if (_enemyDeath != null) _enemyDeath.DeathExplosionSpawned += OnDeathExplosionSpawned;
            if (_enemyBrain != null) _enemyBrain.TargetSpotted += OnTargetSpotted;
        }

        private void OnDisable()
        {
            if (_health != null)
            {
                _health.Damaged -= OnDamaged;
                _health.Died -= OnDied;
            }

            if (_movement != null)
            {
                _movement.Jumped -= OnJumped;
                _movement.Landed -= OnLanded;
            }

            if (_footsteps != null) _footsteps.FootstepEmitted -= OnFootstepEmitted;
            if (_dodge != null) _dodge.Dodged -= OnDodged;
            if (_attack != null)
            {
                _attack.AttackVoiceRequested -= OnAttackVoice;
                _attack.SwordWhooshRequested -= OnSwordWhoosh;
                _attack.AttackSoundRequested -= OnEnemyAttackSound;
            }
            if (_enemyDeath != null) _enemyDeath.DeathExplosionSpawned -= OnDeathExplosionSpawned;
            if (_enemyBrain != null) _enemyBrain.TargetSpotted -= OnTargetSpotted;

            if (_alertSoundRoutine != null)
            {
                StopCoroutine(_alertSoundRoutine);
                _alertSoundRoutine = null;
            }

            _wasPatrolling = false;
        }

        private void CacheReferences()
        {
            if (_health == null) _health = GetComponent<Health>();
            if (_movement == null) _movement = GetComponent<CharacterMovement>();
            if (_footsteps == null) _footsteps = GetComponent<CharacterFootsteps>();
            if (_dodge == null) _dodge = GetComponent<CharacterDodge>();
            if (_attack == null) _attack = GetComponent<CharacterAttack>();
            if (_enemyDeath == null) _enemyDeath = GetComponent<EnemyDeath>();
            if (_enemyBrain == null) _enemyBrain = GetComponent<EnemyBrain>();
        }

        private void Update()
        {
            if (_enemyBrain == null || !_idleSound.IsValid()) return;

            if (_enemyBrain.State != EnemyState.Patrol)
            {
                _wasPatrolling = false;
                return;
            }

            if (!_wasPatrolling)
            {
                _wasPatrolling = true;
                ScheduleNextIdleSound();
                return;
            }

            if (Time.time < _nextIdleSoundTime) return;

            PlayFollowingTransform(_idleSound);
            ScheduleNextIdleSound();
        }

        private void OnDamaged(DamageInfo info)
        {
            if (_health != null && !_health.IsAlive && _deathExplosion.IsValid()) return;
            PlayAtPosition(_hitReaction, info.HitPoint);
        }

        private void OnDied()
        {
            PlayAtPosition(_deathSpark, transform.position);
        }

        private void OnDeathExplosionSpawned(Vector3 position)
        {
            PlayAtPosition(_deathExplosion, position);
        }

        private void OnJumped()
        {
            PlayFollowingTransform(_jump);
        }

        private void OnLanded(float fallHeight)
        {
            if (_movement == null || fallHeight <= _movement.LandingEffectsFallHeightThreshold) return;

            PlayAtPosition(_landing, transform.position);
        }

        private void OnFootstepEmitted(Vector3 position)
        {
            PlayAtPosition(_footstepSound, position);
        }

        private void OnDodged(Vector3 _)
        {
            PlayFollowingTransform(_dodgeSound);
        }

        private void OnAttackVoice()
        {
            PlayFollowingTransform(_attackVoice);
        }

        private void OnSwordWhoosh()
        {
            PlayFollowingTransform(_attackSwing);
        }

        private void OnEnemyAttackSound()
        {
            PlayFollowingTransform(_enemyAttackSound);
        }

        private void OnTargetSpotted(Transform _)
        {
            if (!_alertSound.IsValid()) return;

            if (_alertSoundRoutine != null) StopCoroutine(_alertSoundRoutine);
            _alertSoundRoutine = StartCoroutine(PlayAlertSoundAfterDelay());
        }

        private IEnumerator PlayAlertSoundAfterDelay()
        {
            if (_alertSoundDelay > 0f) yield return new WaitForSeconds(_alertSoundDelay);

            if (isActiveAndEnabled && (_health == null || _health.IsAlive))
            {
                PlayFollowingTransform(_alertSound);
            }

            _alertSoundRoutine = null;
        }

        private void ScheduleNextIdleSound()
        {
            float minimum = Mathf.Max(0f, _idleSoundInterval.x);
            float maximum = Mathf.Max(minimum, _idleSoundInterval.y);
            _nextIdleSoundTime = Time.time + Random.Range(minimum, maximum);
        }

        private void PlayAtPosition(SoundID sound, Vector3 position)
        {
            if (sound.IsValid()) BroAudio.Play(sound, position);
        }

        private void PlayFollowingTransform(SoundID sound)
        {
            if (sound.IsValid()) BroAudio.Play(sound, transform);
        }
    }
}
