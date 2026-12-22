using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using PunkGame.Core.Combat;
using PunkGame.UI;
using UnityEngine;

namespace PunkGame.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class EnemyHealthBarSystem : BootstrapSystemBehaviour
    {
        [SerializeField] private HealthBar _healthBarPrefab;

        private readonly Dictionary<Health, HealthBar> _healthBars = new Dictionary<Health, HealthBar>();
        private IEnemySpawnService _enemySpawnService;
        private IUIContext _uiContext;

        protected override UniTask OnInitializeAsync(CancellationToken cancellationToken)
        {
            if (_healthBarPrefab == null)
            {
                throw new InvalidOperationException(
                    $"[{nameof(EnemyHealthBarSystem)}] Assign an enemy HealthBar prefab.");
            }

            _enemySpawnService = Context.Get<IEnemySpawnService>();
            _uiContext = Context.Get<IUIContext>();

            if (_uiContext.ScreenSpaceRoot == null)
            {
                throw new InvalidOperationException(
                    $"[{nameof(EnemyHealthBarSystem)}] IUIContext.ScreenSpaceRoot is null.");
            }

            _enemySpawnService.EnemyRegistered += HandleEnemyRegistered;
            _enemySpawnService.EnemyUnregistered += HandleEnemyUnregistered;

            SynchronizeAliveEnemies();
            return UniTask.CompletedTask;
        }

        protected override void OnShutdown()
        {
            if (_enemySpawnService != null)
            {
                _enemySpawnService.EnemyRegistered -= HandleEnemyRegistered;
                _enemySpawnService.EnemyUnregistered -= HandleEnemyUnregistered;
            }

            foreach (KeyValuePair<Health, HealthBar> entry in _healthBars)
            {
                if (entry.Value != null) Destroy(entry.Value.gameObject);
            }

            _healthBars.Clear();
            _enemySpawnService = null;
            _uiContext = null;
        }

        public HealthBar RegisterEnemy(Health enemy)
        {
            if (enemy == null || _uiContext == null || _uiContext.ScreenSpaceRoot == null)
                return null;

            if (_healthBars.TryGetValue(enemy, out HealthBar registeredBar) && registeredBar != null)
                return registeredBar;

            HealthBar healthBar = FindHealthBar(enemy);
            if (healthBar == null)
                healthBar = Instantiate(_healthBarPrefab, _uiContext.ScreenSpaceRoot, false);

            healthBar.Bind(enemy);
            if (healthBar.TryGetComponent(out WorldToScreenFollower follower))
                follower.SetTarget(enemy.transform);

            _healthBars[enemy] = healthBar;
            return healthBar;
        }

        public void UnregisterEnemy(Health enemy)
        {
            if (ReferenceEquals(enemy, null) || !_healthBars.TryGetValue(enemy, out HealthBar healthBar))
                return;

            _healthBars.Remove(enemy);
            if (healthBar != null) Destroy(healthBar.gameObject);
        }

        private void HandleEnemyRegistered(Health enemy) => RegisterEnemy(enemy);
        private void HandleEnemyUnregistered(Health enemy) => UnregisterEnemy(enemy);

        private void SynchronizeAliveEnemies()
        {
            if (_enemySpawnService == null) return;

            foreach (Health enemy in _enemySpawnService.AliveEnemies)
                RegisterEnemy(enemy);
        }

        private HealthBar FindHealthBar(Health owner)
        {
            HealthBar[] bars = _uiContext.ScreenSpaceRoot.GetComponentsInChildren<HealthBar>(true);
            for (int i = 0; i < bars.Length; i++)
            {
                if (bars[i].Owner == owner) return bars[i];
            }

            return null;
        }
    }
}
