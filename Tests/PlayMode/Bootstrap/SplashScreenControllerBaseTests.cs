using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Bootstrap;
using ErccDev.Foundation.Loader;

public class SplashScreenControllerBaseTests
{
    private class RecordingLoader : SceneLoader
    {
        public readonly List<string> Loaded = new();
        public override void LoadSceneAsync(string sceneName, bool additive = false) => Loaded.Add(sceneName);
    }

    private class TestSplash : SplashScreenControllerBase
    {
        public void CallLoadNow() => LoadNow();
    }

    private GameObject _splashGo, _loaderGo;

    [SetUp]
    public void SetUp()
    {
        typeof(SceneLoader).GetProperty("Instance").SetValue(null, null);
    }

    [TearDown]
    public void TearDown()
    {
        if (_splashGo) Object.DestroyImmediate(_splashGo);
        if (_loaderGo) Object.DestroyImmediate(_loaderGo);
        typeof(SceneLoader).GetProperty("Instance").SetValue(null, null);
    }

    private TestSplash MakeSplash(string scene)
    {
        _splashGo = new GameObject("splash");
        var s = _splashGo.AddComponent<TestSplash>();   // RequireComponent adds the VideoPlayer
        typeof(SplashScreenControllerBase)
            .GetField("nextSceneName", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(s, scene);
        return s;
    }

    [Test]
    public void LoadNow_Uses_The_SceneLoader_Singleton()
    {
        _loaderGo = new GameObject("loader");
        var loader = _loaderGo.AddComponent<RecordingLoader>();
        Assert.AreSame(loader, SceneLoader.Instance);

        MakeSplash("Next").CallLoadNow();

        CollectionAssert.AreEqual(new[] { "Next" }, loader.Loaded);
    }

    [Test]
    public void LoadNow_Falls_Back_To_SceneManager_When_The_Loader_Is_Gone()
    {
        _loaderGo = new GameObject("loader");
        _loaderGo.AddComponent<RecordingLoader>();
        Object.DestroyImmediate(_loaderGo);              // Instance now points at a destroyed object

        var splash = MakeSplash("NoSuchScene_Phase2");
        LogAssert.Expect(LogType.Error, new Regex("NoSuchScene_Phase2"));

        Assert.DoesNotThrow(() => splash.CallLoadNow());
    }
}
