using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Save;

public class SaveVersioningTests
{
    [Serializable] private class Data { public string name = "Zoë"; public int score = 5; }

    private class Migrator : ISaveMigrator
    {
        public readonly List<string> Calls = new();

        public string Migrate(string fileName, int fromVersion, int toVersion, string json)
        {
            Calls.Add($"{fileName} {fromVersion}->{toVersion}");
            return json.Replace("old", "new");
        }
    }

    private string _dir;
    private string PathOf(string suffix = "") => Path.Combine(_dir, File1 + suffix);
    private const string File1 = "data.json";

    [SetUp]
    public void SetUp() => _dir = Path.Combine(Application.persistentDataPath, "test_" + Guid.NewGuid().ToString("N"));

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }

    private static string Raw(string json) => json;

    private bool Read(SaveFileStorage storage, out string json) => storage.TryRead(File1, Raw, out json);

    private byte[] Bytes(string suffix = "") => File.ReadAllBytes(PathOf(suffix));

    private static void AssertEnvelope(byte[] file) => Assert.AreEqual("EDSV", Encoding.ASCII.GetString(file, 0, 4));

    private SaveFileStorage Storage(int version, ISaveMigrator migrator = null)
        => new(_dir, new SaveFileOptions { SchemaVersion = version, Migrator = migrator });

    [TestCase(true)]
    [TestCase(false)]
    public void Default_Options_Write_Plain_Json_Byte_For_Byte(bool pretty)
    {
        var data = new Data();
        new JsonFileSaveService(_dir).SaveObject(data, File1, pretty);

        CollectionAssert.AreEqual(new UTF8Encoding(false).GetBytes(JsonUtility.ToJson(data, pretty)), Bytes());
    }

    [Test]
    public void A_Schema_Version_Writes_The_Documented_Envelope()
    {
        Storage(2).Write(File1, "{}");

        CollectionAssert.AreEqual(new byte[] { (byte)'E', (byte)'D', (byte)'S', (byte)'V', 1, 0, 2, 0, 0, 0, (byte)'{', (byte)'}' }, Bytes());
        Assert.IsTrue(Read(Storage(2), out var json));
        Assert.AreEqual("{}", json);
    }

    [Test]
    public void A_Plain_File_Is_Migrated_From_Version_0()
    {
        var migrator = new Migrator();
        new SaveFileStorage(_dir).Write(File1, "old");

        Assert.IsTrue(Read(Storage(2, migrator), out var json));

        Assert.AreEqual("new", json);
        CollectionAssert.AreEqual(new[] { File1 + " 0->2" }, migrator.Calls);
    }

    [Test]
    public void An_Older_Envelope_Is_Migrated_And_The_Next_Write_Stores_The_Current_Version()
    {
        var migrator = new Migrator();
        Storage(1).Write(File1, "old");

        var current = Storage(2, migrator);
        Assert.IsTrue(Read(current, out var json));
        Assert.AreEqual("new", json);
        CollectionAssert.AreEqual(new[] { File1 + " 1->2" }, migrator.Calls);

        current.Write(File1, json);
        Assert.IsTrue(Read(current, out json));
        Assert.AreEqual(1, migrator.Calls.Count, "A current file is not migrated.");
    }

    [Test]
    public void An_Older_File_Without_A_Migrator_Loads_As_It_Is()
    {
        Storage(1).Write(File1, "old");
        Assert.IsTrue(Read(Storage(2), out var json));
        Assert.AreEqual("old", json);
    }

    [Test]
    public void A_Newer_File_Warns_And_Still_Loads()
    {
        var migrator = new Migrator();
        Storage(3).Write(File1, "data");

        LogAssert.Expect(LogType.Warning, new Regex("has schema 3, newer than 2; loading anyway"));
        Assert.IsTrue(Read(Storage(2, migrator), out var json));

        Assert.AreEqual("data", json);
        Assert.IsEmpty(migrator.Calls);
    }

    [Test]
    public void An_Unknown_Envelope_Version_Falls_Back_To_The_Backup()
    {
        var storage = Storage(1);
        storage.Write(File1, "first");
        storage.Write(File1, "second");
        var bytes = Bytes();
        bytes[4] = 99;
        File.WriteAllBytes(PathOf(), bytes);

        LogAssert.Expect(LogType.Warning, new Regex("unknown file format version 99"));
        Assert.IsTrue(Read(storage, out var json));
        Assert.AreEqual("first", json);

        File.WriteAllBytes(PathOf(), bytes);
        File.Delete(PathOf(".bak"));
        Assert.IsFalse(Read(storage, out json));
        Assert.IsNull(json);
    }

    [Test]
    public void A_Truncated_Header_Is_Unreadable()
    {
        File.WriteAllBytes(Path.Combine(Storage(1).BaseDirectory, File1), Encoding.ASCII.GetBytes("EDSV\u0001"));
        LogAssert.Expect(LogType.Warning, new Regex("header is incomplete"));
        Assert.IsFalse(Read(Storage(1), out _));
    }

    [Test]
    public void A_Plain_File_With_A_Bom_Is_Readable()
    {
        File.WriteAllText(Path.Combine(Storage(0).BaseDirectory, File1), "{\"score\":1}", new UTF8Encoding(true));
        Assert.IsTrue(Read(Storage(0), out var json));
        Assert.AreEqual("{\"score\":1}", json);
    }

    // Written by the code of 2.3.0, before the write queue: {"entries":[{"key":"coins","value":"{\"value\":42}"}]}, schema 3, gzip and AES (key 0..31).
    private const string SealedBy230 =
        "RURTVgEDAwAAAMKsbrhwiuU4Qf1Kv/TvJx5lDhwFnqjC8Z7jEGYTTOHz+YebR+kzkrFBwjdFXJ/2Hp2wo2l7FAKJFRDJlaNkP1lKmPZoHtvcRRUI7+tGbccb7pl0sXrnqsAxB8xQGsjpiRmnSS18ocEu5BsO/kKs975KRhh4eBH1jq0Kl/xotBTK";

    [TestCase(false)]
    [TestCase(true)]
    public void Files_Written_By_2_3_0_Load_And_Can_Be_Saved_Again(bool encrypted)
    {
        var options = new SaveFileOptions();
        if (encrypted)
        {
            var key = new byte[32];
            for (int i = 0; i < key.Length; i++) key[i] = (byte)i;
            options = new SaveFileOptions { SchemaVersion = 3, Transforms = { new GzipSaveTransform(), new AesHmacSaveTransform(key) } };
        }
        var storage = new SaveFileStorage(_dir, options);
        File.WriteAllBytes(storage.PathOf("old.json"), encrypted
            ? Convert.FromBase64String(SealedBy230)
            : Encoding.UTF8.GetBytes("{\"entries\":[{\"key\":\"coins\",\"value\":\"{\\\"value\\\":42}\"}]}"));

        var store = new FileSaveStore(storage, "old.json");
        Assert.AreEqual(42, store.Get("coins", 0));

        store.Set("coins", 43);
        store.FlushAsync();
        store.Flush();
        Assert.AreEqual(43, new FileSaveStore(storage, "old.json").Get("coins", 0));
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void The_Service_Uses_The_Options_For_Objects_And_ScriptableObjects()
    {
        var service = new JsonFileSaveService(Storage(4), null);

        service.SaveObject(new Data { score = 8 }, File1);
        AssertEnvelope(Bytes());
        Assert.IsTrue(service.TryLoadObject(File1, out Data data));
        Assert.AreEqual(8, data.score);
        Assert.AreEqual("Zoë", data.name);
    }
}
