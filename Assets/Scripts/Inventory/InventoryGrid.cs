using System;
using System.Collections.Generic;
using Game.Items;

namespace Game.Inventory
{
    public enum MoveStatus { None, Moved, Stacked, Swapped, Blocked, Partial }

    /// <summary>Результат операции перемещения: статус и количество, которое реально перенеслось.</summary>
    public struct MoveResult
    {
        public MoveStatus status;
        public int movedAmount;
    }

    /// <summary>
    /// Модель инвентаря (чистый C#), хранит массив слотов и подаёт события SlotChanged при любых изменениях.
    /// Не зависит от Unity API, удобна для тестов и переиспользования.
    /// </summary>
    public class InventoryGrid
    {
        /// <summary>Ширина (кол-во колонок).</summary>
        public int Width { get; }

        /// <summary>Высота (кол-во строк).</summary>
        public int Height { get; }

        /// <summary>Ёмкость = Width * Height.</summary>
        public int Capacity => Width * Height;

        private readonly InventorySlot[] slots;

        /// <summary>Событие об изменении конкретного слота (передаётся индекс).</summary>
        public event Action<int> SlotChanged;

        /// <summary>Создать сетку указанного размера (все слоты пустые).</summary>
        public InventoryGrid(int width, int height)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException();
            Width = width; Height = height;
            slots = new InventorySlot[Capacity];
            for (int i = 0; i < slots.Length; i++) slots[i] = new InventorySlot();
        }

        /// <summary>Получить слот по индексу (с проверкой границ).</summary>
        public InventorySlot GetSlot(int index)
        {
            if (!IsIndexValid(index)) throw new IndexOutOfRangeException();
            return slots[index];
        }

        /// <summary>Проверка валидности индекса.</summary>
        public bool IsIndexValid(int index) => index >= 0 && index < slots.Length;

        /// <summary>
        /// Пытается добавить указанное количество предмета.
        /// - Сначала достаковывает в существующие стеки того же предмета (до MaxStack).
        /// - Затем заполняет пустые ячейки (для не стекуемых — по 1).
        /// Возвращает остаток (если не всё поместилось).
        /// </summary>
        public int TryAdd(ItemSO item, int amount)
        {
            if (item == null || amount <= 0) return amount;
            int remaining = amount;

            // 1) Достакать в существующие стеки
            if (item.Stackable)
            {
                for (int i = 0; i < slots.Length && remaining > 0; i++)
                {
                    var s = slots[i];
                    if (!s.IsEmpty && s.item == item && s.count < item.MaxStack)
                    {
                        int space = item.MaxStack - s.count;
                        int toAdd = Math.Min(space, remaining);
                        s.count += toAdd;
                        remaining -= toAdd;
                        SlotChanged?.Invoke(i);
                    }
                }
            }

            // 2) Заполнять пустые ячейки
            for (int i = 0; i < slots.Length && remaining > 0; i++)
            {
                var s = slots[i];
                if (s.IsEmpty)
                {
                    if (item.Stackable)
                    {
                        int toAdd = Math.Min(item.MaxStack, remaining);
                        s.item = item;
                        s.count = toAdd;
                        remaining -= toAdd;
                        SlotChanged?.Invoke(i);
                    }
                    else
                    {
                        s.item = item;
                        s.count = 1;
                        remaining -= 1;
                        SlotChanged?.Invoke(i);
                    }
                }
            }

            return remaining;
        }

        /// <summary>
        /// Добавить количество в конкретный слот (если пуст — инициализировать).
        /// Вернёт остаток, если не всё поместилось.
        /// </summary>
        public int AddToSlot(int index, ItemSO item, int amount)
        {
            if (!IsIndexValid(index) || item == null || amount <= 0) return amount;
            var s = slots[index];
            int remaining = amount;

            if (s.IsEmpty)
            {
                if (item.Stackable)
                {
                    int toAdd = Math.Min(item.MaxStack, remaining);
                    s.item = item;
                    s.count = toAdd;
                    remaining -= toAdd;
                    SlotChanged?.Invoke(index);
                }
                else
                {
                    s.item = item;
                    s.count = 1;
                    remaining -= 1;
                    SlotChanged?.Invoke(index);
                }
                return remaining;
            }

            if (s.item == item && item.Stackable)
            {
                int space = item.MaxStack - s.count;
                if (space > 0)
                {
                    int toAdd = Math.Min(space, remaining);
                    s.count += toAdd;
                    remaining -= toAdd;
                    SlotChanged?.Invoke(index);
                }
            }
            return remaining;
        }

