using UnityEngine;

namespace ErccDev.Foundation.Core.Haptics
{
    /// <summary>
    /// Static facade over an IHapticsService. The default gives native feedback on Android and iOS and does
    /// nothing elsewhere; swap it for gamepad rumble, a haptics SDK or a test fake. <see cref="Enabled"/> is the
    /// user's setting and silences everything that goes through here.
    /// </summary>
    public static class HapticsService
    {
        private const string EnabledKey = "haptics_enabled";

        private static IHapticsService _default;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _default = null;   // back to the lazy default

        /// <summary>Current default haptics service (a DeviceHapticsService, created on first use).</summary>
        public static IHapticsService Default => _default ??= new DeviceHapticsService();

        /// <summary>Allows swapping the implementation (gamepad rumble, SDK, tests...).</summary>
        public static void SetDefault(IHapticsService customService)
        {
            if (customService != null)
                _default = customService;
        }

        // ---------- User setting ----------

        /// <summary>The user's vibration setting, saved in PlayerPrefs. True until turned off.</summary>
        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(EnabledKey, 1) != 0;
            set
            {
                if (value == Enabled) return;

                PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        // ---------- Convenience API ----------

        public static void Vibrate()
        {
            if (Enabled) Default.Vibrate();
        }

        /// <summary>Plays a preset; a service without <see cref="IHapticPresetService"/> just vibrates.</summary>
        public static void Play(HapticPreset preset)
        {
            if (!Enabled) return;

            if (Default is IHapticPresetService presets) presets.Play(preset);
            else Default.Vibrate();
        }
    }
}
