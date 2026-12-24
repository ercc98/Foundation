namespace ErccDev.Foundation.Audio
{
    /// <summary>Why a controlled sound ended.</summary>
    public enum AudioEndReason
    {
        Completed,   // reached the end of its clip
        Stopped,     // Stop, or the manager was disabled
        NotPlayed    // never started: unknown id, inside minInterval, or manager disabled
    }
}
