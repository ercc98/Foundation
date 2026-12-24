namespace ErccDev.Foundation.Core.Save
{
    /// <summary>A save file as it is on disk, for tools. Text is null when it could not be decoded; Error says why.</summary>
    internal sealed class SaveFilePeek
    {
        public bool   HasHeader;
        public int    SchemaVersion;
        public byte   Flags;
        public string Text;
        public string Error;

        public bool Compressed => (Flags & GzipSaveTransform.FlagBit) != 0;
        public bool Encrypted  => (Flags & AesHmacSaveTransform.FlagBit) != 0;
    }
}
