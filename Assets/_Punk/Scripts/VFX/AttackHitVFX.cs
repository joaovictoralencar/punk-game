using UnityEngine;
using PunkGame.Combat;
using PunkGame.Core.Combat;

namespace PunkGame.VFX
{
    [DisallowMultipleComponent]
    public class AttackHitVFX : MonoBehaviour
    {
        private const float MinDirectionSqrMagnitude = 0.0001f;

        [SerializeField]
        private WeaponHitbox _hitbox;

        [Header("Default hit feedback")]
        [Tooltip("Optional impact effect used when the struck surface has no override.")]
        [SerializeField]
        private GameObject _impactPrefab;

        [Tooltip("Optional text effects. One is chosen randomly for each hit.")]
        [SerializeField]
        private GameObject[] _textPrefabs;

        [Tooltip("Lifetime for the impact effect. Set to 0 to let the prefab manage its own lifetime.")]
        [SerializeField, Min(0f)]
        private float _impactLifetime = 1f;

        [Tooltip("Lifetime for the text effect. Set to 0 to let the prefab manage its own lifetime.")]
        [SerializeField, Min(0f)]
        private float _textLifetime = 3f;

        [Tooltip("Uniform multiplier applied to the text prefab's authored scale.")]
        [SerializeField, Min(0f)]
        private float _textScale = 0.5f;

        [Tooltip("World-space offset applied to both effects.")]
        [SerializeField]
        private Vector3 _spawnOffset;

        [Tooltip("Additional world-space offset applied only to the text effect.")]
        [SerializeField]
        private Vector3 _textSpawnOffset;

        [Tooltip("Maximum random world-space offset on each axis.")]
        [SerializeField]
        private Vector3 _randomPositionOffset;

        private void OnEnable()
        {
            if (_hitbox != null) _hitbox.Hit += OnHit;
        }

        private void OnDisable()
        {
            if (_hitbox != null) _hitbox.Hit -= OnHit;
        }

        private void Reset()
        {
            _hitbox = GetComponent<WeaponHitbox>();
        }

        private void OnHit(IDamageable target, Collider hitCollider, DamageInfo damageInfo, DamageResult result)
        {
            HitVFXSurface surface = null;
            if (hitCollider != null)
            {
                surface = hitCollider.GetComponentInParent<HitVFXSurface>();
            }
            else if (target is Component targetComponent)
            {
                surface = targetComponent.GetComponentInParent<HitVFXSurface>();
            }

            GameObject impactPrefab = surface != null && surface.ImpactPrefabOverride != null
                ? surface.ImpactPrefabOverride
                : _impactPrefab;
            GameObject[] textPrefabs = surface != null && surface.TextPrefabOverrides != null && surface.TextPrefabOverrides.Length > 0
                ? surface.TextPrefabOverrides
                : _textPrefabs;

            Vector3 position = damageInfo.HitPoint + _spawnOffset + GetRandomPositionOffset();
            Quaternion impactRotation = GetImpactRotation(damageInfo.HitDirection);

            Spawn(impactPrefab, position, impactRotation, _impactLifetime);
            GameObject textInstance = Spawn(
                ChooseTextPrefab(textPrefabs),
                position + _textSpawnOffset,
                Quaternion.identity,
                _textLifetime);
            if (textInstance != null) textInstance.transform.localScale *= _textScale;
        }

        private GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, float lifetime)
        {
            if (prefab == null) return null;

            GameObject instance = Instantiate(prefab, position, rotation);
            if (lifetime > 0f) Destroy(instance, lifetime);
            return instance;
        }

        private static GameObject ChooseTextPrefab(GameObject[] prefabs)
        {
            if (prefabs == null || prefabs.Length == 0) return null;

            int startIndex = Random.Range(0, prefabs.Length);
            for (int i = 0; i < prefabs.Length; i++)
            {
                GameObject prefab = prefabs[(startIndex + i) % prefabs.Length];
                if (prefab != null) return prefab;
            }

            return null;
        }

        private Vector3 GetRandomPositionOffset()
        {
            return new Vector3(
                Random.Range(-Mathf.Abs(_randomPositionOffset.x), Mathf.Abs(_randomPositionOffset.x)),
                Random.Range(-Mathf.Abs(_randomPositionOffset.y), Mathf.Abs(_randomPositionOffset.y)),
                Random.Range(-Mathf.Abs(_randomPositionOffset.z), Mathf.Abs(_randomPositionOffset.z)));
        }

        private Quaternion GetImpactRotation(Vector3 hitDirection)
        {
            if (hitDirection.sqrMagnitude < MinDirectionSqrMagnitude) return transform.rotation;
            return Quaternion.LookRotation(-hitDirection);
        }
    }

}