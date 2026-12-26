using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Loader;
using ErccDev.Foundation.Loader.UGUI;
using ErccDev.Foundation.UI.UGUI;
using Object = UnityEngine.Object;

public class CurtainSceneLoaderTests
{
    /// <summary>A curtain that waits to be told it is closed or open.</summary>
    private class FakeCurtain : UiCurtain
    {
        public Action covered, opened;
        public int covers, opens;

        public override void Cover(Vector2 screenPoint, Action done) { covers++; covered = done; }
        public override void Open(Action done)                       { opens++;  opened = done; }
    }

    /// <summary>Loads nothing: the load lasts until <see cref="finish"/>. With <see cref="real"/> it is the base one.</summary>
    private class FakeLoader : CurtainSceneLoader
    {
        public readonly List<string> loads = new();
        public bool finish = true, real;

        protected override IEnumerator LoadSceneCoroutine(string sceneName, bool additive = false)
        {
            loads.Add(sceneName);
            if (real)
            {
                yield return base.LoadSceneCoroutine(sceneName, additive);
                yield break;
            }

            IsLoading = true;
            while (!finish) yield return null;
            IsLoading = false;
        }
    }

    private readonly List<Object> _spawned = new();
    private FakeLoader _loader;
    private UiTheme _theme;
    private FakeCurtain _template;
    private bool _reduced;

    [SetUp]
    public void SetUp()
    {
        _reduced = UiMotionSettings.Reduced;
        UiMotionSettings.Reduced = false;

        _template = new GameObject("curtain", typeof(RectTransform)).AddComponent<FakeCurtain>();
        _spawned.Add(_template.gameObject);
        _theme = ScriptableObject.CreateInstance<UiTheme>();
        _theme.curtain = _template;
        _spawned.Add(_theme);

        var go = new GameObject("loader");
        _spawned.Add(go);
        go.AddComponent<UiThemeProvider>().Theme = _theme;
        _loader = go.AddComponent<FakeLoader>();
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        UiMotionSettings.Reduced = _reduced;
        foreach (var o in _spawned) if (o) Object.DestroyImmediate(o);
        _spawned.Clear();
    }

    private FakeCurtain Curtain => (FakeCurtain)_loader.Curtain;

    private static IEnumerator Frames(int count)
    {
        for (int i = 0; i < count; i++) yield return null;
    }

    [UnityTest]
    public IEnumerator Load_Starts_Only_When_Covered()
    {
        _loader.LoadSceneAsync("Level");
        yield return Frames(2);
        Assert.IsEmpty(_loader.loads);

        Curtain.covered();
        yield return Frames(1);

        CollectionAssert.AreEqual(new[] { "Level" }, _loader.loads);
    }

    [UnityTest]
    public IEnumerator Curtain_Opens_After_The_Load_And_Then_Hides()
    {
        _loader.finish = false;
        _loader.LoadSceneAsync("Level");
        Curtain.covered();
        yield return Frames(4);
        Assert.AreEqual(0, Curtain.opens);

        _loader.finish = true;
        yield return Frames(5);
        Assert.AreEqual(1, Curtain.opens);
        Assert.IsTrue(Curtain.gameObject.activeSelf);

        Curtain.opened();
        yield return Frames(2);
        Assert.IsFalse(Curtain.gameObject.activeSelf);
    }

    [UnityTest]
    public IEnumerator Second_Request_While_Covering_Is_Ignored()
    {
        _loader.LoadSceneAsync("Level");
        LogAssert.Expect(LogType.Warning, new Regex("'Other' ignored"));

        _loader.LoadSceneAsync("Other");
        Curtain.covered();
        yield return Frames(2);

        CollectionAssert.AreEqual(new[] { "Level" }, _loader.loads);
        Assert.AreEqual(1, Curtain.covers);
    }

