using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ErccDev.Foundation.Core.Save
{
    /// <summary>
    /// Save slots: Select("slot1") sends SaveService and SaveStore to a folder of their own, and game code stays the same.
    /// Choose the slot before the scene that loads your data: managers that already loaded keep the values of the previous one.
    /// </summary>
    public static class SaveSlots
    {
        private const string DefaultFolder = "slots";
        private const int    MaxIdLength   = 64;

        private static SaveFileOptions _options;
        private static ISaveSerializer _serializer;
        private static string          _folder = DefaultFolder;

        private static SaveSlotSession _current;   // null when no slot is selected

        // What Deselect restores
        private static ISaveService _previousService;
        private static (SaveFileStorage storage, ISaveSerializer serializer, string defaultFileName) _previousStore;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _options         = null;
            _serializer      = null;
            _folder          = DefaultFolder;
            _previousService = null;
            _previousStore   = default;
            _current         = null;
            Changed          = null;
            RootOverride     = null;
        }

        /// <summary>
        /// File options (encryption, compression, version) and serializer of the slots, and the folder that holds them.
        /// They do not come from SaveService or SaveStore: pass the same ones. Call it before the first Select.
        /// </summary>
        public static void Configure(SaveFileOptions options = null, ISaveSerializer serializer = null, string folder = DefaultFolder)
        {
            if (_current != null) throw new InvalidOperationException("[SaveSlots] Deselect the slot before Configure.");
            if (!IsValidName(folder)) throw new ArgumentException($"'{folder}' is not a valid folder name.", nameof(folder));

            _options    = options;
            _serializer = serializer;
            _folder     = folder;
        }

        /// <summary>Id of the selected slot, or null.</summary>
        public static string Current => _current?.Id;

        /// <summary>Raised after Select and Deselect with the new id, or null.</summary>
        public static event Action<string> Changed;

        /// <summary>Time played in the selected slot, saved with each save. Time in the background does not count.</summary>
        public static TimeSpan PlayTime => _current?.PlayTime ?? TimeSpan.Zero;

        // ---------- Select ----------

        /// <summary>
        /// Writes what is pending and moves SaveService and SaveStore to that slot. Nothing is created until the first save.
        /// As in SaveStore.Configure, open stores are dropped: do not keep ISaveStore references across it.
        /// </summary>
        /// <param name="id">1 to 64 letters (a to z), digits, '-' or '_'.</param>
        /// <param name="title">Text for the menu. Null keeps the one it had.</param>
        public static void Select(string id, string title = null)
        {
            string folder = FolderOf(id);
            if (id == Current)
            {
                _current.SetTitle(title);
                return;
            }

            var slot = new SaveSlotSession(id, folder, _options);   // before any change: bad options throw here
            WritePending();
            if (_current == null)
            {
                _previousService = SaveService.Configured;
                _previousStore   = SaveStore.Configuration;
            }

            SaveService.Configured = new JsonFileSaveService(slot.Files, _serializer);
            SaveStore.Configure(slot.Files, _serializer, _previousStore.defaultFileName);

            _current = slot;
            _current.SetTitle(title);

            SaveStoreFlusher.Ensure();
            Changed?.Invoke(id);
        }

        /// <summary>Writes what is pending and goes back to the service and store used before the first Select.</summary>
        public static void Deselect()
        {
            if (_current == null) return;

            WritePending();
            SaveService.Configured = _previousService;
            SaveStore.Configure(_previousStore.storage, _previousStore.serializer, _previousStore.defaultFileName);

            _current = null;
            Changed?.Invoke(null);
        }

        // ---------- Slots on disk ----------

        /// <summary>Every slot with data, the newest first.</summary>
        public static IReadOnlyList<SaveSlotInfo> List()
        {
            SaveWriteQueue.SettleAll();
            WriteMeta();

            var slots = new List<SaveSlotInfo>();
            foreach (var folder in Folders())
            {
                string id = Path.GetFileName(folder);
                if (IsValidName(id) && HasFiles(folder)) slots.Add(SaveSlotMeta.Read(folder).ToInfo(id));
            }
            slots.Sort((a, b) => a.SavedAtUtc != b.SavedAtUtc ? b.SavedAtUtc.CompareTo(a.SavedAtUtc) : string.CompareOrdinal(a.Id, b.Id));
            return slots;
        }

        /// <summary>True when the slot has data.</summary>
        public static bool Exists(string id)
        {
            string folder = FolderOf(id);
            SaveWriteQueue.SettleAll();
            return HasFiles(folder);
        }

        /// <summary>Deletes the slot with all its files. True when it had data. Throws for the selected slot: a pause would write it back.</summary>
        public static bool Delete(string id)
        {
            string folder = FolderOf(id);
            if (id == Current) throw new InvalidOperationException($"[SaveSlots] '{id}' is selected. Deselect first.");

            bool existed = Exists(id);
            DeleteFolder(folder);
            return existed;
        }

        /// <summary>Renames first: if deleting is interrupted, half a slot is never listed or loaded.</summary>
        internal static void DeleteFolder(string folder) => SaveWriteQueue.Locked(() =>
        {
            string trash = folder + ".deleted";   // not a valid id
            if (Directory.Exists(trash)) Directory.Delete(trash, true);
            if (!Directory.Exists(folder)) return;

            Directory.Move(folder, trash);
            Directory.Delete(trash, true);
        });

        // ---------- Flusher ----------

        /// <summary>Every frame.</summary>
        internal static void Tick(float deltaTime) => _current?.Tick(deltaTime);

        /// <summary>On pause and quit, after everything else is on disk.</summary>
        internal static void WriteMeta() => _current?.WriteMeta();

        // ---------- Helpers ----------

        /// <summary>For tests. Null uses Application.persistentDataPath.</summary>
        internal static string RootOverride { get; set; }

        private static string Root => Path.Combine(RootOverride ?? Application.persistentDataPath, _folder);

        private static void WritePending()
        {
            SaveStore.FlushAll();
            SaveWriteQueue.SettleAll();
            WriteMeta();
        }

        private static string[] Folders() => Directory.Exists(Root) ? Directory.GetDirectories(Root) : Array.Empty<string>();

        internal static bool HasFiles(string folder) => Directory.Exists(folder) && Directory.GetFileSystemEntries(folder).Length > 0;

        private static string FolderOf(string id)
        {
            if (!IsValidName(id))
                throw new ArgumentException($"'{id}' is not a valid slot id: use 1 to {MaxIdLength} letters (a to z), digits, '-' or '_'.", nameof(id));

            // Windows and macOS would share the folder.
            if (IsCaseTwin(id, Current)) throw CaseTwin(id, Current);
            foreach (var folder in Folders())
                if (IsCaseTwin(id, Path.GetFileName(folder))) throw CaseTwin(id, Path.GetFileName(folder));

            return Path.Combine(Root, id);
        }

        private static bool IsCaseTwin(string id, string other) => id != other && string.Equals(id, other, StringComparison.OrdinalIgnoreCase);

        private static ArgumentException CaseTwin(string id, string other) => new($"Slot '{id}' differs only in case from '{other}'.", nameof(id));

        internal static bool IsValidName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length > MaxIdLength) return false;
            foreach (char c in name)
                if (!(c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-' or '_')) return false;
            return true;
        }
    }
}
