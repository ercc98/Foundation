using UnityEngine;

namespace ErccDev.Foundation.Audio
{
    /// <summary>
    /// Default store: PlayerPrefs with the keys <c>audio_{category}_vol</c> (float) and <c>audio_{category}</c> (int 0/1),
    /// unchanged since before the store existed, so saved preferences keep loading.
    /// The master uses <c>audio_Master_vol</c> and <c>audio_Master</c>.
    /// Volumes are written to disk on <see cref="Flush"/> (app pause or quit), toggles right away.
    /// </summary>
    public sealed class PlayerPrefsAudioSettingsStore : IFlushableAudioSettingsStore, IMasterAudioSettingsStore
    {
        public void Flush() => PlayerPrefs.Save();

        public float GetVolume(SoundCategory category) => PlayerPrefs.GetFloat($"audio_{category}_vol", 1f);

        public void SetVolume(SoundCategory category, float volume01)
            => PlayerPrefs.SetFloat($"audio_{category}_vol", Mathf.Clamp01(volume01));

        public bool GetEnabled(SoundCategory category) => PlayerPrefs.GetInt($"audio_{category}", 1) == 1;

        public void SetEnabled(SoundCategory category, bool enabled)
        {
            PlayerPrefs.SetInt($"audio_{category}", enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        // ---------- Master ----------
        public float GetMasterVolume() => PlayerPrefs.GetFloat("audio_Master_vol", 1f);

        public void SetMasterVolume(float volume01) => PlayerPrefs.SetFloat("audio_Master_vol", Mathf.Clamp01(volume01));

        public bool GetMasterEnabled() => PlayerPrefs.GetInt("audio_Master", 1) == 1;

        public void SetMasterEnabled(bool enabled)
        {
            PlayerPrefs.SetInt("audio_Master", enabled ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
