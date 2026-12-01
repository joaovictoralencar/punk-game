using System.Collections;
using Sirenix.OdinInspector;
using UnityEngine;
using PunkGame.Core.Combat;

namespace PunkGame.VFX
{
    public class DamageHitVFX : MonoBehaviour
    {
        #region Serialized Fields

        [FoldoutGroup("References")] [SerializeField]
        private Health _healthOwner;

        [FoldoutGroup("Hit Impact")] [SerializeField]
        private GameObject _hitImpactVFXPrefab;

        [FoldoutGroup("Hit Impact")] [Tooltip("When disabled, the impact spawns at this component's position instead of the hit point.")] [SerializeField]
        private bool _spawnAtHitLocation = true;

        [FoldoutGroup("Hit Impact")] [Tooltip("World-space offset applied to the selected hit or fixed spawn location.")] [SerializeField]
        private Vector3 _spawnOffset;

        [FoldoutGroup("Hit Impact")] [Tooltip("Maximum random world-space offset on each axis, applied after spawning.")] [SerializeField]
        private Vector3 _randomPositionOffset;

        [FoldoutGroup("Hit Impact")] [MinValue(0f)] [SerializeField]
        private float _hitImpactLifetime = 1f;

        [FoldoutGroup("Body Damage")] [SerializeField]
        private GameObject _damageBodyVFX;

        [FoldoutGroup("Body Damage")] [MinValue(0f)] [SerializeField]
        private float _bodyDamageVfxLifetime = 0.5f;

        #endregion

        #region Runtime State

        private Coroutine _bodyDamageVfxCoroutine;

        #endregion

        #region Unity Lifecycle

        private void OnEnable()
        {
            if (_healthOwner)
            {
                _healthOwner.Damaged += OnDamaged;
                _healthOwner.Died += OnDied;
            }
        }

        private void OnDisable()
        {
            if (_healthOwner)
            {
                _healthOwner.Damaged -= OnDamaged;
            }

            if (_bodyDamageVfxCoroutine != null)
            {
                _damageBodyVFX.SetActive(false);
                StopCoroutine(_bodyDamageVfxCoroutine);
            }
        }

        #endregion

        #region Damage Handling

        private void OnDamaged(DamageInfo damageInfo)
        {
            if (_hitImpactVFXPrefab)
            {
                SpawnHitImpact(damageInfo);
            }
        }

        private void SpawnHitImpact(DamageInfo damageInfo)
        {
            var spawnPosition = _spawnAtHitLocation ? damageInfo.HitPoint : transform.position;
            spawnPosition += _spawnOffset;

            var hit = Instantiate(
                _hitImpactVFXPrefab,
                spawnPosition,
                Quaternion.LookRotation(damageInfo.HitDirection * -1));

            hit.transform.position += GetRandomPositionOffset();
            Destroy(hit, _hitImpactLifetime);
        }

        private Vector3 GetRandomPositionOffset()
        {
            return new Vector3(
                Random.Range(-Mathf.Abs(_randomPositionOffset.x), Mathf.Abs(_randomPositionOffset.x)),
                Random.Range(-Mathf.Abs(_randomPositionOffset.y), Mathf.Abs(_randomPositionOffset.y)),
                Random.Range(-Mathf.Abs(_randomPositionOffset.z), Mathf.Abs(_randomPositionOffset.z)));
        }

        #endregion

        #region Body Damage VFX

        private void OnDied()
        {
            HandleDamageBodyVFX();
        }

        private void HandleDamageBodyVFX()
        {
            if (_damageBodyVFX == null || !gameObject.activeInHierarchy) return;
            if (_bodyDamageVfxCoroutine != null)
            {
                StopCoroutine(_bodyDamageVfxCoroutine);
            }

            _bodyDamageVfxCoroutine = StartCoroutine(ShowAndHideBodyDamageVfx());
        }

        private IEnumerator ShowAndHideBodyDamageVfx()
        {
            _damageBodyVFX.SetActive(true);
            yield return new WaitForSeconds(_bodyDamageVfxLifetime);
            _damageBodyVFX.SetActive(false);
        }

        #endregion
    }
}