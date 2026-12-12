using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Loader;

public class SceneLoadEventsTests
{
    private class EventsSceneLoader : SceneLoader
    {
        public IEnumerator CallLoadByName(string name) => base.LoadSceneCoroutine(name, false);
        public void ForceLoading(bool value)           => IsLoading = value;
    }

    private GameObject _go;
    private EventsSceneLoader _loader;
    private readonly List<string> _log = new();

    [SetUp]
    public void SetUp()
    {
        _log.Clear();                                           // NUnit reuses the fixture instance
        _go = new GameObject("SceneLoader_Events");
        _loader = _go.AddComponent<EventsSceneLoader>();
        _loader.LoadStarted   += () => _log.Add("started");
        _loader.Progress      += p => _log.Add($"progress:{p}");
        _loader.LoadCompleted += () => _log.Add("completed");
    }

    [TearDown]
    public void TearDown() { if (_go) Object.DestroyImmediate(_go); }

    [Test]
    public void SceneLoader_Exposes_ISceneLoadEvents()
        => Assert.IsInstanceOf<ISceneLoadEvents>(_loader);

    [UnityTest]
    public IEnumerator Load_Raises_Started_Then_Full_Progress_Then_Completed_Even_When_It_Fails()
    {
        LogAssert.Expect(LogType.Error, new Regex("TestScene_DoesNotExist"));

        yield return _loader.CallLoadByName("TestScene_DoesNotExist");   // invalid scene: AsyncOperation is null

        CollectionAssert.AreEqual(new[] { "started", "progress:1", "completed" }, _log);
        Assert.IsFalse(_loader.IsLoading, "IsLoading must be cleared before LoadCompleted so a handler can chain a load.");
    }

    [UnityTest]
    public IEnumerator Ignored_Request_Raises_Nothing()
    {
        _loader.ForceLoading(true);
        LogAssert.Expect(LogType.Warning, new Regex("TestScene_DoesNotExist"));

        yield return _loader.CallLoadByName("TestScene_DoesNotExist");

        Assert.IsEmpty(_log);
        _loader.ForceLoading(false);
    }

    [UnityTest]
    public IEnumerator A_Throwing_Subscriber_Does_Not_Stop_Later_Subscribers()
    {
        var other = new List<string>();
        _loader.LoadCompleted += () => throw new System.InvalidOperationException("boom");
        _loader.LoadCompleted += () => other.Add("late");        // subscribed after the thrower
        _loader.Progress      += _ => throw new System.InvalidOperationException("boom");
        _loader.Progress      += p => other.Add("late-progress");
        LogAssert.Expect(LogType.Error, new Regex("TestScene_DoesNotExist"));
        LogAssert.Expect(LogType.Exception, new Regex("boom"));   // Progress
        LogAssert.Expect(LogType.Exception, new Regex("boom"));   // LoadCompleted

        yield return _loader.CallLoadByName("TestScene_DoesNotExist");

        CollectionAssert.AreEqual(new[] { "late-progress", "late" }, other);
    }

    [UnityTest]
    public IEnumerator A_Throwing_Subscriber_Does_Not_Break_The_Load()
    {
        _loader.LoadStarted += () => throw new System.InvalidOperationException("boom");
        LogAssert.Expect(LogType.Exception, new Regex("boom"));
        LogAssert.Expect(LogType.Error, new Regex("TestScene_DoesNotExist"));

        yield return _loader.CallLoadByName("TestScene_DoesNotExist");

        Assert.IsFalse(_loader.IsLoading);
        CollectionAssert.Contains(_log, "completed");
    }
}
