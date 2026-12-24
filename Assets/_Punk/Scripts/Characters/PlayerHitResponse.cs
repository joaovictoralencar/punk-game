using Sirenix.OdinInspector;
using UnityEngine;
using PunkGame.GlobalServices;
using PunkGame.Characters;
using PunkGame.Combat;
using PunkGame.Core.Combat;

namespace PunkGame.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerHitResponse : MonoBehaviour
    {
        [FoldoutGroup("References")]
        [Required, SerializeField]
        private WeaponHitbox _hitbox;

        [FoldoutGroup("References")]
        [Required, SerializeField]
        private CharacterAnimations _playerAnimations;

        [FoldoutGroup("Hit Response")]
        [SerializeField, MinValue(0f)]
        private float _lightHitStopDuration = 0.05f;

        [FoldoutGroup("Hit Response")]
        [SerializeField, MinValue(0f)]
        private float _heavyHitStopDuration = 0.1f;

        [FoldoutGroup("Hit Response")]
        [SerializeField, MinValue(0f)]
        private float _lightCameraShakeStrength = 0.25f;

        [FoldoutGroup("Hit Response")]
        [SerializeField, MinValue(0f)]
        private float _heavyCameraShakeStrength = 0.5f;

        private ICameraShakeService _cameraShakeService;
        private bool _warnedMissingCameraShake;

        public void Configure(ICameraShakeService cameraShakeService)
        {
            _cameraShakeService = cameraShakeService;
            _warnedMissingCameraShake = false;
        }

        private void Reset()
        {
            _hitbox = GetComponentInChildren<WeaponHitbox>(true);
            _playerAnimations = GetComponentInChildren<CharacterAnimations>(true);
        }

        private void Awake()
        {
            if (_hitbox == null) _hitbox = GetComponentInChildren<WeaponHitbox>(true);
            if (_playerAnimations == null) _playerAnimations = GetComponentInChildren<CharacterAnimations>(true);

            if (_hitbox == null)
            {
                Debug.LogError("PlayerHitResponse requires a WeaponHitbox.", this);
            }

            if (_playerAnimations == null)
            {
                Debug.LogError("PlayerHitResponse requires CharacterAnimations on the player.", this);
            }
        }

        private void OnEnable()
        {
            if (_hitbox != null) _hitbox.Hit += OnHit;
        }

        private void OnDisable()
        {
            if (_hitbox != null) _hitbox.Hit -= OnHit;
        }

        private void OnHit(IDamageable target, Collider hitCollider, DamageInfo damageInfo, DamageResult result)
        {
            if (damageInfo.Team != Team.Player
                || target == null
                || target.Team != Team.Enemy
                || result == DamageResult.Ignored)
            {
                return;
            }

            float hitStopDuration = damageInfo.Strength == HitStrength.Heavy
                ? _heavyHitStopDuration
                : _lightHitStopDuration;
            float cameraShakeStrength = damageInfo.Strength == HitStrength.Heavy
                ? _heavyCameraShakeStrength
                : _lightCameraShakeStrength;

            if (_playerAnimations != null) _playerAnimations.FreezeFor(hitStopDuration);

            if (target is Component targetComponent)
            {
                CharacterAnimations targetAnimations =
                    targetComponent.GetComponentInParent<CharacterAnimations>();
                if (targetAnimations == null)
                {
                    targetAnimations = targetComponent.GetComponentInChildren<CharacterAnimations>(true);
                }

                if (targetAnimations != null) targetAnimations.FreezeFor(hitStopDuration);
            }

            if (_cameraShakeService != null)
            {
                _cameraShakeService.RequestShake(cameraShakeStrength, damageInfo.HitPoint);
            }
            else if (!_warnedMissingCameraShake)
            {
                Debug.LogWarning(
                    $"[{nameof(PlayerHitResponse)}] ICameraShakeService is not configured. Call Configure(...) when spawning the player.",
                    this);
                _warnedMissingCameraShake = true;
            }
        }
    }
}
