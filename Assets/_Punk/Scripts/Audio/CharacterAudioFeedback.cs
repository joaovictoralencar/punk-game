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
        private CharacterDodge _dodge;

        [FoldoutGroup("References")]
        [SerializeField]
        private CharacterAttack _attack;

        [FoldoutGroup("References")]
        [SerializeField]
        private EnemyDeath _enemyDeath;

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
        private SoundID _attackSwing;

        [FoldoutGroup("Sounds")]
        [SerializeField]
        private SoundID _deathSpark;

        [FoldoutGroup("Sounds")]
        [SerializeField]
        private SoundID _deathExplosion;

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

            if (_dodge != null) _dodge.Dodged += OnDodged;
            if (_attack != null) _attack.AttackStarted += OnAttackStarted;
            if (_enemyDeath != null) _enemyDeath.DeathExplosionSpawned += OnDeathExplosionSpawned;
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

            if (_dodge != null) _dodge.Dodged -= OnDodged;
            if (_attack != null) _attack.AttackStarted -= OnAttackStarted;
            if (_enemyDeath != null) _enemyDeath.DeathExplosionSpawned -= OnDeathExplosionSpawned;
        }

        private void CacheReferences()
        {
            if (_health == null) _health = GetComponent<Health>();
            if (_movement == null) _movement = GetComponent<CharacterMovement>();
            if (_dodge == null) _dodge = GetComponent<CharacterDodge>();
            if (_attack == null) _attack = GetComponent<CharacterAttack>();
            if (_enemyDeath == null) _enemyDeath = GetComponent<EnemyDeath>();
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

        private void OnDodged(Vector3 _)
        {
            PlayFollowingTransform(_dodgeSound);
        }

        private void OnAttackStarted(AttackStep _, int __)
        {
            PlayFollowingTransform(_attackSwing);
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
