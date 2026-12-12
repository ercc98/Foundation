using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Audio;

public class AudioSettingsStoreTests
{
    private class StoreAudioManager : AudioManagerBase { }

    private class FakeStore : IAudioSettingsStore
    {
        public readonly Dictionary<SoundCategory, float> Volumes = new();
        public readonly Dictionary<SoundCategory, bool>  Enabled = new();

        public float GetVolume(SoundCategory c)  => Volumes.TryGetValue(c, out var v) ? v : 1f;
        public void  SetVolume(SoundCategory c, float v) => Volumes[c] = v;
        public bool  GetEnabled(SoundCategory c) => !Enabled.TryGetValue(c, out var e) || e;
        public void  SetEnabled(SoundCategory c, bool e) => Enabled[c] = e;
    }

    private GameObject _root;
    private StoreAudioManager _mgr;

    [SetUp]
    public void SetUp()
    {
        PlayerPrefs.DeleteAll();
        _root = new GameObject("AudioManager_Store");
        _mgr  = _root.AddComponent<StoreAudioManager>();
    }

    [TearDown]
    public void TearDown()
    {
        if (_root) Object.DestroyImmediate(_root);
        PlayerPrefs.DeleteAll();
    }

    [Test]
    public void Default_Store_Reads_And_Writes_The_Legacy_PlayerPrefs_Keys()
    {
        PlayerPrefs.SetFloat("audio_Music_vol", 0.4f);
        PlayerPrefs.SetInt("audio_Music", 0);

        var store = new PlayerPrefsAudioSettingsStore();
        Assert.AreEqual(0.4f, store.GetVolume(SoundCategory.Music), 1e-4);
        Assert.IsFalse(store.GetEnabled(SoundCategory.Music));
        Assert.AreEqual(1f, store.GetVolume(SoundCategory.UI), 1e-4, "Unset volume defaults to 1.");
        Assert.IsTrue(store.GetEnabled(SoundCategory.UI), "Unset toggle defaults to on.");

        store.SetVolume(SoundCategory.UI, 5f);
        store.SetEnabled(SoundCategory.UI, false);
        Assert.AreEqual(1f, PlayerPrefs.GetFloat("audio_UI_vol", -1f), 1e-4, "Volume is clamped to 0..1.");
        Assert.AreEqual(0, PlayerPrefs.GetInt("audio_UI", 1));
    }

    [Test]
    public void Manager_Uses_PlayerPrefs_Store_By_Default()
        => Assert.IsInstanceOf<PlayerPrefsAudioSettingsStore>(_mgr.SettingsStore);

    [Test]
    public void Custom_Store_Receives_Volume_And_Toggle_Instead_Of_PlayerPrefs()
    {
        var store = new FakeStore();
        _mgr.SetSettingsStore(store);

        _mgr.SetVolume(SoundCategory.SFX, 2f);
        _mgr.Toggle(SoundCategory.SFX, false);

        Assert.AreEqual(1f, store.Volumes[SoundCategory.SFX], 1e-4, "Volume is clamped before it reaches the store.");
        Assert.IsFalse(store.Enabled[SoundCategory.SFX]);
        Assert.IsFalse(PlayerPrefs.HasKey("audio_SFX_vol"));
        Assert.IsFalse(PlayerPrefs.HasKey("audio_SFX"));
    }

    [Test]
    public void SetSettingsStore_Null_Restores_PlayerPrefs()
    {
        _mgr.SetSettingsStore(new FakeStore());
        _mgr.SetSettingsStore(null);

        Assert.IsInstanceOf<PlayerPrefsAudioSettingsStore>(_mgr.SettingsStore);
    }
}
