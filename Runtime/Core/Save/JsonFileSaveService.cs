using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace ErccDev.Foundation.Core.Save
{
    /// <summary>
    /// JSON-based implementation of ISaveService.
    /// Writes/reads files under a base directory (by default Application.persistentDataPath).
    /// Supports ScriptableObjects (overwrite) and plain serializable objects.
    /// </summary>
    public class JsonFileSaveService : ISaveService
    {
        private readonly string _baseDirectory;

        /// <param name="baseDirectory">
        /// Optional base directory for all save files.
        /// If null or empty, uses Application.persistentDataPath.
        /// </param>
        public JsonFileSaveService(string baseDirectory = null)
        {
            if (string.IsNullOrWhiteSpace(baseDirectory))
                _baseDirectory = Application.persistentDataPath;
            else
                _baseDirectory = baseDirectory;

            if (!Directory.Exists(_baseDirectory))
                Directory.CreateDirectory(_baseDirectory);
        }

        private string GetFilePath(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                throw new ArgumentException("fileName cannot be null/empty.", nameof(fileName));

            return Path.Combine(_baseDirectory, fileName);
        }

        // ---------- ScriptableObject API ----------

        public void SaveSO<T>(T data, string fileName, bool pretty = true) where T : ScriptableObject
        {
            if (!data) return;
            string json = JsonUtility.ToJson(data, pretty);
            AtomicWrite(GetFilePath(fileName), json);
        }

        public void LoadSO<T>(T data, string fileName) where T : ScriptableObject
        {
            if (!data) return;
            string path = GetFilePath(fileName);
            if (File.Exists(path))
            {
                try { JsonUtility.FromJsonOverwrite(File.ReadAllText(path), data); }
                catch (Exception e) { WarnCorrupt(path, e); }   // unreadable file: keep the current data
            }
            else
            {
                // If no file exists yet, save the current default state
                SaveSO(data, fileName);
            }
        }

        /// <summary>
        /// Writes the keyed format (matched by SO name + type on load, so reordering the list is safe)
        /// plus the legacy index list, so older package versions can still read the file.
        /// </summary>
        public void SaveAllSO(List<ScriptableObject> dataObjects, string fileName, bool pretty = true)
        {
            if (dataObjects == null || dataObjects.Count == 0) return;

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

            string json = JsonUtility.ToJson(payload, pretty);
            AtomicWrite(GetFilePath(fileName), json);
        }

        /// <summary>Loads by key when the file has entries; a legacy index-only file falls back to list order.</summary>
        public void LoadAllSO(List<ScriptableObject> dataObjects, string fileName)
        {
            if (dataObjects == null || dataObjects.Count == 0) return;

            string path = GetFilePath(fileName);
            if (!File.Exists(path)) return;

            try
            {
                var payload = JsonUtility.FromJson<JsonDataList>(File.ReadAllText(path));
                if (payload == null) return;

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
            catch (Exception e) { WarnCorrupt(path, e); }
        }

        // ---------- Plain object API ----------

        public void SaveObject<T>(T data, string fileName, bool pretty = true)
        {
            string json = JsonUtility.ToJson(data, pretty);
            AtomicWrite(GetFilePath(fileName), json);
        }

        public bool TryLoadObject<T>(string fileName, out T data)
        {
            string path = GetFilePath(fileName);
            if (File.Exists(path))
            {
                try
                {
                    data = JsonUtility.FromJson<T>(File.ReadAllText(path));
                    return true;
                }
                catch (Exception e) { WarnCorrupt(path, e); }
            }

            data = default;
            return false;
        }

        // ---------- Helpers ----------

        private void AtomicWrite(string path, string contents)
        {
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, contents);

            if (File.Exists(path))
                File.Replace(tmp, path, null);
            else
                File.Move(tmp, path);
        }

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

        /// <summary>Keeps a copy of the unreadable file (.bak) before the next save overwrites it.</summary>
        private static void WarnCorrupt(string path, Exception e)
        {
            try { File.Copy(path, path + ".bak", true); } catch { /* best effort */ }
            Debug.LogWarning($"[JsonFileSaveService] Could not read '{path}' (copy kept as .bak): {e.Message}");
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