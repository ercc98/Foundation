using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Save;

public class SaveSecurityTests
{
    private const string Json = "{\"coins\":10,\"name\":\"Zoë\"}";

    private static readonly byte[] Key = Encoding.ASCII.GetBytes("0123456789abcdef");

    /// <summary>A game-side transform on a free flag bit.</summary>
    private class XorTransform : ISaveTransform
    {
        public byte   Flag                => 4;
        public byte[] Encode(byte[] data) => Array.ConvertAll(data, b => (byte)(b ^ 0x5A));
        public byte[] Decode(byte[] data) => Encode(data);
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

    private SaveFileStorage Storage(params ISaveTransform[] transforms)
        => new(_dir, new SaveFileOptions { Transforms = new List<ISaveTransform>(transforms) });

    private SaveFileStorage Encrypted(byte[] key = null) => Storage(new AesHmacSaveTransform(key ?? Key));

    private void AssertRoundTrip(SaveFileStorage storage, byte flags)
    {
        storage.Write(File1, Json);

        AssertEnvelope(Bytes());
        Assert.AreEqual(flags, Bytes()[5]);
        StringAssert.DoesNotContain("coins", Encoding.UTF8.GetString(Bytes()));
        Assert.IsTrue(Read(storage, out var json));
        Assert.AreEqual(Json, json);
    }

    [Test] public void Gzip_Round_Trip() => AssertRoundTrip(Storage(new GzipSaveTransform()), 1);
    [Test] public void Aes_Round_Trip()  => AssertRoundTrip(Encrypted(), 2);

    // Listed in the wrong order on purpose: the flag decides the order.
    [Test] public void All_Transforms_Round_Trip() => AssertRoundTrip(Storage(new XorTransform(), new AesHmacSaveTransform(Key), new GzipSaveTransform()), 7);

    [Test]
    public void Gzip_Runs_Before_Aes()
    {
        string repeated = new string('a', 10000);
        Storage(new AesHmacSaveTransform(Key), new GzipSaveTransform()).Write(File1, repeated);
        Assert.Less(Bytes().Length, 500, "Encrypted data does not compress, so gzip has to go first.");
    }

    [TestCase(0)]
    [TestCase(15)]
    [TestCase(16)]
    public void Aes_Handles_Block_Boundaries(int length)
    {
        var aes  = new AesHmacSaveTransform(Key);
        var data = new byte[length];
        CollectionAssert.AreEqual(data, aes.Decode(aes.Encode(data)));
    }

    [Test]
    public void Two_Writes_Of_The_Same_Data_Differ()
    {
        var storage = Encrypted();
        storage.Write(File1, Json);
        storage.Write(File1, Json);
        CollectionAssert.AreNotEqual(Bytes(), Bytes(".bak"));
    }

    [TestCase(10,  TestName = "Tampered_Iv_Restores_The_Backup")]
    [TestCase(30,  TestName = "Tampered_Ciphertext_Restores_The_Backup")]
    [TestCase(-1,  TestName = "Tampered_Tag_Restores_The_Backup")]
    public void Tampered(int index)
    {
        var storage = Encrypted();
        storage.Write(File1, "first");
        storage.Write(File1, "second");
        var bytes = Bytes();
        bytes[index < 0 ? bytes.Length + index : index] ^= 1;
        File.WriteAllBytes(PathOf(), bytes);

        LogAssert.Expect(LogType.Warning, new Regex("failed its integrity check"));
        Assert.IsTrue(Read(storage, out var json));

        Assert.AreEqual("first", json);
    }

    [Test]
    public void A_Wrong_Key_Makes_The_File_Unreadable()
    {
        Encrypted().Write(File1, Json);

        LogAssert.Expect(LogType.Warning, new Regex("failed its integrity check"));
        Assert.IsFalse(Read(Encrypted(Encoding.ASCII.GetBytes("another key, 16+")), out _));
    }

    [Test]
    public void A_Plain_File_Stays_Readable_And_Is_Encrypted_On_The_Next_Save()
    {
        new SaveFileStorage(_dir).Write(File1, Json);
        var storage = Encrypted();

        Assert.IsTrue(Read(storage, out var json));
        Assert.AreEqual(Json, json);

        storage.Write(File1, json);
        AssertEnvelope(Bytes());
        Assert.AreEqual(2, Bytes()[5] & 2);
    }

    [Test]
    public void An_Encrypted_File_Without_The_Transform_Warns_And_Falls_Back()
    {
        Encrypted().Write(File1, Json);
        File.WriteAllText(PathOf(".bak"), "plain backup");

        LogAssert.Expect(LogType.Warning, new Regex("encrypted with a key that is not configured"));
        Assert.IsTrue(Read(new SaveFileStorage(_dir), out var json));

        Assert.AreEqual("plain backup", json);
    }

    [Test]
    public void A_Short_Key_Throws()
    {
        Assert.Throws<ArgumentException>(() => new AesHmacSaveTransform(null));
        Assert.Throws<ArgumentException>(() => new AesHmacSaveTransform(new byte[15]));
    }

    [Test]
    public void Two_Transforms_With_The_Same_Flag_Throw()
        => Assert.Throws<ArgumentException>(() => Storage(new GzipSaveTransform(), new GzipSaveTransform()));

    private static SaveSecuritySettings Settings(string json)
    {
        var settings = ScriptableObject.CreateInstance<SaveSecuritySettings>();
        JsonUtility.FromJsonOverwrite(json, settings);
        return settings;
    }

    [Test]
    public void ToOptions_Maps_The_Fields()
    {
        var empty = Settings("{}").ToOptions();
        Assert.AreEqual(0, empty.SchemaVersion);
        Assert.IsNull(empty.Migrator);
        Assert.IsEmpty(empty.Transforms);

        var options = Settings("{\"passphrase\":\"a long enough passphrase\",\"encrypt\":true,\"compress\":true,\"schemaVersion\":3}").ToOptions();
        Assert.AreEqual(3, options.SchemaVersion);
        Assert.AreEqual(2, options.Transforms.Count);
        Assert.IsInstanceOf<GzipSaveTransform>(options.Transforms[0]);
        Assert.IsInstanceOf<AesHmacSaveTransform>(options.Transforms[1]);
    }

    [Test]
    public void Encrypting_Without_A_Passphrase_Throws()
        => Assert.Throws<InvalidOperationException>(() => Settings("{\"encrypt\":true}").ToOptions());

    [Test]
    public void The_Passphrase_Decides_The_Key()
    {
        SaveFileStorage From(string passphrase) => new(_dir, Settings($"{{\"passphrase\":\"{passphrase}\",\"encrypt\":true}}").ToOptions());
        From("a long enough passphrase").Write(File1, Json);

        Assert.IsTrue(Read(From("a long enough passphrase"), out _));
        Assert.IsFalse(Read(From("a different passphrase"), out _));
    }
}
