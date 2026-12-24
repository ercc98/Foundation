using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Save;

public class SaveSlotsTests
{
    private const string Meta = "slot.json";

    [Serializable] private class Data { public int score; }

    private string _root;

    [SetUp]
    public void SetUp()
    {
        ResetStatics();
        _root = Path.Combine(Application.persistentDataPath, "test_" + Guid.NewGuid().ToString("N"));
        SaveSlots.RootOverride = _root;
        SaveService.SetDefault(new JsonFileSaveService(_root));
        SaveStore.Configure(new SaveFileStorage(_root));
    }

    [TearDown]
    public void TearDown()
    {
        ResetStatics();
        foreach (var flusher in Resources.FindObjectsOfTypeAll<SaveStoreFlusher>())
            UnityEngine.Object.DestroyImmediate(flusher.gameObject);
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }

    private static void ResetStatics()
    {
        foreach (var type in new[] { typeof(SaveWriteQueue), typeof(SaveSlots), typeof(SaveStore), typeof(SaveService) })
            type.GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
    }

    private string SlotPath(string id, string fileName = "") => Path.Combine(_root, "slots", id, fileName);

    private static void Send(string message, object value = null)
        => UnityEngine.Object.FindAnyObjectByType<SaveStoreFlusher>().SendMessage(message, value);

    private static void SaveIn(string id, int coins, string title = null)
    {
        SaveSlots.Select(id, title);
        SaveStore.Set("coins", coins);
        SaveStore.Flush();
    }

    // ---------- Select and Deselect ----------

    [Test]
    public void Two_Slots_Keep_Separate_Values()
    {
        SaveSlots.Select("a");
        SaveStore.Set("coins", 1);
        SaveService.SaveObject(new Data { score = 10 }, "run.json");
        SaveSlots.Select("b");
        Assert.AreEqual(0, SaveStore.Get("coins", 0));
        Assert.IsFalse(SaveService.Exists("run.json"));
        SaveStore.Set("coins", 2);
        SaveService.SaveObject(new Data { score = 20 }, "run.json");

        SaveSlots.Select("a");

        Assert.AreEqual(1, SaveStore.Get("coins", 0));
        Assert.IsTrue(SaveService.TryLoadObject("run.json", out Data data));
        Assert.AreEqual(10, data.score);
        Assert.AreEqual("a", SaveSlots.Current);
    }

    [Test]
    public void Select_Flushes_The_Previous_Slot()
    {
        SaveSlots.Select("a");
        SaveStore.Set("coins", 1);
        Assert.IsFalse(File.Exists(SlotPath("a", SaveStore.DefaultFileName)));

        SaveSlots.Select("b");

        Assert.IsTrue(File.Exists(SlotPath("a", SaveStore.DefaultFileName)));
        Assert.IsTrue(File.Exists(SlotPath("a", Meta)));
        Assert.IsFalse(Directory.Exists(SlotPath("b")));
    }

    [Test]
    public void A_Pending_Async_Write_Lands_In_The_Slot_It_Was_Made_In()
    {
        SaveSlots.Select("a");
        var task = SaveService.SaveObjectAsync(new Data { score = 1 }, "run.json");

        SaveSlots.Select("b");

        Assert.IsTrue(task.IsCompleted);
        Assert.IsTrue(File.Exists(SlotPath("a", "run.json")));
        Assert.IsFalse(SaveService.Exists("run.json"));
    }

    [Test]
    public void Deselect_Restores_The_Previous_Service_And_Store()
    {
        var service = SaveService.Default;
        SaveStore.Configure(new SaveFileStorage(_root), null, "main.json");
        SaveStore.Set("coins", 5);

        SaveSlots.Select("a");
        SaveStore.Set("coins", 1);
        SaveSlots.Select("b");
        SaveSlots.Deselect();

        Assert.IsNull(SaveSlots.Current);
        Assert.AreSame(service, SaveService.Default);
        Assert.AreEqual("main.json", SaveStore.Default.FileName);
        Assert.AreEqual(5, SaveStore.Get("coins", 0));
        Assert.AreEqual(TimeSpan.Zero, SaveSlots.PlayTime);
        SaveSlots.Deselect();   // nothing selected: nothing happens
    }

    [Test]
    public void Changed_Tells_The_New_Slot()
    {
        var ids = new List<string>();
        SaveSlots.Changed += ids.Add;

        SaveSlots.Select("a");
        SaveSlots.Select("a");
        SaveSlots.Select("b");
        SaveSlots.Deselect();
        SaveSlots.Deselect();

        CollectionAssert.AreEqual(new[] { "a", "b", null }, ids);
    }

