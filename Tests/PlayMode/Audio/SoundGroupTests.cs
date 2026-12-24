using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Audio;

public class SoundGroupTests : AudioFixtureBase
{
    // Unity calls it after an edit in the inspector.
    private static void Validate(SoundGroup group)
        => typeof(SoundGroup).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(group, null);

    [Test]
    public void FindDuplicateIds_Lists_Each_Repeated_Id_Once_And_Ignores_Empty_Ones()
    {
        var group = MakeGroup(Entry("a"), Entry("b"), Entry("a"), Entry("a"), Entry(""), Entry(""), Entry(null, 1f, MakeClip()), null, Entry("c"), Entry("c"));
        CollectionAssert.AreEqual(new[] { "a", "c" }, group.FindDuplicateIds());
    }

    [Test]
    public void FindDuplicateIds_Is_Empty_Without_Entries()
    {
        var group = MakeGroup();
        group.entries = null;
        Assert.IsEmpty(group.FindDuplicateIds());
    }

    [Test]
    public void The_First_Entry_Of_A_Repeated_Id_Wins()
    {
        var first = Entry("a", 0.2f);
        var group = MakeGroup(first, Entry("a", 0.9f));
        Assert.AreSame(first, group.Get("a"));
    }

    [Test]
    public void An_Entry_Added_In_The_Inspector_Is_Found()
    {
        var group = MakeGroup(Entry("a"));
        Assert.IsNull(group.Get("b"));

        group.entries = new[] { Entry("a"), Entry("b") };
        Validate(group);
        Assert.IsNotNull(group.Get("b"));
    }

    [Test]
    public void A_Manager_That_Starts_Does_Not_Keep_The_Map_Of_The_Last_Run()
    {
        _uiGrp.entries = new[] { Entry("new") };   // its map was built by the first manager
        Object.DestroyImmediate(_root);

        _root = new GameObject("AudioRig");
        _root.SetActive(false);
        _root.AddComponent<RigAudioManager>().uiGroup = _uiGrp;
        _root.SetActive(true);

        Assert.IsNotNull(_uiGrp.Get("new"));
    }

    // The inspector replaces the entry objects, so the running loop holds an old one.
    [Test]
    public void StopLoop_By_Id_Works_After_The_Group_Is_Edited()
    {
        _mgr.PlayLoop("theme", SoundCategory.Music);
        Assume.That(_musicSrc.isPlaying, "Audio output is needed for this test.");

        _musicGrp.entries = new[] { Entry("theme"), Entry("boss") };
        Validate(_musicGrp);

        _mgr.StopLoop("boss", SoundCategory.Music);
        Assert.IsTrue(_musicSrc.isPlaying);
        _mgr.StopLoop("theme", SoundCategory.Music);
        Assert.IsFalse(_musicSrc.isPlaying);
    }
}
