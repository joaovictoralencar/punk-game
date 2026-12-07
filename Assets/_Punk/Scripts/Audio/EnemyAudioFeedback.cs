using System.Collections;
using Ami.BroAudio;
using Sirenix.OdinInspector;
using UnityEngine;
using PunkGame.Characters;
using PunkGame.Core.Combat;
using PunkGame.Enemies;
using PunkGame.VFX;

namespace PunkGame.Audio
{
    [DisallowMultipleComponent]
    public sealed class EnemyAudioFeedback : MonoBehaviour
    {
        [FoldoutGroup("References")]
        [SerializeField]
        private Health _health;

        [FoldoutGroup("References")]
        [SerializeField]
        private CharacterFootsteps _footsteps;

        [FoldoutGroup("References")]
        [SerializeField]
        private AnimationEventRelay _animationEventRelay;

        [FoldoutGroup("References")]
        [SerializeField]
        private EnemyDeath _enemyDeath;

        [FoldoutGroup("References")]
        [SerializeField]
        private EnemyBrain _enemyBrain;

        [FoldoutGroup("Audio Players")]
        [SerializeField]
        private ConfigurableSoundSource _hitReactionPlayer;

        [FoldoutGroup("Audio Players")]
        [SerializeField]
        private ConfigurableSoundSource _deathSparkPlayer;

        [FoldoutGroup("Audio Players")]
        [SerializeField]
        private ConfigurableSoundSource _deathExplosionPlayer;

        [FoldoutGroup("Audio Players")]
        [SerializeField]
        private ConfigurableSoundSource _alertPlayer;

        [FoldoutGroup("Audio Players")]
        [SerializeField]
        private ConfigurableSoundSource _idlePlayer;

        [FoldoutGroup("Audio Players")]
        [SerializeField]
        private ConfigurableSoundSource _enemyAttackPlayer;

        [FoldoutGroup("Audio Players")]
        [SerializeField]
        private ConfigurableSoundSource _enemyWalkExtraPlayer;

        [FoldoutGroup("Audio Players")]
        [SerializeField, Required]
        private ConfigurableSoundSource _footstepPlayer;

        [FoldoutGroup("Enemy Sounds")]
        [SerializeField, Required]
        private FootstepAudioProfile _footstepAudioProfile;

        [FoldoutGroup("Sounds")]
        [SerializeField]
        private SoundID _hitReaction;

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
        [SerializeField, MinValue(0f)]
        private float _nearPlayerSoundRange = 12f;

        [FoldoutGroup("Enemy Sounds")]
        [SerializeField]
        private SoundID _enemyAttackSound;

        [FoldoutGroup("Enemy Sounds")]
        [SerializeField]
        private SoundID _enemyWalkExtraSound;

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
            ConfigureSoundPlayers();
            ValidateFootstepAudioConfiguration();
        }

        private void OnEnable()
        {
            if (_health != null)
            {
                _health.Damaged += OnDamaged;
                _health.Died += OnDied;
            }

            if (_footsteps != null) _footsteps.FootstepEmitted += OnFootstepEmitted;
            if (_animationEventRelay != null)
            {
                _animationEventRelay.ChompEmitted += OnChompEmitted;
                _animationEventRelay.AttackSoundRequested += OnEnemyAttackSound;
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

            if (_footsteps != null) _footsteps.FootstepEmitted -= OnFootstepEmitted;
            if (_animationEventRelay != null)
            {
                _animationEventRelay.ChompEmitted -= OnChompEmitted;
                _animationEventRelay.AttackSoundRequested -= OnEnemyAttackSound;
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
            if (_footsteps == null) _footsteps = GetComponent<CharacterFootsteps>();
            if (_animationEventRelay == null) _animationEventRelay = GetComponentInChildren<AnimationEventRelay>(true);
            if (_enemyDeath == null) _enemyDeath = GetComponent<EnemyDeath>();
            if (_enemyBrain == null) _enemyBrain = GetComponent<EnemyBrain>();
        }

        private void ConfigureSoundPlayers()
        {
            SetSound(_hitReactionPlayer, _hitReaction);
            SetSound(_deathSparkPlayer, _deathSpark);
            SetSound(_deathExplosionPlayer, _deathExplosion);
            SetSound(_alertPlayer, _alertSound);
            SetSound(_idlePlayer, _idleSound);
            SetSound(_enemyAttackPlayer, _enemyAttackSound);
            SetSound(_enemyWalkExtraPlayer, _enemyWalkExtraSound);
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

            if (IsNearPlayer) PlayFollowingTransform(_idleSound, _idlePlayer);
            ScheduleNextIdleSound();
        }

        private void OnDamaged(DamageInfo info)
        {
            if (_health != null && !_health.IsAlive && _deathExplosion.IsValid()) return;
            PlayAtPosition(_hitReaction, _hitReactionPlayer, info.HitPoint);
        }

        private void OnDied()
        {
            PlayAtPosition(_deathSpark, _deathSparkPlayer, transform.position);
        }

        private void OnDeathExplosionSpawned(Vector3 position)
        {
            PlayAtPosition(_deathExplosion, _deathExplosionPlayer, position);
        }

        private void OnFootstepEmitted(Vector3 position, SurfaceDefinition surface)
        {
            if (!IsNearPlayer) return;
            if (_footstepAudioProfile == null || _footstepPlayer == null) return;
            if (!_footstepAudioProfile.TryGetSound(surface, out SoundID sound)) return;

            _footstepPlayer.SetSound(sound);
            _footstepPlayer.Play(position);
        }

        private void ValidateFootstepAudioConfiguration()
        {
            if (_footstepPlayer == null)
            {
                Debug.LogError($"{nameof(EnemyAudioFeedback)} requires a footstep audio source.", this);
            }

            if (_footstepAudioProfile == null)
            {
                Debug.LogError($"{nameof(EnemyAudioFeedback)} requires a footstep audio profile.", this);
            }
        }

        private void OnChompEmitted()
        {
            if (!IsNearPlayer) return;
            PlayFollowingTransform(_enemyWalkExtraSound, _enemyWalkExtraPlayer);
        }

        private void OnEnemyAttackSound()
        {
            if (!IsNearPlayer) return;
            PlayFollowingTransform(_enemyAttackSound, _enemyAttackPlayer);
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
                PlayFollowingTransform(_alertSound, _alertPlayer);
            }

            _alertSoundRoutine = null;
        }

        private void ScheduleNextIdleSound()
        {
            float minimum = Mathf.Max(0f, _idleSoundInterval.x);
            float maximum = Mathf.Max(minimum, _idleSoundInterval.y);
            _nextIdleSoundTime = Time.time + Random.Range(minimum, maximum);
        }

        private static void SetSound(ConfigurableSoundSource player, SoundID sound)
        {
            if (player != null) player.SetSound(sound);
        }

        private void PlayAtPosition(SoundID sound, ConfigurableSoundSource player, Vector3 position)
        {
            if (sound.IsValid() && player != null) player.Play(position);
        }

        private void PlayFollowingTransform(SoundID sound, ConfigurableSoundSource player)
        {
            if (sound.IsValid() && player != null) player.Play(transform);
        }

        private bool IsNearPlayer =>
            _enemyBrain != null
            && _enemyBrain.Target != null
            && _enemyBrain.TargetDistance <= _nearPlayerSoundRange;
    }
}
