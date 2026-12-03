using PunkGame.Combat;
using UnityEngine;

namespace PunkGame.VFX
{
    [DisallowMultipleComponent]
    public sealed class SwordSwingVFX : MonoBehaviour
    {
        [Header("Swing VFX")]
        [Tooltip("In-place particle system played by the SwordWhoosh animation event.")]
        [SerializeField]
        private ParticleSystem _particleSystem;

        [Tooltip("Extra time added after the start delay and start lifetime before disabling the particle object.")]
        [SerializeField, Min(0f)]
        private float _extraDisableDelay;

        private CharacterAttack _attack;
        private float _disableTimer;
        private bool _isPlaying;

        private void Awake()
        {
            _attack = GetComponentInParent<CharacterAttack>();

            if (_particleSystem != null)
            {
                // Make sure it only plays when requested.
                var main = _particleSystem.main;
                main.playOnAwake = false;
                _particleSystem.gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (_attack == null) _attack = GetComponentInParent<CharacterAttack>();
            if (_attack != null) _attack.SwordWhooshRequested += OnSwordWhoosh;
        }

        private void OnDisable()
        {
            if (_attack != null) _attack.SwordWhooshRequested -= OnSwordWhoosh;
            StopVfx();
        }

        private void Update()
        {
            if (!_isPlaying) return;

            _disableTimer -= Time.deltaTime;
            if (_disableTimer <= 0f) StopVfx();
        }

        private void OnSwordWhoosh()
        {
            if (_particleSystem == null) return;

            GameObject vfxObject = _particleSystem.gameObject;

            // Restart if it is already performing.
            if (_isPlaying)
                _particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            if (!vfxObject.activeSelf) vfxObject.SetActive(true);

            _particleSystem.Clear(true);
            _particleSystem.Play(true);

            var main = _particleSystem.main;
            _disableTimer = GetMax(main.startDelay) + GetMax(main.startLifetime) + _extraDisableDelay;
            _isPlaying = true;
        }

        private void StopVfx()
        {
            _isPlaying = false;

            if (_particleSystem == null) return;

            _particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            _particleSystem.gameObject.SetActive(false);
        }

        // Returns the largest possible value of a MinMaxCurve, whatever its mode.
        private static float GetMax(ParticleSystem.MinMaxCurve curve)
        {
            switch (curve.mode)
            {
                case ParticleSystemCurveMode.Constant:
                case ParticleSystemCurveMode.TwoConstants:
                    return curve.constantMax;
                case ParticleSystemCurveMode.Curve:
                case ParticleSystemCurveMode.TwoCurves:
                    return curve.curveMultiplier; // Curves are normalized, so the multiplier is the peak.
                default:
                    return 0f;
            }
        }
    }
}