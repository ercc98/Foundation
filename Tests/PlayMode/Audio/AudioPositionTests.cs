using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Audio;

public class AudioPositionTests : AudioFixtureBase
{
    private const string VoiceName = "SFXPositionedVoice";
    private static readonly Vector3 Point = new(10f, 2f, -5f);

    private enum Sfx { hit }

    private GameObject _target;

    protected override void Configure()
    {
        _sfxSrc.minDistance = 2f;
        _sfxSrc.maxDistance = 80f;
        _mgr.sfxGroup = MakeGroup(Entry("hit", 0.75f), Entry("blip", 0.75f, MakeClip("blip", 4410)));   // blip: 0.1 s

        _target = new GameObject("Target");
        _target.transform.position = Point;
        _owned.Add(_target);
    }

    private AudioSource PositionedVoice => Voice(VoiceName);

    private int VoiceCount()
    {
        int n = 0;
        foreach (Transform t in _root.transform) if (t.name == VoiceName) n++;
        return n;
    }

    private static void AssertPosition(Vector3 expected, AudioSource voice)
        => Assert.Less(Vector3.Distance(expected, voice.transform.position), 1e-3f, $"Voice at {voice.transform.position}");

    private void AssumeAudio() => Assume.That(PositionedVoice.isPlaying, "Audio output is needed for this test.");

    // ---------- PlayAt ----------

    [Test]
    public void PlayAt_Plays_In_3D_At_The_Position()
    {
        var handle = _mgr.PlayAt("hit", SoundCategory.SFX, Point);

        Assert.IsTrue(handle.IsPlaying);
        AssertPosition(Point, PositionedVoice);
        Assert.AreEqual(1f,    PositionedVoice.spatialBlend, 1e-4);
        Assert.AreEqual(0.75f, PositionedVoice.volume,       1e-4);
        Assert.AreEqual(0f,    _sfxSrc.spatialBlend,         1e-4, "The category's source must not change.");
    }

    [Test]
    public void Enum_Ids_Use_The_Name()
    {
        Assert.IsTrue(_mgr.PlayAt(Sfx.hit, SoundCategory.SFX, Point).IsPlaying);
        Assert.IsTrue(_mgr.PlayAttached(Sfx.hit, SoundCategory.SFX, _target.transform).IsPlaying);
    }

    [Test]
    public void A_Partial_Blend_On_The_Category_Source_Is_Kept()
    {
        _sfxSrc.spatialBlend = 0.4f;
        _mgr.PlayAt("hit", SoundCategory.SFX, Point);
        Assert.AreEqual(0.4f, PositionedVoice.spatialBlend, 1e-4);
    }

    [Test]
    public void A_Blend_Curve_On_The_Category_Source_Is_Kept()
    {
        _sfxSrc.SetCustomCurve(AudioSourceCurveType.SpatialBlend, AnimationCurve.Linear(0f, 0f, 1f, 1f));
        _mgr.PlayAt("hit", SoundCategory.SFX, Point);
        Assert.AreEqual(2, PositionedVoice.GetCustomCurve(AudioSourceCurveType.SpatialBlend).length);
    }

    [UnityTest]
    public IEnumerator The_Entry_Range_Wins_And_Does_Not_Stay_On_A_Reused_Source()
    {
        var entry = _mgr.sfxGroup.Get("hit");
        entry.minDistance = 5f;
        entry.maxDistance = 30f;
        var first = _mgr.PlayAt("hit", SoundCategory.SFX, Point);
        Assert.AreEqual(5f,  PositionedVoice.minDistance, 1e-4);
        Assert.AreEqual(30f, PositionedVoice.maxDistance, 1e-4);

        first.Stop();
        yield return null;
        yield return null;

        _mgr.PlayAt("blip", SoundCategory.SFX, Point);
        Assert.AreEqual(1, VoiceCount(), "A free source must be reused.");
        Assert.AreEqual(2f,  PositionedVoice.minDistance, 1e-4);
        Assert.AreEqual(80f, PositionedVoice.maxDistance, 1e-4);
    }

    [UnityTest]
    public IEnumerator Positioned_And_Controlled_Sounds_Do_Not_Share_Sources()
    {
        _mgr.PlayAt("hit", SoundCategory.SFX, Point).Stop();
        yield return null;
        yield return null;

        _mgr.PlayControlled("hit", SoundCategory.SFX);
        Assert.AreEqual(0f, Voice("SFXControlledVoice").spatialBlend, 1e-4);
    }

