using System;
using System.IO;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Save;

public class SaveServiceTests
{
    [Serializable]
    private class TestData
    {
        public string name;
        public int score;
    }

    private class TestSO : ScriptableObject
    {
        public string id;
        public int level;
    }

    private class KeyedSO : TestSO, ISaveKeyProvider
    {
        public string key;
        public string SaveKey => key;
    }

    private string _testFile;
    private string _persistentPath => Application.persistentDataPath;

    [SetUp]
    public void SetUp()
    {
        // unique file per test
        _testFile = Path.Combine(_persistentPath, $"test_{Guid.NewGuid()}.json");
        if (!Directory.Exists(_persistentPath))
            Directory.CreateDirectory(_persistentPath);
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var file in Directory.GetFiles(_persistentPath, "test_*.json*"))
            File.Delete(file);
    }

    // ---------------------------
    // Plain object tests
    // ---------------------------

    [Test]
    public void SaveObject_Creates_File_And_Can_Load_Back()
    {
        var data = new TestData { name = "Player", score = 99 };
        SaveService.SaveObject(data, Path.GetFileName(_testFile));

        Assert.IsTrue(File.Exists(_testFile), "File should exist after saving.");

        bool result = SaveService.TryLoadObject(Path.GetFileName(_testFile), out TestData loaded);
        Assert.IsTrue(result);
        Assert.AreEqual(data.name, loaded.name);
        Assert.AreEqual(data.score, loaded.score);
    }

    [Test]
    public void TryLoadObject_Returns_False_When_File_Not_Exist()
    {
        bool result = SaveService.TryLoadObject("nonexistent.json", out TestData data);
        Assert.IsFalse(result);
        Assert.IsNull(data);
    }

    // ---------------------------
    // ScriptableObject tests
    // ---------------------------

    [Test]
    public void SaveSO_Creates_File_And_LoadSO_Overwrites_Data()
    {
        var so = ScriptableObject.CreateInstance<TestSO>();
        so.id = "ABC";
        so.level = 5;

        SaveService.SaveSO(so, Path.GetFileName(_testFile));
        Assert.IsTrue(File.Exists(_testFile));

        // Change values before loading
        so.id = "Changed";
        so.level = 0;

        SaveService.LoadSO(so, Path.GetFileName(_testFile));

        Assert.AreEqual("ABC", so.id);
        Assert.AreEqual(5, so.level);
    }

    [Test]
    public void LoadSO_Creates_New_File_When_Not_Exist()
    {
        var so = ScriptableObject.CreateInstance<TestSO>();
        so.id = "Initial";
        so.level = 1;

        string fileName = Path.GetFileName(_testFile);
        string path = Path.Combine(_persistentPath, fileName);

        Assert.IsFalse(File.Exists(path));
        SaveService.LoadSO(so, fileName);
        Assert.IsTrue(File.Exists(path));
    }

    [Test]
    public void SaveAllSO_And_LoadAllSO_Works_For_Multiple_Objects()
    {
        var so1 = ScriptableObject.CreateInstance<TestSO>();
        var so2 = ScriptableObject.CreateInstance<TestSO>();
        so1.id = "One"; so1.level = 1;
        so2.id = "Two"; so2.level = 2;

        var list = new List<ScriptableObject> { so1, so2 };
        SaveService.SaveAllSO(list, Path.GetFileName(_testFile));
        Assert.IsTrue(File.Exists(_testFile));

        // mutate before loading
        so1.id = "X"; so2.id = "Y";

        SaveService.LoadAllSO(list, Path.GetFileName(_testFile));

        Assert.AreEqual("One", so1.id);
        Assert.AreEqual("Two", so2.id);
    }

    // ---------------------------
    // Keyed / legacy SaveAllSO format
    // ---------------------------

    private static TestSO MakeSO(string name, string id, int level)
    {
        var so = ScriptableObject.CreateInstance<TestSO>();
        so.name = name; so.id = id; so.level = level;
        return so;
    }

    [Test]
    public void LoadAllSO_Matches_By_Key_When_The_List_Is_Reordered()
    {
        var a = MakeSO("a", "A", 1);
        var b = MakeSO("b", "B", 2);
        SaveService.SaveAllSO(new List<ScriptableObject> { a, b }, Path.GetFileName(_testFile));

        var a2 = MakeSO("a", "x", 0);
        var b2 = MakeSO("b", "y", 0);
        SaveService.LoadAllSO(new List<ScriptableObject> { b2, a2 }, Path.GetFileName(_testFile));   // swapped order

        Assert.AreEqual("A", a2.id); Assert.AreEqual(1, a2.level);
        Assert.AreEqual("B", b2.id); Assert.AreEqual(2, b2.level);
    }

    [Test]
    public void LoadAllSO_Keeps_Same_Named_Objects_Of_The_Same_Type_Apart()
    {
        var first  = MakeSO("dup", "first", 1);
        var second = MakeSO("dup", "second", 2);
        LogAssert.Expect(LogType.Warning, new Regex("share the save key"));
        SaveService.SaveAllSO(new List<ScriptableObject> { first, second }, Path.GetFileName(_testFile));

        var f2 = MakeSO("dup", "", 0);
        var s2 = MakeSO("dup", "", 0);
        LogAssert.Expect(LogType.Warning, new Regex("share the save key"));
        SaveService.LoadAllSO(new List<ScriptableObject> { f2, s2 }, Path.GetFileName(_testFile));

        Assert.AreEqual("first", f2.id);
        Assert.AreEqual("second", s2.id);
    }

    [Test]
    public void LoadAllSO_Matches_Same_Named_Objects_By_SaveKey_When_Reordered()
    {
        KeyedSO Make(string key, string id) { var s = ScriptableObject.CreateInstance<KeyedSO>(); s.name = "dup"; s.key = key; s.id = id; return s; }
        SaveService.SaveAllSO(new List<ScriptableObject> { Make("k1", "one"), Make("k2", "two") }, Path.GetFileName(_testFile));

        var k1 = Make("k1", ""); var k2 = Make("k2", "");
        SaveService.LoadAllSO(new List<ScriptableObject> { k2, k1 }, Path.GetFileName(_testFile));   // swapped

        Assert.AreEqual("one", k1.id);
        Assert.AreEqual("two", k2.id);
    }

    [Test]
    public void LoadAllSO_Skips_Objects_Missing_From_The_File_And_Ignores_Extra_Entries()
    {
        SaveService.SaveAllSO(new List<ScriptableObject> { MakeSO("a", "A", 1), MakeSO("gone", "G", 9) }, Path.GetFileName(_testFile));

        var a2   = MakeSO("a", "x", 0);
        var added = MakeSO("new", "keep", 7);
        SaveService.LoadAllSO(new List<ScriptableObject> { added, a2 }, Path.GetFileName(_testFile));

        Assert.AreEqual("A", a2.id);
        Assert.AreEqual("keep", added.id, "An object absent from the file keeps its current data.");
    }

    [Test]
    public void LoadAllSO_Warns_For_An_Object_Without_A_Saved_Entry()
    {
        SaveService.SaveAllSO(new List<ScriptableObject> { MakeSO("a", "A", 1) }, Path.GetFileName(_testFile));
        var renamed = MakeSO("renamed", "keep", 4);

        LogAssert.Expect(LogType.Warning, new Regex("No saved entry for 'renamed"));
        SaveService.LoadAllSO(new List<ScriptableObject> { renamed }, Path.GetFileName(_testFile));

        Assert.AreEqual("keep", renamed.id);
    }

    [Test]
    public void LoadAllSO_Reads_A_Legacy_Index_Based_File()
    {
        string legacy = "{\"jsonData\":[\"{\\\"id\\\":\\\"One\\\",\\\"level\\\":1}\",\"{\\\"id\\\":\\\"Two\\\",\\\"level\\\":2}\"]}";
        File.WriteAllText(_testFile, legacy);

        var s1 = MakeSO("whatever1", "x", 0);
        var s2 = MakeSO("whatever2", "y", 0);
        SaveService.LoadAllSO(new List<ScriptableObject> { s1, s2 }, Path.GetFileName(_testFile));

        Assert.AreEqual("One", s1.id); Assert.AreEqual(1, s1.level);
        Assert.AreEqual("Two", s2.id); Assert.AreEqual(2, s2.level);
    }

    [Test]
    public void SaveAllSO_Still_Writes_The_Legacy_Index_List_For_Older_Readers()
    {
        SaveService.SaveAllSO(new List<ScriptableObject> { MakeSO("a", "A", 1) }, Path.GetFileName(_testFile));
        string json = File.ReadAllText(_testFile);
        StringAssert.Contains("jsonData", json);
        StringAssert.Contains("entries", json);
    }

    // ---------------------------
    // Corrupt files
    // ---------------------------

    [Test]
    public void TryLoadObject_Returns_False_And_Warns_On_Corrupt_Json()
    {
        File.WriteAllText(_testFile, "{ not json");
        LogAssert.Expect(LogType.Warning, new Regex("Could not read"));

        bool ok = SaveService.TryLoadObject(Path.GetFileName(_testFile), out TestData data);

        Assert.IsFalse(ok);
        Assert.IsNull(data);
        Assert.IsTrue(File.Exists(_testFile + ".corrupt"), "A .corrupt copy of the unreadable file is kept.");
        Assert.IsFalse(File.Exists(_testFile + ".bak"), ".bak is reserved for the last good file.");
    }

    [Test]
    public void LoadSO_And_LoadAllSO_Leave_Data_Untouched_On_Corrupt_Json()
    {
        File.WriteAllText(_testFile, "{ not json");
        var so = MakeSO("a", "keep", 3);

        LogAssert.Expect(LogType.Warning, new Regex("Could not read"));
        Assert.DoesNotThrow(() => SaveService.LoadSO(so, Path.GetFileName(_testFile)));
        LogAssert.Expect(LogType.Warning, new Regex("Could not read"));
        Assert.DoesNotThrow(() => SaveService.LoadAllSO(new List<ScriptableObject> { so }, Path.GetFileName(_testFile)));

        Assert.AreEqual("keep", so.id);
        Assert.AreEqual(3, so.level);
    }

    // ---------------------------
    // Lazy default
    // ---------------------------

    [Test]
    public void Default_Is_Created_Lazily_And_Reset_Returns_To_Lazy()
    {
        var reset = typeof(SaveService).GetMethod("ResetStatics", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        var field = typeof(SaveService).GetField("_default", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);

        reset.Invoke(null, null);
        Assert.IsNull(field.GetValue(null), "No service is created until first use.");

        Assert.IsInstanceOf<JsonFileSaveService>(SaveService.Default);
        Assert.IsNotNull(field.GetValue(null));
    }

    [Test]
    public void SaveSO_Does_Nothing_When_Null()
    {
        Assert.DoesNotThrow(() =>
        {
            SaveService.SaveSO<TestSO>(null, Path.GetFileName(_testFile));
        });
    }

    [Test]
    public void LoadAllSO_Does_Nothing_When_File_Not_Exist()
    {
        var so1 = ScriptableObject.CreateInstance<TestSO>();
        var list = new List<ScriptableObject> { so1 };
        Assert.DoesNotThrow(() => SaveService.LoadAllSO(list, "missing.json"));
    }
}