    [UnityTest]
    public IEnumerator Request_While_Opening_Covers_Again()
    {
        _loader.LoadSceneAsync("Level");
        Curtain.covered();
        yield return Frames(5);
        Assert.AreEqual(1, Curtain.opens);

        _loader.LoadSceneAsync("Other");
        Assert.AreEqual(2, Curtain.covers);
        Curtain.covered();
        yield return Frames(2);

        CollectionAssert.AreEqual(new[] { "Level", "Other" }, _loader.loads);
    }

    [UnityTest]
    public IEnumerator A_Second_Cover_Leaves_No_Wait_Behind()
    {
        _loader.LoadSceneAsync("Level");
        Curtain.covered();
        yield return Frames(5);

        _loader.LoadSceneAsync("Other");   // the first opening never answers: its wait goes with it
        Curtain.covered();
        yield return Frames(5);
        Curtain.opened();

        yield return new WaitForSecondsRealtime(4f);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator Keys_Are_Held_While_Covering_And_Loading()
    {
        _loader.finish = false;
        _loader.LoadSceneAsync("Level");
        Assert.AreEqual(1, ScreenNavigator.InputHolds);
        Curtain.covered();
        yield return Frames(2);
        Assert.AreEqual(1, ScreenNavigator.InputHolds);

        _loader.finish = true;
        yield return Frames(5);
        Assert.AreEqual(0, ScreenNavigator.InputHolds);
    }

    [UnityTest]
    public IEnumerator Curtain_Opens_When_The_Load_Fails()
    {
        _loader.real = true;
        LogAssert.Expect(LogType.Error, new Regex("TestScene_DoesNotExist"));

        _loader.LoadSceneAsync("TestScene_DoesNotExist");
        Curtain.covered();
        yield return Frames(6);

        Assert.AreEqual(1, Curtain.opens);
    }

    [UnityTest]
    public IEnumerator Additive_Load_Has_No_Curtain()
    {
        _loader.LoadSceneAsync("Extra", true);
        yield return Frames(1);

        CollectionAssert.AreEqual(new[] { "Extra" }, _loader.loads);
        Assert.IsNull(_loader.Curtain);
    }

    [UnityTest]
    public IEnumerator Reduced_Motion_Loads_Without_Waiting()
    {
        UiMotionSettings.Reduced = true;
        _theme.curtain = null;

        _loader.LoadSceneAsync("Level");

        CollectionAssert.AreEqual(new[] { "Level" }, _loader.loads);
        yield return Frames(5);
        Assert.IsFalse(_loader.Curtain.gameObject.activeSelf);
    }

    [UnityTest]
    public IEnumerator Works_With_TimeScale_Zero()
    {
        _theme.curtain = null;
        Time.timeScale = 0f;

        _loader.LoadSceneAsync("Level");
        for (float time = 0f; time < 1.5f; time += Mathf.Min(Time.unscaledDeltaTime, .05f)) yield return null;

        CollectionAssert.AreEqual(new[] { "Level" }, _loader.loads);
        Assert.IsFalse(_loader.Curtain.gameObject.activeSelf);
    }

    [Test]
    public void Uses_The_Curtain_Of_The_Theme()
    {
        _loader.LoadSceneAsync("Level");

        Assert.IsInstanceOf<FakeCurtain>(_loader.Curtain);
        Assert.AreNotSame(_template, _loader.Curtain);
        Assert.AreSame(_loader.transform, _loader.Curtain.transform.parent);
    }

    [Test]
    public void Without_One_In_The_Theme_It_Grows()
    {
        _theme.curtain = null;

        _loader.LoadSceneAsync("Level");

        Assert.IsInstanceOf<GrowCurtain>(_loader.Curtain);
    }

    [UnityTest]
    public IEnumerator A_Disabled_Loader_Takes_The_Curtain_Away()
    {
        _loader.LoadSceneAsync("Level");
        _loader.enabled = false;
        yield return Frames(1);

        Assert.IsFalse(Curtain.gameObject.activeSelf);
        Assert.AreEqual(0, ScreenNavigator.InputHolds);
    }
}
