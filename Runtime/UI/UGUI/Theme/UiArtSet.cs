using System;
using System.Collections.Generic;
using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>The art behind one key. With a prefab and a sprite, the prefab wins; with neither, nothing is shown.</summary>
    [Serializable]
    public struct UiArtEntry
    {
        [UiArtKey] public string key;
        public Sprite     sprite;
        public GameObject prefab;
        /// <summary>A white shape that takes the colour of its place, like an icon. Off keeps its own colours.</summary>
        public bool       tint;
    }

    /// <summary>A game's art by key. What it does not have comes from <see cref="fallback"/>.</summary>
    [CreateAssetMenu(fileName = "UiArtSet", menuName = "ErccDev/UI/Art Set")]
    public class UiArtSet : ScriptableObject
    {
        private const int MaxDepth = 8;   // a set may fall back to itself

        public UiArtSet fallback;
        [SerializeField] internal List<UiArtEntry> entries = new();

        public bool TryGet(string key, out UiArtEntry entry)
        {
            int depth = 0;
            for (var set = this; set && depth < MaxDepth; set = set.fallback, depth++)
            {
                foreach (var candidate in set.entries)
                {
                    if (candidate.key != key) continue;
                    entry = candidate;
                    return true;
                }
            }

            entry = default;
            return false;
        }
    }
}
