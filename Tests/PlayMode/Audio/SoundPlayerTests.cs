using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Audio;

public class SoundPlayerTests : AudioFixtureBase
{
    private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic;

    private GameObject _go;

    [SetUp]
    public void SetUp() => typeof(SoundPlayer).GetMethod("ResetStatics", Any).Invoke(null, null);

    [TearDown]
    public void TearDown() { if (_go) Object.DestroyImmediate(_go); }

    private SoundPlayer Make(bool playOnEnable = false)
    {
        _go = new GameObject("Player");
        _go.SetActive(false);
        var player = _go.AddComponent<SoundPlayer>();
        Set(player, "id", "click");
        Set(player, "playOnEnable", playOnEnable);
        _go.SetActive(true);
        return player;
    }

    private static void Set(SoundPlayer player, string field, object value) => typeof(SoundPlayer).GetField(field, Any).SetValue(player, value);

    [Test]
    public void Plays_Through_The_Games_Own_Manager_Class()
    {
        Make().Play();
        Assert.AreEqual(0.6f, _uiSrc.volume, 1e-4);
        Assert.IsTrue(_uiSrc.isPlaying);
    }

    [Test]
    public void Without_A_Manager_It_Warns_Once()
    {
        Object.DestroyImmediate(_root);
        var player = Make();

        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("'click' not played: there is no audio manager"));
        player.Play();
        player.Play();
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void The_Warning_Comes_Back_After_A_Static_Reset()
    {
        var reset = typeof(SoundPlayer).GetMethod("ResetStatics", Any);
        Assert.IsNotNull(reset.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>());

        typeof(SoundPlayer).GetField("_warned", Any).SetValue(null, true);
        reset.Invoke(null, null);
        Assert.IsFalse((bool)typeof(SoundPlayer).GetField("_warned", Any).GetValue(null));
    }

    // In a scene, the player's first OnEnable may run before the manager's Awake.
    [UnityTest]
    public IEnumerator PlayOnEnable_Works_When_The_Manager_Wakes_Up_Later()
    {
        yield return null;   // a new AudioSource reports isPlaying for its first frame
        var slot = typeof(AudioManagerBase).GetField("_instance", Any);
        slot.SetValue(null, null);
        Make(playOnEnable: true);
        slot.SetValue(null, _mgr);
        Assert.IsFalse(_uiSrc.isPlaying);

        yield return null;
        Assert.IsTrue(_uiSrc.isPlaying);

        _uiSrc.Stop();
        _go.SetActive(false);
        _go.SetActive(true);
        Assert.IsTrue(_uiSrc.isPlaying, "Later enables play at once.");
    }

    [UnityTest]
    public IEnumerator Without_PlayOnEnable_It_Stays_Silent()
    {
        yield return null;
        Make();
        yield return null;
        Assert.IsFalse(_uiSrc.isPlaying);
    }
}
