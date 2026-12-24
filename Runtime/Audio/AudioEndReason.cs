namespace ErccDev.Foundation.Audio
{
    /// <summary>Why a controlled sound ended.</summary>
    public enum AudioEndReason
    {
        Completed,   // reached the end of its clip
        Stopped,     // Stop, the manager was disabled, or a loop lost the target it followed
        NotPlayed    // never started: unknown id, inside minInterval, manager disabled, or no target to follow
    }
}
