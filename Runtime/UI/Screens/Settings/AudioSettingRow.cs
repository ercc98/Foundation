using UnityEngine;
using UnityEngine.UI;
using ErccDev.Foundation.Audio;
using ErccDev.Foundation.UI.UGUI;

namespace ErccDev.Foundation.UI.Screens
{
    /// <summary>
    /// One volume and its switch: the listed sound categories, or the master. The first category is what the row
    /// shows; a change is written to all of them. Reads the saved values every time it opens.
    /// </summary>
    [AddComponentMenu("ErccDev/UI/Audio Setting Row")]
    public class AudioSettingRow : MonoBehaviour
    {
        [SerializeField] internal bool master;
        [SerializeField] internal SoundCategory[] categories = { SoundCategory.SFX };

        [Header("Parts (optional)")]
        [SerializeField] internal Slider volume;
        [SerializeField] internal UiSwitch toggle;

        private IAudioService _audio;
        private IAudioSettingsStore _store;
        private bool _wired;

        /// <summary>Without this call the row uses <see cref="AudioManagerBase.Current"/> and its settings store.</summary>
        public void Bind(IAudioService audio, IAudioSettingsStore store)
        {
            _audio = audio;
            _store = store;
            Show();
        }

        protected virtual void OnEnable() => Show();

        // A manager created after the row was enabled is found here.
        protected virtual void Start() => Show();

        // ---------- State ----------

        private IAudioService Audio
        {
            get
            {
                if (_audio != null) return _audio is Object o && !o ? null : _audio;
                var current = AudioManagerBase.Current;
                return current ? current : null;
            }
        }

        private IAudioSettingsStore Store => _store ?? (Audio as AudioManagerBase)?.SettingsStore;

        private bool Available => master
            ? Audio is IAudioMasterService
            : categories != null && categories.Length > 0 && Audio != null && Store != null;

        private void Show()
        {
            Wire();

            bool available = Available, on = true;
            float value = 1f;
            if (available && master)
            {
                var service = (IAudioMasterService)Audio;
                value = service.MasterVolume;
                on    = service.MasterEnabled;
            }
            else if (available)
            {
                value = Store.GetVolume(categories[0]);
                on    = Store.GetEnabled(categories[0]);
            }

            if (volume)
            {
                volume.SetValueWithoutNotify(Mathf.Lerp(volume.minValue, volume.maxValue, value));
                volume.interactable = available && on;
            }
            if (toggle)
            {
                toggle.SetIsOnWithoutNotify(on);
                toggle.interactable = available;
            }
        }

        // ---------- Changes ----------

        private void Wire()
        {
            if (_wired) return;
            _wired = true;

            if (toggle) toggle.onValueChanged.AddListener(SetOn);
            if (!volume) return;
            volume.onValueChanged.AddListener(_ => SetVolume(volume.normalizedValue));
            volume.gameObject.AddComponent<SliderRelease>().released = PlaySample;
        }

        private void SetVolume(float volume01)
        {
            if (!Available) return;

            if (master) ((IAudioMasterService)Audio).SetMasterVolume(volume01);
            else foreach (var category in categories) Audio.SetVolume(category, volume01);
        }

        private void SetOn(bool on)
        {
            if (!Available) return;

            if (master) ((IAudioMasterService)Audio).ToggleMaster(on);
            else foreach (var category in categories) Audio.Toggle(category, on);
            if (volume) volume.interactable = on;
        }

        private void PlaySample()
        {
            if (volume.IsInteractable()) UiFeedback.Play(UiThemeLink.ThemeOf(this), UiCue.Tap);
        }
    }
}
