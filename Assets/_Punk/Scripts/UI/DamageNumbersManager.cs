using System;
using DamageNumbersPro;
using PunkGame.Core.Combat;
using UnityEngine;

namespace PunkGame.UI
{
    [RequireComponent(typeof(Health))]
    public class DamageNumbersManager : MonoBehaviour
    {
        [SerializeField] private GameObject DamageNumber;
        [SerializeField] Vector3 spawnOffSet = new Vector3(0f, 1f, 0f);
        [SerializeField] private Health _health;

        private DamageNumberMesh _damageNumberPrefab;

        private void Reset()
        {
            _health = GetComponent<Health>();
        }

        private void Awake()
        {
            if (_health == null) _health = GetComponent<Health>();
            if (DamageNumber != null) _damageNumberPrefab = DamageNumber.GetComponent<DamageNumberMesh>();
        }

        private void OnEnable()
        {
            _health.Damaged += OnHealthChanged;
        }

        private void OnDisable()
        {
            if (_health != null) _health.Damaged -= OnHealthChanged;
        }

        private void OnHealthChanged(DamageInfo damageInfo)
        {
            if (damageInfo.Amount <= 0f) return;


            if (_damageNumberPrefab == null)
            {
                Debug.LogError($"[{nameof(DamageNumbersManager)}] Assign a DamageNumberGUI prefab", this);
                return;
            }

            DamageNumber damageNumber = _damageNumberPrefab.Spawn(transform.position + spawnOffSet);
            damageNumber.number = damageInfo.Amount;
            damageNumber.SetFollowedTarget(transform);
        }
    }
}