using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Audio;

public class AudioMasterTests : AudioFixtureBase
{
    // A store written before the master existed.
    private class PlainStore : IAudioSettingsStore
    {
        private readonly Dictionary<SoundCategory, float> _volumes = new();
        private readonly Dictionary<SoundCategory, bool>  _enabled = new();

        public float GetVolume(SoundCategory c)  => _volumes.TryGetValue(c, out var v) ? v : 1f;
        public void  SetVolume(SoundCategory c, float v) => _volumes[c] = v;
        public bool  GetEnabled(SoundCategory c) => !_enabled.TryGetValue(c, out var e) || e;
        public void  SetEnabled(SoundCategory c, bool e) => _enabled[c] = e;
    }

    [Test]
    public void Defaults_To_Full_Volume_And_On()
    {
        Assert.AreEqual(1f, _mgr.MasterVolume, 1e-4);
        Assert.IsTrue(_mgr.MasterEnabled);
    }

    [Test]
    public void SetMasterVolume_Scales_The_Running_Loop_And_New_Sounds()
    {
        _mgr.SetVolume(SoundCategory.Music, 0.5f);
        _mgr.PlayLoop("theme", SoundCategory.Music);   // entry volume 0.5

        _mgr.SetMasterVolume(0.4f);
        _mgr.Play("hit", SoundCategory.SFX);           // entry volume 0.75

        Assert.AreEqual(0.1f, _musicSrc.volume, 1e-4);
        Assert.AreEqual(0.3f, Voice("SFXVoice_1").volume, 1e-4);
    }

    [Test]
    public void SetMasterVolume_Clamps_And_Persists_Without_Touching_The_Categories()
    {
        _mgr.SetVolume(SoundCategory.Music, 0.5f);
        _mgr.SetMasterVolume(3f);
        Assert.AreEqual(1f, PlayerPrefs.GetFloat("audio_Master_vol", -1f), 1e-4);

        _mgr.SetMasterVolume(0.3f);
        Assert.AreEqual(0.3f, new PlayerPrefsAudioSettingsStore().GetMasterVolume(), 1e-4);
        Assert.AreEqual(0.5f, _mgr.SettingsStore.GetVolume(SoundCategory.Music), 1e-4);
    }

    [Test]
    public void ToggleMaster_Silences_And_Restores_Everything()
    {
        _mgr.SetMasterVolume(0.5f);
        _mgr.PlayLoop("theme", SoundCategory.Music);

        _mgr.ToggleMaster(false);
        Assert.AreEqual(0f, _musicSrc.volume, 1e-4);
        Assert.AreEqual(0, PlayerPrefs.GetInt("audio_Master", -1));

        _mgr.ToggleMaster(true);
        Assert.AreEqual(0.25f, _musicSrc.volume, 1e-4);
    }

    [Test]
    public void Category_Changes_Do_Not_Bypass_A_Muted_Master()
    {
        _mgr.PlayLoop("theme", SoundCategory.Music);
        _mgr.ToggleMaster(false);

        _mgr.SetVolume(SoundCategory.Music, 0.8f);
        _mgr.Toggle(SoundCategory.Music, true);

        Assert.AreEqual(0f, _musicSrc.volume, 1e-4);
    }

    [Test]
    public void ToggleMaster_On_Keeps_A_Muted_Category_Silent()
    {
        _mgr.PlayLoop("theme", SoundCategory.Music);
        _mgr.Toggle(SoundCategory.Music, false);

        _mgr.ToggleMaster(false);
        _mgr.ToggleMaster(true);

        Assert.AreEqual(0f, _musicSrc.volume, 1e-4);
    }

    [Test]
    public void Master_Works_With_A_Store_That_Cannot_Save_It()
    {
        _mgr.SetSettingsStore(new PlainStore());
        _mgr.PlayLoop("theme", SoundCategory.Music);

        _mgr.SetMasterVolume(0.5f);
        Assert.AreEqual(0.5f,  _mgr.MasterVolume, 1e-4);
        Assert.AreEqual(0.25f, _musicSrc.volume, 1e-4);

        _mgr.ToggleMaster(false);
        Assert.IsFalse(_mgr.MasterEnabled);
        Assert.AreEqual(0f, _musicSrc.volume, 1e-4);
    }
}
