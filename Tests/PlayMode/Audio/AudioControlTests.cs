using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Audio;

public class AudioControlTests : AudioFixtureBase
{
    private const string VoiceName = "UIControlledVoice";

    protected override void Configure()
    {
        var shortClip = Entry("blip", 0.6f, MakeClip("blip", 4410));   // 0.1 s
        _mgr.uiGroup = MakeGroup(Entry("click", 0.6f), shortClip);
    }

    [TearDown]
    public void ResetListener() => AudioListener.pause = false;

    private IAudioHandle PlayUi(string id = "click", bool loop = false)
    {
        var handle = _mgr.PlayControlled(id, SoundCategory.UI, loop);
        Assume.That(Voice(VoiceName).isPlaying || _mgr.IsCategoryPaused(SoundCategory.UI), "Audio output is needed for this test.");
        return handle;
    }

    private static IEnumerator WaitForEnd(IAudioHandle handle, float timeout = 3f)
    {
        float limit = Time.realtimeSinceStartup + timeout;
        while (!handle.IsEnded && Time.realtimeSinceStartup < limit) yield return null;
    }

    private int VoiceCount()
    {
        int n = 0;
        foreach (Transform t in _root.transform) if (t.name == VoiceName) n++;
        return n;
    }

    // ---------- Handle ----------

    [UnityTest]
    public IEnumerator PlayControlled_Uses_Its_Own_Source_And_The_Entry_Volume()
    {
        yield return null;   // a new AudioSource reports isPlaying for its first frame
        var handle = PlayUi();

        Assert.IsTrue(handle.IsPlaying);
        Assert.AreEqual(0.6f, Voice(VoiceName).volume, 1e-4);
        Assert.IsFalse(_uiSrc.isPlaying, "The category's source must stay free.");
    }

    [Test]
    public void Volume_And_Pitch_Change_The_Sound_While_It_Plays()
    {
        _mgr.SetVolume(SoundCategory.UI, 0.5f);
        var handle = PlayUi();

        handle.Volume = 0.5f;
        handle.Pitch  = 1.5f;
        Assert.AreEqual(0.15f, Voice(VoiceName).volume, 1e-4);
        Assert.AreEqual(1.5f,  Voice(VoiceName).pitch,  1e-4);

        handle.Volume = 9f;
        handle.Pitch  = -1f;
        Assert.AreEqual(1f,    handle.Volume, 1e-4);
        Assert.AreEqual(0.01f, handle.Pitch,  1e-4);
    }

    [UnityTest]
    public IEnumerator Category_And_Master_Volume_Reach_A_Playing_Sound()
    {
        PlayUi(loop: true);
        _mgr.SetVolume(SoundCategory.UI, 0.5f);
        _mgr.SetMasterVolume(0.5f);
        yield return null;
        yield return null;

        Assert.AreEqual(0.15f, Voice(VoiceName).volume, 1e-4);
    }

    [UnityTest]
    public IEnumerator Ended_Reports_Completed_Once_When_The_Clip_Finishes()
    {
        var reasons = new List<AudioEndReason>();
        var handle  = PlayUi("blip");
        handle.Ended += reasons.Add;

        yield return WaitForEnd(handle);
        yield return null;

        CollectionAssert.AreEqual(new[] { AudioEndReason.Completed }, reasons);
        Assert.IsFalse(handle.IsPlaying);
    }

    [UnityTest]
    public IEnumerator A_Looped_Sound_Keeps_Playing_Until_Stopped()
    {
        var handle = PlayUi("blip", loop: true);
        yield return new WaitForSecondsRealtime(0.4f);
        Assert.IsTrue(handle.IsPlaying);

        handle.Stop();
        Assert.IsTrue(handle.IsEnded);
        Assert.IsFalse(Voice(VoiceName).isPlaying);
    }

    [Test]
    public void Stop_Raises_Ended_Once_And_Later_Calls_Are_Ignored()
    {
        var reasons = new List<AudioEndReason>();
        var handle  = PlayUi();
        handle.Ended += reasons.Add;

        handle.Stop();
        handle.Stop();
        handle.Resume();
        handle.Volume = 0.2f;

        CollectionAssert.AreEqual(new[] { AudioEndReason.Stopped }, reasons);
        Assert.IsFalse(Voice(VoiceName).isPlaying);
    }

    [UnityTest]
    public IEnumerator Stop_With_Fade_Lowers_The_Volume_And_Then_Ends()
    {
        var reason = AudioEndReason.NotPlayed;
        var handle = PlayUi(loop: true);
        handle.Ended += r => reason = r;

        handle.Stop(0.3f);
        Assert.IsTrue(handle.IsPlaying);
        yield return new WaitForSecondsRealtime(0.1f);
        Assert.Less(Voice(VoiceName).volume, 0.6f);

        yield return WaitForEnd(handle);
        Assert.AreEqual(AudioEndReason.Stopped, reason);
    }

