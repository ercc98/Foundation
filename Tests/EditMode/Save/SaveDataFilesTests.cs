using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Save;
using ErccDev.Foundation.Core.Save.Editor;

/// <summary>What the Save Data window lists, reads and deletes.</summary>
public class SaveDataFilesTests
{
    private string _root;
    private readonly List<SaveSecuritySettings> _keys = new();

    [SetUp]
    public void SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "foundation_save_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var key in _keys) UnityEngine.Object.DestroyImmediate(key);
        _keys.Clear();
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }

    private string PathOf(string name) => Path.Combine(_root, name);

    private void Put(string name, string text = "{}")
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathOf(name)));
        File.WriteAllText(PathOf(name), text);
    }

    private SaveSecuritySettings Key(string passphrase)
    {
        var key = ScriptableObject.CreateInstance<SaveSecuritySettings>();
        using (var so = new SerializedObject(key))
        {
            so.FindProperty("passphrase").stringValue = passphrase;
            so.FindProperty("encrypt").boolValue      = true;
            so.FindProperty("compress").boolValue     = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        _keys.Add(key);
        return key;
    }

    private Dictionary<string, string> Snapshot()
        => Directory.GetFiles(_root, "*", SearchOption.AllDirectories).ToDictionary(p => p, p => Convert.ToBase64String(File.ReadAllBytes(p)));

    // ---------- Read ----------

    [Test]
    public void Plain_Files_Decode()
    {
        Put("a.json", "{\"score\":3}");
        var peek = SaveDataFiles.Read(PathOf("a.json"), null);

        Assert.IsFalse(peek.HasHeader);
        Assert.AreEqual("{\"score\":3}", peek.Text);
        Assert.IsNull(peek.Error);
    }

    [Test]
    public void Gzip_Files_Decode_Without_A_Key()
    {
        new SaveFileStorage(_root, new SaveFileOptions { SchemaVersion = 7, Transforms = { new GzipSaveTransform() } }).Write("a.json", "{\"score\":3}");
        var peek = SaveDataFiles.Read(PathOf("a.json"), null);

        Assert.IsTrue(peek.HasHeader);
        Assert.IsTrue(peek.Compressed);
        Assert.IsFalse(peek.Encrypted);
        Assert.AreEqual(7, peek.SchemaVersion);
        Assert.AreEqual("{\"score\":3}", peek.Text);
    }

    [Test]
    public void Encrypted_Files_Need_The_Right_Key()
    {
        var key = Key("a passphrase for tests");
        new SaveFileStorage(_root, key.ToOptions()).Write("a.json", "{\"score\":3}");

        Assert.AreEqual("{\"score\":3}", SaveDataFiles.Read(PathOf("a.json"), key).Text);

        var without = SaveDataFiles.Read(PathOf("a.json"), null);
        Assert.IsTrue(without.Encrypted);
        Assert.IsNull(without.Text);
        StringAssert.Contains("key", without.Error);

        var wrong = SaveDataFiles.Read(PathOf("a.json"), Key("another passphrase here"));
        Assert.IsNull(wrong.Text);
        Assert.AreEqual("wrong key or damaged file", wrong.Error);
    }

    private class CustomTransform : ISaveTransform
    {
        public byte   Flag                => 16;
        public byte[] Encode(byte[] data) => data;
        public byte[] Decode(byte[] data) => data;
    }

    [Test]
    public void An_Unknown_Transform_Shows_Only_The_Header()
    {
        new SaveFileStorage(_root, new SaveFileOptions { SchemaVersion = 2, Transforms = { new CustomTransform() } }).Write("a.json", "secret");
        var peek = SaveDataFiles.Read(PathOf("a.json"), null);

        Assert.AreEqual(2, peek.SchemaVersion);
        Assert.IsNull(peek.Text);
        StringAssert.Contains("flag 16", peek.Error);
    }

    [Test]
    public void Reading_A_Corrupt_File_Changes_Nothing()
    {
        var key = Key("a passphrase for tests");
        var storage = new SaveFileStorage(_root, key.ToOptions());
        storage.Write("a.json", "1");
        storage.Write("a.json", "2");
        var bytes = File.ReadAllBytes(PathOf("a.json"));
        bytes[^1] ^= 1;
        File.WriteAllBytes(PathOf("a.json"), bytes);
        File.WriteAllBytes(PathOf("short.json"), Encoding.ASCII.GetBytes("EDSV"));
        var before = Snapshot();

        int events = 0;
        void Count(string _) => events++;
        SaveService.FileRecovered += Count;
        SaveService.FileCorrupt   += Count;
        try
        {
            foreach (var file in SaveDataFiles.List(_root)) SaveDataFiles.Read(file.Path, key);
            Assert.IsNotNull(SaveDataFiles.Read(PathOf("a.json"), key).Error);
            Assert.IsNotNull(SaveDataFiles.Read(PathOf("short.json"), key).Error);
            Assert.IsNotNull(SaveDataFiles.Read(PathOf("missing.json"), key).Error);
        }
        finally
        {
            SaveService.FileRecovered -= Count;
            SaveService.FileCorrupt   -= Count;
        }

        Assert.AreEqual(0, events);
        CollectionAssert.AreEquivalent(before, Snapshot());
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void A_Store_File_Gives_Its_Keys_And_Another_File_Does_Not()
    {
        var store = new FileSaveStore(new SaveFileStorage(_root), "store.json");
        store.Set("coins", 10);
        store.Set("name", "Ana");
        store.Flush();

        var values = SaveDataFiles.StoreValues(File.ReadAllText(PathOf("store.json")));
        CollectionAssert.AreEquivalent(new[] { "coins", "name" }, values.Keys);
        Assert.AreEqual("{\"value\":10}", values["coins"]);

        Assert.IsNull(SaveDataFiles.StoreValues("{\"score\":3}"));
        Assert.IsNull(SaveDataFiles.StoreValues("{\"entries\":[ broken"));
    }

    // ---------- Text ----------

    [Test]
    public void Text_Is_Indented_And_Cut()
    {
        Assert.AreEqual("{\n    \"a\": [\n        1,\n        \"x,{ \\\"y\"\n    ],\n    \"b\": {}\n}", SaveDataFiles.Pretty("{\"a\":[1,\"x,{ \\\"y\"],\"b\":{}}", 1000, out bool cut));
        Assert.IsFalse(cut);

        Assert.AreEqual(100, SaveDataFiles.Pretty(new string('x', 500), 100, out cut).Length);
        Assert.IsTrue(cut);
    }

    // ---------- List ----------

    [Test]
    public void Siblings_Are_Grouped_Under_Their_File()
    {
        Put("a.json");
        Put("a.json.bak");
        Put("a.json.tmp");
        Put("a.json.corrupt");
        Put("lost.json.bak");   // interrupted write: the main file is missing

        var files = SaveDataFiles.List(_root);

        CollectionAssert.AreEqual(new[] { "a.json", "lost.json" }, files.Select(f => f.Name));
        CollectionAssert.AreEquivalent(new[] { ".bak", ".tmp", ".corrupt" }, files[0].Siblings.Select(Path.GetExtension));
        Assert.IsTrue(files[0].Exists);
        Assert.IsFalse(files[1].Exists);
        Assert.AreEqual(1, files[1].Siblings.Count);
    }

    [Test]
    public void Files_Are_Grouped_By_Root_And_Slot()
    {
        Put("a.json");
        Put("slots/one/slot.json");
        Put("slots/one/store.json");
        Put("slots/one/sub/deep.json");
        Put("profiles/two/slot.json");
        Put("other/b.json");

        var files = SaveDataFiles.List(_root).ToDictionary(f => f.Folder.Length == 0 ? f.Name : f.Folder + ":" + f.Name);

        CollectionAssert.AreEquivalent(new[] { "a.json", "slots/one:slot.json", "slots/one:store.json", "slots/one:sub/deep.json", "profiles/two:slot.json", "other:b.json" }, files.Keys);
        Assert.IsTrue(files["slots/one:store.json"].IsSlot);
        Assert.IsTrue(files["profiles/two:slot.json"].IsSlot);
        Assert.IsFalse(files["other:b.json"].IsSlot);
        Assert.IsFalse(files["a.json"].IsSlot);
    }

    [Test]
    public void Foreign_Files_Are_Not_Listed()
    {
        Put("Player.log", "x");
        Put("photo.png.bak", "x");
        Put("Unity/abc/Analytics/config.json");
        new SaveFileStorage(_root, new SaveFileOptions { SchemaVersion = 1 }).Write("progress.dat", "x");

        CollectionAssert.AreEqual(new[] { "progress.dat" }, SaveDataFiles.List(_root).Select(f => f.Name));
        Assert.IsEmpty(SaveDataFiles.List(PathOf("missing")));
    }

    // ---------- Delete ----------

    [Test]
    public void Delete_Removes_The_File_And_Its_Siblings()
    {
        Put("a.json");
        Put("a.json.bak");
        Put("a.json.corrupt");
        Put("b.json");

        SaveDataFiles.Delete(_root, SaveDataFiles.List(_root)[0]);

        CollectionAssert.AreEqual(new[] { PathOf("b.json") }, Directory.GetFiles(_root));
    }

    [Test]
    public void Delete_Slot_Removes_Its_Folder_Only()
    {
        Put("slots/one/slot.json");
        Put("slots/one/photo.png");
        Put("slots/two/slot.json");

        SaveDataFiles.DeleteSlot(_root, "slots/one");

        Assert.IsFalse(Directory.Exists(PathOf("slots/one")));
        Assert.IsTrue(File.Exists(PathOf("slots/two/slot.json")));
    }

    [Test]
    public void A_Path_Outside_The_Root_Is_Refused()
    {
        string inner = PathOf("inner");
        Put("a.json");
        Put("outside/slot.json");
        Directory.CreateDirectory(inner);
        var outside = SaveDataFiles.List(_root).First(f => f.Name == "a.json");

        Assert.Throws<ArgumentException>(() => SaveDataFiles.Delete(inner, outside));
        Assert.Throws<ArgumentException>(() => SaveDataFiles.DeleteSlot(inner, "../outside"));
        Assert.Throws<ArgumentException>(() => SaveDataFiles.DeleteSlot(inner, ""));
        Assert.Throws<ArgumentException>(() => SaveDataFiles.DeleteSlot(inner, "."));

        Assert.IsTrue(File.Exists(PathOf("a.json")));
        Assert.IsTrue(File.Exists(PathOf("outside/slot.json")));
        Assert.IsTrue(Directory.Exists(inner));
    }

    [Test]
    public void Delete_All_Keeps_Foreign_Files()
    {
        Put("a.json");
        Put("a.json.bak");
        Put("slots/one/slot.json");
        Put("Player.log", "x");
        Put("Unity/config.json");

        SaveDataFiles.DeleteAll(_root);

        Assert.IsEmpty(SaveDataFiles.List(_root));
        Assert.IsFalse(Directory.Exists(PathOf("slots/one")));
        Assert.IsTrue(File.Exists(PathOf("Player.log")));
        Assert.IsTrue(File.Exists(PathOf("Unity/config.json")));
    }

    // ---------- Assembly ----------

    [Test]
    public void The_Window_Opens_And_Draws()
    {
        var window = EditorWindow.GetWindow<SaveDataWindow>();
        try     { window.Repaint(); Assert.AreEqual("Save Data", window.titleContent.text); }
        finally { window.Close(); }
    }
}
