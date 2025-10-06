using Game.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class InventoryView : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private InventoryController controller;
        [SerializeField] private RectTransform gridRoot;
        [SerializeField] private GridLayoutGroup gridLayout;
        [SerializeField] private InventorySlotView slotPrefab;
        [SerializeField] private TooltipUI tooltip;
        [SerializeField] private DragItemUI dragUI;

        [Header("Actions Bar")]
        [SerializeField] private Button useButton;
        [SerializeField] private Button dropButton;
        [SerializeField] private Button sortByNameButton;
        [SerializeField] private Button sortByTypeButton;
        [SerializeField] private Button saveButton;
        [SerializeField] private Button loadButton;
        [SerializeField] private Button fillButton;
        [SerializeField] private Button clearButton;
        [SerializeField] private TextMeshProUGUI titleLabel;

        private InventorySlotView[] slotViews;
        private int selectedIndex = -1;

        private void Awake()
        {
            BuildGrid();
            controller.OnSlotChanged += OnSlotChanged;

            if (useButton) useButton.onClick.AddListener(UseSelected);
            if (dropButton) dropButton.onClick.AddListener(DropSelected);
            if (sortByNameButton) sortByNameButton.onClick.AddListener(controller.SortByName);
            if (sortByTypeButton) sortByTypeButton.onClick.AddListener(controller.SortByType);
            if (saveButton) saveButton.onClick.AddListener(Save);
            if (loadButton) loadButton.onClick.AddListener(Load);
            if (fillButton) fillButton.onClick.AddListener(controller.FillInventory);
            if (clearButton) clearButton.onClick.AddListener(controller.ClearInventory);
        }

        private void Start()
        {
            controller.FillInventory();
        }

        private void OnDestroy()
        {
            if (controller != null)
                controller.OnSlotChanged -= OnSlotChanged;

            if (slotViews != null)
                foreach (var v in slotViews)
                    if (v != null) v.Selected -= HandleSelected;

            if (useButton) useButton.onClick.RemoveListener(UseSelected);
            if (dropButton) dropButton.onClick.RemoveListener(DropSelected);
            if (sortByNameButton) sortByNameButton.onClick.RemoveListener(controller.SortByName);
            if (sortByTypeButton) sortByTypeButton.onClick.RemoveListener(controller.SortByType);
            if (saveButton) saveButton.onClick.RemoveListener(Save);
            if (loadButton) loadButton.onClick.RemoveListener(Load);
            if (fillButton) fillButton.onClick.RemoveListener(controller.FillInventory);
            if (clearButton) clearButton.onClick.RemoveListener(controller.ClearInventory);
        }

        private void BuildGrid()
        {
            if (controller == null || controller.Grid == null)
            {
                Debug.LogError("InventoryView: controller or controller.Grid is null");
                return;
            }
            if (gridRoot == null || slotPrefab == null)
            {
                Debug.LogError("InventoryView: gridRoot or slotPrefab is null");
                return;
            }

            int capacity = controller.Grid.Capacity;
            slotViews = new InventorySlotView[capacity];

            if (gridLayout != null)
            {
                gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                gridLayout.constraintCount = controller.Grid.Width;
            }

            for (int i = 0; i < capacity; i++)
            {
                var view = Instantiate(slotPrefab, gridRoot);
                view.Init(i, controller, tooltip, dragUI, gridRoot);
                view.Selected += HandleSelected;
                slotViews[i] = view;
            }

            RefreshAll();
        }

        private void HandleSelected(int index)
        {
            if (selectedIndex == index) return;
            if (selectedIndex >= 0 && selectedIndex < slotViews.Length)
                slotViews[selectedIndex].SetSelected(false);

            selectedIndex = index;
            if (selectedIndex >= 0) slotViews[selectedIndex].SetSelected(true);
        }

        private void RefreshAll()
        {
            for (int i = 0; i < slotViews.Length; i++)
            {
                slotViews[i].UpdateView(controller.Grid.GetSlot(i));
                slotViews[i].SetSelected(i == selectedIndex);
            }
            titleLabel?.SetText($"Система инвентаря с drag & drop | {controller.Grid.Width}x{controller.Grid.Height}");
        }

        private void OnSlotChanged(int index, InventorySlot slot)
        {
            if (index >= 0 && index < slotViews.Length)
                slotViews[index].UpdateView(slot);
        }

        private void UseSelected()
        {
            if (selectedIndex >= 0) controller.Use(selectedIndex);
        }

        private void DropSelected()
        {
            if (selectedIndex >= 0) controller.Drop(selectedIndex, int.MaxValue);
        }

        // Кнопки Save/Load можно повесить на эти методы, если надо
        public void Save() => controller.Save();
        public void Load()
        {
            if (controller.Load())
            {
                if (slotViews == null || slotViews.Length != controller.Grid.Capacity)
                {
                    foreach (Transform child in gridRoot) Destroy(child.gameObject);
                    BuildGrid();
                }
                else
                {
                    RefreshAll();
                }
            }
        }
    }
}
