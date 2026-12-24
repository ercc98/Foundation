using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Core.Haptics;
using ErccDev.Foundation.Input.Haptics;
using ErccDev.Foundation.Input.Swipe;
using ErccDev.Foundation.Input.Tap;

public class GestureHapticsTests : GestureFixture
{
    private class FakeHaptics : IHapticsService, IHapticPresetService
    {
        public readonly List<HapticPreset> Played = new();
        public void Vibrate() { }
        public void Play(HapticPreset preset) => Played.Add(preset);
    }

    private FakeHaptics _fake;
    private IHapticsService _original;
    private bool _wasEnabled;

    public override void Setup()
    {
        base.Setup();
        _original   = HapticsService.Default;
        _wasEnabled = HapticsService.Enabled;
        HapticsService.Enabled = true;
        HapticsService.SetDefault(_fake = new FakeHaptics());
    }

    public override void TearDown()
    {
        HapticsService.SetDefault(_original);
        HapticsService.Enabled = _wasEnabled;
        base.TearDown();
    }

    private GameObject WithSystems<T>() where T : Component
    {
        var go = Own(new GameObject("GestureHaptics_Test"));
        go.AddComponent<T>();
        PinDpi(go);
        go.AddComponent<GestureHaptics>();
        return go;
    }

    [Test]
    public void A_Tap_Plays_The_Tap_Preset_Once()
    {
        WithSystems<TapInputSystem>();

        Drag(new Vector2(100f, 100f), new Vector2(100f, 100f));

        CollectionAssert.AreEqual(new[] { HapticPreset.Light }, _fake.Played);
    }

    [Test]
    public void A_Swipe_Plays_Once()
    {
        WithSystems<SwipeInputSystem>();

        Drag(new Vector2(100f, 100f), new Vector2(400f, 100f));

        CollectionAssert.AreEqual(new[] { HapticPreset.Light }, _fake.Played);
    }

    [Test]
    public void Disabled_It_Plays_Nothing()
    {
        WithSystems<TapInputSystem>().GetComponent<GestureHaptics>().enabled = false;

        Drag(new Vector2(100f, 100f), new Vector2(100f, 100f));

        Assert.IsEmpty(_fake.Played);
    }
}
