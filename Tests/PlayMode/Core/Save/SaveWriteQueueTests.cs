using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Save;

/// <summary>Background writes: the newest data wins, and nothing is left behind on pause or quit.</summary>
public class SaveWriteQueueTests
{
    private const int    Limit = 5000;   // ms: a deadlock fails the test instead of hanging it
    private const string File1 = "a.json";
    private const string Held  = "held.json";

    /// <summary>Holds the worker inside Encode until Release, so a job can be kept "running". Never blocks the main thread.</summary>
    private class GateTransform : ISaveTransform
    {
        private readonly int _mainThread = Thread.CurrentThread.ManagedThreadId;

        public readonly ManualResetEventSlim Started = new(false);
        public readonly ManualResetEventSlim Release = new(true);

        public volatile int LastThread;

        public byte Flag => 4;

        public bool RanOnTheMainThread => LastThread == _mainThread;

        public byte[] Encode(byte[] data)
        {
            LastThread = Thread.CurrentThread.ManagedThreadId;
            if (LastThread != _mainThread)
            {
                Started.Set();
                Release.Wait(Limit);
            }
            if (Encoding.UTF8.GetString(data) == "bad") throw new InvalidDataException("cannot encode");
            return data;
        }

        public byte[] Decode(byte[] data) => data;
    }

    private string          _dir;
    private GateTransform   _gate;
    private SaveFileStorage _storage;

    [SetUp]
    public void SetUp()
    {
        ResetQueue();
        _dir     = Path.Combine(Application.persistentDataPath, "test_" + Guid.NewGuid().ToString("N"));
        _gate    = new GateTransform();
        _storage = new SaveFileStorage(_dir, new SaveFileOptions { Transforms = { _gate } });
    }

    [TearDown]
    public void TearDown()
    {
        _gate.Release.Set();
        ResetQueue();
        foreach (var flusher in Resources.FindObjectsOfTypeAll<SaveStoreFlusher>())
            UnityEngine.Object.DestroyImmediate(flusher.gameObject);
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }

    private static void ResetQueue()
        => typeof(SaveWriteQueue).GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);

    private string PathOf(string fileName) => Path.Combine(_dir, fileName);

    private string Read(string fileName) => _storage.TryRead(fileName, text => text, out var text) ? text : null;

    /// <summary>The bytes on disk, without going through the queue.</summary>
    private string OnDisk(string fileName)
        => File.Exists(PathOf(fileName)) ? Encoding.UTF8.GetString(File.ReadAllBytes(PathOf(fileName)), 10, (int)new FileInfo(PathOf(fileName)).Length - 10) : null;

    private static void Finish(Task task) => Assert.AreEqual(0, Task.WaitAny(new[] { task }, Limit), "The task did not end in time.");

    /// <summary>Also waits for the worker to end: it logs an error after the task has it.</summary>
    private static void FinishFailed(Task task)
    {
        Finish(task);
        var working = typeof(SaveWriteQueue).GetField("_working", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.IsTrue(SpinWait.SpinUntil(() => !(bool)working.GetValue(null), Limit), "The worker did not end in time.");
        Assert.IsTrue(task.IsFaulted);
    }

    /// <summary>Starts a write and returns once the worker is stopped inside it.</summary>
    private Task HoldWorker(string fileName, string text)
    {
        _gate.Started.Reset();
        _gate.Release.Reset();
        var task = _storage.WriteAsync(fileName, text);
        Assert.IsTrue(_gate.Started.Wait(Limit), "The worker did not start.");
        return task;
    }

    private void ReleaseSoon() => Task.Run(() => { Thread.Sleep(100); _gate.Release.Set(); });

    // ---------- Order ----------

    [Test]
    public void Newer_Write_Replaces_The_Queued_One_And_Shares_Its_Task()
    {
        HoldWorker(Held, "x");
        var first  = _storage.WriteAsync(File1, "1");
        var second = _storage.WriteAsync("./" + File1, "2");

        Assert.AreSame(first, second);
        Assert.IsFalse(first.IsCompleted);

        _gate.Release.Set();
        Finish(second);
        Assert.AreEqual("2", OnDisk(File1));
        Assert.IsFalse(File.Exists(PathOf(File1 + ".bak")), "The replaced text is never written.");
    }

    [Test]
    public void A_Write_During_A_Running_One_Is_Written_After_It()
    {
        var running = HoldWorker(File1, "1");
        var newer   = _storage.WriteAsync(File1, "2");
        Assert.AreNotSame(running, newer);

        _gate.Release.Set();
        Finish(newer);

        Assert.IsTrue(running.IsCompleted);
        Assert.AreEqual("2", OnDisk(File1));
        Assert.AreEqual("1", OnDisk(File1 + ".bak"));
    }

    [Test]
    public void Sync_Write_Wins_Over_A_Queued_And_A_Running_Job()
    {
        var running = HoldWorker(File1, "running");
        var queued  = _storage.WriteAsync(File1, "queued");
        ReleaseSoon();

        _storage.Write(File1, "sync");

        Assert.IsTrue(running.IsCompleted, "The running job ends before the sync write.");
        Assert.AreEqual("sync", OnDisk(File1));
        Finish(queued);
        Assert.IsFalse(queued.IsFaulted);
        SaveWriteQueue.SettleAll();
        Assert.AreEqual("sync", OnDisk(File1));
        Assert.AreEqual("running", OnDisk(File1 + ".bak"), "The queued text was dropped.");
    }

    [Test]
    public void A_Failed_Sync_Write_Faults_The_Task_It_Replaced()
    {
        HoldWorker(Held, "x");
        var queued = _storage.WriteAsync("missing-folder/a.json", "old");

        Assert.Catch<IOException>(() => _storage.Write("missing-folder/a.json", "new"));

        Finish(queued);
        Assert.IsInstanceOf<IOException>(queued.Exception.InnerException);
    }

    [Test]
    public void A_Sync_Write_That_Cannot_Be_Encoded_Keeps_The_Queued_One()
    {
        HoldWorker(Held, "x");
        var queued = _storage.WriteAsync(File1, "good");

        Assert.Throws<InvalidDataException>(() => _storage.Write(File1, "bad"));
        _gate.Release.Set();
        Finish(queued);

        Assert.AreEqual("good", OnDisk(File1));
    }

    // ---------- Reads and deletes ----------

    [Test]
    public void Read_Sees_A_Queued_Write()
    {
        _storage.Write(File1, "old");
        HoldWorker(Held, "x");
        var queued = _storage.WriteAsync(File1, "new");
        var other  = _storage.WriteAsync("b.json", "b");

        Assert.AreEqual("new", Read(File1));
        Assert.IsTrue(queued.IsCompleted);
        Assert.IsTrue(_storage.Exists("b.json"));
        Assert.IsTrue(other.IsCompleted);
    }

    [Test]
    public void Read_Waits_For_A_Running_Write()
    {
        _storage.Write(File1, "old");
        HoldWorker(File1, "new");
        ReleaseSoon();

        Assert.AreEqual("new", Read(File1));
    }

    [Test]
    public void Delete_Drops_The_Queued_Write()
    {
        _storage.Write(File1, "old");
        HoldWorker(Held, "x");
        var queued = _storage.WriteAsync(File1, "new");

        Assert.IsTrue(_storage.Delete(File1));
        _gate.Release.Set();
        SaveWriteQueue.SettleAll();

        Finish(queued);
        Assert.IsFalse(queued.IsFaulted);
        Assert.IsFalse(_storage.Exists(File1));
    }

    [Test]
    public void Delete_Waits_For_A_Running_Write()
    {
        HoldWorker(File1, "new");
        ReleaseSoon();

        Assert.IsTrue(_storage.Delete(File1));
        SaveWriteQueue.SettleAll();
        Assert.IsFalse(_storage.Exists(File1));
    }

    // ---------- Pause, quit and reset ----------

    [Test]
    public void SettleAll_Leaves_Nothing_Pending()
    {
        var tasks = new[]
        {
            HoldWorker(Held, "x"),
            _storage.WriteAsync(Held, "newer"),
            _storage.WriteAsync(File1, "1"),
            _storage.WriteAsync("b.json", "2")
        };
        ReleaseSoon();

        SaveWriteQueue.SettleAll();

        foreach (var task in tasks) Assert.IsTrue(task.IsCompleted);
        Assert.AreEqual("newer", OnDisk(Held));
        Assert.AreEqual("1", OnDisk(File1));
        Assert.AreEqual("2", OnDisk("b.json"));
    }

    [Test]
    public void After_Quit_Starts_Async_Writes_Inline()
    {
        Finish(_storage.WriteAsync(File1, "1"));
        Assert.IsFalse(_gate.RanOnTheMainThread);

        UnityEngine.Object.FindAnyObjectByType<SaveStoreFlusher>().SendMessage("OnApplicationQuit");
        var task = _storage.WriteAsync(File1, "2");

        Assert.IsTrue(task.IsCompleted);
        Assert.IsTrue(_gate.RanOnTheMainThread);
        Assert.AreEqual("2", OnDisk(File1));
    }

    [Test]
    public void While_Paused_Async_Writes_Are_Inline()
    {
        Finish(_storage.WriteAsync(File1, "1"));
        var flusher = UnityEngine.Object.FindAnyObjectByType<SaveStoreFlusher>();

        flusher.SendMessage("OnApplicationPause", true);
        Assert.IsTrue(_storage.WriteAsync(File1, "2").IsCompleted);
        Assert.IsTrue(_gate.RanOnTheMainThread);

        flusher.SendMessage("OnApplicationPause", false);
        Finish(_storage.WriteAsync(File1, "3"));
        Assert.IsFalse(_gate.RanOnTheMainThread);
    }

    [Test]
    public void The_Queue_Works_After_A_Static_Reset()
    {
        Finish(_storage.WriteAsync(File1, "1"));
        SaveWriteQueue.Inline = true;

        ResetQueue();
        Finish(_storage.WriteAsync(File1, "2"));

        Assert.IsFalse(_gate.RanOnTheMainThread);
        Assert.AreEqual("2", OnDisk(File1));
    }

    // ---------- Errors ----------

    [Test]
    public void A_Failed_Write_Faults_The_Task_And_Keeps_The_Previous_File()
    {
        _storage.Write(File1, "good");

        LogAssert.Expect(LogType.Exception, new Regex("cannot encode"));
        var task = _storage.WriteAsync(File1, "bad");
        FinishFailed(task);

        Assert.IsInstanceOf<InvalidDataException>(task.Exception.InnerException);
        Assert.AreEqual("good", OnDisk(File1));

        Finish(_storage.WriteAsync(File1, "next"));
        Assert.AreEqual("next", OnDisk(File1), "The queue goes on after an error.");
    }

    [Test]
    public void A_Disk_Error_In_The_Background_Keeps_The_Previous_File_And_Its_Backup()
    {
        _storage.Write(File1, "older");
        _storage.Write(File1, "good");
        Directory.CreateDirectory(PathOf(File1 + ".tmp"));   // the temporary file cannot be created

        LogAssert.Expect(LogType.Exception, new Regex("Exception"));
        var task = _storage.WriteAsync(File1, "new");
        FinishFailed(task);

        Assert.AreEqual("good", OnDisk(File1));
        Assert.AreEqual("older", OnDisk(File1 + ".bak"));
    }

    [Test]
    public void A_Write_Cut_In_The_Middle_Leaves_The_Previous_File()
    {
        _storage.Write(File1, "good");
        File.WriteAllText(PathOf(File1 + ".tmp"), "ha");   // what a killed app leaves

        Assert.AreEqual("good", Read(File1));
        Finish(_storage.WriteAsync(File1, "next"));
        Assert.AreEqual("next", OnDisk(File1));
        Assert.IsFalse(File.Exists(PathOf(File1 + ".tmp")));
    }

    [Test]
    public void A_Log_Listener_Can_Use_The_File_That_Failed()
    {
        bool free = false;
        void OnLog(string message, string stack, LogType type)   // a crash logger that saves; probed from another thread so it cannot hang
        {
            if (type == LogType.Exception) free = Task.Run(() => SaveWriteQueue.Settle(PathOf(File1))).Wait(1000);
        }

        LogAssert.Expect(LogType.Exception, new Regex("cannot encode"));
        HoldWorker(Held, "x");
        _storage.WriteAsync(File1, "bad");
        Application.logMessageReceivedThreaded += OnLog;
        try     { SaveWriteQueue.Settle(PathOf(File1)); }
        finally { Application.logMessageReceivedThreaded -= OnLog; }

        Assert.IsTrue(free, "The file was still claimed while the error was logged.");
    }

    [Test]
    public void The_Flusher_Exists_Before_The_First_Save()
    {
        // Created inside a pause message, it might not receive that message.
        var create = typeof(SaveStoreFlusher).GetMethod("CreateAtStartup", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.AreEqual(RuntimeInitializeLoadType.BeforeSceneLoad, create.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>().loadType);

        create.Invoke(null, null);
        Assert.IsNotNull(UnityEngine.Object.FindAnyObjectByType<SaveStoreFlusher>());
    }

    [Test]
    public void An_Invalid_File_Name_Throws_At_Once()
        => Assert.Throws<ArgumentException>(() => _storage.WriteAsync(" ", "x"));

    [Test]
    public void Many_Writes_From_Both_Sides_End_With_The_Newest_Text()
    {
        for (int i = 0; i < 60; i++)
        {
            _storage.WriteAsync(File1, "async" + i);
            if (i % 7 == 0) _storage.Write(File1, "sync" + i);
            if (i % 11 == 0) Assert.AreEqual((i % 7 == 0 ? "sync" : "async") + i, Read(File1));
        }
        SaveWriteQueue.SettleAll();
        Assert.AreEqual("async59", OnDisk(File1));
    }
}