    [Test]
    public void An_Unused_Slot_Leaves_No_Folder()
    {
        SaveSlots.Select("a", "Title");
        SaveStore.Get("coins", 0);
        SaveService.TryLoadObject("run.json", out Data _);
        Send("Update");
        Send("OnApplicationPause", true);
        SaveSlots.Deselect();

        Assert.IsFalse(Directory.Exists(Path.Combine(_root, "slots")));
        Assert.IsFalse(SaveSlots.Exists("a"));
        Assert.IsEmpty(SaveSlots.List());
    }

    // ---------- List ----------

    [Test]
    public void List_Gives_The_Newest_First_With_Its_Metadata()
    {
        var before = DateTime.UtcNow.AddSeconds(-1);
        SaveIn("old", 1, "First run");
        System.Threading.Thread.Sleep(30);
        SaveIn("new", 2);

        var list = SaveSlots.List();   // also while a slot is selected

        CollectionAssert.AreEqual(new[] { "new", "old" }, list.Select(s => s.Id));
        CollectionAssert.AreEqual(new[] { "new", "First run" }, list.Select(s => s.Title));
        Assert.That(list[0].SavedAtUtc, Is.InRange(before, DateTime.UtcNow.AddSeconds(1)));
        Assert.AreEqual(DateTimeKind.Utc, list[0].SavedAtUtc.Kind);
        Assert.IsTrue(SaveSlots.Exists("old"));
    }

    [Test]
    public void A_Title_Survives_And_Can_Be_Changed()
    {
        SaveIn("a", 1, "One");
        SaveIn("b", 1);
        var savedAt = SaveSlots.List().First(s => s.Id == "a").SavedAtUtc;

        SaveSlots.Select("a");
        SaveSlots.Select("b");
        Assert.AreEqual("One", SaveSlots.List().First(s => s.Id == "a").Title);

        SaveSlots.Select("a", "Two");
        SaveSlots.Deselect();
        var info = SaveSlots.List().First(s => s.Id == "a");
        Assert.AreEqual("Two", info.Title);
        Assert.AreEqual(savedAt, info.SavedAtUtc, "A new title is not a save.");
    }

