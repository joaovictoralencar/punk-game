using PunkGame.Combat;
using PunkGame.Core.Combat;
using PunkGame.Data;
using UnityEngine;

namespace PunkGame.VFX
{
    [DisallowMultipleComponent]
    public class AttackHitVFX : MonoBehaviour
    {
        private const float MinDirectionSqrMagnitude = 0.0001f;

        [SerializeField]
        private WeaponHitbox _hitbox;

        [Tooltip("Optional reusable weapon feedback profile. When assigned, its defaults and surface overrides take precedence over inline fields.")]
        [SerializeField]
        private HitFeedbackProfile _feedbackProfile;

        [Header("Default hit feedback (fallback when no profile is assigned)")]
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
            SurfaceDefinition surface = SurfaceIdentifier.Resolve(hitCollider, target as Component);

            HitFeedbackProfile.SurfaceHitOverride surfaceOverride = null;
            if (_feedbackProfile != null)
            {
                _feedbackProfile.TryGetOverride(surface, out surfaceOverride);
            }

            Vector3 spawnOffset = _feedbackProfile != null ? _feedbackProfile.SpawnOffset : _spawnOffset;
            Vector3 textSpawnOffset = _feedbackProfile != null ? _feedbackProfile.TextSpawnOffset : _textSpawnOffset;
            Vector3 randomOffsetRange = _feedbackProfile != null ? _feedbackProfile.RandomPositionOffset : _randomPositionOffset;
            float defaultImpactLifetime = _feedbackProfile != null ? _feedbackProfile.ImpactLifetime : _impactLifetime;
            float textLifetime = _feedbackProfile != null ? _feedbackProfile.TextLifetime : _textLifetime;
            float textScale = _feedbackProfile != null ? _feedbackProfile.TextScale : _textScale;

            ResolveImpact(surfaceOverride, surface, defaultImpactLifetime, out GameObject impactPrefab, out float impactLifetime);
            GameObject textPrefab = ResolveTextPrefab(surfaceOverride);

            Vector3 position = damageInfo.HitPoint + spawnOffset + GetRandomPositionOffset(randomOffsetRange);
            Quaternion impactRotation = GetImpactRotation(damageInfo.HitDirection);

            Spawn(impactPrefab, position, impactRotation, impactLifetime);

            GameObject textInstance = Spawn(textPrefab, position + textSpawnOffset, Quaternion.identity, textLifetime);
            if (textInstance != null) textInstance.transform.localScale *= textScale;
        }

        private void ResolveImpact(
            HitFeedbackProfile.SurfaceHitOverride surfaceOverride,
            SurfaceDefinition surface,
            float defaultLifetime,
            out GameObject impactPrefab,
            out float impactLifetime)
        {
            if (surfaceOverride != null && surfaceOverride.ImpactPrefab != null)
            {
                impactPrefab = surfaceOverride.ImpactPrefab;
                impactLifetime = defaultLifetime;
                return;
            }

            if (surface != null && surface.HitImpactPrefab != null)
            {
                impactPrefab = surface.HitImpactPrefab;
                impactLifetime = surface.HitImpactLifetime;
                return;
            }

            impactPrefab = _feedbackProfile != null ? _feedbackProfile.ImpactPrefab : _impactPrefab;
            impactLifetime = defaultLifetime;
        }

        private GameObject ResolveTextPrefab(HitFeedbackProfile.SurfaceHitOverride surfaceOverride)
        {
            GameObject overrideText = surfaceOverride != null ? ChooseTextPrefab(surfaceOverride.TextPrefabs) : null;
            if (overrideText != null) return overrideText;

            GameObject[] defaults = _feedbackProfile != null ? _feedbackProfile.TextPrefabs : _textPrefabs;
            return ChooseTextPrefab(defaults);
        }

        private static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, float lifetime)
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

        private static Vector3 GetRandomPositionOffset(Vector3 range)
        {
            return new Vector3(
                Random.Range(-Mathf.Abs(range.x), Mathf.Abs(range.x)),
                Random.Range(-Mathf.Abs(range.y), Mathf.Abs(range.y)),
                Random.Range(-Mathf.Abs(range.z), Mathf.Abs(range.z)));
        }

        private Quaternion GetImpactRotation(Vector3 hitDirection)
        {
            if (hitDirection.sqrMagnitude < MinDirectionSqrMagnitude) return transform.rotation;
            return Quaternion.LookRotation(-hitDirection);
        }
    }
}
