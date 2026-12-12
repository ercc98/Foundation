using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Save;

public class SaveFileOpsTests
{
    [Serializable] private class Data { public int score; }

    /// <summary>A custom service written before ISaveFileOps existed.</summary>
    private class LegacyService : ISaveService
    {
        public void SaveSO<T>(T data, string fileName, bool pretty = true) where T : ScriptableObject { }
        public void LoadSO<T>(T data, string fileName) where T : ScriptableObject { }
        public void SaveAllSO(List<ScriptableObject> dataObjects, string fileName, bool pretty = true) { }
        public void LoadAllSO(List<ScriptableObject> dataObjects, string fileName) { }
        public void SaveObject<T>(T data, string fileName, bool pretty = true) { }
        public bool TryLoadObject<T>(string fileName, out T data) { data = default; return false; }
    }

    private string _dir;
    private string PathOf(string suffix = "") => Path.Combine(_dir, File1 + suffix);
    private const string File1 = "data.json";

    [SetUp]
    public void SetUp() => _dir = Path.Combine(Application.persistentDataPath, "test_" + Guid.NewGuid().ToString("N"));

    [TearDown]
    public void TearDown()
    {
        SaveService.SetDefault(new JsonFileSaveService());
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }

    [Test]
    public void Exists_Is_False_Before_And_True_After_A_Save()
    {
        SaveService.SetDefault(new JsonFileSaveService(_dir));
        Assert.IsFalse(SaveService.Exists(File1));

        SaveService.SaveObject(new Data { score = 1 }, File1);

        Assert.IsTrue(SaveService.Exists(File1));
    }

    [Test]
    public void Exists_Counts_A_Backup_That_A_Load_Would_Restore()
    {
        SaveService.SetDefault(new JsonFileSaveService(_dir));
        File.WriteAllText(PathOf(".bak"), "{\"score\":3}");

        Assert.IsTrue(SaveService.Exists(File1));
        Assert.IsTrue(SaveService.TryLoadObject(File1, out Data data));
        Assert.AreEqual(3, data.score);
    }

    [Test]
    public void Delete_Removes_The_File_And_Its_Siblings()
    {
        SaveService.SetDefault(new JsonFileSaveService(_dir));
        SaveService.SaveObject(new Data(), File1);
        foreach (var suffix in new[] { ".tmp", ".bak", ".corrupt" }) File.WriteAllText(PathOf(suffix), "x");

        Assert.IsTrue(SaveService.Delete(File1));

        Assert.IsEmpty(Directory.GetFiles(_dir));
        Assert.IsFalse(SaveService.Exists(File1));
    }

    [Test]
    public void Delete_On_A_Missing_File_Returns_False()
    {
        SaveService.SetDefault(new JsonFileSaveService(_dir));
        Assert.IsFalse(SaveService.Delete("missing.json"));
    }

    [Test]
    public void Delete_Rejects_A_Path_Outside_The_Folder()
    {
        string inner = Path.Combine(_dir, "slot");
        SaveService.SetDefault(new JsonFileSaveService(inner));
        File.WriteAllText(PathOf(), "x");
        File.WriteAllText(PathOf(".bak"), "x");
        string sibling = inner + "2";   // shares the folder's name as a prefix
        Directory.CreateDirectory(sibling);
        File.WriteAllText(Path.Combine(sibling, File1), "x");

        Assert.Throws<ArgumentException>(() => SaveService.Delete("../" + File1));
        Assert.Throws<ArgumentException>(() => SaveService.Delete("a/../../" + File1));
        Assert.Throws<ArgumentException>(() => SaveService.Delete("../slot2/" + File1));
        Assert.Throws<ArgumentException>(() => SaveService.Delete(PathOf()));

        Assert.IsTrue(File.Exists(PathOf()));
        Assert.IsTrue(File.Exists(PathOf(".bak")));
        Assert.IsTrue(File.Exists(Path.Combine(sibling, File1)));
    }

    [Test]
    public void Delete_Accepts_Subfolders_And_Absolute_Paths_Inside_The_Folder()
    {
        SaveService.SetDefault(new JsonFileSaveService(_dir));
        string sub = Path.Combine(_dir, "sub");
        Directory.CreateDirectory(sub);
        File.WriteAllText(Path.Combine(sub, File1), "x");
        File.WriteAllText(PathOf(), "x");
        File.WriteAllText(Path.Combine(_dir, "..odd.json"), "x");

        Assert.IsTrue(SaveService.Delete("sub/" + File1));
        Assert.IsTrue(SaveService.Delete(PathOf()));
        Assert.IsTrue(SaveService.Delete("..odd.json"));
    }

    [Test]
    public void Facade_Returns_False_And_Warns_When_The_Service_Has_No_File_Ops()
    {
        SaveService.SetDefault(new LegacyService());

        LogAssert.Expect(LogType.Warning, new Regex("LegacyService does not implement ISaveFileOps"));
        Assert.IsFalse(SaveService.Exists(File1));
        LogAssert.Expect(LogType.Warning, new Regex("LegacyService does not implement ISaveFileOps"));
        Assert.IsFalse(SaveService.Delete(File1));
    }
}
