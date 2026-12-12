using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Save;

public class SaveStoreTests
{
    private enum Difficulty { Easy, Hard }

    [Serializable] private class Profile { public string name; public int level; }

    private const string File1 = "store.json";

    private string          _dir;
    private SaveFileStorage _storage;

    [SetUp]
    public void SetUp()
    {
        _dir     = Path.Combine(Application.persistentDataPath, "test_" + Guid.NewGuid().ToString("N"));
        _storage = new SaveFileStorage(_dir);
        ResetStatics();
    }

    [TearDown]
    public void TearDown()
    {
        ResetStatics();
        foreach (var flusher in Resources.FindObjectsOfTypeAll<SaveStoreFlusher>())
            UnityEngine.Object.DestroyImmediate(flusher.gameObject);
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }

    private static void ResetStatics()
        => typeof(SaveStore).GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);

    private FileSaveStore NewStore() => new(_storage, File1);

    private string PathOf(string fileName) => Path.Combine(_dir, fileName);

    // ---------- FileSaveStore ----------

    [Test]
    public void Values_Round_Trip_Through_The_File()
    {
        var store = NewStore();
        store.Set("int", 10);
        store.Set("float", 0.5f);
        store.Set("bool", true);
        store.Set("string", "Zoë \"q\"");
        store.Set("enum", Difficulty.Hard);
        store.Set("class", new Profile { name = "Ana", level = 3 });
        store.Set("list", new List<int> { 1, 2, 3 });
        store.Flush();

        var loaded = NewStore();
        Assert.AreEqual(10, loaded.Get("int", 0));
        Assert.AreEqual(0.5f, loaded.Get("float", 0f));
        Assert.IsTrue(loaded.Get("bool", false));
        Assert.AreEqual("Zoë \"q\"", loaded.Get("string", ""));
        Assert.AreEqual(Difficulty.Hard, loaded.Get("enum", Difficulty.Easy));
        Assert.AreEqual(3, loaded.Get<Profile>("class").level);
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, loaded.Get<List<int>>("list"));
        Assert.IsFalse(loaded.IsDirty);
    }

    [Test]
    public void A_Missing_Key_Gives_The_Default()
    {
        var store = NewStore();
        Assert.AreEqual(7, store.Get("coins", 7));
        Assert.IsFalse(store.TryGet("coins", out int value));
        Assert.AreEqual(0, value);
    }

    [Test]
    public void HasKey_Keys_DeleteKey_And_Clear()
    {
        var store = NewStore();
        store.Set("a", 1);
        store.Set("b", 2);
        store.Set("c", 3);

        CollectionAssert.AreEquivalent(new[] { "a", "b", "c" }, store.Keys);
        Assert.IsTrue(store.DeleteKey("a"));
        Assert.IsFalse(store.DeleteKey("a"));
        Assert.IsFalse(store.HasKey("a"));
        Assert.IsTrue(store.HasKey("b"));

        store.Flush();
        store.Clear();
        Assert.IsTrue(store.IsDirty);
        Assert.IsEmpty(store.Keys);
        store.Flush();
        Assert.IsEmpty(NewStore().Keys);
    }

    [Test]
    public void Nothing_Is_Written_Before_Flush()
    {
        var store = NewStore();
        store.Set("coins", 1);
        Assert.IsFalse(File.Exists(PathOf(File1)));
        Assert.IsTrue(store.IsDirty);

        store.Flush();
        Assert.IsTrue(File.Exists(PathOf(File1)));
        Assert.IsFalse(store.IsDirty);
    }

    [Test]
    public void Setting_The_Same_Value_Or_Flushing_A_Clean_Store_Does_Nothing()
    {
        var store = NewStore();
        store.Set("coins", 1);
        store.Flush();

        store.Set("coins", 1);
        store.Flush();

        Assert.IsFalse(store.IsDirty);
        Assert.IsFalse(File.Exists(PathOf(File1 + ".bak")), "A second write would have left a backup.");
    }

    [Test]
    public void Set_Takes_A_Snapshot_And_Get_Returns_A_Copy()
    {
        var store   = NewStore();
        var profile = new Profile { level = 1 };
        store.Set("profile", profile);

        profile.level = 99;
        store.Get<Profile>("profile").level = 50;

        Assert.AreEqual(1, store.Get<Profile>("profile").level);
    }

    [Test]
    public void Reload_Drops_Unsaved_Changes()
    {
        var store = NewStore();
        store.Set("coins", 1);
        store.Flush();
        store.Set("coins", 2);
        store.Set("extra", 1);

        store.Reload();

        Assert.AreEqual(1, store.Get("coins", 0));
        Assert.IsFalse(store.HasKey("extra"));
        Assert.IsFalse(store.IsDirty);
    }

    [Test]
    public void A_Null_Or_Empty_Key_Throws()
    {
        var store = NewStore();
        Assert.Throws<ArgumentException>(() => store.Set("", 1));
        Assert.Throws<ArgumentException>(() => store.Get<int>(null));
        Assert.Throws<ArgumentException>(() => store.HasKey(""));
        Assert.Throws<ArgumentException>(() => store.DeleteKey(null));
        Assert.Throws<ArgumentException>(() => new FileSaveStore(_storage, " "));
    }

    [Test]
    public void A_Value_That_Cannot_Be_Read_Warns_And_Gives_The_Default()
    {
        _storage.Write(File1, "{\"entries\":[{\"key\":\"coins\",\"value\":\"{ not json\"}]}");

        LogAssert.Expect(LogType.Warning, new Regex("'coins' in 'store.json' could not be read as Int32"));
        Assert.AreEqual(7, NewStore().Get("coins", 7));
    }

    [Test]
    public void A_Failed_Flush_Throws_And_Stays_Dirty()
    {
        var store = NewStore();
        store.Set("coins", 1);
        Directory.Delete(_dir, true);

        Assert.Catch<IOException>(() => store.Flush());

        Assert.IsTrue(store.IsDirty);
    }

    [TestCase("{ not json")]
    [TestCase("")]
    public void A_Corrupt_File_Recovers_From_The_Backup(string broken)
    {
        var store = NewStore();
        store.Set("coins", 1);
        store.Flush();
        store.Set("coins", 2);
        store.Flush();
        File.WriteAllText(PathOf(File1), broken);

        LogAssert.Expect(LogType.Warning, new Regex("restored from .bak"));
        Assert.AreEqual(1, NewStore().Get("coins", 0));
    }

    [Test]
    public void An_Unreadable_File_Gives_An_Empty_Store_That_Event_Handlers_Can_Use()
    {
        File.WriteAllText(PathOf(File1), "{ not json");
        var store = NewStore();
        void OnCorrupt(string file) => store.Set("lost", true);

        SaveService.FileCorrupt += OnCorrupt;
        try     { Assert.IsFalse(store.HasKey("coins")); }
        finally { SaveService.FileCorrupt -= OnCorrupt; }

        Assert.IsTrue(store.Get("lost", false));
        Assert.IsTrue(store.IsDirty);
    }

    [Test]
    public void An_Encrypted_Store_Round_Trips()
    {
        _storage = new SaveFileStorage(_dir, new SaveFileOptions { Transforms = { new GzipSaveTransform(), new AesHmacSaveTransform(new byte[32]) } });
        var store = NewStore();
        store.Set("coins", 10);
        store.Flush();

        Assert.AreEqual("EDSV", Encoding.ASCII.GetString(File.ReadAllBytes(PathOf(File1)), 0, 4));
        Assert.AreEqual(10, NewStore().Get("coins", 0));
    }

    // ---------- SaveStore facade ----------

    [Test]
    public void Open_Returns_The_Same_Instance_Per_File()
    {
        SaveStore.Configure(_storage);
        Assert.AreSame(SaveStore.Open("a.json"), SaveStore.Open("a.json"));
        Assert.AreNotSame(SaveStore.Open("a.json"), SaveStore.Open("b.json"));
        Assert.AreSame(SaveStore.Default, SaveStore.Open(SaveStore.DefaultFileName));
        Assert.Throws<ArgumentException>(() => SaveStore.Open(null));
    }

    [Test]
    public void The_Shortcuts_Use_The_Default_Store()
    {
        SaveStore.Configure(_storage, defaultFileName: "main.json");

        SaveStore.Set("coins", 10);
        Assert.AreEqual(10, SaveStore.Get("coins", 0));
        Assert.IsTrue(SaveStore.HasKey("coins"));
        SaveStore.Flush();
        Assert.IsTrue(File.Exists(PathOf("main.json")));
        Assert.IsTrue(SaveStore.DeleteKey("coins"));
        Assert.IsFalse(SaveStore.HasKey("coins"));
    }

    [Test]
    public void FlushAll_Writes_Every_Dirty_Store_Even_When_One_Fails()
    {
        SaveStore.Configure(_storage);
        SaveStore.Open("missing-folder/a.json").Set("x", 1);
        SaveStore.Open("b.json").Set("x", 1);
        SaveStore.Open("clean.json");

        LogAssert.Expect(LogType.Exception, new Regex("DirectoryNotFoundException"));
        SaveStore.FlushAll();

        Assert.IsTrue(File.Exists(PathOf("b.json")));
        Assert.IsFalse(File.Exists(PathOf("clean.json")));
        SaveStore.Open("missing-folder/a.json").Clear();
        Directory.CreateDirectory(PathOf("missing-folder"));
    }

    [Test]
    public void Configure_Flushes_And_Drops_The_Open_Stores()
    {
        SaveStore.Configure(_storage);
        var old = SaveStore.Default;
        SaveStore.Set("coins", 10);

        SaveStore.Configure(_storage);

        Assert.IsFalse(old.IsDirty);
        Assert.AreNotSame(old, SaveStore.Default);
        Assert.AreEqual(10, SaveStore.Get("coins", 0));
    }

    [Test]
    public void Reset_Clears_Stores_And_Settings_Without_Flushing()
    {
        SaveStore.Configure(_storage);
        var old = SaveStore.Default;
        SaveStore.Set("coins", 10);
        SaveStore.AutoFlushInterval = 5f;

        ResetStatics();
        SaveStore.Configure(_storage);

        Assert.AreEqual(0f, SaveStore.AutoFlushInterval);
        Assert.AreNotSame(old, SaveStore.Default);
        Assert.IsFalse(File.Exists(PathOf(SaveStore.DefaultFileName)));
    }

    [Test]
    public void AutoFlushInterval_Is_Never_Negative()
    {
        SaveStore.AutoFlushInterval = -1f;
        Assert.AreEqual(0f, SaveStore.AutoFlushInterval);
    }

    // ---------- Flusher ----------

    private static SaveStoreFlusher Flusher()
    {
        var found = Resources.FindObjectsOfTypeAll<SaveStoreFlusher>();
        Assert.AreEqual(1, found.Length, "One flusher for every store.");
        return found[0];
    }

    [UnityTest]
    public IEnumerator The_Flusher_Writes_On_Pause_And_On_Quit()
    {
        SaveStore.Configure(_storage);
        SaveStore.Open("other.json");
        SaveStore.Set("coins", 1);
        yield return null;
        Assert.IsTrue(SaveStore.Default.IsDirty, "No automatic flush by default.");

        Flusher().SendMessage("OnApplicationPause", false);
        Assert.IsTrue(SaveStore.Default.IsDirty);
        Flusher().SendMessage("OnApplicationPause", true);
        Assert.IsFalse(SaveStore.Default.IsDirty);

        SaveStore.Set("coins", 2);
        Flusher().SendMessage("OnApplicationQuit");
        Assert.IsFalse(SaveStore.Default.IsDirty);
        Assert.AreEqual(2, new FileSaveStore(_storage, SaveStore.DefaultFileName).Get("coins", 0));
    }

    [UnityTest]
    public IEnumerator The_Flusher_Writes_Every_Interval()
    {
        SaveStore.Configure(_storage);
        SaveStore.AutoFlushInterval = 0.05f;
        SaveStore.Set("coins", 1);
        Assert.IsTrue(SaveStore.Default.IsDirty);

        yield return new WaitForSecondsRealtime(0.3f);

        Assert.IsFalse(SaveStore.Default.IsDirty);
    }
}
