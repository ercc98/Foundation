namespace ErccDev.Foundation.Audio
{
    /// <summary>One volume and one mute on top of every category. Works with and without an Audio Mixer.</summary>
    public interface IAudioMasterService
    {
        float MasterVolume  { get; }     // 0..1
        bool  MasterEnabled { get; }
        void SetMasterVolume(float volume01);
        void ToggleMaster(bool isOn);    // keeps the saved volume
    }
}
