using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Core.Save;
using ErccDev.Foundation.Core.Save.NewtonsoftJson;

public class NewtonsoftSaveStoreTests
{
    private string          _dir;
    private SaveFileStorage _storage;

    [SetUp]
    public void SetUp()
    {
        _dir     = Path.Combine(Application.persistentDataPath, "test_" + Guid.NewGuid().ToString("N"));
        _storage = new SaveFileStorage(_dir);
    }

    [TearDown]
    public void TearDown() => Directory.Delete(_dir, true);

    private FileSaveStore NewStore() => new(_storage, "store.json", new NewtonsoftSaveSerializer());

    [Test]
    public void Dictionaries_And_Sets_Round_Trip()
    {
        var store = NewStore();
        store.Set("items", new Dictionary<string, int> { ["sword"] = 1, ["potion"] = 5 });
        store.Set("tags", new HashSet<string> { "a", "b" });
        store.Flush();

        var loaded = NewStore();
        Assert.AreEqual(5, loaded.Get<Dictionary<string, int>>("items")["potion"]);
        CollectionAssert.AreEquivalent(new[] { "a", "b" }, loaded.Get<HashSet<string>>("tags"));
    }

    [Test]
    public void Reads_A_Store_Written_With_The_Default_Serializer()
    {
        var old = new FileSaveStore(_storage, "store.json");
        old.Set("coins", 10);
        old.Set("name", "Ana");
        old.Set("list", new List<int> { 1, 2 });
        old.Flush();

        var store = NewStore();
        Assert.AreEqual(10, store.Get("coins", 0));
        Assert.AreEqual("Ana", store.Get("name", ""));
        CollectionAssert.AreEqual(new[] { 1, 2 }, store.Get<List<int>>("list"));
    }
}
