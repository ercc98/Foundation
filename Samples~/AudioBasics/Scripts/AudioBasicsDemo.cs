using UnityEngine;
using UnityEngine.UI;
using ErccDev.Foundation.Audio;

namespace ErccDev.Foundation.Samples.AudioBasicsSample
{
    /// <summary>Music and a small settings screen. The effects need no code: each button calls its own SoundPlayer.</summary>
    public class AudioBasicsDemo : MonoBehaviour
    {
        [SoundId] [SerializeField] private string theme = "theme";

        [Header("Settings")]
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider effectsSlider;
        [SerializeField] private Toggle muteToggle;
        [SerializeField] private Button musicButton;

        private bool _playing;

        private void Start()
        {
            var audio = DefaultAudioManager.Instance;

            // The manager remembers the volumes: show the saved ones before listening to changes.
            musicSlider.SetValueWithoutNotify(audio.SettingsStore.GetVolume(SoundCategory.Music));
            effectsSlider.SetValueWithoutNotify(audio.SettingsStore.GetVolume(SoundCategory.SFX));
            muteToggle.SetIsOnWithoutNotify(!audio.MasterEnabled);

            musicSlider.onValueChanged.AddListener(v => audio.SetVolume(SoundCategory.Music, v));
            effectsSlider.onValueChanged.AddListener(v => audio.SetVolume(SoundCategory.SFX, v));
            muteToggle.onValueChanged.AddListener(muted => audio.ToggleMaster(!muted));
            musicButton.onClick.AddListener(ToggleMusic);

            ToggleMusic();
        }

        private void ToggleMusic()
        {
            _playing = !_playing;
            if (_playing) DefaultAudioManager.Instance.PlayLoop(theme, SoundCategory.Music, 0.5f);   // 0.5 s fade
            else          DefaultAudioManager.Instance.StopLoop(SoundCategory.Music, 0.5f);
        }
    }
}
