using Game.Items;
using System;
using UnityEngine;

namespace Game.Inventory
{
    /// <summary>
    /// Контроллер: мост между UI/миром и моделью (InventoryGrid).
    /// Содержит бизнес-операции (Use/Drop/Sort/Save/Load) и демо-утилиты (Fill/Clear).
    /// </summary>
    [DefaultExecutionOrder(-100)] // гарантирует, что Grid создастся до Start у View
    public class InventoryController : MonoBehaviour
    {
        [Header("Config")]
        [SerializeField] private int width = 5;
        [SerializeField] private int height = 4;
        [SerializeField] private ItemDatabaseSO itemDatabase;

        [Tooltip("Минимум для демо-количества стекуемых предметов")]
        [SerializeField] private int itemMinStack = 3;

        public InventoryGrid Grid { get; private set; }

        /// <summary>Событие UI: пробрасываем наружу изменения слота модели.</summary>
        public event Action<int, InventorySlot> OnSlotChanged;

        /// <summary>Создать модель инвентаря и подписаться на её события.</summary>
        private void Awake()
        {
            Grid = new InventoryGrid(width, height);
            Grid.SlotChanged += HandleSlotChanged;
        }

        /// <summary>Симметричная отписка от событий модели.</summary>
        private void OnDestroy()
        {
            if (Grid != null) Grid.SlotChanged -= HandleSlotChanged;
        }

        /// <summary>Внутренний обработчик: ретранслируем слот наружу.</summary>
        private void HandleSlotChanged(int index)
        {
            OnSlotChanged?.Invoke(index, Grid.GetSlot(index));
        }

        /// <summary>Обёртка для UI: переместить предметы между слотами.</summary>
        public MoveResult Move(int from, int to, int amount = int.MaxValue) => Grid.Move(from, to, amount);

        /// <summary>
        /// Заполнить инвентарь демо-предметами из базы.
        /// Для стекуемых берётся случайное количество в диапазоне [itemMinStack .. MaxStack] (включительно), с зажимом нижней границы.
        /// </summary>
        [ContextMenu("DEBUG/Fill Demo Items")]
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
                    int lower = Mathf.Max(1, Mathf.Min(itemMinStack, item.MaxStack));
                    int upper = item.MaxStack;
                    amount = UnityEngine.Random.Range(lower, upper + 1); // верхняя граница включительно
                }

                Add(item, amount);
            }
        }

        /// <summary>Полностью очистить инвентарь.</summary>
        public void ClearInventory()
        {
            Grid.Clear();
        }

        /// <summary>Использовать предмет из слота. Примерная логика: зелье тратится, weapon — лог.</summary>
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

        /// <summary>
        /// Выбросить предмет из слота (пока только удаление из инвентаря и лог).
        /// Для игры сюда можно добавить спавн префаба предмета в мире.
        /// </summary>
        public void Drop(int index, int amount = int.MaxValue)
        {
            var slot = Grid.GetSlot(index);
            if (slot.IsEmpty) return;
            string name = slot.item.DisplayName;
            int removed = Grid.RemoveAt(index, Math.Min(amount, slot.count));
            Debug.Log($"Dropped {removed} x {name}");
        }

        /// <summary>Добавить предметы через TryAdd, вернуть остаток (если не всё поместилось).</summary>
        public int Add(ItemSO item, int amount) => Grid.TryAdd(item, amount);

        /// <summary>Сортировка по имени (затем по типу).</summary>
        public void SortByName() => Grid.Sort(InventoryGrid.CompareByNameThenType());

        /// <summary>Сортировка по типу (затем по имени).</summary>
        public void SortByType() => Grid.Sort(InventoryGrid.CompareByTypeThenName());

        private const string PlayerPrefsKey = "DEMO_INVENTORY";

        /// <summary>
        /// Сохранить инвентарь в PlayerPrefs (JSON):
        /// размеры и список заполненных слотов (index, itemId, count).
        /// </summary>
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

        /// <summary>
        /// Загрузить из PlayerPrefs. Корректно переподписывает новый Grid (если размеры отличаются).
        /// Использует базу для резолва itemId -> ItemSO.
        /// </summary>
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
    }
}