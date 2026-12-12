using UnityEngine;

namespace ErccDev.Foundation.Core.Haptics
{
    /// <summary>
    /// Static facade over an IHapticsService. The default vibrates the handset on Android/iOS
    /// (Handheld.Vibrate) and does nothing elsewhere; swap it for gamepad rumble, a haptics SDK or a test fake.
    /// </summary>
    public static class HapticsService
    {
        private static IHapticsService _default;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _default = null;   // back to the lazy default

        /// <summary>Current default haptics service (a HandheldHapticsService, created on first use).</summary>
        public static IHapticsService Default => _default ??= new HandheldHapticsService();

        /// <summary>Allows swapping the implementation (gamepad rumble, SDK, tests...).</summary>
        public static void SetDefault(IHapticsService customService)
        {
            if (customService != null)
                _default = customService;
        }

        // ---------- Convenience API ----------

        public static void Vibrate() => Default.Vibrate();

        // ---------- Default implementation ----------

        private sealed class HandheldHapticsService : IHapticsService
        {
            public void Vibrate()
            {
#if UNITY_ANDROID || UNITY_IOS
                Handheld.Vibrate();
#endif
            }
        }
    }
}
