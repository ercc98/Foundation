using System;

namespace ErccDev.Foundation.Audio
{
    /// <summary>Sounds that can be changed or stopped while they play, and pause per category.</summary>
    public interface IAudioControlService
    {
        /// <summary>Plays on a source of its own. Never returns null: a sound that could not start returns an ended handle.</summary>
        IAudioHandle PlayControlled(string id, SoundCategory category, bool loop = false);
        IAudioHandle PlayControlled(Enum id,  SoundCategory category, bool loop = false);

        /// <summary>Pauses everything in the category. Meanwhile Play is ignored, and loops and controlled sounds start paused.</summary>
        void PauseCategory(SoundCategory category);
        void ResumeCategory(SoundCategory category);
        bool IsCategoryPaused(SoundCategory category);
    }
}
