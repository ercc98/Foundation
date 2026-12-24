using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Save;

/// <summary>The async calls of the services and stores.</summary>
public class AsyncSaveTests
{
    private const int    Limit = 5000;   // ms
    private const string File1 = "data.json";

    [Serializable] private class Data { public int score; }

    private class DataSO : ScriptableObject { public int level; }

    /// <summary>A custom service written before IAsyncSaveService existed.</summary>
    private class LegacyService : ISaveService
    {
        public int  Saves;
        public bool Fails;

        private void Save() { if (Fails) throw new IOException("legacy failure"); Saves++; }

        public void SaveSO<T>(T data, string fileName, bool pretty = true) where T : ScriptableObject => Save();
        public void LoadSO<T>(T data, string fileName) where T : ScriptableObject { }
        public void SaveAllSO(List<ScriptableObject> dataObjects, string fileName, bool pretty = true) => Save();
        public void LoadAllSO(List<ScriptableObject> dataObjects, string fileName) { }
        public void SaveObject<T>(T data, string fileName, bool pretty = true) => Save();
        public bool TryLoadObject<T>(string fileName, out T data) { data = default; return false; }
    }

    private class SpyTransform : ISaveTransform
    {
        public volatile int  EncodeThread;
        public volatile bool Fails;

        public byte Flag => 4;

        public byte[] Encode(byte[] data)
        {
            EncodeThread = Thread.CurrentThread.ManagedThreadId;
            if (Fails) throw new IOException("disk full");
            return data;
        }

        public byte[] Decode(byte[] data) => data;
    }

    private string             _dir;
    private SpyTransform       _spy;
    private SaveFileStorage    _storage;
    private JsonFileSaveService _service;

