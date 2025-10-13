using System;
using Game.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Представление одного слота: тултип, выбор, двойной клик Use, ПКМ Drop 1, drag&drop с учетом Shift-половины.
    /// Безопасная отмена, если отпустили «между ячейками» (внутри области инвентаря).
    /// </summary>
    public class InventorySlotView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI countLabel;
        [SerializeField] private Image selectionHighlight;

        public int Index { get; private set; }
        private InventoryController controller;
        private RectTransform inventoryArea;
        private TooltipUI tooltip;
        private DragItemUI dragUI;

        public event Action<int> Selected;

        private int dragAmount;
        private float lastClickTime = -1f;
        private const float DoubleClickDelay = 0.25f;
        private InventorySlot cachedSlot;

        /// <summary>Инициализация слота ссылками на контроллер и утилиты UI.</summary>
        public void Init(int index, InventoryController controller, TooltipUI tooltip, DragItemUI dragUI, RectTransform inventoryArea)
        {
            Index = index;
            this.controller = controller;
            this.tooltip = tooltip;
            this.dragUI = dragUI;
            this.inventoryArea = inventoryArea;

            UpdateView(controller.Grid.GetSlot(index));
            SetSelected(false);
        }

        /// <summary>Обновить визуал слота по данным (иконка, количество).</summary>
        public void UpdateView(InventorySlot slot)
        {
            cachedSlot = slot;
            if (slot.IsEmpty)
            {
                icon.enabled = false;
                countLabel.text = "";
            }
            else
            {
                icon.enabled = true;
                icon.sprite = slot.item.Icon;
                countLabel.text = slot.item.Stackable && slot.count > 1 ? slot.count.ToString() : "";
            }
        }

        /// <summary>Показать/скрыть выделение слота.</summary>
        public void SetSelected(bool on)
        {
            if (selectionHighlight != null) selectionHighlight.enabled = on;
        }

        /// <summary>Показать тултип при наведении.</summary>
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!cachedSlot.IsEmpty)
                tooltip.Show(BuildTitle(cachedSlot), cachedSlot.item.Description, cachedSlot.item.Icon);
        }

        /// <summary>Спрятать тултип при уходе курсора.</summary>
        public void OnPointerExit(PointerEventData eventData)
        {
            tooltip.Hide();
        }

        /// <summary>Выбор слота, двойной клик ЛКМ — Use, ПКМ — Drop 1.</summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            Selected?.Invoke(Index);

            if (eventData.button == PointerEventData.InputButton.Left)
            {
                float t = Time.unscaledTime;
                if (t - lastClickTime <= DoubleClickDelay)
                {
                    controller.Use(Index);
                    lastClickTime = -1f;
                }
                else
                {
                    lastClickTime = t;
                }
            }
            else if (eventData.button == PointerEventData.InputButton.Right)
            {
                if (!cachedSlot.IsEmpty) controller.Drop(Index, 1);
            }
        }

        /// <summary>Начало перетаскивания: рассчитываем количество (Shift — половина) и показываем drag-иконку.</summary>
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (cachedSlot.IsEmpty) return;
            dragAmount = cachedSlot.count;
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                dragAmount = Mathf.CeilToInt(dragAmount / 2f);

            tooltip.Hide();
            dragUI.Show(cachedSlot.item.Icon, dragAmount);
        }

        /// <summary>Во время драга ничего не делаем — позиционированием занимается DragItemUI.</summary>
        public void OnDrag(PointerEventData eventData) { }

        /// <summary>
        /// Завершение перетаскивания:
        /// - если над другим слотом — Move(from->to, dragAmount);
        /// - если внутри области инвентаря, но не над слотом — отмена (cancel);
        /// - если вне области инвентаря — Drop(dragAmount).
        /// </summary>
        public void OnEndDrag(PointerEventData eventData)
        {
            if (dragUI != null) dragUI.Hide();

            var results = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(eventData, results);
            InventorySlotView target = null;
            foreach (var r in results)
            {
                target = r.gameObject.GetComponentInParent<InventorySlotView>();
                if (target != null) break;
            }

            if (target == null)
            {
                // если курсор в пределах области инвентаря — отменяем дроп
                bool overInventory = inventoryArea != null &&
                    RectTransformUtility.RectangleContainsScreenPoint(
                        inventoryArea,
                        eventData.position,
                        inventoryArea.GetComponentInParent<Canvas>()?.worldCamera
                    );

                if (overInventory)
                {
                    // Cancel: ничего не делаем, предмет остаётся на месте
                    return;
                }

                // курсор вне области инвентаря — дропаем
                if (!cachedSlot.IsEmpty) controller.Drop(Index, dragAmount);
            }
            else
            {
                controller.Move(Index, target.Index, dragAmount);
            }
        }

        /// <summary>Собрать заголовок для тултипа (Имя, xКол-во, Тип).</summary>
        private string BuildTitle(InventorySlot slot)
        {
            string type = slot.item.Type.ToString();
            string name = slot.item.DisplayName;
            return slot.item.Stackable && slot.count > 1 ? $"{name} x{slot.count} ({type})" : $"{name} ({type})";
        }
    }
}