    [Test]
    public void A_Listener_Added_After_The_End_Is_Called_At_Once()
    {
        var handle = PlayUi();
        handle.Stop();

        AudioEndReason? reason = null;
        handle.Ended += r => reason = r;
        Assert.AreEqual(AudioEndReason.Stopped, reason);
    }

    [Test]
    public void A_Listener_That_Throws_Does_Not_Stop_The_Others()
    {
        bool called = false;
        var handle  = PlayUi();
        handle.Ended += _ => throw new System.InvalidOperationException("listener");
        handle.Ended += _ => called = true;

        LogAssert.Expect(LogType.Exception, "InvalidOperationException: listener");
        handle.Stop();
        Assert.IsTrue(called);
    }

    [Test]
    public void Unknown_Id_Returns_An_Ended_Handle()
    {
        LogAssert.Expect(LogType.Warning, "[Audio] 'missing' not found in UI.");
        var handle = _mgr.PlayControlled("missing", SoundCategory.UI);

        AudioEndReason? reason = null;
        handle.Ended += r => reason = r;
        Assert.IsTrue(handle.IsEnded);
        Assert.AreEqual(AudioEndReason.NotPlayed, reason);
        Assert.DoesNotThrow(() => { handle.Volume = 0.5f; handle.Pause(); handle.Resume(); handle.Stop(1f); });
    }

    [Test]
    public void MinInterval_Also_Limits_Controlled_Sounds()
    {
        _mgr.uiGroup.Get("click").minInterval = 10f;
        PlayUi();
        Assert.IsTrue(_mgr.PlayControlled("click", SoundCategory.UI).IsEnded);
    }

    [Test]
    public void A_Skipped_Sound_Does_Not_Use_Up_A_Variation()
    {
        var entry = _mgr.uiGroup.Get("click");
        entry.variations  = new[] { MakeClip("click_b") };
        entry.minInterval = 10f;

        var first = entry.PickClip();
        PlayUi();                                                             // the other clip
        Assert.IsTrue(_mgr.PlayControlled("click", SoundCategory.UI).IsEnded);   // inside minInterval
        Assert.AreSame(first, entry.PickClip());

        entry.minInterval = 0f;
        _mgr.PauseCategory(SoundCategory.UI);
        _mgr.Play("click", SoundCategory.UI);                                 // ignored while paused
        Assert.AreNotSame(first, entry.PickClip());
    }

    [UnityTest]
    public IEnumerator Sounds_Overlap_And_Free_Sources_Are_Reused()
    {
        var a = PlayUi();
        var b = PlayUi();
        Assert.AreEqual(2, VoiceCount());

        a.Stop();
        b.Stop();
        yield return null;
        yield return null;

        var c = PlayUi();
        Assert.AreEqual(2, VoiceCount(), "A free source must be reused.");
        a.Stop();
        a.Volume = 0f;
        Assert.IsTrue(c.IsPlaying, "An old handle must not affect the sound that reuses its source.");
    }

    [UnityTest]
    public IEnumerator A_Sound_Can_Be_Chained_From_Ended()
    {
        IAudioHandle next = null;
        var first = PlayUi("blip");
        first.Ended += _ => next = _mgr.PlayControlled("click", SoundCategory.UI);

        yield return WaitForEnd(first);
        yield return null;

        Assert.IsNotNull(next);
        Assert.IsTrue(next.IsPlaying);
    }

    [Test]
    public void Disabling_The_Manager_Stops_Controlled_Sounds_And_Starts_No_Chained_One()
    {
        IAudioHandle next = null;
        var handle = PlayUi();
        handle.Ended += _ => next = _mgr.PlayControlled("click", SoundCategory.UI);

        _mgr.enabled = false;

        Assert.IsTrue(handle.IsEnded);
        Assert.IsTrue(next.IsEnded);
    }

    // ---------- Pause ----------

    [UnityTest]
    public IEnumerator A_Paused_Sound_Does_Not_End_And_Resumes()
    {
        var handle = PlayUi("blip");
        handle.Pause();
        yield return new WaitForSecondsRealtime(0.4f);   // longer than the clip

        Assert.IsTrue(handle.IsPaused);
        Assert.IsFalse(handle.IsEnded);

        handle.Resume();
        Assert.IsTrue(handle.IsPlaying);
        yield return WaitForEnd(handle);
        Assert.IsTrue(handle.IsEnded);
    }

