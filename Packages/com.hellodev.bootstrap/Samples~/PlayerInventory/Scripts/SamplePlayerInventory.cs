using System;
using System.Collections.Generic;

namespace HelloDev.Bootstrap.Samples.PlayerInventory
{
    /// <summary>Plain C# inventory; it has no Unity component lifecycle.</summary>
    public sealed class SamplePlayerInventory : IExampleInventory
    {
        private readonly Dictionary<string, int> _items = new Dictionary<string, int>();
        public event Action Changed;

        public SamplePlayerInventory(int startingPotions)
        {
            if (startingPotions < 0) throw new ArgumentOutOfRangeException(nameof(startingPotions));
            if (startingPotions > 0) _items["Potion"] = startingPotions;
        }

        public int GetCount(string itemId)
            => _items.TryGetValue(itemId, out int count) ? count : 0;

        public void AddItem(string itemId, int amount)
        {
            if (string.IsNullOrWhiteSpace(itemId)) throw new ArgumentException("Item ID is required.", nameof(itemId));
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
            _items[itemId] = GetCount(itemId) + amount;
            Changed?.Invoke();
        }
    }
}
