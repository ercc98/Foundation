namespace ErccDev.Foundation.Core.Save
{
    /// <summary>Optional file operations of an ISaveService. Kept apart so custom services keep compiling.</summary>
    public interface ISaveFileOps
    {
        /// <summary>True when there is something to load: the file, or its .bak after an interrupted write.</summary>
        bool Exists(string fileName);

        /// <summary>Deletes the file and its .tmp/.bak/.corrupt siblings. True when the main file existed.</summary>
        bool Delete(string fileName);
    }
}