    [TestCase("{ not json")]
    [TestCase("")]
    [TestCase("{\"savedAtTicks\":-5,\"playSeconds\":1e300}")]
    public void A_Broken_Slot_File_Still_Lists(string broken)
    {
        SaveIn("a", 1, "One");
        SaveSlots.Deselect();
        File.WriteAllText(SlotPath("a", Meta), broken);

        int events = 0;
        SaveService.FileCorrupt += _ => events++;
        var info = SaveSlots.List().Single();

        Assert.AreEqual("a", info.Id);
        Assert.AreEqual("a", info.Title);
        Assert.AreEqual(TimeSpan.Zero, info.PlayTime);
        Assert.Less((DateTime.UtcNow - info.SavedAtUtc).Duration(), TimeSpan.FromMinutes(1));
        Assert.AreEqual(0, events);
        Assert.IsFalse(File.Exists(SlotPath("a", Meta + ".corrupt")));
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void An_Interrupted_Slot_File_Is_Read_From_Its_Backup()
    {
        SaveIn("a", 1, "One");
        SaveSlots.Deselect();
        File.Move(SlotPath("a", Meta), SlotPath("a", Meta + ".bak"));

        Assert.AreEqual("One", SaveSlots.List().Single().Title);
    }

    [Test]
    public void Encrypted_Slots_List_Without_The_Key()
    {
        SaveSlots.Configure(new SaveFileOptions { Transforms = { new AesHmacSaveTransform(new byte[32]) } });
        SaveIn("a", 1, "Secret run");
        SaveSlots.Deselect();
        Assert.AreEqual("EDSV", Encoding.ASCII.GetString(File.ReadAllBytes(SlotPath("a", SaveStore.DefaultFileName)), 0, 4));

        SaveSlots.Configure();

        Assert.AreEqual("Secret run", SaveSlots.List().Single().Title);
    }

    // ---------- Metadata timing ----------

    [UnityTest]
    public IEnumerator The_Metadata_Is_Written_On_The_Next_Update()
    {
        SaveSlots.Select("a");
        SaveService.SaveObject(new Data(), "run.json");
        Assert.IsFalse(File.Exists(SlotPath("a", Meta)));

        yield return null;
        yield return null;
        SaveWriteQueue.SettleAll();

        Assert.IsTrue(File.Exists(SlotPath("a", Meta)));
    }

    [TestCase("OnApplicationPause")]
    [TestCase("OnApplicationQuit")]
    public void Pause_And_Quit_Leave_Data_And_Metadata_On_Disk(string message)
    {
        SaveSlots.Select("a");
        SaveStore.Set("coins", 1);
        SaveService.SaveObjectAsync(new Data(), "run.json");

        Send(message, true);

        Assert.IsTrue(File.Exists(SlotPath("a", SaveStore.DefaultFileName)));
        Assert.IsTrue(File.Exists(SlotPath("a", "run.json")));
        Assert.IsTrue(File.Exists(SlotPath("a", Meta)));
    }

    [Test]
    public void Play_Time_Ignores_A_Long_Frame_And_Continues_Later()
    {
        SaveSlots.Select("a");
        SaveSlots.Tick(0.5f);
        SaveSlots.Tick(10f);
        Assert.AreEqual(1.5, SaveSlots.PlayTime.TotalSeconds, 0.001);

        SaveStore.Set("coins", 1);
        SaveSlots.Select("b");
        Assert.AreEqual(0, SaveSlots.PlayTime.TotalSeconds);
        SaveSlots.Select("a");

        Assert.AreEqual(1.5, SaveSlots.PlayTime.TotalSeconds, 0.001);
        Assert.AreEqual(1.5, SaveSlots.List().Single().PlayTime.TotalSeconds, 0.001);
    }

    // ---------- Delete ----------

    [Test]
    public void Delete_Removes_The_Whole_Slot()
    {
        SaveIn("a", 1);
        SaveIn("b", 1);

        Assert.IsTrue(SaveSlots.Delete("a"));
        Assert.IsFalse(SaveSlots.Delete("a"));

        CollectionAssert.AreEqual(new[] { SlotPath("b") }, Directory.GetDirectories(Path.Combine(_root, "slots")));
        SaveSlots.Select("a");
        Assert.AreEqual(0, SaveStore.Get("coins", 0));
    }

    [Test]
    public void Deleting_The_Current_Slot_Throws()
    {
        SaveIn("a", 1);
        Assert.Throws<InvalidOperationException>(() => SaveSlots.Delete("a"));
        Assert.IsTrue(SaveSlots.Exists("a"));
    }

    // ---------- Names ----------

    [TestCase(null)]
    [TestCase("")]
    [TestCase("..")]
    [TestCase("a/b")]
    [TestCase("a b")]
    [TestCase("ñ")]
    [TestCase("a.b")]
    public void An_Invalid_Id_Throws(string id)
    {
        Assert.Throws<ArgumentException>(() => SaveSlots.Select(id));
        Assert.Throws<ArgumentException>(() => SaveSlots.Exists(id));
        Assert.Throws<ArgumentException>(() => SaveSlots.Delete(id));
        Assert.IsNull(SaveSlots.Current);
    }

    [Test]
    public void A_Failed_Background_Metadata_Write_Is_Tried_Again_On_Pause_With_The_Date_Of_The_Save()
    {
        SaveWriteQueue.Inline = true;   // the write of Update runs here, so its log arrives in order
        SaveIn("a", 1, "Old");
        Send("Update");
        SaveSlots.Select("a", "New");
        Directory.CreateDirectory(SlotPath("a", Meta + ".tmp"));   // the temporary file cannot be created
        SaveStore.Set("coins", 2);
        SaveStore.Flush();
        LogAssert.Expect(LogType.Exception, new Regex("Exception"));
        Send("Update");
        Send("Update");   // not again every frame: a second log would fail the test
        var failedAt = DateTime.UtcNow;
        Directory.Delete(SlotPath("a", Meta + ".tmp"));
        System.Threading.Thread.Sleep(30);

        Send("OnApplicationPause", true);

        var info = SaveSlotMeta.Read(SlotPath("a")).ToInfo("a");
        Assert.AreEqual("New", info.Title);
        Assert.LessOrEqual(info.SavedAtUtc, failedAt);
    }

    [Test]
    public void A_Failed_Metadata_Write_On_Pause_Is_Tried_Again_On_The_Next_One()
    {
        SaveIn("a", 1, "New");
        Directory.CreateDirectory(SlotPath("a", Meta + ".tmp"));
        LogAssert.Expect(LogType.Exception, new Regex("Exception"));
        Send("OnApplicationPause", true);
        Assert.IsFalse(File.Exists(SlotPath("a", Meta)));
        Directory.Delete(SlotPath("a", Meta + ".tmp"));

        Send("OnApplicationPause", false);
        Send("OnApplicationPause", true);

        Assert.AreEqual("New", SaveSlotMeta.Read(SlotPath("a")).title);

        File.Delete(SlotPath("a", Meta));
        Send("OnApplicationPause", true);
        Assert.IsFalse(File.Exists(SlotPath("a", Meta)));   // written once: nothing is pending any more
    }

    [Test]
    public void A_File_Name_Cannot_Leave_The_Selected_Slot()
    {
        SaveSlots.Select("b");
        SaveService.SaveObject(new Data { score = 2 }, "run.json");
        SaveSlots.Select("a");
        string absolute = SlotPath("b", "run.json");

        foreach (var name in new[] { "../b/run.json", "x/../../b/run.json", absolute })
        {
            Assert.Throws<ArgumentException>(() => SaveService.SaveObject(new Data { score = 1 }, name), name);
            Assert.Throws<ArgumentException>(() => SaveService.SaveObjectAsync(new Data { score = 1 }, name), name);
            Assert.Throws<ArgumentException>(() => SaveService.TryLoadObject(name, out Data _), name);
        }
        StringAssert.Contains("2", File.ReadAllText(absolute));

        SaveService.SaveObject(new Data { score = 1 }, "x/../run.json");   // stays inside
        Assert.IsTrue(File.Exists(SlotPath("a", "run.json")));

        SaveSlots.Deselect();
        SaveService.SaveObject(new Data(), "x/../../" + Path.GetFileName(_root) + "/run.json");   // as before slots existed
    }

    [Test]
    public void Ids_Have_A_Length_Limit()
    {
        Assert.Throws<ArgumentException>(() => SaveSlots.Select(new string('a', 65)));
        SaveSlots.Select(new string('a', 64));
        SaveSlots.Select("Slot_1-b");
    }

    [Test]
    public void An_Id_That_Differs_Only_In_Case_Throws()
    {
        SaveIn("save1", 1);
        Assert.Throws<ArgumentException>(() => SaveSlots.Select("Save1"));
        SaveSlots.Deselect();
        Assert.Throws<ArgumentException>(() => SaveSlots.Select("Save1"));

        SaveSlots.Select("other");   // selected, not on disk yet
        Assert.Throws<ArgumentException>(() => SaveSlots.Select("OTHER"));
    }

    [Test]
    public void The_Metadata_File_Name_Is_Reserved_Inside_A_Slot()
    {
        SaveSlots.Select("a");
        Assert.Throws<ArgumentException>(() => SaveService.SaveObject(new Data(), Meta));
        Assert.Throws<ArgumentException>(() => SaveService.SaveObject(new Data(), "./Slot.json"));

        SaveSlots.Deselect();
        SaveService.SaveObject(new Data(), Meta);   // free outside slots
    }

    [Test]
    public void Configure_Needs_No_Slot_Selected_And_A_Plain_Folder_Name()
    {
        Assert.Throws<ArgumentException>(() => SaveSlots.Configure(folder: "../out"));
        SaveSlots.Configure(folder: "profiles");
        SaveIn("a", 1);

        Assert.IsTrue(Directory.Exists(Path.Combine(_root, "profiles", "a")));
        Assert.Throws<InvalidOperationException>(() => SaveSlots.Configure());
    }

    [Test]
    public void Without_Slots_Nothing_Changes()
    {
        SaveService.SaveObject(new Data(), "run.json");
        SaveStore.Set("coins", 1);
        Send("Update");
        Send("OnApplicationPause", true);

        CollectionAssert.AreEquivalent(new[] { "run.json", SaveStore.DefaultFileName }, Directory.GetFileSystemEntries(_root).Select(Path.GetFileName));
    }

    [Test]
    public void Reset_Forgets_The_Slot()
    {
        SaveSlots.Select("a");
        int calls = 0;
        SaveSlots.Changed += _ => calls++;

        ResetStatics();
        SaveSlots.RootOverride = _root;

        Assert.IsNull(SaveSlots.Current);
        SaveSlots.Select("b");
        Assert.AreEqual(0, calls);
    }
}
