using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.TestTools;
using ErccDev.Foundation.Audio;

public class DefaultAudioManagerTests
{
    private const string MixerPath = "Assets/DefaultAudioManagerTests.mixer";

    private GameObject _go, _second;
    private SoundGroup _group;

    private class OtherManager : AudioManagerBase { }

    [SetUp]
    public void SetUp()
    {
        PlayerPrefs.DeleteAll();
        _group = ScriptableObject.CreateInstance<SoundGroup>();
        _group.entries = new[] { new SoundEntry { id = "click", clip = AudioClip.Create("click", 44100, 1, 44100, false) } };
        _go = new GameObject("Audio");
        _go.SetActive(false);   // Awake runs when the test turns it on
    }

    [TearDown]
    public void TearDown()
    {
        if (_go)     Object.DestroyImmediate(_go);
        if (_second) Object.DestroyImmediate(_second);
        Object.DestroyImmediate(_group);
        PlayerPrefs.DeleteAll();
#if UNITY_EDITOR
        UnityEditor.AssetDatabase.DeleteAsset(MixerPath);
#endif
    }

    private DefaultAudioManager Add() => _go.AddComponent<DefaultAudioManager>();

    [Test]
    public void Plays_With_Only_A_Group_Assigned()
    {
        var manager = Add();
        manager.uiGroup = _group;
        _go.SetActive(true);

        manager.Play("click", SoundCategory.UI);
        Assert.IsTrue(manager.uiSource.isPlaying);
    }

    [Test]
    public void Creates_One_2D_Child_Per_Category()
    {
        var manager = Add();
        _go.SetActive(true);

        var sources = new[] { manager.ambientSource, manager.musicSource, manager.sfxSource, manager.uiSource, manager.voiceSource };
        var names   = new[] { "Ambient", "Music", "SFX", "UI", "Voice" };
        for (int i = 0; i < sources.Length; i++)
        {
            Assert.AreEqual(names[i], sources[i].name);
            Assert.AreSame(_go.transform, sources[i].transform.parent);
            Assert.IsFalse(sources[i].playOnAwake);
            Assert.AreEqual(0f, sources[i].spatialBlend);
        }
        Assert.IsNotNull(_go.transform.Find("SFXVoice_0"), "The pool is built from the created source.");
    }

    [Test]
    public void Keeps_Assigned_Sources_As_They_Are()
    {
        var own = new GameObject("MyMusic").AddComponent<AudioSource>();
        own.transform.SetParent(_go.transform);
        own.playOnAwake  = true;
        own.spatialBlend = 0.7f;

        var manager = Add();
        manager.musicSource = own;
        _go.SetActive(true);

        Assert.AreSame(own, manager.musicSource);
        Assert.IsTrue(own.playOnAwake);
        Assert.AreEqual(0.7f, own.spatialBlend, 1e-4);
        Assert.IsNull(_go.transform.Find("Music"));
        Assert.IsNotNull(manager.uiSource);
    }

    [UnityTest]
    public IEnumerator A_Duplicate_Destroys_Itself_And_Creates_No_Sources()
    {
        var manager = Add();
        _go.SetActive(true);

        _second = new GameObject("Second");
        _second.AddComponent<DefaultAudioManager>();
        Assert.AreEqual(0, _second.transform.childCount);
        yield return null;

        Assert.IsTrue(_second == null);
        Assert.AreSame(manager, DefaultAudioManager.Instance);
    }

    [Test]
    public void Instance_Is_Null_Before_After_And_With_Another_Subclass()
    {
        Assert.IsNull(DefaultAudioManager.Instance);
        var manager = Add();
        _go.SetActive(true);
        Assert.AreSame(manager, DefaultAudioManager.Instance);

        Object.DestroyImmediate(_go);
        Assert.IsNull(DefaultAudioManager.Instance);

        _second = new GameObject("Other");
        _second.AddComponent<OtherManager>();
        Assert.IsNull(DefaultAudioManager.Instance);
    }

    [Test]
    public void Instance_Is_Null_After_A_Static_Reset()
    {
        Add();
        _go.SetActive(true);
        typeof(AudioManagerBase).GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        Assert.IsNull(DefaultAudioManager.Instance);
    }

    [Test]
    public void Created_Sources_Use_The_Mixer_Group_With_The_Categorys_Name()
    {
        var manager = Add();
        manager.audioMixer = MakeMixer("Music", "Music/Boss", "GUI");
        _go.SetActive(true);

        Assert.AreEqual("Music", manager.musicSource.outputAudioMixerGroup.name);
        Assert.IsNull(manager.uiSource.outputAudioMixerGroup, "GUI is not UI.");
        Assert.IsNull(manager.voiceSource.outputAudioMixerGroup);
    }

    // Mixers can only be created by the Editor's internal controller class.
    private static AudioMixer MakeMixer(params string[] paths)
    {
#if UNITY_EDITOR
        var type  = System.Type.GetType("UnityEditor.Audio.AudioMixerController, UnityEditor.CoreModule") ?? System.Type.GetType("UnityEditor.Audio.AudioMixerController, UnityEditor");
        var make  = type?.GetMethod("CreateMixerControllerAtPath", BindingFlags.Static | BindingFlags.Public);
        var group = type?.GetMethod("CreateNewGroup", new[] { typeof(string), typeof(bool) });
        var add   = type?.GetMethod("AddChildToParent");
        if (make == null || group == null || add == null) Assert.Ignore("This Unity version has no way to create a mixer from code.");

        var mixer = (AudioMixer)make.Invoke(null, new object[] { MixerPath });
        foreach (var path in paths)
        {
            int cut    = path.LastIndexOf('/');
            var parent = mixer.FindMatchingGroups(cut < 0 ? "Master" : path[..cut])[0];
            var child  = group.Invoke(mixer, new object[] { path[(cut + 1)..], false });
            add.Invoke(mixer, new[] { child, parent });
        }
        return mixer;
#else
        Assert.Ignore("Needs the Editor.");
        return null;
#endif
    }
}
