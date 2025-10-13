using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Items
{
    /// <summary>
    /// База предметов: хранит список ItemSO и строит карту Id -> ItemSO.
    /// Позволяет надёжно резолвить предметы из сейвов по стабильному Id.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Item Database", fileName = "ItemDatabase")]
    public class ItemDatabaseSO : ScriptableObject
    {
        [SerializeField] private List<ItemSO> items = new List<ItemSO>();
        private Dictionary<string, ItemSO> map;

        /// <summary>Перестроить карту при активации ассета.</summary>
        private void OnEnable() => BuildMap();

#if UNITY_EDITOR
        /// <summary>В редакторе пересобираем карту при изменении ассета (устойчиво к дублям/нулям).</summary>
        private void OnValidate() => BuildMap();
#endif

        /// <summary>
        /// Полная пересборка словаря Id->ItemSO.
        /// Логирует дубли Id и пропускает пустые записи.
        /// </summary>
        public void BuildMap()
        {
            map = new Dictionary<string, ItemSO>(StringComparer.Ordinal);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var it in items)
            {
                if (it == null || string.IsNullOrEmpty(it.Id)) continue;
                if (!seen.Add(it.Id))
                    Debug.LogWarning($"Duplicate ItemSO Id detected: {it.Id} ({it.name})");
                map[it.Id] = it;
            }
        }

        /// <summary>Найти предмет по стабильному Id. Возвращает null, если нет в базе.</summary>
        public ItemSO GetById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (map == null) BuildMap();
            return map.TryGetValue(id, out var item) ? item : null;
        }

        /// <summary>Все зарегистрированные предметы (для заполнения демо/редактора).</summary>
        public IReadOnlyList<ItemSO> All => items;
    }
}