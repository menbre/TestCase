using System;
using Game.Items;

namespace Game.Inventory
{
    [Serializable]
    public class InventorySlot
    {
        public ItemSO item;
        public int count;

        public bool IsEmpty => item == null || count <= 0;

        public void Clear()
        {
            item = null;
            count = 0;
        }

        public override string ToString() => IsEmpty ? "(Empty)" : $"{item.DisplayName} x{count}";
    }
}
