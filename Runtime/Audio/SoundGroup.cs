using System.Collections.Generic;
using UnityEngine;

namespace ErccDev.Foundation.Audio
{
    [CreateAssetMenu(menuName = "ErccDev/Audio/Sound Group")]
    public class SoundGroup : ScriptableObject
    {
        public SoundEntry[] entries;
        private Dictionary<string, SoundEntry> _map;

        public void Init()
        {
            if (_map != null) return;
            _map = new Dictionary<string, SoundEntry>(entries?.Length ?? 0);
            if (entries == null) return;
            foreach (var e in entries)
            {
                if (e != null && !string.IsNullOrEmpty(e.id) && !_map.ContainsKey(e.id))
                    _map.Add(e.id, e);
            }
        }

        public SoundEntry Get(string id)
        {
            if (_map == null) Init();
            return (id != null && _map != null && _map.TryGetValue(id, out var e)) ? e : null;
        }

        /// <summary>Ids used by more than one entry, each listed once. Only the first entry of each plays.</summary>
        public List<string> FindDuplicateIds()
        {
            var duplicates = new List<string>();
            if (entries == null) return duplicates;

            var seen = new HashSet<string>();
            foreach (var e in entries)
                if (e != null && !string.IsNullOrEmpty(e.id) && !seen.Add(e.id) && !duplicates.Contains(e.id))
                    duplicates.Add(e.id);
            return duplicates;
        }

        /// <summary>Forgets the ids read before, so edited entries are found. Runs after an edit in the inspector; overrides must call base.</summary>
        protected virtual void OnValidate() => _map = null;

        /// <summary>Reads the entries again: with domain reload off, the map of the last run is still here.</summary>
        internal void Rebuild()
        {
            _map = null;
            Init();
        }
    }
}