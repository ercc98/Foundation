using System;
using UnityEngine;

namespace ErccDev.Foundation.Core.Save
{
    /// <summary>The selected slot: its files, its play time, and when slot.json has to be written.</summary>
    internal sealed class SaveSlotSession
    {
        private const float MaxFrame = 1f;   // seconds of play time one frame can add, so time in the background does not count

        private readonly string          _folder;
        private readonly SaveFileStorage _metaFile;
        private readonly SaveSlotMeta    _meta;

        private int  _seenWrites;
        private bool _titleChanged;

        public SaveSlotSession(string id, string folder, SaveFileOptions options)
        {
            Id        = id;
            Files     = new SaveFileStorage(folder, options, SaveSlotMeta.FileName);
            _folder   = folder;
            _metaFile = new SaveFileStorage(folder, null, null);
            _meta     = SaveSlotMeta.Read(folder);
        }

        public string Id { get; }

        /// <summary>Where the game saves while the slot is selected.</summary>
        public SaveFileStorage Files { get; }

        public TimeSpan PlayTime => TimeSpan.FromSeconds(_meta.playSeconds);

        /// <summary>Null keeps the title. A slot without data stays off the disk.</summary>
        public void SetTitle(string title)
        {
            if (title == null || title == _meta.title) return;
            _meta.title   = title;
            _titleChanged = SaveSlots.HasFiles(_folder);
        }

        /// <summary>Counts play time, and writes slot.json in the background after a save.</summary>
        public void Tick(float deltaTime)
        {
            _meta.playSeconds += Mathf.Min(deltaTime, MaxFrame);
            if (!TakeChange()) return;

            try { _metaFile.WriteAsync(SaveSlotMeta.FileName, JsonUtility.ToJson(_meta)); }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>Writes slot.json now, only if there was a save since the last time. An error is logged: the data itself is safe.</summary>
        public void WriteMeta()
        {
            if (!TakeChange()) return;

            try { _metaFile.Write(SaveSlotMeta.FileName, JsonUtility.ToJson(_meta)); }
            catch (Exception e) { Debug.LogException(e); }
        }

        private bool TakeChange()
        {
            int  writes = Files.WriteCount;
            bool saved  = writes != _seenWrites;
            if (!saved && !_titleChanged) return false;

            if (saved) _meta.savedAtTicks = DateTime.UtcNow.Ticks;
            _seenWrites   = writes;
            _titleChanged = false;
            return true;
        }
    }
}
