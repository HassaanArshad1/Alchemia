using System.Collections.Generic;
using UnityEngine;

namespace Alchemia.Data
{
    [CreateAssetMenu(fileName = "ItemRegistry", menuName = "Alchemia/Item Registry")]
    public class ItemRegistry : ScriptableObject
    {
        [SerializeField] private List<MergeItem> items = new List<MergeItem>();

        private Dictionary<string, MergeItem> lookup;

        private void OnEnable()
        {
            BuildLookup();
        }

        private void BuildLookup()
        {
            lookup = new Dictionary<string, MergeItem>();
            foreach (MergeItem item in items)
            {
                if (item == null) continue;

                string key = item.Key;
                if (lookup.ContainsKey(key))
                {
                    Debug.LogWarning($"ItemRegistry: duplicate key '{key}' on '{item.name}' — check for a chainId/tier collision.");
                    continue;
                }
                lookup[key] = item;
            }
        }
        
        public static string MakeKey(string chainId, int tier) => $"{chainId}_{tier}";
        
        public MergeItem GetItem(string chainId, int tier)
        {
            if (lookup == null) BuildLookup();

            lookup.TryGetValue(MakeKey(chainId, tier), out MergeItem result);
            if (result == null)
                Debug.LogWarning($"ItemRegistry: no MergeItem found for '{MakeKey(chainId, tier)}'.");

            return result;
        }

        // Silent lookup for cases where a missing item is expected (e.g. probing for the next tier).
        public bool TryGetItem(string chainId, int tier, out MergeItem item)
        {
            if (lookup == null) BuildLookup();
            return lookup.TryGetValue(MakeKey(chainId, tier), out item) && item != null;
        }

        // Returns null at the top of a chain. That is expected, so no warning is logged.
        public MergeItem GetNextTier(MergeItem current)
        {
            TryGetItem(current.ChainId, current.Tier + 1, out MergeItem next);
            return next;
        }

        public bool IsMaxTier(MergeItem item) => GetNextTier(item) == null;
    }
}
