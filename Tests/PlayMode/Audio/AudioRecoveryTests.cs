using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using ErccDev.Foundation.Audio;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

/// <summary>From C#, an engine restart looks like every source stopping at once: the tests stop a source by hand and call the trigger.</summary>
public class AudioRecoveryTests : AudioFixtureBase
{
    private const string WavPath = "Assets/AudioRecoveryTests.wav";

    private class RecoveryManager : RigAudioManager
    {
        public int Recovered;
        protected override void OnAudioRecovered() => Recovered++;
    }

    private RecoveryManager _rec;

    protected override RigAudioManager AddManager() => _rec = _root.AddComponent<RecoveryManager>();

    protected override void Configure()
        => _mgr.uiGroup = MakeGroup(Entry("click", 0.6f), Entry("blip", 0.6f, MakeClip("blip", 11025)));   // 1 s and 0.25 s

    [TearDown]
    public void TearDown()
    {
        AudioListener.pause = false;
#if UNITY_EDITOR
        UnityEditor.AssetDatabase.DeleteAsset(WavPath);
#endif
    }

    private AudioSource UiVoice => Voice("UIControlledVoice");

    private void DeviceChange() => _rec.HandleConfigurationChanged(true);
    private void Resume()       => _rec.SendMessage("OnApplicationPause", false);

    private static IEnumerator Wait(float seconds) { yield return new WaitForSecondsRealtime(seconds); }

    private IEnumerator StartTheme(float playFor = 0.3f)
    {
        yield return null;   // a new AudioSource reports isPlaying for its first frame
        _rec.PlayLoop("theme", SoundCategory.Music);
        Assume.That(_musicSrc.isPlaying, "Audio output is needed for this test.");
        yield return Wait(playFor);
    }

    // ---------- Loops ----------

    [UnityTest]
    public IEnumerator Loop_Restarts_Near_Its_Position()
    {
        yield return StartTheme();
        int before = _musicSrc.timeSamples;
        Assume.That(before, Is.GreaterThan(4410));

        _musicSrc.Stop();
        DeviceChange();

        Assert.IsTrue(_musicSrc.isPlaying);
        Assert.IsTrue(_musicSrc.loop);
        Assert.AreEqual(before, _musicSrc.timeSamples, 4410);
        Assert.AreEqual(0.5f, _musicSrc.volume, 1e-4);
    }

    [UnityTest]
    public IEnumerator Loop_Comes_Back_On_The_Frame_After_Resuming()
    {
        yield return StartTheme();
        _musicSrc.Stop();
        Resume();
        yield return null;
        yield return null;
        Assert.IsTrue(_musicSrc.isPlaying);
    }

    [UnityTest]
    public IEnumerator Loop_Lost_A_Moment_After_Resuming_Comes_Back()
    {
        yield return StartTheme();
        Resume();
        yield return Wait(0.15f);
        _musicSrc.Stop();
        yield return Wait(0.1f);
        Assert.IsFalse(_musicSrc.isPlaying);
        yield return Wait(0.5f);
        Assert.IsTrue(_musicSrc.isPlaying);
    }

    [UnityTest]
    public IEnumerator Loop_Stopped_By_The_Game_Stays_Stopped()
    {
        yield return StartTheme();
        _rec.StopLoop(SoundCategory.Music);
        DeviceChange();
        yield return null;
        yield return null;
        Assert.IsFalse(_musicSrc.isPlaying);
        Assert.AreEqual(0, _rec.Recovered);
    }

    [UnityTest]
    public IEnumerator Loop_Stopped_Through_Its_Source_Before_The_Pause_Stays_Stopped()
    {
        yield return StartTheme();
        _musicSrc.Stop();
        yield return null;
        yield return null;

        Resume();
        yield return Wait(0.7f);
        DeviceChange();
        Assert.IsFalse(_musicSrc.isPlaying);
    }

    [UnityTest]
    public IEnumerator Fade_In_Goes_On_After_Recovery()
    {
        _rec.PlayLoop("theme", SoundCategory.Music, 0.6f);
        Assume.That(_musicSrc.isPlaying, "Audio output is needed for this test.");
        yield return Wait(0.2f);
        float level = _musicSrc.volume;

        _musicSrc.Stop();
        DeviceChange();
        Assert.IsTrue(_musicSrc.isPlaying);
        Assert.AreEqual(level, _musicSrc.volume, 1e-4);

        yield return Wait(0.7f);
        Assert.AreEqual(0.5f, _musicSrc.volume, 1e-4);
    }

