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
        private const float  MaxFrame      = 1f;   // seconds of play time one frame can add, so time in the background does not count

        private static SaveFileOptions _options;
        private static ISaveSerializer _serializer;
        private static string          _folder = DefaultFolder;

        // The selected slot
        private static SaveFileStorage _files;
        private static SaveFileStorage _metaFile;
        private static SaveSlotMeta    _meta;
        private static int             _seenWrites;
        private static bool            _titleChanged;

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
            Current          = null;
            Changed          = null;
            RootOverride     = null;
            Close();
        }

        /// <summary>
        /// File options (encryption, compression, version) and serializer of the slots, and the folder that holds them.
        /// They do not come from SaveService or SaveStore: pass the same ones. Call it before the first Select.
        /// </summary>
        public static void Configure(SaveFileOptions options = null, ISaveSerializer serializer = null, string folder = DefaultFolder)
        {
            if (Current != null) throw new InvalidOperationException("[SaveSlots] Deselect the slot before Configure.");
            if (!IsValidName(folder)) throw new ArgumentException($"'{folder}' is not a valid folder name.", nameof(folder));

            _options    = options;
            _serializer = serializer;
            _folder     = folder;
        }

        /// <summary>Id of the selected slot, or null.</summary>
        public static string Current { get; private set; }

        /// <summary>Raised after Select and Deselect with the new id, or null.</summary>
        public static event Action<string> Changed;

        /// <summary>Time played in the selected slot, saved with each save. Time in the background does not count.</summary>
        public static TimeSpan PlayTime => TimeSpan.FromSeconds(_meta?.playSeconds ?? 0);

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
                SetTitle(title);
                return;
            }

            var files = new SaveFileStorage(folder, _options, SaveSlotMeta.FileName);   // before any change: bad options throw here
            WritePending();
            if (Current == null)
            {
                _previousService = SaveService.Configured;
                _previousStore   = SaveStore.Configuration;
            }

            SaveService.Configured = new JsonFileSaveService(files, _serializer);
            SaveStore.Configure(files, _serializer, _previousStore.defaultFileName);

            Current     = id;
            _files      = files;
            _seenWrites = files.WriteCount;
            _metaFile   = new SaveFileStorage(folder, null, null);
            _meta       = SaveSlotMeta.Read(folder);
            SetTitle(title);

            SaveStoreFlusher.Ensure();
            Changed?.Invoke(id);
        }

        /// <summary>Writes what is pending and goes back to the service and store used before the first Select.</summary>
        public static void Deselect()
        {
            if (Current == null) return;

            WritePending();
            SaveService.Configured = _previousService;
            SaveStore.Configure(_previousStore.storage, _previousStore.serializer, _previousStore.defaultFileName);

            Current = null;
            Close();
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

        // ---------- Metadata ----------

        /// <summary>Called by the flusher every frame: counts play time and writes slot.json after a save.</summary>
        internal static void Tick(float deltaTime)
        {
            if (Current == null) return;

            _meta.playSeconds += Mathf.Min(deltaTime, MaxFrame);
            if (!TakeMetaChange()) return;

            try { _metaFile.WriteAsync(SaveSlotMeta.FileName, JsonUtility.ToJson(_meta)); }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>Writes slot.json now, only if there was a save since the last time. An error is logged: the data itself is safe.</summary>
        internal static void WriteMeta()
        {
            if (Current == null || !TakeMetaChange()) return;

            try { _metaFile.Write(SaveSlotMeta.FileName, JsonUtility.ToJson(_meta)); }
            catch (Exception e) { Debug.LogException(e); }
        }

        private static bool TakeMetaChange()
        {
            int  writes = _files.WriteCount;
            bool saved  = writes != _seenWrites;
            if (!saved && !_titleChanged) return false;

            if (saved) _meta.savedAtTicks = DateTime.UtcNow.Ticks;
            _seenWrites   = writes;
            _titleChanged = false;
            return true;
        }

        private static void SetTitle(string title)
        {
            if (title == null || title == _meta.title) return;
            _meta.title   = title;
            _titleChanged = HasFiles(FolderOf(Current));   // a slot without data stays off the disk
        }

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

        private static void Close()
        {
            _files        = null;
            _metaFile     = null;
            _meta         = null;
            _titleChanged = false;
        }

        private static string[] Folders() => Directory.Exists(Root) ? Directory.GetDirectories(Root) : Array.Empty<string>();

        private static bool HasFiles(string folder) => Directory.Exists(folder) && Directory.GetFileSystemEntries(folder).Length > 0;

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
