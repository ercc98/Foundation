using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ErccDev.Foundation.Audio;
using ErccDev.Foundation.Core.Haptics;
using ErccDev.Foundation.UI.Screens;
using ErccDev.Foundation.UI.UGUI;

public class SettingRowTests
{
    private class FakeAudio : IAudioService, IAudioMasterService, IAudioSettingsStore
    {
        public readonly Dictionary<SoundCategory, float> Volumes = new();
        public readonly Dictionary<SoundCategory, bool>  Switches = new();
        public int Writes;

        public float GetVolume(SoundCategory c)  => Volumes.TryGetValue(c, out var v) ? v : 1f;
        public bool  GetEnabled(SoundCategory c) => !Switches.TryGetValue(c, out var on) || on;
        public void  SetVolume(SoundCategory c, float v) { Volumes[c] = v; Writes++; }
        public void  SetEnabled(SoundCategory c, bool on) => Toggle(c, on);
        public void  Toggle(SoundCategory c, bool on)    { Switches[c] = on; Writes++; }

        public float MasterVolume  { get; private set; } = .5f;
        public bool  MasterEnabled { get; private set; } = true;
        public void SetMasterVolume(float v) { MasterVolume = v; Writes++; }
        public void ToggleMaster(bool on)    { MasterEnabled = on; Writes++; }

        public void Play(string id, SoundCategory category) { }
        public void Play(Enum id, SoundCategory category) { }
        public void PlayLoop(string id, SoundCategory category) { }
        public void PlayLoop(Enum id, SoundCategory category) { }
        public void StopLoop(SoundCategory category) { }
        public void StopLoop(Enum id, SoundCategory category) { }
    }

    private class FakeHaptics : IHapticsService, IHapticPresetService
    {
        public int Played;
        public void Vibrate() => Played++;
        public void Play(HapticPreset preset) => Played++;
    }

    private readonly ScreenTestScene _scene = new();
    private readonly FakeAudio _audio = new();
    private FakeHaptics _haptics;
    private IHapticsService _previous;
    private bool _vibration, _reduced;

    [SetUp]
    public void SetUp()
    {
        _audio.Volumes.Clear();
        _audio.Switches.Clear();
        _audio.Writes = 0;
        _previous  = HapticsService.Default;
        _vibration = HapticsService.Enabled;
        _reduced   = UiMotionSettings.Reduced;
        HapticsService.SetDefault(_haptics = new FakeHaptics());
    }

    [TearDown]
    public void TearDown()
    {
        HapticsService.SetDefault(_previous);
        HapticsService.Enabled   = _vibration;
        UiMotionSettings.Reduced = _reduced;
        _scene.Clear();
    }

    private UiSwitch Switch(Transform parent) => _scene.Node("switch", parent).AddComponent<UiSwitch>();

    private AudioSettingRow Row(params SoundCategory[] categories)
    {
        var go = _scene.Node("row", _scene.Canvas());
        go.SetActive(false);
        var row = go.AddComponent<AudioSettingRow>();
        row.volume = _scene.Node("slider", go.transform).AddComponent<Slider>();
        row.toggle = Switch(go.transform);
        if (categories.Length > 0) row.categories = categories;
        go.SetActive(true);
        return row;
    }

    private DeviceSettingRow Device(DeviceSetting setting)
    {
        var go = _scene.Node("row", _scene.Canvas());
        go.SetActive(false);
        var row = go.AddComponent<DeviceSettingRow>();
        row.setting = setting;
        row.toggle  = Switch(go.transform);
        go.SetActive(true);
        return row;
    }

    // ---------- Audio ----------

    [Test]
    public void Shows_The_Saved_Values_Without_Raising_Changes()
    {
        _audio.Volumes[SoundCategory.Music]  = .25f;
        _audio.Switches[SoundCategory.Music] = false;
        var row = Row(SoundCategory.Music);
        int changes = 0;
        row.volume.onValueChanged.AddListener(_ => changes++);
        row.toggle.onValueChanged.AddListener(_ => changes++);

        row.Bind(_audio, _audio);

        Assert.AreEqual(.25f, row.volume.value, .001f);
        Assert.IsFalse(row.toggle.isOn);
        Assert.AreEqual(0, changes);
        Assert.AreEqual(0, _audio.Writes);
    }