        /// <summary>
        /// Перенести предметы между слотами.
        /// - Пустая цель: перемещение (с учётом MaxStack). Если перенесено меньше запрошенного — Partial.
        /// - Тот же предмет и стекуется: стэкинг (если не всё влезло — Partial).
        /// - Разные предметы и переносится весь стак: свап (Swapped).
        /// Иначе: Blocked.
        /// </summary>
        public MoveResult Move(int fromIndex, int toIndex, int amount = int.MaxValue)
        {
            if (!IsIndexValid(fromIndex) || !IsIndexValid(toIndex) || fromIndex == toIndex)
                return new MoveResult { status = MoveStatus.Blocked, movedAmount = 0 };

            var from = slots[fromIndex];
            var to = slots[toIndex];
            if (from.IsEmpty) return new MoveResult { status = MoveStatus.Blocked, movedAmount = 0 };

            int moveAmount = Math.Min(amount, from.count);

            // Пустая цель
            if (to.IsEmpty)
            {
                if (from.item.Stackable)
                {
                    int toMove = Math.Min(moveAmount, from.item.MaxStack);
                    to.item = from.item;
                    to.count = toMove;
                    from.count -= toMove;
                    if (from.count == 0) from.Clear();
                    SlotChanged?.Invoke(fromIndex);
                    SlotChanged?.Invoke(toIndex);

                    var status = (toMove < moveAmount) ? MoveStatus.Partial : MoveStatus.Moved;
                    return new MoveResult { status = status, movedAmount = toMove };
                }
                else
                {
                    to.item = from.item;
                    to.count = 1;
                    from.count -= 1;
                    if (from.count == 0) from.Clear();
                    SlotChanged?.Invoke(fromIndex);
                    SlotChanged?.Invoke(toIndex);
                    return new MoveResult { status = MoveStatus.Moved, movedAmount = 1 };
                }
            }

            // Тот же предмет и стекуется — стекаем
            if (to.item == from.item && from.item.Stackable)
            {
                int space = from.item.MaxStack - to.count;
                if (space <= 0) return new MoveResult { status = MoveStatus.Blocked, movedAmount = 0 };

                int toMove = Math.Min(space, moveAmount);
                to.count += toMove;
                from.count -= toMove;
                if (from.count == 0) from.Clear();
                SlotChanged?.Invoke(fromIndex);
                SlotChanged?.Invoke(toIndex);

                var status = (toMove < moveAmount) ? MoveStatus.Partial : MoveStatus.Stacked;
                return new MoveResult { status = status, movedAmount = toMove };
            }

            // Разные предметы: свап (только полный стак)
            if (moveAmount == from.count)
            {
                var tmpItem = to.item;
                var tmpCount = to.count;
                to.item = from.item;
                to.count = from.count;
                from.item = tmpItem;
                from.count = tmpCount;
                SlotChanged?.Invoke(fromIndex);
                SlotChanged?.Invoke(toIndex);
                return new MoveResult { status = MoveStatus.Swapped, movedAmount = to.count };
            }

            return new MoveResult { status = MoveStatus.Blocked, movedAmount = 0 };
        }

        /// <summary>Снять с указанного слота amount штук. Возвращает, сколько реально снято.</summary>
        public int RemoveAt(int index, int amount)
        {
            if (!IsIndexValid(index) || amount <= 0) return 0;
            var s = slots[index];
            if (s.IsEmpty) return 0;
            int removed = Math.Min(s.count, amount);
            s.count -= removed;
            if (s.count <= 0) s.Clear();
            SlotChanged?.Invoke(index);
            return removed;
        }

        /// <summary>Полная очистка инвентаря с эвентами на изменённые слоты.</summary>
        public void Clear()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty)
                {
                    slots[i].Clear();
                    SlotChanged?.Invoke(i);
                }
            }
        }

        /// <summary>Прямо установить содержимое слота (для загрузки/отладки).</summary>
        public void SetSlot(int index, ItemSO item, int count)
        {
            if (!IsIndexValid(index)) return;
            var s = slots[index];
            s.item = item;
            s.count = count;
            if (s.count <= 0 || s.item == null) s.Clear();
            SlotChanged?.Invoke(index);
        }

        /// <summary>
        /// Сортировка непустых слотов по компаратору. Безопасная запись (снапшот значений).
        /// В начало массива записываются отсортированные значения, хвост очищается.
        /// </summary>
        public void Sort(Comparison<InventorySlot> comparison)
        {
            // собрать непустые значения
            var nonEmpty = new List<(ItemSO item, int count)>();
            for (int i = 0; i < slots.Length; i++)
                if (!slots[i].IsEmpty)
                    nonEmpty.Add((slots[i].item, slots[i].count));

            // временные слоты для сравнения
            var tempSlots = new List<InventorySlot>(nonEmpty.Count);
            foreach (var (item, count) in nonEmpty)
                tempSlots.Add(new InventorySlot { item = item, count = count });

            tempSlots.Sort(comparison);

            // записать отсортированные в начало массива, хвост очистить
            int k = 0;
            for (; k < tempSlots.Count; k++)
            {
                slots[k].item = tempSlots[k].item;
                slots[k].count = tempSlots[k].count;
                SlotChanged?.Invoke(k);
            }
            for (; k < slots.Length; k++)
            {
                if (!slots[k].IsEmpty)
                {
                    slots[k].Clear();
                    SlotChanged?.Invoke(k);
                }
            }
        }

        /// <summary>Компаратор: по имени (без регистров), затем по типу.</summary>
        public static Comparison<InventorySlot> CompareByNameThenType()
        {
            return (a, b) =>
            {
                if (a.IsEmpty && b.IsEmpty) return 0;
                if (a.IsEmpty) return 1;
                if (b.IsEmpty) return -1;
                int nameCmp = string.Compare(a.item.DisplayName, b.item.DisplayName, StringComparison.OrdinalIgnoreCase);
                if (nameCmp != 0) return nameCmp;
                return a.item.Type.CompareTo(b.item.Type);
            };
        }

        /// <summary>Компаратор: по типу, затем по имени (без регистров).</summary>
        public static Comparison<InventorySlot> CompareByTypeThenName()
        {
            return (a, b) =>
            {
                if (a.IsEmpty && b.IsEmpty) return 0;
                if (a.IsEmpty) return 1;
                if (b.IsEmpty) return -1;
                int typeCmp = a.item.Type.CompareTo(b.item.Type);
                if (typeCmp != 0) return typeCmp;
                return string.Compare(a.item.DisplayName, b.item.DisplayName, StringComparison.OrdinalIgnoreCase);
            };
        }
    }
}