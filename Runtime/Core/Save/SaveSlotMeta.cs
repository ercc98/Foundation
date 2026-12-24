using System;
using System.IO;
using UnityEngine;

namespace ErccDev.Foundation.Core.Save
{
    /// <summary>The slot.json of a slot: always plain JSON, so a menu can list encrypted slots without the key.</summary>
    [Serializable]
    internal sealed class SaveSlotMeta
    {
        public const string FileName = "slot.json";

        private const double MaxPlaySeconds = 1e10;   // about 300 years: anything above is a damaged file

        public string title;
        public long   savedAtTicks;   // UTC
        public double playSeconds;

        /// <summary>
        /// Never fails and never warns: it only describes the slot. Without a readable file or backup it is empty, with the
        /// time of the newest file.
        /// </summary>
        public static SaveSlotMeta Read(string folder)
        {
            string path = Path.Combine(folder, FileName);
            return TryRead(path) ?? TryRead(path + SaveFileStorage.BackupSuffix) ?? new SaveSlotMeta { savedAtTicks = NewestFile(folder).Ticks };
        }

        public SaveSlotInfo ToInfo(string id) => new()
        {
            Id         = id,
            Title      = string.IsNullOrEmpty(title) ? id : title,
            SavedAtUtc = new DateTime(savedAtTicks, DateTimeKind.Utc),
            PlayTime   = TimeSpan.FromSeconds(playSeconds)
        };

        private static SaveSlotMeta TryRead(string path)
        {
            try
            {
                var meta = JsonUtility.FromJson<SaveSlotMeta>(File.ReadAllText(path));
                return meta != null && meta.IsValid ? meta : null;
            }
            catch { return null; }
        }

        private bool IsValid => savedAtTicks > 0 && savedAtTicks <= DateTime.MaxValue.Ticks && playSeconds >= 0 && playSeconds < MaxPlaySeconds;

        private static DateTime NewestFile(string folder)
        {
            var newest = DateTime.MinValue;
            if (!Directory.Exists(folder)) return newest;

            foreach (var file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
            {
                var time = File.GetLastWriteTimeUtc(file);
                if (time > newest) newest = time;
            }
            return newest;
        }
    }
}