    [Test]
    public void Reads_The_Values_Again_When_It_Opens()
    {
        var row = Row();
        row.Bind(_audio, _audio);

        row.gameObject.SetActive(false);
        _audio.Volumes[SoundCategory.SFX] = .75f;
        row.gameObject.SetActive(true);

        Assert.AreEqual(.75f, row.volume.value, .001f);
    }

    [Test]
    public void Writes_Every_Category_Of_The_Row()
    {
        var row = Row(SoundCategory.SFX, SoundCategory.UI);
        row.Bind(_audio, _audio);

        row.volume.value = .5f;
        row.toggle.isOn  = false;

        Assert.AreEqual(.5f, _audio.Volumes[SoundCategory.SFX], .001f);
        Assert.AreEqual(.5f, _audio.Volumes[SoundCategory.UI], .001f);
        Assert.IsFalse(_audio.Switches[SoundCategory.SFX]);
        Assert.IsFalse(_audio.Switches[SoundCategory.UI]);
    }

    [Test]
    public void The_Master_Row_Uses_The_Master_Service()
    {
        var row = Row();
        row.master     = true;
        row.categories = Array.Empty<SoundCategory>();
        row.Bind(_audio, _audio);
        Assert.AreEqual(.5f, row.volume.value, .001f);

        row.volume.value = .2f;
        row.toggle.isOn  = false;

        Assert.AreEqual(.2f, _audio.MasterVolume, .001f);
        Assert.IsFalse(_audio.MasterEnabled);
        Assert.IsEmpty(_audio.Volumes);
    }

    [Test]
    public void Off_Keeps_The_Volume()
    {
        var row = Row();
        row.Bind(_audio, _audio);
        row.volume.value = .5f;

        row.toggle.isOn = false;

        Assert.IsFalse(row.volume.interactable);
        Assert.AreEqual(.5f, row.volume.value, .001f);
        Assert.AreEqual(.5f, _audio.Volumes[SoundCategory.SFX], .001f);

        row.toggle.isOn = true;
        Assert.IsTrue(row.volume.interactable);
    }

    [Test]
    public void No_Manager_Disables_The_Row()
    {
        Assume.That(!AudioManagerBase.Current);

        var row = Row();

        Assert.IsFalse(row.volume.interactable);
        Assert.IsFalse(row.toggle.interactable);
    }

    [Test]
    public void Lifting_The_Finger_From_The_Slider_Plays_A_Sample()
    {
        var theme = _scene.Make<UiTheme>();
        var row   = Row();
        var provider = row.transform.parent.gameObject.AddComponent<UiThemeProvider>();
        provider.Theme = theme;
        row.Bind(_audio, _audio);
        HapticsService.Enabled = true;

        ExecuteEvents.Execute(row.volume.gameObject, new PointerEventData(null), ExecuteEvents.pointerUpHandler);

        Assert.AreEqual(1, _haptics.Played);
    }

    // ---------- Device ----------

    [Test]
    public void Vibration_Row_Changes_HapticsService_Enabled()
    {
        HapticsService.Enabled = false;
        var row = Device(DeviceSetting.Vibration);
        Assert.IsFalse(row.toggle.isOn);

        row.toggle.isOn = true;
        Assert.IsTrue(HapticsService.Enabled);

        row.toggle.isOn = false;
        Assert.IsFalse(HapticsService.Enabled);
    }

    [Test]
    public void Motion_Row_Changes_Reduced_Motion_And_Reads_It_When_It_Opens()
    {
        UiMotionSettings.Reduced = false;
        var row = Device(DeviceSetting.ReducedMotion);

        row.toggle.isOn = true;
        Assert.IsTrue(UiMotionSettings.Reduced);

        row.gameObject.SetActive(false);
        UiMotionSettings.Reduced = false;
        row.gameObject.SetActive(true);
        Assert.IsFalse(row.toggle.isOn);
    }
}
