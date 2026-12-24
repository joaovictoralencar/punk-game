using Sirenix.OdinInspector;
using UnityEngine;
using PunkGame.Characters;
using PunkGame.Core.Combat;

namespace PunkGame.Player
{
    public class PlayerAnimations : CharacterAnimations
    {
        private static readonly int DodgeHash = Animator.StringToHash("Dodge");
        private static readonly int HitRng = Animator.StringToHash("HitRng");

        [FoldoutGroup("References")] [Tooltip("Optional CharacterDodge component for dodge animation triggers.")] [SerializeField]
        private CharacterDodge _dodge;

        [FoldoutGroup("Combat")] [Tooltip("Min/max range for hit random integer animation")] [SerializeField]
        private Vector2Int _hitRngRange = new Vector2Int(0, 5);

        protected override void Reset()
        {
            base.Reset();
            if (!_dodge) _dodge = GetComponentInParent<CharacterDodge>();
        }

        protected override void Awake()
        {
            base.Awake();
            if (!_dodge) _dodge = GetComponentInParent<CharacterDodge>();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (_dodge != null) _dodge.DodgeRequested += OnDodge;
            if (_health != null) _health.Damaged += OnPlayerDamaged;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (_dodge != null) _dodge.DodgeRequested -= OnDodge;
            if (_health != null) _health.Damaged -= OnPlayerDamaged;
        }

        private void OnPlayerDamaged(DamageInfo obj)
        {
            if (!_animator) return;

            _animator.SetFloat(HitRng, Random.Range(Mathf.Max(0, _hitRngRange.x), Mathf.Max(0, _hitRngRange.y)));
        }


        private void OnDodge(Vector3 direction)
        {
            if (!_animator) return;

            _animator.SetTrigger(DodgeHash);
        }
    }
}