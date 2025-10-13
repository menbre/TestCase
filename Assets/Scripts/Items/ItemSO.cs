using UnityEngine;

namespace Game.Items
{
    /// <summary>
    /// Дефиниция предмета (ScriptableObject): имя, иконка, описание, тип, стекуемость, MaxStack, стабильный Id для сейвов.
    /// Не содержит изменяемого состояния (количества) — оно хранится в инвентаре.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Item", fileName = "Item_")]
    public class ItemSO : ScriptableObject
    {
        [SerializeField] private string id;               // уникальный ID для сохранений
        public string Id => id;

        [SerializeField] private string displayName;
        public string DisplayName => displayName;

        [SerializeField] private Sprite icon;
        public Sprite Icon => icon;

        [SerializeField, TextArea] private string description;
        public string Description => description;

        [SerializeField] private ItemType type;
        public ItemType Type => type;

        [SerializeField] private bool stackable = true;
        public bool Stackable => stackable;

        [SerializeField, Min(1)] private int maxStack = 99;
        public int MaxStack => maxStack;

#if UNITY_EDITOR
        /// <summary>
        /// В редакторе: выправляет MaxStack для не стекуемых и гарантирует заполнение стабильного Id (GUID).
        /// </summary>
        private void OnValidate()
        {
            if (!stackable) maxStack = 1;
            else if (maxStack < 1) maxStack = 1;

            if (string.IsNullOrWhiteSpace(id))
                id = UnityEditor.GUID.Generate().ToString();
        }
#endif
    }
}