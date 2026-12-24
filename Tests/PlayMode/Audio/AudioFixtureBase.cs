using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Audio;

/// <summary>Shared rig for the Audio tests: a manager with one child source and one group per category, no mixer.</summary>
public abstract class AudioFixtureBase
{
    protected class RigAudioManager : AudioManagerBase { }

    protected GameObject      _root;
    protected RigAudioManager _mgr;
    protected AudioSource     _musicSrc, _sfxSrc, _uiSrc;
    protected SoundGroup      _musicGrp, _sfxGrp, _uiGrp;
    protected readonly List<Object> _owned = new();

    protected static AudioClip MakeClip(string name = "clip", int samples = 44100)
        => AudioClip.Create(name, samples, 1, 44100, false);

    protected SoundGroup MakeGroup(params SoundEntry[] entries)
    {
        var group = ScriptableObject.CreateInstance<SoundGroup>();
        group.entries = entries;
        _owned.Add(group);
        return group;
    }

    protected static SoundEntry Entry(string id, float volume = 1f, AudioClip clip = null)
        => new() { id = id, clip = clip ?? MakeClip(id), volume = volume };

    protected AudioSource ChildSource(string name)
    {
        var src = new GameObject(name).AddComponent<AudioSource>();
        src.transform.SetParent(_root.transform);
        return src;
    }

    [SetUp]
    public void BaseSetUp()
    {
        PlayerPrefs.DeleteAll();
        _root = new GameObject("AudioRig");
        _mgr  = AddManager();

        _musicSrc = ChildSource("MusicSrc");
        _sfxSrc   = ChildSource("SFXSrc");
        _uiSrc    = ChildSource("UISrc");
        _mgr.musicSource = _musicSrc;
        _mgr.sfxSource   = _sfxSrc;
        _mgr.uiSource    = _uiSrc;

        _musicGrp = MakeGroup(Entry("theme", 0.5f), Entry("boss", 0.8f));
        _sfxGrp   = MakeGroup(Entry("hit", 0.75f));
        _uiGrp    = MakeGroup(Entry("click", 0.6f));
        _mgr.musicGroup = _musicGrp;
        _mgr.sfxGroup   = _sfxGrp;
        _mgr.uiGroup    = _uiGrp;

        Configure();
        _mgr.SendMessage("Awake", SendMessageOptions.DontRequireReceiver);
    }

    /// <summary>Hook to use a manager with more to observe.</summary>
    protected virtual RigAudioManager AddManager() => _root.AddComponent<RigAudioManager>();

    /// <summary>Hook to change the rig before Awake runs.</summary>
    protected virtual void Configure() { }

    [TearDown]
    public void BaseTearDown()
    {
        if (_root) Object.DestroyImmediate(_root);
        foreach (var o in _owned) if (o) Object.DestroyImmediate(o);
        _owned.Clear();
        PlayerPrefs.DeleteAll();
    }

    protected AudioSource Voice(string name) => _root.transform.Find(name)?.GetComponent<AudioSource>();
}
