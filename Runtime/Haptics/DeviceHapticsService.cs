using System;
using UnityEngine;
using UnityEngine.Scripting;

namespace ErccDev.Foundation.Core.Haptics
{
    /// <summary>The built-in service: native presets on a phone, nothing elsewhere. Never throws into the game.</summary>
    internal sealed class DeviceHapticsService : IHapticsService, IHapticPresetService
    {
        private static bool _warned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _warned = false;

        // Also what makes Unity add the VIBRATE permission to the Android manifest, so it must not be stripped.
        [Preserve]
        public void Vibrate()
        {
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }

        public void Play(HapticPreset preset)
        {
#if UNITY_IOS && !UNITY_EDITOR
            try { IosHaptics.Play(preset); }
            catch (Exception e) { Fallback(preset, e); }
#elif UNITY_ANDROID && !UNITY_EDITOR && FOUNDATION_ANDROIDJNI
            try { AndroidHaptics.Play(preset); }
            catch (Exception e) { Fallback(preset, e); }
#endif
        }

        private void Fallback(HapticPreset preset, Exception error)
        {
            if (!_warned)
            {
                _warned = true;
                Debug.LogWarning($"[Haptics] Native feedback failed, falling back to a plain vibration: {error.Message}");
            }

            if (preset != HapticPreset.Light)   // a long buzz is worse than nothing for a light tick
                Vibrate();
        }
    }
}
