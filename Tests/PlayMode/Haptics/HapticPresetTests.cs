using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Core.Haptics;

public class HapticPresetTests
{
    private const string Key = "haptics_enabled";

    private class FakeHaptics : IHapticsService
    {
        public int Vibrations;
        public void Vibrate() => Vibrations++;
    }

    private class FakePresetHaptics : FakeHaptics, IHapticPresetService
    {
        public readonly List<HapticPreset> Played = new();
        public void Play(HapticPreset preset) => Played.Add(preset);
    }

    private IHapticsService _original;
    private bool _hadKey;
    private int _savedValue;

    [SetUp]
    public void SetUp()
    {
        _original   = HapticsService.Default;
        _hadKey     = PlayerPrefs.HasKey(Key);
        _savedValue = PlayerPrefs.GetInt(Key, 1);
        PlayerPrefs.DeleteKey(Key);
    }

    [TearDown]
    public void TearDown()
    {
        HapticsService.SetDefault(_original);

        if (_hadKey) PlayerPrefs.SetInt(Key, _savedValue);
        else         PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }

    [Test]
    public void Play_Calls_The_Preset_Service_With_The_Preset()
    {
        var fake = new FakePresetHaptics();
        HapticsService.SetDefault(fake);

        HapticsService.Play(HapticPreset.Heavy);

        CollectionAssert.AreEqual(new[] { HapticPreset.Heavy }, fake.Played);
        Assert.AreEqual(0, fake.Vibrations);
    }

    [Test]
    public void Play_Falls_Back_To_Vibrate_Without_A_Preset_Service()
    {
        var fake = new FakeHaptics();
        HapticsService.SetDefault(fake);

        HapticsService.Play(HapticPreset.Light);

        Assert.AreEqual(1, fake.Vibrations);
    }

    [Test]
    public void Disabled_Silences_Play_And_Vibrate()
    {
        var fake = new FakePresetHaptics();
        HapticsService.SetDefault(fake);
        HapticsService.Enabled = false;

        HapticsService.Play(HapticPreset.Success);
        HapticsService.Vibrate();

        Assert.IsEmpty(fake.Played);
        Assert.AreEqual(0, fake.Vibrations);
    }

    [Test]
    public void Enabled_Is_Saved_And_Defaults_To_True()
    {
        Assert.IsTrue(HapticsService.Enabled);

        HapticsService.Enabled = false;

        Assert.IsFalse(HapticsService.Enabled);
        Assert.AreEqual(0, PlayerPrefs.GetInt(Key, -1));

        HapticsService.Enabled = true;

        Assert.AreEqual(1, PlayerPrefs.GetInt(Key, -1));
    }

    [Test]
    public void Setting_The_Same_Value_Writes_Nothing()
    {
        HapticsService.Enabled = true;

        Assert.IsFalse(PlayerPrefs.HasKey(Key));
    }

    [Test]
    public void Play_Is_Safe_In_The_Editor()
    {
        Reset();   // the built-in service

        foreach (HapticPreset preset in Enum.GetValues(typeof(HapticPreset)))
            Assert.DoesNotThrow(() => HapticsService.Play(preset));

        Assert.IsInstanceOf<IHapticPresetService>(HapticsService.Default);
    }

    [Test]
    public void HapticFeedback_Plays_Its_Preset()
    {
        var fake = new FakePresetHaptics();
        HapticsService.SetDefault(fake);
        var go = new GameObject("HapticFeedback_Test");

        try
        {
            var feedback = go.AddComponent<HapticFeedback>();
            typeof(HapticFeedback).GetField("preset", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(feedback, HapticPreset.Error);

            feedback.Play();

            CollectionAssert.AreEqual(new[] { HapticPreset.Error }, fake.Played);
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    private static void Reset()
        => typeof(HapticsService).GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
}
