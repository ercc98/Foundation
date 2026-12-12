using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Save;

/// <summary>The previous good file is kept as .bak and comes back when the main one cannot be read.</summary>
public class SaveRecoveryTests
{
    [Serializable] private class Data { public int score; }

    private class DataSO : ScriptableObject { public int level; }

    private const string Garbage = "{ not json";

    private readonly List<string> _recovered = new();
    private readonly List<string> _corrupt   = new();
    private JsonFileSaveService   _service;

    private string _dir;
    private string PathOf(string suffix = "") => Path.Combine(_dir, File1 + suffix);
    private const string File1 = "data.json";

    [SetUp]
    public void SetUp()
    {
        _dir = Path.Combine(Application.persistentDataPath, "test_" + Guid.NewGuid().ToString("N"));
        _service = new JsonFileSaveService(_dir);
        _recovered.Clear();
        _corrupt.Clear();
        SaveService.FileRecovered += _recovered.Add;
        SaveService.FileCorrupt   += _corrupt.Add;
    }

    [TearDown]
    public void TearDown()
    {
        SaveService.FileRecovered -= _recovered.Add;
        SaveService.FileCorrupt   -= _corrupt.Add;
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }

    private static DataSO MakeSO(int level)
    {
        var so = ScriptableObject.CreateInstance<DataSO>();
        so.name = "so"; so.level = level;
        return so;
    }

    private static void ExpectRecovery()
    {
        LogAssert.Expect(LogType.Warning, new Regex("Could not read"));
        LogAssert.Expect(LogType.Warning, new Regex("restored from .bak"));
    }

    /// <summary>Saves twice, so the first version is the .bak, then breaks the main file.</summary>
    private void SaveTwiceAndBreak(Action<int> save)
    {
        save(1);
        save(2);
        File.WriteAllText(PathOf(), Garbage);
    }

    private void AssertRecovered()
    {
        CollectionAssert.AreEqual(new[] { File1 }, _recovered);
        Assert.IsEmpty(_corrupt);
        Assert.AreEqual(Garbage, File.ReadAllText(PathOf(".corrupt")));
        Assert.AreEqual(File.ReadAllText(PathOf(".bak")), File.ReadAllText(PathOf()), "The main file is restored.");
    }

    [Test]
    public void The_Second_Save_Keeps_The_First_One_As_Bak()
    {
        _service.SaveObject(new Data { score = 1 }, File1);
        string first = File.ReadAllText(PathOf());
        Assert.IsFalse(File.Exists(PathOf(".bak")));

        _service.SaveObject(new Data { score = 2 }, File1);

        Assert.AreEqual(first, File.ReadAllText(PathOf(".bak")));
        Assert.IsFalse(File.Exists(PathOf(".tmp")));
    }

    [Test]
    public void TryLoadObject_Restores_The_Backup()
    {
        SaveTwiceAndBreak(i => _service.SaveObject(new Data { score = i }, File1));

        ExpectRecovery();
        Assert.IsTrue(_service.TryLoadObject(File1, out Data data));

        Assert.AreEqual(1, data.score);
        AssertRecovered();
    }

    [Test]
    public void LoadSO_Restores_The_Backup()
    {
        SaveTwiceAndBreak(i => _service.SaveSO(MakeSO(i), File1));
        var so = MakeSO(99);

        ExpectRecovery();
        _service.LoadSO(so, File1);

        Assert.AreEqual(1, so.level);
        AssertRecovered();
    }

    [Test]
    public void LoadAllSO_Restores_The_Backup()
    {
        SaveTwiceAndBreak(i => _service.SaveAllSO(new List<ScriptableObject> { MakeSO(i) }, File1));
        var so = MakeSO(99);

        ExpectRecovery();
        _service.LoadAllSO(new List<ScriptableObject> { so }, File1);

        Assert.AreEqual(1, so.level);
        AssertRecovered();
    }

    [Test]
    public void LoadSO_Restores_The_Backup_When_The_File_Is_Empty()
    {
        _service.SaveSO(MakeSO(1), File1);
        _service.SaveSO(MakeSO(2), File1);
        File.WriteAllText(PathOf(), string.Empty);
        var so = MakeSO(99);

        ExpectRecovery();
        _service.LoadSO(so, File1);

        Assert.AreEqual(1, so.level);
    }

    [Test]
    public void When_Both_Files_Are_Unreadable_The_Data_In_Memory_Stays()
    {
        File.WriteAllText(PathOf(), Garbage);
        File.WriteAllText(PathOf(".bak"), Garbage);
        var so = MakeSO(7);

        _service.LoadSO(so, File1);
        _service.LoadAllSO(new List<ScriptableObject> { so }, File1);
        Assert.IsFalse(_service.TryLoadObject(File1, out Data data));

        Assert.AreEqual(7, so.level);
        Assert.IsNull(data);
        CollectionAssert.AreEqual(new[] { File1, File1, File1 }, _corrupt);
        Assert.IsEmpty(_recovered);
        Assert.AreEqual(Garbage, File.ReadAllText(PathOf()), "LoadSO must not write defaults over an unreadable file.");
    }

    [Test]
    public void A_Locked_File_Is_Never_Overwritten_By_The_Backup()
    {
        if (Application.platform != RuntimePlatform.WindowsEditor && Application.platform != RuntimePlatform.WindowsPlayer)
            Assert.Ignore("File locks are mandatory only on Windows.");

        _service.SaveObject(new Data { score = 1 }, File1);
        _service.SaveObject(new Data { score = 2 }, File1);

        using (new FileStream(PathOf(), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            LogAssert.Expect(LogType.Warning, new Regex("left as it is"));
            Assert.IsTrue(_service.TryLoadObject(File1, out Data backup));
            Assert.AreEqual(1, backup.score);
        }

        Assert.IsTrue(_service.TryLoadObject(File1, out Data data));
        Assert.AreEqual(2, data.score);
    }

    [Test]
    public void A_Missing_File_With_A_Backup_Loads_The_Backup()
    {
        _service.SaveSO(MakeSO(1), File1);
        File.Move(PathOf(), PathOf(".bak"));
        var so = MakeSO(99);

        LogAssert.Expect(LogType.Warning, new Regex("restored from .bak"));
        _service.LoadSO(so, File1);

        Assert.AreEqual(1, so.level);
        Assert.IsTrue(File.Exists(PathOf()));
        Assert.IsFalse(File.Exists(PathOf(".corrupt")));
        CollectionAssert.AreEqual(new[] { File1 }, _recovered);
    }

    [Test]
    public void A_Missing_File_Without_A_Backup_Is_Not_An_Error()
    {
        Assert.IsFalse(_service.TryLoadObject(File1, out Data _));
        Assert.IsEmpty(_corrupt);
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void Reset_Clears_The_Event_Subscribers()
    {
        typeof(SaveService).GetMethod("ResetStatics", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null);
        File.WriteAllText(PathOf(), Garbage);

        _service.TryLoadObject(File1, out Data _);

        Assert.IsEmpty(_corrupt);
    }
}
