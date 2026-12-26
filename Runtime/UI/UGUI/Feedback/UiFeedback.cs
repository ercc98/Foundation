using ErccDev.Foundation.Audio;
using ErccDev.Foundation.Core.Haptics;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>Plays a cue of a theme. No theme, sound id or audio manager: that part is silent.</summary>
    public static class UiFeedback
    {
        public static void Play(UiTheme theme, UiCue cue)
        {
            if (!theme || theme.cues == null || cue == UiCue.None) return;

            foreach (var entry in theme.cues)
            {
                if (entry.cue != cue) continue;

                var audio = AudioManagerBase.Current;
                if (audio && !string.IsNullOrEmpty(entry.soundId)) audio.Play(entry.soundId, SoundCategory.UI);
                if (entry.vibrate) HapticsService.Play(entry.haptic);
                return;
            }
        }
    }
}
