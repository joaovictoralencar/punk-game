using Ami.BroAudio;
using Sirenix.OdinInspector;
using UnityEngine;
using PunkGame.Characters;
using PunkGame.Core.Combat;
using PunkGame.Data;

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
        private AnimationEventRelay _animationEventRelay;

        [FoldoutGroup("Audio Players")]
        [SerializeField, Required]
        private ConfigurableSoundSource _footstepPlayer;

        [FoldoutGroup("Footsteps")]
        [SerializeField, Required]
        private FootstepAudioProfile _footstepAudioProfile;

        [FoldoutGroup("Audio Players")]
        [SerializeField]
        private ConfigurableSoundSource _hitReactionPlayer;

        [FoldoutGroup("Audio Players")]
        [SerializeField]
        private ConfigurableSoundSource _jumpPlayer;

        [FoldoutGroup("Audio Players")]
        [SerializeField]
        private ConfigurableSoundSource _landingPlayer;

        [FoldoutGroup("Audio Players")]
        [SerializeField]
        private ConfigurableSoundSource _dodgePlayer;

        [FoldoutGroup("Audio Players")]
        [SerializeField]
        private ConfigurableSoundSource _attackVoicePlayer;

        [FoldoutGroup("Audio Players")]
        [SerializeField]
        private ConfigurableSoundSource _attackSwingPlayer;

        [FoldoutGroup("Audio Players")]
        [SerializeField]
        private ConfigurableSoundSource _deathSparkPlayer;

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

            if (_movement != null)
            {
                _movement.Jumped += OnJumped;
                _movement.Landed += OnLanded;
            }

            if (_footsteps != null) _footsteps.FootstepEmitted += OnFootstepEmitted;
            if (_dodge != null) _dodge.Dodged += OnDodged;
            if (_animationEventRelay != null)
            {
                _animationEventRelay.AttackVoiceRequested += OnAttackVoice;
                _animationEventRelay.SwordWhooshRequested += OnSwordWhoosh;
            }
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
            if (_animationEventRelay != null)
            {
                _animationEventRelay.AttackVoiceRequested -= OnAttackVoice;
                _animationEventRelay.SwordWhooshRequested -= OnSwordWhoosh;
            }
        }

        private void CacheReferences()
        {
            if (_health == null) _health = GetComponent<Health>();
            if (_movement == null) _movement = GetComponent<CharacterMovement>();
            if (_footsteps == null) _footsteps = GetComponent<CharacterFootsteps>();
            if (_dodge == null) _dodge = GetComponent<CharacterDodge>();
            if (_animationEventRelay == null) _animationEventRelay = GetComponentInChildren<AnimationEventRelay>(true);
        }

        private void ConfigureSoundPlayers()
        {
            SetSound(_hitReactionPlayer, _hitReaction);
            SetSound(_jumpPlayer, _jump);
            SetSound(_landingPlayer, _landing);
            SetSound(_dodgePlayer, _dodgeSound);
            SetSound(_attackVoicePlayer, _attackVoice);
            SetSound(_attackSwingPlayer, _attackSwing);
            SetSound(_deathSparkPlayer, _deathSpark);
        }

        private void OnDamaged(DamageInfo info)
        {
            PlayAtPosition(_hitReaction, _hitReactionPlayer, info.HitPoint);
        }

        private void OnDied()
        {
            PlayAtPosition(_deathSpark, _deathSparkPlayer, transform.position);
        }

        private void OnJumped()
        {
            PlayFollowingTransform(_jump, _jumpPlayer);
        }

        private void OnLanded(float fallHeight)
        {
            if (_movement == null || fallHeight <= _movement.LandingEffectsFallHeightThreshold) return;

            PlayAtPosition(_landing, _landingPlayer, transform.position);
        }

        private void OnFootstepEmitted(Vector3 position, SurfaceDefinition surface)
        {
            if (_footstepAudioProfile == null || _footstepPlayer == null) return;
            if (!_footstepAudioProfile.TryGetSound(surface, out SoundID sound)) return;

            _footstepPlayer.SetSound(sound);
            _footstepPlayer.Play(position);
        }

        private void ValidateFootstepAudioConfiguration()
        {
            if (_footstepPlayer == null)
            {
                Debug.LogError($"{nameof(CharacterAudioFeedback)} requires a footstep audio source.", this);
            }

            if (_footstepAudioProfile == null)
            {
                Debug.LogError($"{nameof(CharacterAudioFeedback)} requires a footstep audio profile.", this);
            }
        }

        private void OnDodged(Vector3 _)
        {
            PlayFollowingTransform(_dodgeSound, _dodgePlayer);
        }

        private void OnAttackVoice()
        {
            PlayFollowingTransform(_attackVoice, _attackVoicePlayer);
        }

        private void OnSwordWhoosh()
        {
            PlayFollowingTransform(_attackSwing, _attackSwingPlayer);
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
    }
}
