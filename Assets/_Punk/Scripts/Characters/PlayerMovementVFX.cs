using PunkGame.Characters;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.VFX;

namespace PunkGame.Player
{
    public class PlayerMovementVFX : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CharacterMovement _movement;
        [SerializeField] private CharacterDodge _dodge;
        [SerializeField] private Transform _groundedTransform;
        [SerializeField] private GameObject _landingSmokePrefab;
        [SerializeField] private GameObject _dashSmokePrefab;

        [Header("Placement")]
        [SerializeField] private Vector3 _groundOffset = new Vector3(0f, 0.05f, 0f);
        [SerializeField, Min(0f)] private float _dashTrailOffset = 0.15f;

        [Header("Scale")]
        [SerializeField, Min(0.01f)] private float _landingScale = 0.35f;
        [SerializeField, Min(0.01f)] private float _dashScale = 0.3f;
        [FormerlySerializedAs("_impactScalePerSpeed")]
        [SerializeField, Min(0f)] private float _impactScalePerFallHeight = 0.025f;

        [Header("Cleanup")]
        [SerializeField, Min(0.1f)] private float _effectCleanupDelay = 3f;

        private const string DirectionParameter = "Direction_direction";

        private void Reset()
        {
            _movement = GetComponent<CharacterMovement>();
            _dodge = GetComponent<CharacterDodge>();
        }

        private void Awake()
        {
            if (!_movement) _movement = GetComponent<CharacterMovement>();
            if (!_dodge) _dodge = GetComponent<CharacterDodge>();
        }

        private void OnEnable()
        {
            if (_movement) _movement.Landed += OnLanded;
            if (_dodge) _dodge.Dodged += OnDodged;
        }

        private void OnDisable()
        {
            if (_movement) _movement.Landed -= OnLanded;
            if (_dodge) _dodge.Dodged -= OnDodged;
        }

        private void OnLanded(float fallHeight)
        {
            if (!_movement || fallHeight <= _movement.LandingEffectsFallHeightThreshold) return;

            float scale = _landingScale + Mathf.Min(fallHeight, 10f) * _impactScalePerFallHeight;
            SpawnSmoke(_landingSmokePrefab, GetGroundPosition(), scale);
        }

        private void OnDodged(Vector3 direction)
        {
            Vector3 flatDirection = Vector3.ProjectOnPlane(direction, Vector3.up);
            Vector3 worldDirection = direction;
            if (worldDirection.sqrMagnitude <= 0.0001f) worldDirection = transform.forward;
            if (worldDirection.sqrMagnitude <= 0.0001f) worldDirection = Vector3.forward;
            worldDirection.Normalize();

            Vector3 position = GetGroundPosition();
            if (flatDirection.sqrMagnitude > 0.0001f)
            {
                position -= flatDirection.normalized * _dashTrailOffset;
            }

            SpawnSmoke(_dashSmokePrefab, position, _dashScale, worldDirection);
        }

        private Vector3 GetGroundPosition()
        {
            Vector3 position = _groundedTransform ? _groundedTransform.position : transform.position;
            return position + _groundOffset;
        }

        private void SpawnSmoke(GameObject prefab, Vector3 position, float scale, Vector3? direction = null)
        {
            if (!prefab) return;

            GameObject effect = Instantiate(prefab, position, Quaternion.identity);
            effect.transform.localScale = Vector3.one * scale;
            if (direction.HasValue)
            {
                VisualEffect visualEffect = effect.GetComponent<VisualEffect>();
                if (visualEffect && visualEffect.HasVector3(DirectionParameter))
                {
                    visualEffect.SetVector3(DirectionParameter, direction.Value);
                }
            }

            Destroy(effect, _effectCleanupDelay);
        }
    }
}
