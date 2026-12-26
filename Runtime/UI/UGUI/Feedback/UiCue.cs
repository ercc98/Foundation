using System;
using ErccDev.Foundation.Audio;
using ErccDev.Foundation.Core.Haptics;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>What the player is told. Append only: assets store the index.</summary>
    public enum UiCue { None, Tap, Back, Locked, Place, Win }

    /// <summary>The sound and the vibration of one cue.</summary>
    [Serializable]
    public struct UiCueEntry
    {
        public UiCue cue;
        [SoundId] public string soundId;
        public bool vibrate;
        public HapticPreset haptic;
    }
}
