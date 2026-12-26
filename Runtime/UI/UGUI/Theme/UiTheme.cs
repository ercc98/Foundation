using TMPro;
using UnityEngine;
using ErccDev.Foundation.Core.Haptics;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>A look: colours, shapes and fonts. Whatever is left empty keeps what the prefab has.</summary>
    [CreateAssetMenu(fileName = "UiTheme", menuName = "ErccDev/UI/Theme")]
    public class UiTheme : ScriptableObject
    {
        public UiPalette     palette;
        public UiStyle       style;
        public TMP_FontAsset displayFont, bodyFont;
        public UiArtSet      art;
        public UiMotion      motion = new();
        /// <summary>The prefab that hides a change of scene; empty is a growing circle.</summary>
        public UiCurtain     curtain;
        public UiCueEntry[]  cues =
        {
            Cue(UiCue.Tap, HapticPreset.Light),     Cue(UiCue.Back, HapticPreset.Light), Cue(UiCue.Locked, HapticPreset.Error),
            Cue(UiCue.Place, HapticPreset.Medium),  Cue(UiCue.Win, HapticPreset.Success)
        };

        private static UiCueEntry Cue(UiCue cue, HapticPreset haptic) => new() { cue = cue, vibrate = true, haptic = haptic };
    }
}
