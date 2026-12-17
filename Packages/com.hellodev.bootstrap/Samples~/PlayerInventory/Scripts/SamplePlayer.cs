using System;
using System.Threading;
using System.Threading.Tasks;
using HelloDev.Bootstrap;
using HelloDev.Logging;
using UnityEngine;

namespace HelloDev.Bootstrap.Samples.PlayerInventory
{
    /// <summary>Dynamic gameplay service: the base owns readiness and IExamplePlayer registration.</summary>
    public sealed class SamplePlayer : RegisteredServiceBehaviour<IExamplePlayer>, IExamplePlayer
    {
        [SerializeField, Min(0f)] private float _profileLoadSeconds = 0.5f;
        [SerializeField, Min(0)] private int _startingPotions = 2;

        private SamplePlayerInventory _inventory;
        private int _health;
        private bool _gameOver;

        protected override IExamplePlayer Service => this;
        public string Id { get; private set; }
        public int Health => _health;
        public IExampleInventory Inventory => _inventory;
        public event Action<int> HealthChanged;

        protected override async Task InitializeServiceAsync(CancellationToken cancellationToken)
        {
            await Task.Delay(TimeSpan.FromSeconds(_profileLoadSeconds), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            Id = Guid.NewGuid().ToString("N").Substring(0, 8);
            _health = 100;
            _inventory = new SamplePlayerInventory(_startingPotions);
        }

        public void TakeDamage(int amount)
        {
            if (amount <= 0 || _health <= 0) return;
            _health = Mathf.Max(0, _health - amount);
            HealthChanged?.Invoke(_health);
            Logger.LogVerbose("Bootstrap.Player", $"{Id} took {amount} damage; {_health} HP remain.", this);

            if (_health == 0 && !_gameOver)
            {
                _gameOver = true;
                Logger.LogVerbose("Bootstrap.Player", $"{Id} reached game over.", this);
            }
        }

        protected override void ShutdownService()
        {
            _inventory = null;
            _health = 0;
            _gameOver = false;
            Id = null;
        }

        [ContextMenu("Sample / Take 10 Damage")]
        private void DebugTakeDamage() => TakeDamage(10);
    }
}
