using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Audio;

public class AudioFadeTests : AudioFixtureBase
{
    private const float Fade = 0.2f;

    private AudioSource FadeVoice => Voice("MusicFadeVoice");

    [Test]
    public void Manager_Implements_IAudioFadeService()
        => Assert.IsInstanceOf<IAudioFadeService>(_mgr);

    [UnityTest]
    public IEnumerator PlayLoop_With_Fade_Starts_Silent_And_Reaches_The_Entry_Volume()
    {
        _mgr.PlayLoop("theme", SoundCategory.Music, Fade);
        Assert.AreEqual(0f, _musicSrc.volume, 1e-4, "A fade-in starts silent.");
        Assert.AreSame(_musicGrp.Get("theme").clip, _musicSrc.clip);

        yield return new WaitForSecondsRealtime(Fade + 0.1f);
        Assert.AreEqual(0.5f, _musicSrc.volume, 1e-4);
    }

    [UnityTest]
    public IEnumerator Crossfade_Moves_The_Old_Loop_To_The_Fade_Voice_And_Stops_It()
    {
        _mgr.PlayLoop("theme", SoundCategory.Music);
        Assume.That(_musicSrc.isPlaying, "Audio output is needed for this test.");
        var themeClip = _musicSrc.clip;

        _mgr.PlayLoop("boss", SoundCategory.Music, Fade);

        Assert.AreSame(_musicGrp.Get("boss").clip, _musicSrc.clip, "The main source plays the new loop.");
        Assert.IsTrue(FadeVoice != null && FadeVoice.isPlaying, "The old loop keeps playing on the fade voice.");
        Assert.AreSame(themeClip, FadeVoice.clip);

        yield return new WaitForSecondsRealtime(Fade + 0.1f);
        Assert.IsFalse(FadeVoice.isPlaying, "The old loop stops once faded out.");
        Assert.AreEqual(0.8f, _musicSrc.volume, 1e-4);
    }

    [UnityTest]
    public IEnumerator StopLoop_With_Fade_Frees_The_Category_At_Once()
    {
        _mgr.PlayLoop("theme", SoundCategory.Music);
        Assume.That(_musicSrc.isPlaying, "Audio output is needed for this test.");

        _mgr.StopLoop(SoundCategory.Music, Fade);
        Assert.IsFalse(_musicSrc.isPlaying, "The main source is free right away.");
        Assert.IsTrue(FadeVoice.isPlaying);

        yield return new WaitForSecondsRealtime(Fade + 0.1f);
        Assert.IsFalse(FadeVoice.isPlaying);
    }

    [Test]
    public void Fades_Do_Not_Revive_A_Stopped_Loop_While_A_OneShot_Plays()
    {
        _mgr.PlayLoop("theme", SoundCategory.Music);
        _mgr.StopLoop(SoundCategory.Music);
        _mgr.Play("boss", SoundCategory.Music);
        Assume.That(_musicSrc.isPlaying, "Audio output is needed for this test.");

        _mgr.StopLoop(SoundCategory.Music, 5f);
        Assert.IsNull(FadeVoice, "There is no loop to fade out.");

        _mgr.Play("boss", SoundCategory.Music);
        _mgr.PlayLoop("boss", SoundCategory.Music, 5f);
        Assert.IsNull(FadeVoice, "The stopped loop must not come back on the fade voice.");
    }

    [Test]
    public void A_Second_StopLoop_With_Fade_Does_Not_Cut_The_First()
    {
        _mgr.PlayLoop("theme", SoundCategory.Music);
        Assume.That(_musicSrc.isPlaying, "Audio output is needed for this test.");

        _mgr.StopLoop(SoundCategory.Music, 5f);
        _mgr.StopLoop(SoundCategory.Music, 5f);

        Assert.IsTrue(FadeVoice.isPlaying);
    }

    [UnityTest]
    public IEnumerator Muting_During_A_Fade_Out_Silences_The_Outgoing_Loop()
    {
        _mgr.PlayLoop("theme", SoundCategory.Music);
        Assume.That(_musicSrc.isPlaying, "Audio output is needed for this test.");
        _mgr.PlayLoop("boss", SoundCategory.Music, 5f);

        _mgr.Toggle(SoundCategory.Music, false);
        yield return null;
        yield return null;

        Assert.AreEqual(0f, FadeVoice.volume, 1e-4);
        Assert.AreEqual(0f, _musicSrc.volume, 1e-4);
    }

    [UnityTest]
    public IEnumerator SetVolume_During_A_Fade_Out_Scales_The_Outgoing_Loop()
    {
        _mgr.PlayLoop("theme", SoundCategory.Music);   // entry volume 0.5
        Assume.That(_musicSrc.isPlaying, "Audio output is needed for this test.");
        _mgr.StopLoop(SoundCategory.Music, 60f);

        _mgr.SetVolume(SoundCategory.Music, 0.2f);
        yield return null;
        yield return null;

        Assert.AreEqual(0.1f, FadeVoice.volume, 0.01f);
    }

    [UnityTest]
    public IEnumerator Unmuting_During_A_Fade_Out_Brings_The_Outgoing_Loop_Back()
    {
        _mgr.Toggle(SoundCategory.Music, false);
        _mgr.PlayLoop("theme", SoundCategory.Music);
        Assume.That(_musicSrc.isPlaying, "Audio output is needed for this test.");
        _mgr.StopLoop(SoundCategory.Music, 60f);

        _mgr.Toggle(SoundCategory.Music, true);
        yield return null;
        yield return null;

        Assert.AreEqual(0.5f, FadeVoice.volume, 0.02f);
    }

    [Test]
    public void Instant_StopLoop_Cuts_A_Running_Fade()
    {
        _mgr.PlayLoop("theme", SoundCategory.Music);
        Assume.That(_musicSrc.isPlaying, "Audio output is needed for this test.");
        _mgr.PlayLoop("boss", SoundCategory.Music, 5f);

        _mgr.StopLoop(SoundCategory.Music);

        Assert.IsFalse(_musicSrc.isPlaying);
        Assert.IsFalse(FadeVoice.isPlaying);
    }

    [Test]
    public void Zero_Fade_Behaves_Like_The_Instant_Call()
    {
        _mgr.PlayLoop("theme", SoundCategory.Music, 0f);
        Assert.AreEqual(0.5f, _musicSrc.volume, 1e-4);
        Assert.IsNull(FadeVoice);
    }

    [Test]
    public void Disabled_Manager_Falls_Back_To_The_Instant_Call()
    {
        _mgr.enabled = false;
        _mgr.PlayLoop("theme", SoundCategory.Music, Fade);
        Assert.AreEqual(0.5f, _musicSrc.volume, 1e-4);
    }

    [UnityTest]
    public IEnumerator Disabling_Mid_Fade_Completes_It()
    {
        _mgr.PlayLoop("theme", SoundCategory.Music, 5f);
        yield return null;

        _mgr.enabled = false;
        Assert.AreEqual(0.5f, _musicSrc.volume, 1e-4, "A fade-in jumps to its volume when the manager is disabled.");
    }

    [UnityTest]
    public IEnumerator Fade_Runs_On_Unscaled_Time()
    {
        float scale = Time.timeScale;
        Time.timeScale = 0f;
        try
        {
            _mgr.PlayLoop("theme", SoundCategory.Music, Fade);
            yield return new WaitForSecondsRealtime(Fade + 0.1f);
            Assert.AreEqual(0.5f, _musicSrc.volume, 1e-4, "Fades must finish while the game is paused.");
        }
        finally { Time.timeScale = scale; }
    }
}
