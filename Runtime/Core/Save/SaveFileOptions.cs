using System.Collections.Generic;

namespace ErccDev.Foundation.Core.Save
{
    /// <summary>How SaveFileStorage writes its files. With the defaults they are plain JSON. Read once, by the storage constructor.</summary>
    public sealed class SaveFileOptions
    {
        /// <summary>Version stored in every file. 0 = no versioning (plain files).</summary>
        public int SchemaVersion;

        /// <summary>Optional: upgrades files older than SchemaVersion. Without one they load as they are.</summary>
        public ISaveMigrator Migrator;

        /// <summary>Optional compression / encryption, one per flag.</summary>
        public List<ISaveTransform> Transforms = new();
    }
}
