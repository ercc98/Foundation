using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Audio;

public class AudioPlaybackTests : AudioFixtureBase
{
    // UI group with a jittered one-shot and a loop (a new group: SoundGroup caches its entries on first use).
    private void UiGroupWithLoop(float pitchJitter)
    {
        var click = Entry("click", 0.6f);
        click.pitchJitter = pitchJitter;
        _mgr.uiGroup = MakeGroup(click, Entry("ambience", 0.3f));
    }

    [Test]
    public void OneShot_On_A_Looping_Source_Keeps_The_Loop_Volume_And_Pitch()
    {
        UiGroupWithLoop(0.5f);

        _mgr.PlayLoop("ambience", SoundCategory.UI);
        Assume.That(_uiSrc.isPlaying, "Audio output is needed for this test.");

        for (int i = 0; i < 10; i++) _mgr.Play("click", SoundCategory.UI);

        Assert.AreEqual(0.3f, _uiSrc.volume, 1e-4, "The loop's volume must not change.");
        Assert.AreEqual(1f,   _uiSrc.pitch,  1e-4, "The loop's pitch must not change.");
        Assert.IsTrue(_uiSrc.loop);
    }

    [Test]
    public void PlayLoop_Resets_The_Pitch_Left_By_A_OneShot()
    {
        UiGroupWithLoop(1f);

        for (int i = 0; i < 10 && Mathf.Approximately(_uiSrc.pitch, 1f); i++) _mgr.Play("click", SoundCategory.UI);
        Assume.That(_uiSrc.pitch, Is.Not.EqualTo(1f).Within(1e-4f));

        _mgr.PlayLoop("ambience", SoundCategory.UI);
        Assert.AreEqual(1f, _uiSrc.pitch, 1e-4);
    }

    [Test]
    public void OneShot_After_StopLoop_Is_Not_Treated_As_Playing_Over_A_Loop()
    {
        _mgr.uiGroup = MakeGroup(Entry("ambience", 0.3f), Entry("soft", 0.2f), Entry("loud", 0.9f));
        _mgr.PlayLoop("ambience", SoundCategory.UI);
        _mgr.StopLoop(SoundCategory.UI);

        _mgr.Play("soft", SoundCategory.UI);
        Assume.That(_uiSrc.isPlaying, "Audio output is needed for this test.");
        _mgr.Play("loud", SoundCategory.UI);

        Assert.AreEqual(0.9f, _uiSrc.volume, 1e-4, "No loop is running: the one-shot sets its own volume.");
    }

    [Test]
    public void Variations_Never_Repeat_The_Same_Clip_Twice_In_A_Row()
    {
        var entry = _sfxGrp.entries[0];
        entry.variations = new[] { MakeClip("hit_b") };

        var last = entry.PickClip();
        for (int i = 0; i < 20; i++)
        {
            var next = entry.PickClip();
            Assert.AreNotSame(last, next, $"Pick {i} repeated the previous clip.");
            last = next;
        }
    }

    [Test]
    public void Variations_With_Empty_Or_Duplicated_Slots_Do_Not_Repeat_A_Clip()
    {
        var entry = _sfxGrp.entries[0];
        entry.variations = new[] { null, MakeClip("hit_b"), entry.clip };

        var last = entry.PickClip();
        for (int i = 0; i < 100; i++)
        {
            var next = entry.PickClip();
            Assert.IsTrue(next != null);
            Assert.AreNotSame(last, next, $"Pick {i} repeated the previous clip.");
            last = next;
        }
    }

    [Test]
    public void A_Play_Skipped_By_MinInterval_Does_Not_Use_Up_A_Variation()
    {
        var entry = _sfxGrp.entries[0];
        entry.variations  = new[] { MakeClip("hit_b") };
        entry.minInterval = 10f;

        var first = entry.PickClip();
        _mgr.Play("hit", SoundCategory.SFX);   // the other clip
        _mgr.Play("hit", SoundCategory.SFX);   // skipped

        Assert.AreSame(first, entry.PickClip(), "The skipped play must not count as the last clip heard.");
    }

    [Test]
    public void Variations_Fall_Back_To_A_Real_Clip_When_A_Slot_Is_Empty()
    {
        var entry = _sfxGrp.entries[0];
        entry.variations = new AudioClip[] { null, null };

        for (int i = 0; i < 10; i++) Assert.AreSame(entry.clip, entry.PickClip());
    }

    [Test]
    public void Entry_Without_Variations_Always_Uses_Its_Clip()
    {
        var entry = _sfxGrp.entries[0];
        for (int i = 0; i < 5; i++) Assert.AreSame(entry.clip, entry.PickClip());
    }

    [Test]
    public void MinInterval_Skips_A_Repeat_Inside_The_Window()
    {
        _sfxGrp.entries[0].minInterval = 10f;

        _mgr.Play("hit", SoundCategory.SFX);   // first voice used: SFXVoice_1
        _mgr.Play("hit", SoundCategory.SFX);   // skipped: SFXVoice_2 stays untouched

        Assert.AreEqual(0.75f, Voice("SFXVoice_1").volume, 1e-4);
        Assert.AreEqual(1f,    Voice("SFXVoice_2").volume, 1e-4, "The repeat inside minInterval must not play.");
    }

