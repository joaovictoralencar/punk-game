using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using HelloDev.Bootstrap;
using HelloDev.Logging;
using UnityEngine;
using Logger = HelloDev.Logging.Logger;

namespace HelloDev.Bootstrap.Samples.PlayerInventory
{
    /// <summary>Last bootstrap system: consumes the ready player and listens to its events.</summary>
    public sealed class SampleInventoryPanel : BootstrapSystemBehaviour
    {
        private IExamplePlayer _player;

        protected override UniTask OnInitializeAsync(CancellationToken cancellationToken)
        {
            _player = Context.Get<IExamplePlayer>();
            _player.HealthChanged += Refresh;
            _player.Inventory.Changed += RefreshInventory;
            Refresh(_player.Health);
            Logger.LogVerbose("Bootstrap.UI",
                $"Inventory panel initialized | player={_player.Id}.", this);
            return UniTask.CompletedTask;
        }

        protected override void OnShutdown()
        {
            if (_player != null)
            {
                _player.HealthChanged -= Refresh;
                _player.Inventory.Changed -= RefreshInventory;
                _player = null;
            }
        }

        private void Refresh(int health)
        {
            Logger.LogVerbose("Bootstrap.UI",
                $"Inventory state | player={_player.Id} | HP={health} | potions={_player.Inventory.GetCount("Potion")}", this);
        }

        private void RefreshInventory() => Refresh(_player.Health);

        [ContextMenu("Sample / Add Potion")]
        private void AddPotion() => _player?.Inventory.AddItem("Potion", 1);

        [ContextMenu("Sample / Take 10 Damage")]
        private void HurtPlayer() => _player?.TakeDamage(10);

        [ContextMenu("Sample / Trigger Game Over")]
        private void TriggerGameOver()
        {
            if (_player != null) _player.TakeDamage(_player.Health);
        }
    }
}
