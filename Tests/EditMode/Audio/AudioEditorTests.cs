using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Audio;
using ErccDev.Foundation.Audio.Editor;

public class AudioEditorTests
{
    private const string Folder = "Assets/AudioEditorTestsTemp";

    private class Holder : ScriptableObject { [SoundId] public string id; }

    private AudioClip  _clip;
    private GameObject _created;

    [SetUp]
    public void SetUp()
    {
        AssetDatabase.CreateFolder("Assets", "AudioEditorTestsTemp");
        _clip = AudioClip.Create("clip", 100, 1, 44100, false);
        AssetDatabase.CreateAsset(_clip, Folder + "/clip.asset");
    }

    [TearDown]
    public void TearDown()
    {
        if (_created) Object.DestroyImmediate(_created);
        AssetDatabase.DeleteAsset(Folder);
        SoundIdIndex.Invalidate();
    }

    private SoundGroup MakeGroup(string name, params SoundEntry[] entries)
    {
        var group = ScriptableObject.CreateInstance<SoundGroup>();
        group.entries = entries;
        AssetDatabase.CreateAsset(group, $"{Folder}/{name}.asset");
        return group;
    }

    private SoundEntry Entry(string id) => new() { id = id, clip = _clip };

    private static string[] Paths() => SoundIdIndex.Items.Where(i => i.Group.StartsWith("Tmp")).Select(i => i.Path).ToArray();

    // ---------- Index ----------

    [Test]
    public void Index_Lists_The_Ids_Of_Every_Group()
    {
        MakeGroup("TmpB", Entry("tmp_hit"), Entry(""));
        MakeGroup("TmpA", Entry("tmp_theme"), Entry("tmp_theme"), Entry("tmp_boss"));
        CollectionAssert.AreEqual(new[] { "TmpA/tmp_boss", "TmpA/tmp_theme", "TmpB/tmp_hit" }, Paths());
    }

    [Test]
    public void Index_Is_Read_Again_After_A_Group_Changes_Or_Is_Deleted()
    {
        var group = MakeGroup("TmpA", Entry("tmp_one"));
        CollectionAssert.AreEqual(new[] { "TmpA/tmp_one" }, Paths());

        group.entries = new[] { Entry("tmp_two") };
        EditorUtility.SetDirty(group);
        AssetDatabase.SaveAssetIfDirty(group);
        CollectionAssert.AreEqual(new[] { "TmpA/tmp_two" }, Paths());

        AssetDatabase.DeleteAsset(Folder + "/TmpA.asset");
        Assert.IsEmpty(Paths());
    }

    [Test]
    public void Describe_Shows_The_Group_And_Marks_A_Missing_Id()
    {
        MakeGroup("TmpA", Entry("tmp_one"), Entry("tmp_both"));
        MakeGroup("TmpB", Entry("tmp_both"));
        Assert.AreEqual("TmpA/tmp_one",        SoundIdIndex.Describe("tmp_one"));
        Assert.AreEqual("tmp_both (2 groups)", SoundIdIndex.Describe("tmp_both"));
        Assert.AreEqual("tmp_gone (missing)",  SoundIdIndex.Describe("tmp_gone"));
        Assert.AreEqual("(none)",              SoundIdIndex.Describe(""));
    }

    [Test]
    public void Index_Is_Read_Again_After_An_Undo()
    {
        var group = MakeGroup("TmpA", Entry("tmp_one"));
        var so    = new SerializedObject(group);
        so.FindProperty("entries").GetArrayElementAtIndex(0).FindPropertyRelative("id").stringValue = "tmp_two";
        so.ApplyModifiedProperties();
        SoundIdIndex.Invalidate();
        CollectionAssert.AreEqual(new[] { "TmpA/tmp_two" }, Paths());

        Undo.PerformUndo();
        CollectionAssert.AreEqual(new[] { "TmpA/tmp_one" }, Paths());
    }

    // ---------- Drawer ----------

