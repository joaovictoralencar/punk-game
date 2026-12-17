using System;

namespace HelloDev.Bootstrap.Samples.PlayerInventory
{
    public interface IExamplePlayer
    {
        string Id { get; }
        int Health { get; }
        IExampleInventory Inventory { get; }
        event Action<int> HealthChanged;
        void TakeDamage(int amount);
    }

    public interface IExampleInventory
    {
        event Action Changed;
        int GetCount(string itemId);
        void AddItem(string itemId, int amount);
    }
}
