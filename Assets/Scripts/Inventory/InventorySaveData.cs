using System;
using System.Collections.Generic;

namespace Game.Inventory
{
    /// <summary>DTO для сохранения/загрузки инвентаря: размеры и список заполненных слотов.</summary>
    [Serializable]
    public class InventorySaveData
    {
        public int width;
        public int height;
        public List<SlotData> slots = new List<SlotData>();

        [Serializable]
        public class SlotData
        {
            public int index;
            public string itemId;
            public int count;
        }
    }
}