    [SetUp]
    public void SetUp()
    {
        ResetStatics();
        _dir     = Path.Combine(Application.persistentDataPath, "test_" + Guid.NewGuid().ToString("N"));
        _spy     = new SpyTransform();
        _storage = new SaveFileStorage(_dir, new SaveFileOptions { Transforms = { _spy } });
        _service = new JsonFileSaveService(_storage, null);
        SaveService.SetDefault(_service);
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
    {
        foreach (var type in new[] { typeof(SaveWriteQueue), typeof(SaveStore), typeof(SaveService) })
            type.GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
    }

    private static void Finish(Task task) => Assert.AreEqual(0, Task.WaitAny(new[] { task }, Limit), "The task did not end in time.");

    private static void FinishFailed(Task task)
    {
        Finish(task);
        WaitForTheWorker();
        Assert.IsTrue(task.IsFaulted);
    }

    /// <summary>The worker logs an error after the task has it.</summary>
    private static void WaitForTheWorker()
    {
        var working = typeof(SaveWriteQueue).GetField("_working", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.IsTrue(SpinWait.SpinUntil(() => !(bool)working.GetValue(null), Limit), "The worker did not end in time.");
    }

    private static SaveStoreFlusher Flusher() => UnityEngine.Object.FindAnyObjectByType<SaveStoreFlusher>();

    private int LoadedScore() => _service.TryLoadObject(File1, out Data data) ? data.score : -1;

    private static DataSO MakeSO(string name, int level)
    {
        var so = ScriptableObject.CreateInstance<DataSO>();
        so.name = name; so.level = level;
        return so;
    }

    // ---------- Service ----------

    [Test]
    public void Changes_After_The_Call_Are_Not_Saved()
    {
        var data = new Data { score = 1 };
        var task = SaveService.SaveObjectAsync(data, File1);
        data.score = 99;

        Finish(task);
        Assert.AreEqual(1, LoadedScore());
    }

    [Test]
    public void ScriptableObjects_Round_Trip()
    {
        Finish(SaveService.SaveSOAsync(MakeSO("one", 3), File1));
        var loaded = MakeSO("one", 0);
        SaveService.LoadSO(loaded, File1);
        Assert.AreEqual(3, loaded.level);

        Finish(SaveService.SaveAllSOAsync(new List<ScriptableObject> { MakeSO("a", 1), MakeSO("b", 2) }, "all.json"));
        var a = MakeSO("a", 0);
        var b = MakeSO("b", 0);
        SaveService.LoadAllSO(new List<ScriptableObject> { b, a }, "all.json");
        Assert.AreEqual(1, a.level);
        Assert.AreEqual(2, b.level);
    }

    [Test]
    public void Nothing_To_Save_Gives_A_Completed_Task_And_No_File()
    {
        Assert.IsTrue(SaveService.SaveSOAsync<DataSO>(null, File1).IsCompleted);
        Assert.IsTrue(SaveService.SaveAllSOAsync(new List<ScriptableObject>(), File1).IsCompleted);
        Assert.IsFalse(SaveService.Exists(File1));
    }

    [Test]
    public void Async_And_Sync_Calls_Write_The_Same_Bytes()
    {
        var plain = new JsonFileSaveService(Path.Combine(_dir, "plain"));
        plain.SaveObject(new Data { score = 5 }, "sync.json");
        Finish(plain.SaveObjectAsync(new Data { score = 5 }, "async.json"));

        CollectionAssert.AreEqual(File.ReadAllBytes(plain.Storage.PathOf("sync.json")), File.ReadAllBytes(plain.Storage.PathOf("async.json")));
    }

    [Test]
    public void Transforms_Run_Off_The_Main_Thread()
    {
        Finish(SaveService.SaveObjectAsync(new Data(), File1));
        Assert.AreNotEqual(Thread.CurrentThread.ManagedThreadId, _spy.EncodeThread);
    }

    [Test]
    public void A_Service_Without_The_Interface_Saves_Synchronously()
    {
        var legacy = new LegacyService();
        SaveService.SetDefault(legacy);

        Assert.IsTrue(SaveService.SaveObjectAsync(new Data(), File1).IsCompletedSuccessfully);
        Assert.IsTrue(SaveService.SaveSOAsync(MakeSO("a", 1), File1).IsCompletedSuccessfully);
        Assert.IsTrue(SaveService.SaveAllSOAsync(new List<ScriptableObject> { MakeSO("a", 1) }, File1).IsCompletedSuccessfully);
        Assert.AreEqual(3, legacy.Saves);
    }

    [UnityTest]
    public IEnumerator Await_Continues_On_The_Main_Thread()
    {
        int  main = Thread.CurrentThread.ManagedThreadId, after = 0;
        bool done = false;

        async void Save()
        {
            await SaveService.SaveObjectAsync(new Data { score = 1 }, File1);
            after = Thread.CurrentThread.ManagedThreadId;
            done  = true;
        }

        yield return null;   // UnityTest bodies run inside the player loop, with Unity's synchronization context
        Save();
        for (float end = Time.realtimeSinceStartup + 5f; !done && Time.realtimeSinceStartup < end;) yield return null;

        Assert.IsTrue(done);
        Assert.AreEqual(main, after);
    }

    // ---------- Errors ----------

    [UnityTest]
    public IEnumerator WriteFailed_Arrives_On_The_Main_Thread_Once_With_The_File_Name()
    {
        int    main = Thread.CurrentThread.ManagedThreadId, thread = 0, calls = 0;
        string file = null;
        SaveService.WriteFailed += (name, error) => { file = name; thread = Thread.CurrentThread.ManagedThreadId; calls++; };
        _spy.Fails = true;

        LogAssert.Expect(LogType.Exception, new Regex("disk full"));
        var task = SaveService.SaveObjectAsync(new Data(), File1);
        FinishFailed(task);
        Assert.AreEqual(0, calls, "Never from the worker.");
        yield return null;
        yield return null;

        Assert.IsTrue(task.IsFaulted);
        Assert.AreEqual(1, calls);
        Assert.AreEqual(File1, file);
        Assert.AreEqual(main, thread);
    }

    [UnityTest]
    public IEnumerator A_Failing_Service_Without_The_Interface_Faults_The_Task_And_Reports()
    {
        SaveService.SetDefault(new LegacyService { Fails = true });
        string file = null;
        SaveService.WriteFailed += (name, _) => file = name;

        LogAssert.Expect(LogType.Exception, new Regex("legacy failure"));
        Assert.IsTrue(SaveService.SaveObjectAsync(new Data(), File1).IsFaulted);
        yield return null;
        yield return null;

        Assert.AreEqual(File1, file);
    }

    [Test]
    public void A_Failure_Found_While_Pausing_Is_Reported_Before_Pause_Returns()
    {
        string file = null;
        SaveService.WriteFailed += (name, _) => file = name;
        _spy.Fails = true;

        LogAssert.Expect(LogType.Exception, new Regex("disk full"));
        SaveService.SaveObjectAsync(new Data(), File1);
        Flusher().SendMessage("OnApplicationPause", true);
        WaitForTheWorker();

        Assert.AreEqual(File1, file);
    }

    [Test]
    public void A_Handler_That_Retries_While_Paused_Does_Not_Loop()
    {
        int calls = 0;
        SaveService.WriteFailed += (name, _) => { if (++calls < 20) SaveService.SaveObjectAsync(new Data(), name); };
        _spy.Fails = true;

        LogAssert.ignoreFailingMessages = true;
        try
        {
            SaveService.SaveObjectAsync(new Data(), File1);
            Flusher().SendMessage("OnApplicationPause", true);
            Assert.AreEqual(1, calls, "The retry is reported on the next frame.");
            Flusher().SendMessage("Update");
            Assert.AreEqual(2, calls);
        }
        finally
        {
            WaitForTheWorker();
            LogAssert.ignoreFailingMessages = false;
        }
    }

    [Test]
    public void A_Failed_Flush_On_Pause_Raises_WriteFailed_And_Stays_Dirty()
    {
        SaveStore.Configure(_storage);
        SaveStore.Set("coins", 1);
        string file = null;
        SaveService.WriteFailed += (name, _) => file = name;
        _spy.Fails = true;

        LogAssert.Expect(LogType.Exception, new Regex("disk full"));
        Flusher().SendMessage("OnApplicationPause", true);

        Assert.AreEqual(SaveStore.DefaultFileName, file);
        Assert.IsTrue(SaveStore.Default.IsDirty);
        _spy.Fails = false;
        SaveStore.Flush();
    }

    [Test]
    public void A_Synchronous_Error_Throws_And_Does_Not_Raise_WriteFailed()
    {
        int calls = 0;
        SaveService.WriteFailed += (_, _) => calls++;
        _spy.Fails = true;

        Assert.Throws<IOException>(() => SaveService.SaveObject(new Data(), File1));
        SaveStore.Set("coins", 1);   // creates the flusher
        Flusher().SendMessage("Update");

        Assert.AreEqual(0, calls);
    }

    [Test]
    public void Reset_Clears_WriteFailed_And_AutoFlushInBackground()
    {
        Assert.IsFalse(SaveStore.AutoFlushInBackground);
        SaveStore.AutoFlushInBackground = true;
        int calls = 0;
        SaveService.WriteFailed += (_, _) => calls++;

        ResetStatics();
        SaveService.RaiseWriteFailed(File1, new IOException());

        Assert.IsFalse(SaveStore.AutoFlushInBackground);
        Assert.AreEqual(0, calls);
    }

    // ---------- Pause and quit ----------

    [TestCase("OnApplicationPause")]
    [TestCase("OnApplicationQuit")]
    public void Pause_And_Quit_Leave_A_Pending_Save_On_Disk(string message)
    {
        SaveService.SaveObjectAsync(new Data { score = 1 }, File1);
        SaveService.SaveObjectAsync(new Data { score = 2 }, File1);
        SaveService.SaveObjectAsync(new Data { score = 3 }, "other.json");

        Flusher().SendMessage(message, true);

        Assert.IsTrue(File.Exists(_storage.PathOf(File1)));
        Assert.IsTrue(File.Exists(_storage.PathOf("other.json")));
        Assert.AreEqual(2, LoadedScore());
    }

    // ---------- Store ----------

    [Test]
    public void FlushAsync_Then_Flush_Leaves_The_File_On_Disk()
    {
        var store = new FileSaveStore(_storage, File1);
        store.Set("coins", 1);

        var task = store.FlushAsync();
        Assert.IsFalse(store.IsDirty);
        store.Flush();

        Assert.IsTrue(task.IsCompleted);
        Assert.IsTrue(File.Exists(_storage.PathOf(File1)));
        Assert.AreEqual(1, new FileSaveStore(_storage, File1).Get("coins", 0));
    }

    [Test]
    public void A_Value_Set_After_FlushAsync_Is_Dirty_And_Is_Written_By_The_Next_Flush()
    {
        var store = new FileSaveStore(_storage, File1);
        store.Set("coins", 1);
        store.FlushAsync();
        store.Set("coins", 2);
        Assert.IsTrue(store.IsDirty);

        store.Flush();
        SaveWriteQueue.SettleAll();

        Assert.AreEqual(2, new FileSaveStore(_storage, File1).Get("coins", 0));
    }

    [Test]
    public void A_Failed_FlushAsync_Leaves_The_Store_Dirty_And_The_Next_Flush_Retries()
    {
        var store = new FileSaveStore(_storage, File1);
        store.Set("coins", 1);
        _spy.Fails = true;

        LogAssert.Expect(LogType.Exception, new Regex("disk full"));
        FinishFailed(store.FlushAsync());
        Assert.IsTrue(store.IsDirty);

        _spy.Fails = false;
        store.Flush();
        Assert.IsFalse(store.IsDirty);
        Assert.AreEqual(1, new FileSaveStore(_storage, File1).Get("coins", 0));
    }

    [Test]
    public void Flush_Throws_When_The_Pending_Write_Fails_Again()
    {
        var store = new FileSaveStore(_storage, File1);
        store.Set("coins", 1);
        _spy.Fails = true;

        LogAssert.Expect(LogType.Exception, new Regex("disk full"));
        store.FlushAsync();
        Assert.Throws<IOException>(() => store.Flush());
        WaitForTheWorker();

        Assert.IsTrue(store.IsDirty);
    }

    [Test]
    public void Reload_Sees_A_Pending_Flush()
    {
        var store = new FileSaveStore(_storage, File1);
        store.Set("coins", 1);
        store.FlushAsync();
        store.Set("coins", 2);

        store.Reload();

        Assert.AreEqual(1, store.Get("coins", 0));
        Assert.IsFalse(store.IsDirty);
    }

    [Test]
    public void SaveStore_FlushAsync_Writes_The_Default_Store()
    {
        SaveStore.Configure(_storage);
        SaveStore.Set("coins", 1);

        Finish(SaveStore.FlushAsync());

        Assert.IsFalse(SaveStore.Default.IsDirty);
        Assert.IsTrue(File.Exists(_storage.PathOf(SaveStore.DefaultFileName)));
        Assert.IsTrue(SaveStore.FlushAsync().IsCompleted, "Clean: nothing to do.");
    }

    [Test]
    public void Configure_Finishes_Pending_Writes_First()
    {
        SaveStore.Configure(_storage);
        SaveStore.Set("coins", 1);
        var task = SaveStore.FlushAsync();

        SaveStore.Configure(_storage);

        Assert.IsTrue(task.IsCompleted);
        Assert.AreEqual(1, SaveStore.Get("coins", 0));
    }

    [UnityTest]
    public IEnumerator AutoFlushInBackground_Writes_On_The_Worker()
    {
        SaveStore.Configure(_storage);
        SaveStore.AutoFlushInterval     = 0.05f;
        SaveStore.AutoFlushInBackground = true;
        SaveStore.Set("coins", 1);

        yield return new WaitForSecondsRealtime(0.3f);

        Assert.IsFalse(SaveStore.Default.IsDirty);
        SaveWriteQueue.SettleAll();
        Assert.IsTrue(File.Exists(_storage.PathOf(SaveStore.DefaultFileName)));
        Assert.AreNotEqual(Thread.CurrentThread.ManagedThreadId, _spy.EncodeThread);
    }
}
