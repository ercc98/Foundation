using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ErccDev.Foundation.Core.Haptics;
using ErccDev.Foundation.UI.UGUI;

namespace ErccDev.Foundation.Samples.UiKitSample
{
    /// <summary>
    /// Home, a fake run, pause, settings and a popup on one <see cref="ScreenNavigator"/>. The two buttons of Home change
    /// the look and the brand: a brand is one <see cref="UiArtSet"/> asset. A look of another family needs other prefabs,
    /// so each family has its own canvas with this script, and the look button goes on to the next one.
    /// </summary>
    public class UiKitDemo : MonoBehaviour
    {
        private const float MetresPerSecond = 12f, RunLength = 500f;

        [Header("Looks and brands")]
        [SerializeField] private UiThemeProvider provider;
        [SerializeField] private UiTheme[] looks;
        [SerializeField] private UiArtSet[] brands;
        [SerializeField] private Button lookButton, brandButton;
        [Tooltip("The canvas of the next family, opened after the last look of this one.")]
        [SerializeField] private UiKitDemo next;

        [Header("Screens")]
        [SerializeField] private ScreenNavigator navigator;
        [SerializeField] private UiScreen home, run, pause, settings;
        [SerializeField] private UiPopup popup;

        [Header("Home")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button homeSettingsButton;

        [Header("Run")]
        [SerializeField] private UiCounter runDistance;
        [SerializeField] private UiProgressBar runProgress;
        [SerializeField] private Button pauseButton;

        [Header("Pause")]
        [SerializeField] private UiCounter pausedDistance;
        [SerializeField] private UiCounter pausedCoins;
        [SerializeField] private Button resumeButton, restartButton, pauseSettingsButton, leaveButton;

        [Header("Settings")]
        [SerializeField] private Toggle vibration;
        [SerializeField] private Toggle lessMotion;
        [SerializeField] private Button backButton;

        private UiTheme _branded;
        private UiScreen _previous;
        private int _look, _brand;
        private bool _started;
        private float _metres;

        private void Start()
        {
            lookButton.onClick.AddListener(NextLook);
            brandButton.onClick.AddListener(() => { _brand = (_brand + 1) % brands.Length; ApplyLook(); });

            playButton.onClick.AddListener(() => { _metres = 0f; navigator.Push(run); });
            homeSettingsButton.onClick.AddListener(() => navigator.Push(settings));

            pauseButton.onClick.AddListener(() => navigator.Push(pause));
            resumeButton.onClick.AddListener(() => navigator.Back());
            restartButton.onClick.AddListener(() => { _metres = 0f; navigator.Back(); });
            pauseSettingsButton.onClick.AddListener(() => navigator.Push(settings));
            leaveButton.onClick.AddListener(AskToLeave);
            backButton.onClick.AddListener(() => navigator.Back());

            vibration.onValueChanged.AddListener(on => HapticsService.Enabled = on);
            lessMotion.onValueChanged.AddListener(on => UiMotionSettings.Reduced = on);

            navigator.Changed += OnScreenChanged;
            _started = true;
            ReadSettings();
            ApplyLook();
        }

        private void OnDestroy()
        {
            if (navigator) navigator.Changed -= OnScreenChanged;
            if (_branded) Destroy(_branded);
        }

        private void Update()
        {
            if (navigator.Current != run) return;

            _metres = (_metres + Time.deltaTime * MetresPerSecond) % RunLength;
            runDistance.Set(_metres, "{0:0} m");
            runProgress.Set(_metres / RunLength);
        }

        private void OnScreenChanged(UiScreen top)
        {
            // Counted up on the way in only: not again when a popup over the pause closes.
            if (top == pause && _previous == run)
            {
                pausedDistance.Play(_metres, "{0:0} m");
                pausedCoins.Play(_metres / 4f);
            }
            if (top == settings) ReadSettings();   // another family may have changed them
            _previous = top;
        }

        private void ReadSettings()
        {
            vibration.SetIsOnWithoutNotify(HapticsService.Enabled);
            lessMotion.SetIsOnWithoutNotify(UiMotionSettings.Reduced);
        }

        private void AskToLeave()
        {
            var content = new UiPopupContent
            {
                title = "Leave the run?",                    body     = "You will lose the coins of this run.",
                left  = "Leave",                             right    = "Keep going",
                leftKind = UiButtonKind.Leave,               rightKind = UiButtonKind.Advance
            };
            popup.Ask(navigator, content, answer => { if (answer == UiPopupResult.Left) navigator.Reset(home); });
        }

        // ---------- Looks ----------

        // Within a family only the theme changes. The next family has its own prefabs: its canvas opens at its home.
        private void NextLook()
        {
            if (++_look < looks.Length) { ApplyLook(); return; }

            _look = 0;
            if (!next) { ApplyLook(); return; }
            provider.gameObject.SetActive(false);
            next.Show(_brand);
        }

        private void Show(int brand)
        {
            _look = 0; _brand = brand;
            provider.gameObject.SetActive(true);
            if (!_started) return;   // Start does the rest
            ApplyLook();
            navigator.Reset(home);
        }

        // The package's themes are never changed: a brand is put on a copy.
        private void ApplyLook()
        {
            if (_branded) Destroy(_branded);
            _branded = Instantiate(looks[_look]);
            _branded.art = brands[_brand];
            provider.Theme = _branded;

            Caption(lookButton, looks[_look].name);
            Caption(brandButton, brands[_brand].name);
        }

        private static void Caption(Button button, string text) => button.GetComponentInChildren<TMP_Text>(true).text = text;
    }
}
