namespace ErccDev.Foundation.Audio
{
    /// <summary>
    /// Where the player's audio preferences live (per category: volume and on/off).
    /// The default is PlayerPrefs; plug your own to share the game's settings system or cloud save.
    /// </summary>
    public interface IAudioSettingsStore
    {
        float GetVolume(SoundCategory category);                    // 0..1, 1 when never set
        void  SetVolume(SoundCategory category, float volume01);
        bool  GetEnabled(SoundCategory category);                   // true when never set
        void  SetEnabled(SoundCategory category, bool enabled);
    }
}
