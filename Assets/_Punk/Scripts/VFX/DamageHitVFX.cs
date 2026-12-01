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
            if (_healthOwner != null)
            {
                _healthOwner.Died += OnDied;
            }
        }

        private void OnDisable()
        {
            if (_healthOwner != null)
            {
                _healthOwner.Died -= OnDied;
            }

            if (_bodyDamageVfxCoroutine != null)
            {
                StopCoroutine(_bodyDamageVfxCoroutine);
                if (_damageBodyVFX != null) _damageBodyVFX.SetActive(false);
                _bodyDamageVfxCoroutine = null;
            }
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