using System;

namespace ErccDev.Foundation.Audio
{
    /// <summary>
    /// Faded loops (music, ambience). Fades run on unscaled time, so they keep going while the game is paused.
    /// A fade of 0 seconds or less behaves like the instant <see cref="IAudioService"/> call.
    /// </summary>
    public interface IAudioFadeService
    {
        void PlayLoop(string id, SoundCategory category, float fadeSeconds);   // crossfades from the running loop
        void PlayLoop(Enum id,  SoundCategory category, float fadeSeconds);
        void StopLoop(SoundCategory category, float fadeSeconds);
    }
}
