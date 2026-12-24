using System;
using Sirenix.OdinInspector;
using UnityEngine;
using PunkGame.Characters;

namespace PunkGame.Enemies
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyBrain))]
    public sealed class EnemyDeath : CharacterDeath
    {
        public event Action<Vector3> DeathExplosionSpawned;

        [FoldoutGroup("Explosion")]
        [Tooltip("Optional effect spawned shortly before the enemy is deactivated or destroyed.")]
        [SerializeField]
        private GameObject _explosionVfxPrefab;

        [FoldoutGroup("Explosion")]
        [Tooltip("Seconds before cleanup to spawn the explosion.")]
        [SerializeField, MinValue(0f)]
        private float _explosionLeadTime = 0.25f;

        [FoldoutGroup("Explosion")]
        [Tooltip("Lifetime for the spawned explosion. Set to 0 to let the prefab manage its own lifetime.")]
        [SerializeField, MinValue(0f)]
        private float _explosionLifetime = 3f;

        protected override float CleanupLeadTime =>
            _explosionVfxPrefab != null ? _explosionLeadTime : 0f;

        protected override void ConfigureDeathBehaviours()
        {
            base.ConfigureDeathBehaviours();
            AddBehaviourToDisable(GetComponent<EnemyBrain>());
        }

        protected override void OnBeforeCleanup()
        {
            Vector3 position = transform.position;
            if (_explosionVfxPrefab != null)
            {
                GameObject explosion = Instantiate(_explosionVfxPrefab, position, transform.rotation);
                if (_explosionLifetime > 0f) Destroy(explosion, _explosionLifetime);
            }

            DeathExplosionSpawned?.Invoke(position);
        }
    }
}
