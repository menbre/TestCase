using Game.Items;
using System;
using UnityEngine;
using static UnityEditor.Experimental.GraphView.GraphView;

namespace Game.Inventory
{
    [DefaultExecutionOrder(-100)] // гарантирует, что Grid создастся до Start у View
    public class InventoryController : MonoBehaviour
    {
        [Header("Config")]
        [SerializeField] private int width = 5;
        [SerializeField] private int height = 4;
        [SerializeField] private ItemDatabaseSO itemDatabase;

        [SerializeField] private int itemMinStack = 3;

        public InventoryGrid Grid { get; private set; }

        public event Action<int, InventorySlot> OnSlotChanged;

        private void Awake()
        {
            Grid = new InventoryGrid(width, height);
            Grid.SlotChanged += HandleSlotChanged;
        }

        private void OnDestroy()
        {
            if (Grid != null) Grid.SlotChanged -= HandleSlotChanged;
        }

        private void HandleSlotChanged(int index)
        {
            OnSlotChanged?.Invoke(index, Grid.GetSlot(index));
        }

        public MoveResult Move(int from, int to, int amount = int.MaxValue) => Grid.Move(from, to, amount);

        // Заполнить инвентарь демо-предметами (с очисткой перед этим)
        public void FillInventory()
        {
            if (itemDatabase == null || itemDatabase.All.Count == 0)
            {
                Debug.LogWarning("No items in database");
                return;
            }

            Grid.Clear(); // чтобы не наслаивать поверх

            foreach (var item in itemDatabase.All)
            {
                int amount = 1;

                if (item.Stackable)
                {
                    amount = UnityEngine.Random.Range(itemMinStack, item.MaxStack);
                }

                Add(item, amount);
            }
        }

        // Полная очистка
        public void ClearInventory()
        {
            Grid.Clear();
        }

        public void Use(int index)
        {
            var slot = Grid.GetSlot(index);
            if (slot.IsEmpty) return;

            var item = slot.item;
            switch (item.Type)
            {
                case ItemType.Potion:
                    Grid.RemoveAt(index, 1);
                    Debug.Log($"Used potion: {item.DisplayName}. Healed +50 (demo).");
                    break;
                case ItemType.Weapon:
                    Debug.Log($"Equipped weapon: {item.DisplayName} (demo).");
                    break;
                case ItemType.Quest:
                    Debug.Log($"Quest item: {item.DisplayName}. Can't use (demo).");
                    break;
                default:
                    Debug.Log($"Used: {item.DisplayName} (demo).");
                    Grid.RemoveAt(index, 1);
                    break;
            }
        }

        public void Drop(int index, int amount = int.MaxValue)
        {
            var slot = Grid.GetSlot(index);
            if (slot.IsEmpty) return;
            string name = slot.item.DisplayName;
			int removed = Grid.RemoveAt(index, Math.Min(amount, slot.count));
            Debug.Log($"Dropped {removed} x {name}");
            // Здесь можно заспавнить предмет в мире
        }

        public int Add(ItemSO item, int amount) => Grid.TryAdd(item, amount);

        public void SortByName() => Grid.Sort(InventoryGrid.CompareByNameThenType());
        public void SortByType() => Grid.Sort(InventoryGrid.CompareByTypeThenName());

        private const string PlayerPrefsKey = "DEMO_INVENTORY";

        public void Save()
        {
            var data = new InventorySaveData { width = Grid.Width, height = Grid.Height };
            for (int i = 0; i < Grid.Capacity; i++)
            {
                var s = Grid.GetSlot(i);
                if (!s.IsEmpty && !string.IsNullOrEmpty(s.item.Id))
                {
                    data.slots.Add(new InventorySaveData.SlotData
                    {
                        index = i,
                        itemId = s.item.Id,
                        count = s.count
                    });
                }
            }
            var json = JsonUtility.ToJson(data);
            PlayerPrefs.SetString(PlayerPrefsKey, json);
            PlayerPrefs.Save();
            Debug.Log("Inventory saved");
        }

        public bool Load()
        {
            if (!PlayerPrefs.HasKey(PlayerPrefsKey)) return false;
            var json = PlayerPrefs.GetString(PlayerPrefsKey);
            var data = JsonUtility.FromJson<InventorySaveData>(json);
            if (data == null) return false;

            // снять подписку со старой сетки
            if (Grid != null) Grid.SlotChanged -= HandleSlotChanged;

            if (Grid == null || data.width != Grid.Width || data.height != Grid.Height)
            {
                Grid = new InventoryGrid(data.width, data.height);
            }
            else
            {
                Grid.Clear();
            }

            Grid.SlotChanged += HandleSlotChanged;

            foreach (var sd in data.slots)
            {
                var item = itemDatabase.GetById(sd.itemId);
                if (item == null)
                {
                    Debug.LogWarning($"Item id not found in database: {sd.itemId}");
                    continue;
                }
                if (Grid.IsIndexValid(sd.index))
                    Grid.SetSlot(sd.index, item, sd.count);
            }

            Debug.Log("Inventory loaded");
            return true;
        }

        [ContextMenu("DEBUG/Fill Demo Items")]
        public void DebugFill()
        {
            if (itemDatabase == null || itemDatabase.All.Count == 0)
            {
                Debug.LogWarning("No items in database");
                return;
            }
            foreach (var item in itemDatabase.All)
            {
                Add(item, item.Stackable ? UnityEngine.Random.Range(1, Mathf.Min(7, item.MaxStack)) : 1);
            }
        }
    }
}
