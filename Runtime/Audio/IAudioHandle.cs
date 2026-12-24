using System;

namespace ErccDev.Foundation.Audio
{
    /// <summary>
    /// One playing sound, returned by <see cref="IAudioControlService"/> and <see cref="IAudioPositionService"/>. Once it ends every call is ignored,
    /// so a handle can be kept without checking it.
    /// </summary>
    public interface IAudioHandle
    {
        bool  IsPlaying { get; }          // false while paused
        bool  IsPaused  { get; }          // by this handle or by its category
        bool  IsEnded   { get; }
        float Volume    { get; set; }     // 0..1, on top of the entry, category and master volumes
        float Pitch     { get; set; }     // 0.01..3, on top of the entry's pitch variation

        void Pause();
        void Resume();
        void Stop(float fadeSeconds = 0f);   // unscaled time; a paused sound stops at once

        /// <summary>Raised once when the sound ends. A listener added after that is called at once, so chained sounds never hang.</summary>
        event Action<AudioEndReason> Ended;
    }
}