    [UnityTest]
    public IEnumerator Loop_Started_While_Disabled_Is_Watched_After_Enabling()
    {
        _rec.enabled = false;
        _rec.PlayLoop("theme", SoundCategory.Music);
        Assume.That(_musicSrc.isPlaying, "Audio output is needed for this test.");
        _rec.enabled = true;
        yield return Wait(0.3f);
        Assume.That(_musicSrc.timeSamples, Is.GreaterThan(4410));

        _musicSrc.Stop();
        DeviceChange();
        Assert.Greater(_musicSrc.timeSamples, 4000);
    }

    // ---------- Pause ----------

    // An engine restart also drops paused sounds: they must be loaded again, silently, or resuming brings nothing back.
    [UnityTest]
    public IEnumerator Paused_Category_Stays_Paused()
    {
        yield return StartTheme();
        _rec.PauseCategory(SoundCategory.Music);
        yield return null;
        int before = _musicSrc.timeSamples;

        _musicSrc.Stop();
        DeviceChange();
        yield return null;
        yield return null;
        Assert.IsFalse(_musicSrc.isPlaying);

        _rec.ResumeCategory(SoundCategory.Music);
        Assert.IsTrue(_musicSrc.isPlaying);
        Assert.AreEqual(before, _musicSrc.timeSamples, 4410);
    }

    [UnityTest]
    public IEnumerator Paused_Handle_Stays_Paused_And_Can_Resume()
    {
        var handle = _rec.PlayControlled("click", SoundCategory.UI);
        Assume.That(UiVoice.isPlaying, "Audio output is needed for this test.");
        yield return Wait(0.2f);
        handle.Pause();
        yield return null;

        UiVoice.Stop();
        DeviceChange();
        yield return Wait(0.1f);
        Assert.IsFalse(UiVoice.isPlaying);
        Assert.IsTrue(handle.IsPaused);

        handle.Resume();
        Assert.IsTrue(UiVoice.isPlaying);
        yield return null;
        yield return null;
        Assert.IsFalse(handle.IsEnded);
    }

    [UnityTest]
    public IEnumerator Listener_Pause_Is_Respected()
    {
        yield return StartTheme();
        AudioListener.pause = true;
        yield return null;
        yield return null;
        int before = _musicSrc.timeSamples;

        Resume();
        yield return Wait(0.7f);
        Assert.IsFalse(_musicSrc.isPlaying);
        Assert.AreEqual(before, _musicSrc.timeSamples, "Nothing was lost: it must not be touched.");
        Assert.AreEqual(0, _rec.Recovered);

        _musicSrc.Stop();
        DeviceChange();
        yield return null;
        yield return null;
        Assert.IsFalse(_musicSrc.isPlaying, "Still paused.");

        AudioListener.pause = false;
        yield return null;
        Assert.IsTrue(_musicSrc.isPlaying);
    }

    [UnityTest]
    public IEnumerator Loop_Stopped_Through_Its_Source_While_Paused_Stays_Stopped()
    {
        yield return StartTheme();
        _rec.PauseCategory(SoundCategory.Music);
        yield return null;
        _musicSrc.Stop();
        yield return null;
        yield return null;

        DeviceChange();
        _rec.ResumeCategory(SoundCategory.Music);
        Assert.IsFalse(_musicSrc.isPlaying);
    }

    // ---------- Handles ----------

    [UnityTest]
    public IEnumerator Handle_Continues_And_Does_Not_Raise_Ended()
    {
        var reasons = new List<AudioEndReason>();
        var handle  = _rec.PlayControlled("click", SoundCategory.UI);
        handle.Ended += reasons.Add;
        Assume.That(UiVoice.isPlaying, "Audio output is needed for this test.");
        yield return Wait(0.3f);
        int before = UiVoice.timeSamples;

        UiVoice.Stop();
        Resume();
        yield return null;
        yield return null;

        Assert.IsTrue(UiVoice.isPlaying);
        Assert.GreaterOrEqual(UiVoice.timeSamples, before - 4410);
        Assert.IsEmpty(reasons);

        yield return Wait(1f);
        CollectionAssert.AreEqual(new[] { AudioEndReason.Completed }, reasons, "It still ends when its clip does.");
    }

