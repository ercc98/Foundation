#if UNITY_ANDROID && !UNITY_EDITOR && FOUNDATION_ANDROIDJNI
using UnityEngine;

namespace ErccDev.Foundation.Core.Haptics
{
    /// <summary>
    /// android.os.Vibrator. The vibrator and one effect per preset are cached, so playing creates no Java objects
    /// on Android 8+. Without amplitude control the system ignores the amplitudes.
    /// </summary>
    internal static class AndroidHaptics
    {
        private const int EffectClick = 0, EffectTick = 2, EffectHeavyClick = 5;   // VibrationEffect constants

        private static readonly long[] SuccessPattern = { 0, 20, 80, 30 };          // off, on, off, on (ms)
        private static readonly long[] ErrorPattern   = { 0, 40, 60, 40, 60, 40 };

        private static readonly AndroidJavaObject[] Effects = new AndroidJavaObject[5];

        private static AndroidJavaObject _vibrator;
        private static bool _hasVibrator;
        private static int  _sdk;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            for (int i = 0; i < Effects.Length; i++) { Effects[i]?.Dispose(); Effects[i] = null; }

            _vibrator?.Dispose();
            _vibrator    = null;
            _hasVibrator = false;
            _sdk         = 0;
        }

        public static void Play(HapticPreset preset)
        {
            if (_vibrator == null) Connect();
            if (!_hasVibrator) return;

            if (_sdk >= 26) _vibrator.Call("vibrate", Effects[(int)preset] ??= CreateEffect(preset));
            else            PlayLegacy(preset);
        }

        private static void Connect()
        {
            using var version  = new AndroidJavaClass("android.os.Build$VERSION");
            using var player   = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");

            _sdk         = version.GetStatic<int>("SDK_INT");
            _vibrator    = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");   // still works on 31+
            _hasVibrator = _vibrator != null && _vibrator.Call<bool>("hasVibrator");
        }

        private static AndroidJavaObject CreateEffect(HapticPreset preset)
        {
            using var effect = new AndroidJavaClass("android.os.VibrationEffect");

            if (preset == HapticPreset.Success) return effect.CallStatic<AndroidJavaObject>("createWaveform", SuccessPattern, -1);
            if (preset == HapticPreset.Error)   return effect.CallStatic<AndroidJavaObject>("createWaveform", ErrorPattern, -1);

            if (_sdk >= 29)
            {
                int id = preset switch
                {
                    HapticPreset.Light  => EffectTick,
                    HapticPreset.Medium => EffectClick,
                    _                   => EffectHeavyClick
                };
                return effect.CallStatic<AndroidJavaObject>("createPredefined", id);
            }

            var (milliseconds, amplitude) = preset switch
            {
                HapticPreset.Light  => (10L, 80),
                HapticPreset.Medium => (20L, 140),
                _                   => (35L, 255)
            };
            return effect.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, amplitude);
        }

        // Android 7 and older: durations only.
        private static void PlayLegacy(HapticPreset preset)
        {
            switch (preset)
            {
                case HapticPreset.Light:   _vibrator.Call("vibrate", 10L); break;
                case HapticPreset.Medium:  _vibrator.Call("vibrate", 20L); break;
                case HapticPreset.Heavy:   _vibrator.Call("vibrate", 35L); break;
                case HapticPreset.Success: _vibrator.Call("vibrate", SuccessPattern, -1); break;
                default:                   _vibrator.Call("vibrate", ErrorPattern, -1); break;
            }
        }
    }
}
#endif
