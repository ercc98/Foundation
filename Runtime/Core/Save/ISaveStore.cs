using System.Collections.Generic;

namespace ErccDev.Foundation.Core.Save
{
    /// <summary>Key-value data of one save file, cached in memory and written to disk on Flush.</summary>
    public interface ISaveStore
    {
        string FileName { get; }

        /// <summary>True when there are changes that Flush has not written yet.</summary>
        bool IsDirty { get; }

        IReadOnlyCollection<string> Keys { get; }

        bool HasKey(string key);
        T    Get<T>(string key, T defaultValue = default);
        bool TryGet<T>(string key, out T value);
        void Set<T>(string key, T value);
        bool DeleteKey(string key);
        void Clear();

        /// <summary>Writes to disk, only when dirty.</summary>
        void Flush();

        /// <summary>Drops unsaved changes and reads the file again.</summary>
        void Reload();
    }
}
