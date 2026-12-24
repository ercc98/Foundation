using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace ErccDev.Foundation.Core.Save
{
    /// <summary>
    /// JSON-based implementation of ISaveService.
    /// Writes/reads files under a base directory (by default Application.persistentDataPath).
    /// Supports ScriptableObjects (overwrite) and plain serializable objects.
    /// </summary>
    /// <remarks>
    /// The serializer applies to the plain object API only. ScriptableObjects always use JsonUtility: they are loaded by
    /// overwriting an existing asset, which other serializers cannot do correctly.
    /// </remarks>
    public class JsonFileSaveService : ISaveService, ISaveFileOps, IAsyncSaveService
    {
        private readonly ISaveSerializer _serializer;

        /// <param name="baseDirectory">
        /// Optional base directory for all save files.
        /// If null or empty, uses Application.persistentDataPath.
        /// </param>
        public JsonFileSaveService(string baseDirectory = null) : this(new SaveFileStorage(baseDirectory), null) { }

        /// <param name="storage">Where and how the files are written (folder, versioning, compression, encryption).</param>
        /// <param name="serializer">Serializer of the plain object API. Null uses JsonUtilitySaveSerializer.</param>
        public JsonFileSaveService(SaveFileStorage storage, ISaveSerializer serializer)
        {
            Storage     = storage ?? throw new ArgumentNullException(nameof(storage));
            _serializer = serializer ?? new JsonUtilitySaveSerializer();
        }

        /// <summary>The files behind this service. Pass it to SaveStore.Configure to share the folder and options.</summary>
        public SaveFileStorage Storage { get; }

        // ---------- ScriptableObject API ----------

        public void SaveSO<T>(T data, string fileName, bool pretty = true) where T : ScriptableObject
        {
            if (!data) return;
            Storage.Write(fileName, JsonUtility.ToJson(data, pretty));
        }

        public void LoadSO<T>(T data, string fileName) where T : ScriptableObject
        {
            if (!data) return;
            if (Storage.TryRead(fileName, json => { JsonUtility.FromJsonOverwrite(RequireText(json), data); return true; }, out _)) return;

            // If no file exists yet, save the current default state (an unreadable file keeps the current data)
            if (!Storage.Exists(fileName))
                SaveSO(data, fileName);
        }

        /// <summary>
        /// Writes the keyed format (matched by SO name + type on load, so reordering the list is safe)
        /// plus the legacy index list, so older package versions can still read the file.
        /// </summary>
        public void SaveAllSO(List<ScriptableObject> dataObjects, string fileName, bool pretty = true)
        {
            if (dataObjects == null || dataObjects.Count == 0) return;
            Storage.Write(fileName, ListToJson(dataObjects, pretty));
        }

        private static string ListToJson(List<ScriptableObject> dataObjects, bool pretty)
        {
            var keys    = BuildKeys(dataObjects);
            var payload = new JsonDataList
            {
                jsonData = new List<string>(dataObjects.Count),
                entries  = new List<JsonEntry>(dataObjects.Count)
            };

            for (int i = 0; i < dataObjects.Count; i++)
            {
                var so = dataObjects[i];
                if (!so)
                {
                    payload.jsonData.Add(null);
                    continue;
                }

                string soJson = JsonUtility.ToJson(so, pretty);
                payload.jsonData.Add(soJson);
                payload.entries.Add(new JsonEntry { key = keys[i], json = soJson });
            }

            return JsonUtility.ToJson(payload, pretty);
        }

        /// <summary>Loads by key when the file has entries; a legacy index-only file falls back to list order.</summary>
        public void LoadAllSO(List<ScriptableObject> dataObjects, string fileName)
        {
            if (dataObjects == null || dataObjects.Count == 0) return;

            if (!Storage.TryRead(fileName, json => JsonUtility.FromJson<JsonDataList>(RequireText(json)), out var payload) || payload == null) return;

            string path = Storage.PathOf(fileName);
            if (payload.entries != null && payload.entries.Count > 0)
            {
                var byKey = new Dictionary<string, string>(payload.entries.Count, StringComparer.Ordinal);
                foreach (var e in payload.entries)
                    if (e != null && e.key != null) byKey[e.key] = e.json;

                var keys = BuildKeys(dataObjects);
                for (int i = 0; i < dataObjects.Count; i++)
                {
                    if (!dataObjects[i]) continue;
                    if (!byKey.TryGetValue(keys[i], out var soJson))
                    {
                        Debug.LogWarning($"[JsonFileSaveService] No saved entry for '{keys[i]}' in '{path}' (renamed or new asset?); keeping its current data.");
                        continue;
                    }
                    TryOverwrite(soJson, dataObjects[i], path);
                }
                return;
            }

            if (payload.jsonData == null) return;
            for (int i = 0; i < dataObjects.Count && i < payload.jsonData.Count; i++)
            {
                if (!dataObjects[i] || string.IsNullOrEmpty(payload.jsonData[i])) continue;
                TryOverwrite(payload.jsonData[i], dataObjects[i], path);
            }
        }

        // ---------- Plain object API ----------

        public void SaveObject<T>(T data, string fileName, bool pretty = true)
            => Storage.Write(fileName, _serializer.Serialize(data, pretty));

        public bool TryLoadObject<T>(string fileName, out T data)
            => Storage.TryRead(fileName, _serializer.Deserialize<T>, out data);

        // ---------- Async API ----------

        /// <summary>Serializes now and writes on a worker. See SaveFileStorage.WriteAsync.</summary>
        public Task SaveObjectAsync<T>(T data, string fileName, bool pretty = true)
            => Storage.WriteAsync(fileName, _serializer.Serialize(data, pretty));

        public Task SaveSOAsync<T>(T data, string fileName, bool pretty = true) where T : ScriptableObject
            => data ? Storage.WriteAsync(fileName, JsonUtility.ToJson(data, pretty)) : Task.CompletedTask;

        public Task SaveAllSOAsync(List<ScriptableObject> dataObjects, string fileName, bool pretty = true)
            => dataObjects == null || dataObjects.Count == 0
                ? Task.CompletedTask
                : Storage.WriteAsync(fileName, ListToJson(dataObjects, pretty));

        // ---------- File API ----------

        public bool Exists(string fileName) => Storage.Exists(fileName);
        public bool Delete(string fileName) => Storage.Delete(fileName);

        // ---------- Helpers ----------

        /// <summary>A ScriptableObject file is never empty, but JsonUtility accepts empty text without an error.</summary>
        private static string RequireText(string json)
            => string.IsNullOrWhiteSpace(json) ? throw new FormatException("the file is empty") : json;

        /// <summary>
        /// ISaveKeyProvider.SaveKey when implemented, else SO name + type. Repeated keys get a "#n" suffix by list order
        /// (a warning says so): give such objects an ISaveKeyProvider to make them reorder-safe.
        /// </summary>
        private static string[] BuildKeys(List<ScriptableObject> list)
        {
            var keys = new string[list.Count];
            var seen = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < list.Count; i++)
            {
                if (!list[i]) continue;
                string key = list[i] is ISaveKeyProvider p && !string.IsNullOrEmpty(p.SaveKey)
                    ? "key:" + p.SaveKey
                    : list[i].name + "|" + list[i].GetType().FullName;
                seen.TryGetValue(key, out int n);
                seen[key]  = n + 1;
                if (n == 1)
                    Debug.LogWarning($"[JsonFileSaveService] Several objects share the save key '{key}'; they are matched by list order. Implement ISaveKeyProvider to make them reorder-safe.");
                keys[i]    = n == 0 ? key : key + "#" + n;
            }
            return keys;
        }

        /// <summary>Overwrites one SO; a bad entry is reported and skipped so the rest still load.</summary>
        private static void TryOverwrite(string json, ScriptableObject target, string path)
        {
            if (string.IsNullOrEmpty(json)) return;
            try { JsonUtility.FromJsonOverwrite(json, target); }
            catch (Exception e) { Debug.LogWarning($"[JsonFileSaveService] Skipped a corrupt entry for '{target.name}' in '{path}': {e.Message}"); }
        }

        [Serializable]
        private class JsonDataList
        {
            public List<string>    jsonData;   // legacy, index-based
            public List<JsonEntry> entries;    // keyed
        }

        [Serializable]
        private class JsonEntry
        {
            public string key;
            public string json;
        }
    }
}