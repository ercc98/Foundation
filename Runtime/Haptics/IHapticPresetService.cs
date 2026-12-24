namespace ErccDev.Foundation.Core.Haptics
{
    /// <summary>
    /// Optional, next to <see cref="IHapticsService"/>: a service that can tell the presets apart.
    /// </summary>
    public interface IHapticPresetService
    {
        void Play(HapticPreset preset);
    }
}