    [UnityTest]
    public IEnumerator Pausing_The_AudioListener_Does_Not_End_A_Sound()
    {
        var handle = PlayUi("blip");
        AudioListener.pause = true;
        yield return new WaitForSecondsRealtime(0.4f);
        Assert.IsFalse(handle.IsEnded);

        AudioListener.pause = false;
        yield return WaitForEnd(handle);
        Assert.IsTrue(handle.IsEnded);
    }

    [Test]
    public void Resuming_The_Category_Keeps_A_Sound_Paused_By_Its_Handle()
    {
        var own   = PlayUi();
        var other = PlayUi();
        own.Pause();

        _mgr.PauseCategory(SoundCategory.UI);
        Assert.IsTrue(other.IsPaused);

        _mgr.ResumeCategory(SoundCategory.UI);
        Assert.IsTrue(own.IsPaused);
        Assert.IsTrue(other.IsPlaying);
    }

    [Test]
    public void PauseCategory_Pauses_The_Loop_And_Leaves_Other_Categories_Alone()
    {
        _mgr.PlayLoop("theme", SoundCategory.Music);
        Assume.That(_musicSrc.isPlaying, "Audio output is needed for this test.");
        var ui = PlayUi();

        _mgr.PauseCategory(SoundCategory.Music);
        Assert.IsTrue(_mgr.IsCategoryPaused(SoundCategory.Music));
        Assert.IsFalse(_musicSrc.isPlaying);
        Assert.IsTrue(ui.IsPlaying);

        _mgr.ResumeCategory(SoundCategory.Music);
        Assert.IsTrue(_musicSrc.isPlaying);
    }

    [UnityTest]
    public IEnumerator PauseCategory_Pauses_The_Sfx_Pool()
    {
        yield return null;   // a new AudioSource reports isPlaying for its first frame
        _mgr.Play("hit", SoundCategory.SFX);
        var voice = Voice("SFXVoice_1");
        Assume.That(voice.isPlaying, "Audio output is needed for this test.");

        _mgr.PauseCategory(SoundCategory.SFX);
        Assert.IsFalse(voice.isPlaying);

        _mgr.ResumeCategory(SoundCategory.SFX);
        Assert.IsTrue(voice.isPlaying);
    }

    [UnityTest]
    public IEnumerator While_Paused_Play_Is_Ignored_And_Loops_And_Controlled_Sounds_Start_Paused()
    {
        yield return null;   // a new AudioSource reports isPlaying for its first frame
        _mgr.PauseCategory(SoundCategory.UI);
        _mgr.PauseCategory(SoundCategory.Music);

        _mgr.Play("click", SoundCategory.UI);
        _mgr.PlayLoop("theme", SoundCategory.Music);
        var handle = PlayUi();
        Assert.IsFalse(_uiSrc.isPlaying);
        Assert.IsFalse(_musicSrc.isPlaying);
        Assert.IsTrue(handle.IsPaused);

        _mgr.ResumeCategory(SoundCategory.UI);
        _mgr.ResumeCategory(SoundCategory.Music);
        Assert.IsFalse(_uiSrc.isPlaying, "The ignored one-shot must not play later.");
        Assert.IsTrue(_musicSrc.isPlaying);
        Assert.IsTrue(handle.IsPlaying);
    }

    [Test]
    public void A_Loop_Stopped_While_Paused_Does_Not_Come_Back()
    {
        _mgr.PlayLoop("theme", SoundCategory.Music);
        _mgr.PauseCategory(SoundCategory.Music);
        _mgr.StopLoop(SoundCategory.Music);
        _mgr.ResumeCategory(SoundCategory.Music);

        Assert.IsFalse(_musicSrc.isPlaying);
    }

    [UnityTest]
    public IEnumerator A_Fade_Waits_While_Its_Category_Is_Paused()
    {
        _mgr.PlayLoop("theme", SoundCategory.Music);
        Assume.That(_musicSrc.isPlaying, "Audio output is needed for this test.");
        _mgr.PlayLoop("boss", SoundCategory.Music, 0.2f);

        _mgr.PauseCategory(SoundCategory.Music);
        yield return new WaitForSecondsRealtime(0.4f);
        Assert.Less(_musicSrc.volume, 0.8f, "The fade must not finish while paused.");
        Assert.IsFalse(Voice("MusicFadeVoice").isPlaying);

        _mgr.ResumeCategory(SoundCategory.Music);
        Assert.IsTrue(Voice("MusicFadeVoice").isPlaying);
        yield return new WaitForSecondsRealtime(0.4f);
        Assert.AreEqual(0.8f, _musicSrc.volume, 1e-4);
        Assert.IsFalse(Voice("MusicFadeVoice").isPlaying);
    }
}
