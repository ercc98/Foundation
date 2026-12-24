using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace ErccDev.Foundation.Core.Save
{
    /// <summary>
    /// Static facade over the key-value stores: SaveStore.Set("coins", 10), SaveStore.Get("coins", 0).
    /// Changes stay in memory until a flush: on pause, on quit, every AutoFlushInterval, or when you call Flush.
    /// </summary>
    public static class SaveStore
    {
        public const string DefaultFileName = "savestore.json";

        private static readonly Dictionary<string, FileSaveStore> _stores = new(StringComparer.Ordinal);

        private static SaveFileStorage _storage;
        private static ISaveSerializer _serializer;
        private static string          _defaultFileName = DefaultFileName;
        private static float           _autoFlushInterval;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _stores.Clear();
            _storage           = null;
            _serializer        = null;
            _defaultFileName   = DefaultFileName;
            _autoFlushInterval = 0f;

            AutoFlushInBackground = false;
        }

        /// <summary>
        /// Storage and serializer for every store opened afterwards (null = the defaults). Call before first use (e.g. BeforeSceneLoad).
        /// Stores already open are flushed and dropped: ask for them again instead of keeping the old references.
        /// A write error during that flush is logged and the unsaved values of that store are lost.
        /// </summary>
        public static void Configure(SaveFileStorage storage, ISaveSerializer serializer = null, string defaultFileName = DefaultFileName)
        {
            FlushAll();
            SaveWriteQueue.SettleAll();
            _stores.Clear();

            _storage         = storage;
            _serializer      = serializer;
            _defaultFileName = string.IsNullOrWhiteSpace(defaultFileName) ? DefaultFileName : defaultFileName;
        }

        /// <summary>What Configure needs to come back to the current state.</summary>
        internal static (SaveFileStorage storage, ISaveSerializer serializer, string defaultFileName) Configuration
            => (_storage, _serializer, _defaultFileName);

        public static ISaveStore Default => Open(_defaultFileName);

        /// <summary>The store of that file, always the same instance, so FlushAll reaches every one. Always spell the name the same way.</summary>
        public static ISaveStore Open(string fileName)
        {
            if (fileName != null && _stores.TryGetValue(fileName, out var store)) return store;

            store = new FileSaveStore(_storage ??= new SaveFileStorage(), fileName, _serializer);
            _stores.Add(fileName, store);
            SaveStoreFlusher.Ensure();
            return store;
        }

        /// <summary>Writes every dirty store. A store that fails is logged, raises SaveService.WriteFailed and stays dirty; the others are still written.</summary>
        public static void FlushAll()
        {
            foreach (var store in _stores.Values)
            {
                try { store.Flush(); }
                catch (Exception e) { SaveWriteQueue.Report(store.FileName, e); }
            }
        }

        /// <summary>Seconds (unscaled) between automatic flushes. 0 = off (default).</summary>
        public static float AutoFlushInterval
        {
            get => _autoFlushInterval;
            set => _autoFlushInterval = Mathf.Max(0f, value);
        }

        /// <summary>Makes the automatic flushes use FlushAsync, so they cause no frame hitch. Off by default. Pause and quit always write synchronously.</summary>
        public static bool AutoFlushInBackground { get; set; }

        internal static void AutoFlush()
        {
            if (!AutoFlushInBackground)
            {
                FlushAll();
                return;
            }

            foreach (var store in _stores.Values)
            {
                try { store.FlushAsync(); }
                catch (Exception e) { SaveWriteQueue.Report(store.FileName, e); }
            }
        }

        // ---------- Default store shortcuts ----------

        public static bool HasKey(string key)                           => Default.HasKey(key);
        public static T    Get<T>(string key, T defaultValue = default) => Default.Get(key, defaultValue);
        public static void Set<T>(string key, T value)                  => Default.Set(key, value);
        public static bool DeleteKey(string key)                        => Default.DeleteKey(key);

        /// <summary>Writes the default store now. Unlike FlushAll, a write error throws.</summary>
        public static void Flush() => Default.Flush();

        /// <summary>Writes the default store in the background. The values are taken now; later changes wait for the next flush.</summary>
        public static Task FlushAsync() => ((IAsyncSaveStore)Default).FlushAsync();
    }
}
