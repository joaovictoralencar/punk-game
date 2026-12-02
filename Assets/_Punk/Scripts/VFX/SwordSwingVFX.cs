using PunkGame.Combat;
using UnityEngine;

namespace PunkGame.VFX
{
    [DisallowMultipleComponent]
    public sealed class SwordSwingVFX : MonoBehaviour
    {
        [Header("Swing VFX")]
        [Tooltip("Optional slash prefab spawned by the SwordWhoosh animation event.")]
        [SerializeField]
        private GameObject _slashPrefab;

        [Tooltip("Optional spawn point. Defaults to this sword transform.")]
        [SerializeField]
        private Transform _spawnPoint;

        [Tooltip("Set to 0 to let the prefab manage its own lifetime.")]
        [SerializeField, Min(0f)]
        private float _prefabLifetime;

        private CharacterAttack _attack;

        private void Awake()
        {
            _attack = GetComponentInParent<CharacterAttack>();
        }

        private void OnEnable()
        {
            if (_attack == null) _attack = GetComponentInParent<CharacterAttack>();
            if (_attack != null) _attack.SwordWhooshRequested += OnSwordWhoosh;
        }

        private void OnDisable()
        {
            if (_attack != null) _attack.SwordWhooshRequested -= OnSwordWhoosh;
        }

        private void OnSwordWhoosh()
        {
            if (_slashPrefab == null) return;

            GameObject instance = Instantiate(_slashPrefab, _spawnPoint);
            if (_prefabLifetime > 0f) Destroy(instance, _prefabLifetime);
        }
    }
}