    private class DrawWindow : EditorWindow
    {
        public SerializedProperty Property;
        public int Draws;
        private void OnGUI()
        {
            EditorGUILayout.PropertyField(Property);
            Property.serializedObject.ApplyModifiedProperties();
            Draws++;
        }
    }

    [UnityTest]
    public System.Collections.IEnumerator A_Missing_Id_Is_Kept_When_The_Field_Is_Drawn()
    {
        var holder = ScriptableObject.CreateInstance<Holder>();
        holder.id = "tmp_gone";
        var window = EditorWindow.CreateInstance<DrawWindow>();
        window.Property = new SerializedObject(holder).FindProperty("id");
        int dirty = EditorUtility.GetDirtyCount(holder);
        window.ShowUtility();
        try
        {
            for (int i = 0; i < 20 && window.Draws < 2; i++) { window.Repaint(); yield return null; }
            Assert.Greater(window.Draws, 0);
            Assert.AreEqual("tmp_gone", holder.id);
            Assert.AreEqual(dirty, EditorUtility.GetDirtyCount(holder));
        }
        finally
        {
            window.Close();
            Object.DestroyImmediate(holder);
        }
    }

    // ---------- Validation ----------

    [Test]
    public void Validation_Counts_A_Duplicate_An_Empty_Id_And_A_Missing_Clip()
    {
        int before = AudioMenu.ValidateSoundGroups();   // the host project may have its own
        MakeGroup("TmpA", Entry("tmp_a"), Entry("tmp_a"), Entry(""), new SoundEntry { id = "tmp_silent" });
        MakeGroup("TmpB", Entry("tmp_a"), new SoundEntry { id = "tmp_variation", variations = new[] { _clip } });

        LogAssert.Expect(LogType.Warning, new Regex("TmpA: Duplicate id 'tmp_a'"));
        LogAssert.Expect(LogType.Warning, new Regex("TmpA: Element 2 has no id"));
        LogAssert.Expect(LogType.Warning, new Regex("TmpA: 'tmp_silent' \\(element 3\\) has no clip"));
        Assert.AreEqual(before + 3, AudioMenu.ValidateSoundGroups());
    }

    // ---------- Preview ----------

    // If this fails, this Unity version changed its internal preview: the Play buttons are hidden until ClipPreview is updated.
    [Test]
    public void ClipPreview_Finds_Both_Methods_In_This_Unity_Version() => Assert.IsTrue(ClipPreview.Default.Available);

    [Test]
    public void ClipPreview_Does_Nothing_When_The_Methods_Are_Missing()
    {
        foreach (var preview in new[] { new ClipPreview(null), new ClipPreview(typeof(string)) })
        {
            Assert.IsFalse(preview.Available);
            Assert.DoesNotThrow(() => { preview.Play(_clip); preview.Stop(); });
        }
    }

    [Test]
    public void Preview_Takes_The_Clip_And_Its_Variations_In_Turn()
    {
        var other = AudioClip.Create("other", 100, 1, 44100, false);
        var entry = new SoundEntry { clip = _clip, variations = new[] { null, other } };
        Assert.AreSame(_clip, SoundGroupEditor.ClipAt(entry, 0));
        Assert.AreSame(other, SoundGroupEditor.ClipAt(entry, 1));
        Assert.AreSame(_clip, SoundGroupEditor.ClipAt(entry, 2));
        Assert.IsNull(SoundGroupEditor.ClipAt(new SoundEntry(), 0));
        Object.DestroyImmediate(other);
    }

    // ---------- Menu ----------

    [Test]
    public void The_Menu_Does_Not_Create_A_Second_Manager()
    {
        if (Object.FindAnyObjectByType<AudioManagerBase>(FindObjectsInactive.Include) != null) Assert.Ignore("The open scene already has an audio manager.");

        var manager = AudioMenu.CreateAudioManager();
        _created = manager.gameObject;
        Assert.IsInstanceOf<DefaultAudioManager>(manager);

        Selection.activeObject = null;
        Assert.AreSame(manager, AudioMenu.CreateAudioManager());
        Assert.AreSame(_created, Selection.activeGameObject);
    }
}