    [UnityTest]
    public IEnumerator Sound_That_Really_Finished_Ends_As_Completed()
    {
        var reasons = new List<AudioEndReason>();
        var handle  = _rec.PlayControlled("blip", SoundCategory.UI);
        handle.Ended += reasons.Add;
        Assume.That(UiVoice.isPlaying, "Audio output is needed for this test.");
        yield return null;

        Resume();                 // the clip ends before the late check
        yield return Wait(0.42f);
        CollectionAssert.AreEqual(new[] { AudioEndReason.Completed }, reasons);
        Assert.AreEqual(0, _rec.Recovered);
    }

    // ---------- Notice ----------

    [UnityTest]
    public IEnumerator Nothing_Happens_When_Sources_Kept_Playing()
    {
        yield return StartTheme();
        _rec.PlayControlled("click", SoundCategory.UI, loop: true);
        yield return null;

        int before = _musicSrc.timeSamples;
        DeviceChange();
        Resume();
        Assert.GreaterOrEqual(_musicSrc.timeSamples, before);
        yield return Wait(0.7f);
        Assert.AreEqual(0, _rec.Recovered);
    }

    [UnityTest]
    public IEnumerator OnAudioRecovered_Is_Called_Once()
    {
        yield return StartTheme();
        _rec.PlayControlled("click", SoundCategory.UI, loop: true);
        yield return null;

        _musicSrc.Stop();
        UiVoice.Stop();
        DeviceChange();
        Resume();
        yield return Wait(0.7f);
        Assert.AreEqual(1, _rec.Recovered);
    }

    [UnityTest]
    public IEnumerator Volumes_Are_Applied_Again_After_A_Device_Change()
    {
        yield return StartTheme();
        _musicSrc.volume = 0f;
        DeviceChange();
        Assert.AreEqual(0.5f, _musicSrc.volume, 1e-4);
    }

    [UnityTest]
    public IEnumerator Sampling_Does_Not_Allocate()
    {
        yield return StartTheme(0f);
        _rec.PlayControlled("click", SoundCategory.UI, loop: true);
        yield return null;

        var type     = typeof(AudioManagerBase);
        var recovery = (AudioRecovery)type.GetProperty("Recovery", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(_rec);
        recovery.Tick();   // warm up
        TestDelegate tick = () => { recovery.Tick(); };
        Assert.That(tick, Is.Not.AllocatingGCMemory());
    }

    // ---------- The real engine ----------

    // The engine drops clips made with AudioClip.Create, so this one is an imported file.
    [UnityTest]
    public IEnumerator A_Real_Engine_Restart_Keeps_The_Sounds()
    {
#if !UNITY_EDITOR
        Assert.Ignore("Needs the Editor to import a clip.");
        yield break;
#else
        if (AudioSettings.GetConfiguration().sampleRate <= 0) Assert.Ignore("This machine has no audio device.");
        WriteWav(WavPath, 5);
        UnityEditor.AssetDatabase.ImportAsset(WavPath);
        var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(WavPath);
        _rec.musicGroup.Get("theme").clip = clip;
        _rec.uiGroup.Get("click").clip    = clip;

        yield return StartTheme(0f);
        var handle = _rec.PlayControlled("click", SoundCategory.UI);
        var paused = _rec.PlayControlled("click", SoundCategory.UI);
        yield return Wait(0.4f);
        paused.Pause();
        yield return null;
        int before = _musicSrc.timeSamples;
        if (before == 0) Assert.Ignore("This machine plays no audio.");

        int events = 0;
        AudioSettings.AudioConfigurationChangeHandler count = _ => events++;
        AudioSettings.OnAudioConfigurationChanged += count;
        AudioSettings.Reset(AudioSettings.GetConfiguration());
        AudioSettings.OnAudioConfigurationChanged -= count;
        Assert.AreEqual(1, events);

        Assert.IsTrue(_musicSrc.isPlaying);
        Assert.AreEqual(before, _musicSrc.timeSamples, 8820);
        yield return Wait(0.3f);
        Assert.Greater(_musicSrc.timeSamples, before + 4410, "It moves on.");
        Assert.IsTrue(handle.IsPlaying);
        Assert.IsTrue(paused.IsPaused);

        paused.Resume();
        yield return Wait(0.1f);
        Assert.IsTrue(paused.IsPlaying, "It did not end as Completed.");
        Assert.AreEqual(1, _rec.Recovered);
#endif
    }

    private static void WriteWav(string path, int seconds)
    {
        const int rate = 44100;
        int bytes = rate * seconds * 2;
        using var w = new BinaryWriter(File.Create(path));
        w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes);
        w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
        w.Write(new byte[bytes]);
    }
}
