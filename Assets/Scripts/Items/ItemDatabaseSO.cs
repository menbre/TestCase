using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game.Items
{
    [CreateAssetMenu(menuName = "Game/Item Database", fileName = "ItemDatabase")]
    public class ItemDatabaseSO : ScriptableObject
    {
        [SerializeField] private List<ItemSO> items = new List<ItemSO>();
        private Dictionary<string, ItemSO> map;

        private void OnEnable() => BuildMap();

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

        public ItemSO GetById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (map == null || map.Count != items.Count) BuildMap();
            return map.TryGetValue(id, out var item) ? item : null;
        }

        public IReadOnlyList<ItemSO> All => items;
    }
}
