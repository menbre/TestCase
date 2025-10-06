using System;
using System.Collections.Generic;
using Game.Items;

namespace Game.Inventory
{
    public enum MoveStatus { None, Moved, Stacked, Swapped, Blocked, Partial }

    public struct MoveResult
    {
        public MoveStatus status;
        public int movedAmount;
    }

    public class InventoryGrid
    {
        public int Width { get; }
        public int Height { get; }
        public int Capacity => Width * Height;

        private readonly InventorySlot[] slots;
        public event Action<int> SlotChanged;

        public InventoryGrid(int width, int height)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException();
            Width = width; Height = height;
            slots = new InventorySlot[Capacity];
            for (int i = 0; i < slots.Length; i++) slots[i] = new InventorySlot();
        }

        public InventorySlot GetSlot(int index)
        {
            if (!IsIndexValid(index)) throw new IndexOutOfRangeException();
            return slots[index];
        }

        public bool IsIndexValid(int index) => index >= 0 && index < slots.Length;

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
                    return new MoveResult { status = MoveStatus.Moved, movedAmount = toMove };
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
                return new MoveResult { status = MoveStatus.Stacked, movedAmount = toMove };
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

        public void SetSlot(int index, ItemSO item, int count)
        {
            if (!IsIndexValid(index)) return;
            var s = slots[index];
            s.item = item;
            s.count = count;
            if (s.count <= 0 || s.item == null) s.Clear();
            SlotChanged?.Invoke(index);
        }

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