    [UnityTest]
    public IEnumerator A_Fixed_Sound_Stays_In_Place_When_The_Manager_Moves()
    {
        _mgr.PlayAt("hit", SoundCategory.SFX, Point, loop: true);
        AssumeAudio();
        _root.transform.position = new Vector3(100f, 0f, 0f);
        yield return null;
        yield return null;

        AssertPosition(Point, PositionedVoice);
    }

    [Test]
    public void The_Handle_And_The_Category_Control_A_Positioned_Sound()
    {
        _mgr.SetVolume(SoundCategory.SFX, 0.5f);
        var handle = _mgr.PlayAt("hit", SoundCategory.SFX, Point);
        handle.Volume = 0.5f;
        Assert.AreEqual(0.1875f, PositionedVoice.volume, 1e-4);

        _mgr.PauseCategory(SoundCategory.SFX);
        Assert.IsTrue(handle.IsPaused);
        _mgr.ResumeCategory(SoundCategory.SFX);
        Assert.IsTrue(handle.IsPlaying);

        handle.Stop();
        Assert.IsTrue(handle.IsEnded);
    }

    [Test]
    public void Unknown_Id_Returns_An_Ended_Handle()
    {
        LogAssert.Expect(LogType.Warning, "[Audio] 'missing' not found in SFX.");
        Assert.IsTrue(_mgr.PlayAt("missing", SoundCategory.SFX, Point).IsEnded);
    }

    // ---------- PlayAttached ----------

    [UnityTest]
    public IEnumerator PlayAttached_Follows_The_Target_Also_While_Paused()
    {
        var handle = _mgr.PlayAttached("hit", SoundCategory.SFX, _target.transform, loop: true);
        AssertPosition(Point, PositionedVoice);
        AssumeAudio();

        _target.transform.position = Vector3.up * 20f;
        yield return null;
        yield return null;
        AssertPosition(Vector3.up * 20f, PositionedVoice);

        handle.Pause();
        _target.transform.position = Vector3.right * 7f;
        yield return null;
        yield return null;
        AssertPosition(Vector3.right * 7f, PositionedVoice);
    }

    [UnityTest]
    public IEnumerator A_Loop_Stops_When_Its_Target_Is_Gone([Values] bool destroyed)
    {
        AudioEndReason? reason = null;
        var handle = _mgr.PlayAttached("hit", SoundCategory.SFX, _target.transform, loop: true);
        handle.Ended += r => reason = r;
        AssumeAudio();

        LoseTarget(destroyed);
        yield return null;
        yield return null;

        Assert.AreEqual(AudioEndReason.Stopped, reason);
        Assert.IsFalse(PositionedVoice.isPlaying);
    }

    [UnityTest]
    public IEnumerator A_One_Shot_Finishes_In_Place_When_Its_Target_Is_Gone([Values] bool destroyed)
    {
        AudioEndReason? reason = null;
        var handle = _mgr.PlayAttached("blip", SoundCategory.SFX, _target.transform);
        handle.Ended += r => reason = r;
        AssumeAudio();

        LoseTarget(destroyed);
        float limit = Time.realtimeSinceStartup + 3f;
        while (!handle.IsEnded && Time.realtimeSinceStartup < limit) yield return null;

        Assert.AreEqual(AudioEndReason.Completed, reason);
        AssertPosition(Point, PositionedVoice);
    }

    [UnityTest]
    public IEnumerator A_Target_That_Comes_Back_From_A_Pool_Does_Not_Drag_The_Old_Sound()
    {
        _mgr.PlayAttached("hit", SoundCategory.SFX, _target.transform);
        AssumeAudio();

        _target.SetActive(false);
        yield return null;
        yield return null;
        _target.transform.position = Vector3.up * 50f;
        _target.SetActive(true);
        yield return null;
        yield return null;

        AssertPosition(Point, PositionedVoice);
    }

    [Test]
    public void A_Missing_Or_Inactive_Target_Does_Not_Play()
    {
        const string warning = "[Audio] 'hit' not played in SFX: its target is missing or inactive.";
        LogAssert.Expect(LogType.Warning, warning);
        LogAssert.Expect(LogType.Warning, warning);

        AudioEndReason? reason = null;
        _mgr.PlayAttached("hit", SoundCategory.SFX, null).Ended += r => reason = r;
        Assert.AreEqual(AudioEndReason.NotPlayed, reason);

        _target.SetActive(false);
        Assert.IsTrue(_mgr.PlayAttached("hit", SoundCategory.SFX, _target.transform).IsEnded);
        Assert.AreEqual(0, VoiceCount());
    }

    private void LoseTarget(bool destroyed)
    {
        if (destroyed) Object.DestroyImmediate(_target);
        else           _target.SetActive(false);
    }
}
