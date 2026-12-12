using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Data;

#pragma warning disable 0618   // SettingsData is deprecated; still covered until 2.0

public class SettingsDataTests
{
    private SettingsData _data;

    [SetUp]    public void SetUp()    => _data = ScriptableObject.CreateInstance<SettingsData>();
    [TearDown] public void TearDown() { if (_data) Object.DestroyImmediate(_data); }

    private void Set(string field, float v)
        => typeof(SettingsData).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_data, v);

    [Test]
    public void Clamp_Clamps_Every_Volume()
    {
        foreach (var f in new[] { "masterVolume", "ambientVolume", "musicVolume", "sfxVolume", "uiVolume", "voiceVolume" })
            Set(f, 2f);

        _data.Clamp();

        Assert.AreEqual(1f, _data.MasterVolume);
        Assert.AreEqual(1f, _data.AmbientVolume);
        Assert.AreEqual(1f, _data.MusicVolume);
        Assert.AreEqual(1f, _data.SfxVolume);
        Assert.AreEqual(1f, _data.UiVolume);
        Assert.AreEqual(1f, _data.VoiceVolume);
    }

    [Test]
    public void Clamp_Raises_Negative_Volumes_To_Zero()
    {
        Set("uiVolume", -1f);
        Set("voiceVolume", -1f);
        Set("ambientVolume", -1f);

        _data.Clamp();

        Assert.AreEqual(0f, _data.UiVolume);
        Assert.AreEqual(0f, _data.VoiceVolume);
        Assert.AreEqual(0f, _data.AmbientVolume);
    }
}
#pragma warning restore 0618
