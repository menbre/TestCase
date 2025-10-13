using System;
using Game.Items;

namespace Game.Inventory
{
    /// <summary>Слот инвентаря: ссылка на ItemSO и текущее количество.</summary>
    [Serializable]
    public class InventorySlot
    {
        public ItemSO item;
        public int count;

        public bool IsEmpty => item == null || count <= 0;

        /// <summary>Очистить слот (item=null, count=0).</summary>
        public void Clear()
        {
            item = null;
            count = 0;
        }

        public override string ToString() => IsEmpty ? "(Empty)" : $"{item.DisplayName} x{count}";
    }
}