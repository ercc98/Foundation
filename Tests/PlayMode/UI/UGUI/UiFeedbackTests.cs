using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Audio;
using ErccDev.Foundation.Core.Haptics;
using ErccDev.Foundation.UI.UGUI;

public class UiFeedbackTests
{
    private class TestAudioManager : AudioManagerBase { }

    private class FakeHaptics : IHapticsService, IHapticPresetService
    {
        public HapticPreset? Played;
        public void Vibrate() { }
        public void Play(HapticPreset preset) => Played = preset;
    }

    private readonly UiTestScene _scene = new();
    private FakeHaptics _haptics;
    private IHapticsService _previous;
    private bool _enabled;

    [SetUp]
    public void SetUp()
    {
        _previous = HapticsService.Default;
        _enabled  = HapticsService.Enabled;
        HapticsService.SetDefault(_haptics = new FakeHaptics());
        HapticsService.Enabled = true;
    }

    [TearDown]
    public void TearDown()
    {
        HapticsService.SetDefault(_previous);
        HapticsService.Enabled = _enabled;
        _scene.Clear();
    }

    private UiTheme ThemeWith(string soundId)
    {
        var theme = _scene.Theme();
        theme.cues = new[] { new UiCueEntry { cue = UiCue.Tap, soundId = soundId, vibrate = true, haptic = HapticPreset.Medium } };
        return theme;
    }

    [Test]
    public void Feedback_Plays_The_Sound_And_The_Preset_Of_The_Cue()
    {
        var go = _scene.Track(new GameObject("audio"));
        go.SetActive(false);
        var manager = go.AddComponent<TestAudioManager>();
        manager.uiSource = go.AddComponent<AudioSource>();
        manager.uiGroup  = _scene.Make<SoundGroup>();
        manager.uiGroup.entries = new[] { new SoundEntry { id = "tap", clip = _scene.Track(AudioClip.Create("tap", 44100, 1, 44100, false)) } };
        go.SetActive(true);

        UiFeedback.Play(ThemeWith("tap"), UiCue.Tap);

        Assert.IsTrue(manager.uiSource.isPlaying);
        Assert.AreEqual(HapticPreset.Medium, _haptics.Played);
    }

    [Test]
    public void Feedback_Without_An_Audio_Manager_Is_Silent()
    {
        Assert.DoesNotThrow(() => UiFeedback.Play(ThemeWith("tap"), UiCue.Tap));
        Assert.DoesNotThrow(() => UiFeedback.Play(null, UiCue.Tap));
        Assert.DoesNotThrow(() => UiFeedback.Play(ThemeWith("tap"), UiCue.Win));
    }

    [Test]
    public void A_New_Theme_Has_The_Default_Haptics_And_No_Sounds()
    {
        var cues = _scene.Make<UiTheme>().cues;
        var expected = new (UiCue, HapticPreset)[]
        {
            (UiCue.Tap, HapticPreset.Light), (UiCue.Back, HapticPreset.Light), (UiCue.Locked, HapticPreset.Error),
            (UiCue.Place, HapticPreset.Medium), (UiCue.Win, HapticPreset.Success)
        };

        Assert.AreEqual(expected.Length, cues.Length);
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.AreEqual(expected[i], (cues[i].cue, cues[i].haptic));
            Assert.IsTrue(cues[i].vibrate);
            Assert.IsTrue(string.IsNullOrEmpty(cues[i].soundId));
        }
    }
}
