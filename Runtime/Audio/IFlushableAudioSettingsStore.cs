namespace ErccDev.Foundation.Audio
{
    /// <summary>
    /// Optional for an <see cref="IAudioSettingsStore"/> that buffers writes: the manager calls <see cref="Flush"/>
    /// when the app is paused or quits, so a volume slider does not write to disk on every change.
    /// </summary>
    public interface IFlushableAudioSettingsStore : IAudioSettingsStore
    {
        void Flush();
    }
}
