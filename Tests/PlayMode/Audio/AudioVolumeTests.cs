using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Audio;

/// <summary>Volumes with no mixer assigned: they scale the sources.</summary>
public class AudioVolumeTests : AudioFixtureBase
{
    private class FlushStore : IFlushableAudioSettingsStore
    {
        public readonly Dictionary<SoundCategory, float> Volumes = new();
        public readonly Dictionary<SoundCategory, bool>  Enabled = new();
        public int Flushes;

        public float GetVolume(SoundCategory c)  => Volumes.TryGetValue(c, out var v) ? v : 1f;
        public void  SetVolume(SoundCategory c, float v) => Volumes[c] = v;
        public bool  GetEnabled(SoundCategory c) => !Enabled.TryGetValue(c, out var e) || e;
        public void  SetEnabled(SoundCategory c, bool e) => Enabled[c] = e;
        public void  Flush() => Flushes++;
    }

    [Test]
    public void SetVolume_Scales_The_Running_Loop()
    {
        _mgr.PlayLoop("theme", SoundCategory.Music);   // entry volume 0.5
        _mgr.SetVolume(SoundCategory.Music, 0.5f);

        Assert.AreEqual(0.25f, _musicSrc.volume, 1e-4);
    }

    [Test]
    public void PlayLoop_And_Play_Use_The_Saved_Volume()
    {
        _mgr.SetVolume(SoundCategory.Music, 0.5f);
        _mgr.SetVolume(SoundCategory.SFX,   0.4f);

        _mgr.PlayLoop("theme", SoundCategory.Music);
        _mgr.Play("hit", SoundCategory.SFX);

        Assert.AreEqual(0.25f, _musicSrc.volume, 1e-4);
        Assert.AreEqual(0.3f,  Voice("SFXVoice_1").volume, 1e-4);
    }

    [Test]
    public void Toggle_Off_Silences_And_Toggle_On_Restores_The_Loop()
    {
        _mgr.SetVolume(SoundCategory.Music, 0.5f);
        _mgr.PlayLoop("theme", SoundCategory.Music);

        _mgr.Toggle(SoundCategory.Music, false);
        Assert.AreEqual(0f, _musicSrc.volume, 1e-4);

        _mgr.Toggle(SoundCategory.Music, true);
        Assert.AreEqual(0.25f, _musicSrc.volume, 1e-4);
    }

    [Test]
    public void SetVolume_While_Muted_Saves_The_Volume_But_Stays_Silent()
    {
        _mgr.PlayLoop("theme", SoundCategory.Music);
        _mgr.Toggle(SoundCategory.Music, false);

        _mgr.SetVolume(SoundCategory.Music, 0.8f);

        Assert.AreEqual(0f,   _musicSrc.volume, 1e-4, "A muted category must stay silent.");
        Assert.AreEqual(0.8f, _mgr.SettingsStore.GetVolume(SoundCategory.Music), 1e-4, "The new volume is still saved.");

        _mgr.Toggle(SoundCategory.Music, true);
        Assert.AreEqual(0.4f, _musicSrc.volume, 1e-4, "Turning it back on uses the new volume.");
    }

    [Test]
    public void Muted_Category_Plays_OneShots_Silently()
    {
        _mgr.Toggle(SoundCategory.SFX, false);
        _mgr.Play("hit", SoundCategory.SFX);

        Assert.AreEqual(0f, Voice("SFXVoice_1").volume, 1e-4);
    }

    [Test]
    public void App_Pause_And_Quit_Flush_A_Buffering_Store()
    {
        var store = new FlushStore();
        _mgr.SetSettingsStore(store);

        _mgr.SendMessage("OnApplicationPause", false);
        Assert.AreEqual(0, store.Flushes, "Resuming must not flush.");

        _mgr.SendMessage("OnApplicationPause", true);
        _mgr.SendMessage("OnApplicationQuit");
        Assert.AreEqual(2, store.Flushes);
    }

    [Test]
    public void PlayerPrefs_Store_Is_Flushable()
        => Assert.IsInstanceOf<IFlushableAudioSettingsStore>(new PlayerPrefsAudioSettingsStore());
}
