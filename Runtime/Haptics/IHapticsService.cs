namespace ErccDev.Foundation.Core.Haptics
{
    /// <summary>
    /// Device feedback abstraction (phone vibration, gamepad rumble, a platform SDK...).
    /// </summary>
    public interface IHapticsService
    {
        void Vibrate();
    }
}
