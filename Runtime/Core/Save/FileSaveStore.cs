using System;
using System.Collections.Generic;
using UnityEngine;

namespace ErccDev.Foundation.Core.Save
{
    /// <summary>
    /// ISaveStore over one file of a SaveFileStorage. Values are kept serialized: Set takes a snapshot and Get returns a new copy.
    /// The file is read on first access; one that cannot be read gives an empty store. Main thread only.
    /// </summary>
    public sealed class FileSaveStore : ISaveStore
    {
        private readonly SaveFileStorage _storage;
        private readonly ISaveSerializer _serializer;

        private Dictionary<string, string> _values;   // key -> serialized value; null until the first access

        /// <param name="storage">Where and how the file is written.</param>
        /// <param name="fileName">File name inside the storage folder.</param>
        /// <param name="serializer">Serializer of the values. Null uses JsonUtilitySaveSerializer.</param>
        public FileSaveStore(SaveFileStorage storage, string fileName, ISaveSerializer serializer = null)
        {
            _storage    = storage ?? throw new ArgumentNullException(nameof(storage));
            _serializer = serializer ?? new JsonUtilitySaveSerializer();
            _storage.PathOf(fileName);   // throws on an invalid name
            FileName    = fileName;
        }

        public string FileName { get; }
        public bool   IsDirty  { get; private set; }

        public IReadOnlyCollection<string> Keys => Values.Keys;

        private Dictionary<string, string> Values
        {
            get
            {
                if (_values == null) Load();
                return _values;
            }
        }

        // ---------- Values ----------

        public bool HasKey(string key) => Values.ContainsKey(Checked(key));

        public T Get<T>(string key, T defaultValue = default) => TryGet(key, out T value) ? value : defaultValue;

        public bool TryGet<T>(string key, out T value)
        {
            value = default;
            if (!Values.TryGetValue(Checked(key), out var text)) return false;

            try
            {
                value = _serializer.Deserialize<T>(text);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[FileSaveStore] '{key}' in '{FileName}' could not be read as {typeof(T).Name}: {e.Message}");
                return false;
            }
        }

        public void Set<T>(string key, T value)
        {
            string text = _serializer.Serialize(value, false);
            if (Values.TryGetValue(Checked(key), out var current) && current == text) return;

            Values[key] = text;
            IsDirty     = true;
        }

        public bool DeleteKey(string key)
        {
            if (!Values.Remove(Checked(key))) return false;
            IsDirty = true;
            return true;
        }

        public void Clear()
        {
            if (Values.Count == 0) return;
            Values.Clear();
            IsDirty = true;
        }

        // ---------- Disk ----------

        public void Flush()
        {
            if (!IsDirty) return;

            var file = new StoreFile { entries = new List<Entry>(_values.Count) };
            foreach (var pair in _values)
                file.entries.Add(new Entry { key = pair.Key, value = pair.Value });

            _storage.Write(FileName, JsonUtility.ToJson(file));
            IsDirty = false;   // stays dirty when the write throws
        }

        public void Reload() => Load();

        // ---------- Helpers ----------

        private void Load()
        {
            // Filled inside the parse, before the storage raises its events, so a handler that uses this store sees its data.
            _values = new Dictionary<string, string>(StringComparer.Ordinal);
            IsDirty = false;
            _storage.TryRead(FileName, json => _values = Parse(json), out _);
        }

        private static Dictionary<string, string> Parse(string json)
        {
            var file   = JsonUtility.FromJson<StoreFile>(json) ?? throw new FormatException("the file is empty");
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            if (file.entries == null) return values;

            foreach (var entry in file.entries)
                if (!string.IsNullOrEmpty(entry?.key)) values[entry.key] = entry.value;
            return values;
        }

        private static string Checked(string key)
            => string.IsNullOrEmpty(key) ? throw new ArgumentException("key cannot be null/empty.", nameof(key)) : key;

        // The container is always written with JsonUtility, whatever serializer the values use.
        [Serializable]
        private class StoreFile
        {
            public List<Entry> entries;
        }

        [Serializable]
        private class Entry
        {
            public string key;
            public string value;
        }
    }
}
