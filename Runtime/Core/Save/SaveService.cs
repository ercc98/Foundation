using System;
using System.Collections.Generic;
using UnityEngine;

namespace ErccDev.Foundation.Core.Save
{
    /// <summary>
    /// Static facade over an ISaveService (JsonFileSaveService by default).
    /// Allows quick static calls but keeps the system extensible and testable.
    /// </summary>
    public static class SaveService
    {
        private static ISaveService _default;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _default      = null;   // back to the lazy default
            FileRecovered = null;
            FileCorrupt   = null;
        }

        /// <summary>An unreadable or missing file was loaded from its .bak. Argument: file name.</summary>
        public static event Action<string> FileRecovered;

        /// <summary>A file could not be read and no backup could replace it. Argument: file name.</summary>
        public static event Action<string> FileCorrupt;

        /// <summary>
        /// Current default save service (a JsonFileSaveService, created on first use).
        /// </summary>
        public static ISaveService Default => _default ??= new JsonFileSaveService();

        /// <summary>
        /// Allows swapping the implementation (for tests, encryption, cloud, etc).
        /// </summary>
        public static void SetDefault(ISaveService customService)
        {
            if (customService != null)
                _default = customService;
        }

        // ---------- ScriptableObject API ----------

        public static void SaveSO<T>(T data, string fileName, bool pretty = true) where T : ScriptableObject
            => Default.SaveSO(data, fileName, pretty);

        public static void LoadSO<T>(T data, string fileName) where T : ScriptableObject
            => Default.LoadSO(data, fileName);

        public static void SaveAllSO(List<ScriptableObject> dataObjects, string fileName, bool pretty = true)
            => Default.SaveAllSO(dataObjects, fileName, pretty);

        public static void LoadAllSO(List<ScriptableObject> dataObjects, string fileName)
            => Default.LoadAllSO(dataObjects, fileName);

        // ---------- Plain object API ----------

        public static void SaveObject<T>(T data, string fileName, bool pretty = true)
            => Default.SaveObject(data, fileName, pretty);

        public static bool TryLoadObject<T>(string fileName, out T data)
            => Default.TryLoadObject(fileName, out data);

        // ---------- File API ----------

        /// <summary>True when there is something to load. False, with a warning, when the service has no ISaveFileOps.</summary>
        public static bool Exists(string fileName) => FileOps()?.Exists(fileName) ?? false;

        /// <summary>Deletes the file and its siblings; true when it existed. False, with a warning, when the service has no ISaveFileOps.</summary>
        public static bool Delete(string fileName) => FileOps()?.Delete(fileName) ?? false;

        // ---------- Helpers ----------

        private static ISaveFileOps FileOps()
        {
            if (Default is ISaveFileOps ops) return ops;
            Debug.LogWarning($"[SaveService] {Default.GetType().Name} does not implement ISaveFileOps");
            return null;
        }

        internal static void RaiseRecovered(string fileName) => FileRecovered?.Invoke(fileName);
        internal static void RaiseCorrupt(string fileName)   => FileCorrupt?.Invoke(fileName);
    }
}