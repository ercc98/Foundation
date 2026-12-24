using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace ErccDev.Foundation.Audio.Editor
{
    /// <summary>The ids of every SoundGroup in the project. Cached: it is read again after a group changes.</summary>
    internal static class SoundIdIndex
    {
        public readonly struct Item
        {
            public readonly string Group, Id;
            public Item(string group, string id) { Group = group; Id = id; }
            public string Path => $"{Group}/{Id}";
        }

        private static List<Item> _items;

        /// <summary>Every group and id, sorted, each pair once.</summary>
        public static IReadOnlyList<Item> Items => _items ??= Read();

        public static void Invalidate() => _items = null;

        /// <summary>Text for a field that holds this id: Group/id, or the id marked as missing when no group has it.</summary>
        public static string Describe(string id)
        {
            if (string.IsNullOrEmpty(id)) return "(none)";

            int    groups = 0;
            string path   = null;
            foreach (var item in Items)
                if (item.Id == id) { groups++; path ??= item.Path; }

            return groups switch
            {
                0 => $"{id} (missing)",
                1 => path,
                _ => $"{id} ({groups} groups)"
            };
        }

        /// <summary>Every SoundGroup asset in the project.</summary>
        public static IEnumerable<SoundGroup> LoadGroups()
            => AssetDatabase.FindAssets($"t:{nameof(SoundGroup)}")
                            .Select(AssetDatabase.GUIDToAssetPath)
                            .Distinct()
                            .Select(AssetDatabase.LoadAssetAtPath<SoundGroup>)
                            .Where(g => g != null);

        private static List<Item> Read()
            => LoadGroups().SelectMany(g => (g.entries ?? Array.Empty<SoundEntry>())
                               .Where(e => !string.IsNullOrEmpty(e?.id))
                               .Select(e => new Item(g.name, e.id)))
                           .Distinct()
                           .OrderBy(i => i.Path, StringComparer.OrdinalIgnoreCase)
                           .ToList();

        // An undo changes a group without an import.
        [InitializeOnLoadMethod]
        private static void WatchUndo() => Undo.undoRedoPerformed += Invalidate;

        // A deleted asset has no type left to check, so any .asset counts.
        private class Refresher : AssetPostprocessor
        {
            private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
            {
                if (HasAsset(imported) || HasAsset(deleted) || HasAsset(moved)) Invalidate();
            }

            private static bool HasAsset(string[] paths) => Array.Exists(paths, p => p.EndsWith(".asset", StringComparison.OrdinalIgnoreCase));
        }
    }
}