    [Test]
    public void MinInterval_Zero_Lets_Every_Play_Through()
    {
        _mgr.Play("hit", SoundCategory.SFX);
        _mgr.Play("hit", SoundCategory.SFX);

        Assert.AreEqual(0.75f, Voice("SFXVoice_2").volume, 1e-4);
    }

    [Test]
    public void StopLoop_By_String_Id_Stops_Only_The_Matching_Loop()
    {
        _mgr.PlayLoop("theme", SoundCategory.Music);
        Assume.That(_musicSrc.isPlaying, "Audio output is needed for this test.");

        _mgr.StopLoop("boss", SoundCategory.Music);
        Assert.IsTrue(_musicSrc.isPlaying, "A different id must not stop the loop.");

        _mgr.StopLoop("theme", SoundCategory.Music);
        Assert.IsFalse(_musicSrc.isPlaying);
    }

    [Test]
    public void StopLoop_By_Id_Matches_A_Loop_Started_From_A_Variation()
    {
        var theme = _musicGrp.Get("theme");
        theme.variations = new[] { MakeClip("theme_b") };

        _mgr.PlayLoop("theme", SoundCategory.Music);
        _mgr.StopLoop("theme", SoundCategory.Music);

        Assert.IsFalse(_musicSrc.isPlaying);
    }
}

/// <summary>Sources placed on the manager's own GameObject: the pool must not clone the manager.</summary>
public class AudioSourcesOnManagerTests : AudioFixtureBase
{
    protected override void Configure()
    {
        Object.DestroyImmediate(_sfxSrc.gameObject);
        _sfxSrc = _root.AddComponent<AudioSource>();
        _mgr.sfxSource = _sfxSrc;
        _root.AddComponent<AudioSource>();   // a second source on the same GameObject
    }

    [UnityTest]
    public IEnumerator Pool_Voices_Survive_When_The_Source_Shares_The_Managers_GameObject()
    {
        yield return null;   // a cloned manager would have destroyed its GameObject by now

        var voice = Voice("SFXVoice_1");
        Assert.IsTrue(voice != null, "Pool voices must exist and stay alive.");
        Assert.IsNull(voice.GetComponent<AudioManagerBase>(), "A voice must not carry a copy of the manager.");
        Assert.AreEqual(1, voice.GetComponents<AudioSource>().Length);

        _mgr.Play("hit", SoundCategory.SFX);
        Assert.AreEqual(0.75f, voice.volume, 1e-4);
    }
}

/// <summary>Sources that share a child GameObject: voices keep its position, filters and curves.</summary>
public class AudioSharedSourceTests : AudioFixtureBase
{
    protected override void Configure()
    {
        var go = _sfxSrc.gameObject;
        go.AddComponent<AudioSource>();
        go.transform.localPosition = new Vector3(5f, 1f, 0f);

        go.AddComponent<AudioLowPassFilter>().cutoffFrequency = 800f;
        var echo = go.AddComponent<AudioEchoFilter>();
        echo.delay   = 250f;
        echo.enabled = false;

        _sfxSrc.spatialBlend = 1f;
        _sfxSrc.maxDistance  = 40f;
        _sfxSrc.rolloffMode  = AudioRolloffMode.Custom;
        _sfxSrc.SetCustomCurve(AudioSourceCurveType.CustomRolloff, AnimationCurve.Linear(0f, 1f, 1f, 0.25f));
    }

    private AudioSource PoolVoice()
    {
        foreach (var v in _root.GetComponentsInChildren<AudioSource>()) if (v.name == "SFXVoice_1") return v;
        return null;
    }

    [Test]
    public void Voice_Stays_Where_The_Source_Is_And_Follows_It()
    {
        var voice = PoolVoice();
        Assert.Less(Vector3.Distance(_sfxSrc.transform.position, voice.transform.position), 1e-3f);

        _sfxSrc.transform.position = new Vector3(-3f, 0f, 2f);
        Assert.Less(Vector3.Distance(_sfxSrc.transform.position, voice.transform.position), 1e-3f);
    }

    [Test]
    public void Voice_Keeps_The_Filters_And_Whether_They_Are_On()
    {
        var voice = PoolVoice();
        Assert.IsTrue(voice.TryGetComponent<AudioLowPassFilter>(out var lowPass));
        Assert.AreEqual(800f, lowPass.cutoffFrequency, 1f);

        Assert.IsTrue(voice.TryGetComponent<AudioEchoFilter>(out var echo));
        Assert.AreEqual(250f, echo.delay, 1f);
        Assert.IsFalse(echo.enabled);
    }

    [Test]
    public void Voice_Keeps_The_Custom_Rolloff()
    {
        var voice = PoolVoice();
        Assert.AreEqual(AudioRolloffMode.Custom, voice.rolloffMode);
        Assert.AreEqual(0.25f, voice.GetCustomCurve(AudioSourceCurveType.CustomRolloff).Evaluate(1f), 0.01f);
        Assert.AreEqual(1f, voice.spatialBlend, 1e-4);
    }
}
