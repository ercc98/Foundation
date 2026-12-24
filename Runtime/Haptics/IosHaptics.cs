#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;

namespace ErccDev.Foundation.Core.Haptics
{
    /// <summary>UIKit feedback generators, through Plugins/iOS/ErccDevHaptics.mm.</summary>
    internal static class IosHaptics
    {
        [DllImport("__Internal")]
        private static extern void ErccDevHaptics_Play(int preset);

        public static void Play(HapticPreset preset) => ErccDevHaptics_Play((int)preset);
    }
}
#endif
