namespace ErccDev.Foundation.Audio
{
    /// <summary>
    /// Optional for an <see cref="IAudioSettingsStore"/>: also stores the master volume and mute.
    /// With a store that does not implement it, the master works but is not saved.
    /// </summary>
    public interface IMasterAudioSettingsStore : IAudioSettingsStore
    {
        float GetMasterVolume();                 // 0..1, 1 when never set
        void  SetMasterVolume(float volume01);
        bool  GetMasterEnabled();                // true when never set
        void  SetMasterEnabled(bool enabled);
    }
}
