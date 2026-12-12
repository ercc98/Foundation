namespace ErccDev.Foundation.Core.Save
{
    /// <summary>Upgrades the JSON of files written with an older SaveFileOptions.SchemaVersion.</summary>
    public interface ISaveMigrator
    {
        /// <summary>
        /// Returns the JSON upgraded from fromVersion to toVersion. Called before parsing.
        /// Plain files (no envelope) are version 0. Throwing makes the file count as unreadable.
        /// </summary>
        string Migrate(string fileName, int fromVersion, int toVersion, string json);
    }
}
