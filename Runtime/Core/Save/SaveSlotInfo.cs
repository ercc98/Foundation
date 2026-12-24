using System;

namespace ErccDev.Foundation.Core.Save
{
    /// <summary>What a menu needs to show a save slot. A copy: changing it changes nothing on disk.</summary>
    public sealed class SaveSlotInfo
    {
        public string   Id;
        public string   Title;        // the id when the slot has no title
        public DateTime SavedAtUtc;
        public TimeSpan PlayTime;
    }
}
