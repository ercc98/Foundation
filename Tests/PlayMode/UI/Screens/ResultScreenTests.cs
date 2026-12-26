using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ErccDev.Foundation.Core.Haptics;
using ErccDev.Foundation.UI.Screens;
using ErccDev.Foundation.UI.UGUI;

public class ResultScreenTests
{
    private class FakeHaptics : IHapticsService, IHapticPresetService
    {
        public int Wins;
        public void Vibrate() { }
        public void Play(HapticPreset preset) { if (preset == HapticPreset.Success) Wins++; }
    }

    private readonly ScreenTestScene _scene = new();
    private FakeHaptics _haptics;
    private IHapticsService _previous;
    private bool _vibration;
    private ScreenNavigator _navigator;
    private ResultScreen _screen;
    private UiTheme _theme;

    [SetUp]
    public void SetUp()
    {
        _previous  = HapticsService.Default;
        _vibration = HapticsService.Enabled;
        HapticsService.SetDefault(_haptics = new FakeHaptics());
        HapticsService.Enabled = true;

        _theme = _scene.Make<UiTheme>();
        _theme.palette = _scene.Make<UiPalette>();
        _theme.palette.Set(UiColorToken.Best, Color.yellow);
        _theme.palette.Set(UiColorToken.BestInk, Color.black);

        var canvas = _scene.Canvas();
        canvas.gameObject.AddComponent<UiThemeProvider>().Theme = _theme;
        _navigator = _scene.Node("navigator").AddComponent<ScreenNavigator>();
        _navigator.Push(_scene.Node("run", canvas).AddComponent<UiScreen>());

        var go = _scene.Node("results", canvas);
        go.SetActive(false);
        _screen       = go.AddComponent<ResultScreen>();
        _screen.title = _scene.Text(go.transform);
        _screen.stats = new[] { Stat(go.transform), Stat(go.transform), Stat(go.transform) };
        _screen.rule   = _scene.Text(go.transform);
        _screen.earned = _scene.Text(go.transform);
        _screen.reward      = _scene.Node("reward", go.transform);
        _screen.rewardTitle = _scene.Text(_screen.reward.transform);
        _screen.rewardText  = _scene.Text(_screen.reward.transform);
        _screen.rewardIcon  = _scene.Image(_screen.reward.transform);
        _screen.replay  = _scene.Button(go.transform);
        _screen.context = _scene.Button(go.transform);
        _screen.menu    = _scene.Button(go.transform);
    }

    [TearDown]
    public void TearDown()
    {
        HapticsService.SetDefault(_previous);
        HapticsService.Enabled = _vibration;
        _scene.Clear();
    }

    private ResultStatView Stat(Transform parent)
    {
        var root  = _scene.Node("stat", parent);
        var back  = _scene.Image(root.transform);
        var label = _scene.Text(root.transform, "label");
        var note  = _scene.Text(root.transform, "note");
        var value = _scene.Text(root.transform, "value");
        return new ResultStatView
        {
            root = root, back = back, label = label, note = note,
            value = value.gameObject.AddComponent<UiCounter>(), inks = new Graphic[] { label, value, note }
        };
    }

    private static ResultData Data(params ResultStat[] stats) => new() { title = "Done", stats = stats };

    private static ResultStat Stat(string label, float value, bool best = false)
        => new() { label = label, value = value, isBest = best };

    private void Open(ResultData data)
    {
        _screen.Show(data);
        _navigator.Push(_screen);
    }

    private static string Value(ResultStatView view) => view.value.GetComponent<TMPro.TMP_Text>().text;

    // Past the counters.
    private static IEnumerator Counted()
    {
        for (float time = 0f; time < 1.1f;)
        {
            yield return null;
            time += Mathf.Min(Time.unscaledDeltaTime, .05f);
        }
    }

    [UnityTest]
    public IEnumerator Shows_Up_To_Three_Stats()
    {
        Open(Data(Stat("A", 1), new ResultStat { label = "B", value = 2, format = "{0:0} m", note = "new" }));
        yield return Counted();

        Assert.AreEqual("Done", _screen.title.text);
        Assert.IsTrue(_screen.stats[1].root.activeSelf);
        Assert.IsFalse(_screen.stats[2].root.activeSelf);
        Assert.AreEqual("B", _screen.stats[1].label.text);
        Assert.AreEqual("2 m", Value(_screen.stats[1]));
        Assert.AreEqual("new", _screen.stats[1].note.text);
        Assert.IsFalse(_screen.stats[0].note.gameObject.activeSelf);

        Assert.DoesNotThrow(() => _screen.Show(Data(Stat("A", 1), Stat("B", 2), Stat("C", 3), Stat("D", 4))));
    }

    [Test]
    public void The_Rule_Hides_With_What_Is_Behind_It()
    {
        var back = _scene.Node("strip", _screen.transform);
        _screen.rule.transform.SetParent(back.transform, false);
        _screen.ruleRoot = back;

        Open(new ResultData { title = "t" });
        Assert.IsFalse(back.activeSelf);

        _screen.Show(new ResultData { title = "t", rule = "One per record" });
        Assert.IsTrue(back.activeSelf);
    }

    [Test]
    public void Hides_The_Reward_When_Empty()
    {
        Open(Data());

        Assert.IsFalse(_screen.reward.activeSelf);
        Assert.IsFalse(_screen.rule.gameObject.activeSelf);
        Assert.IsFalse(_screen.earned.gameObject.activeSelf);
    }

    [Test]
    public void Shows_The_Reward_The_Rule_And_The_Coins()
    {
        var icon = _scene.Sprite();

        Open(new ResultData { rule = "One per record", earned = "+85", rewardTitle = "New", rewardText = "Skin", rewardIcon = icon });

        Assert.IsTrue(_screen.reward.activeSelf);
        Assert.AreEqual("New", _screen.rewardTitle.text);
        Assert.AreEqual("Skin", _screen.rewardText.text);
        Assert.AreSame(icon, _screen.rewardIcon.sprite);
        Assert.AreEqual("One per record", _screen.rule.text);
        Assert.AreEqual("+85", _screen.earned.text);
    }

    [Test]
    public void A_Best_Row_Is_Painted_And_Wins()
    {
        Open(Data(Stat("A", 1), Stat("B", 2, true)));

        Assert.AreEqual(Color.yellow, _screen.stats[1].back.color);
        Assert.AreEqual(Color.black, _screen.stats[1].label.color);
        Assert.AreNotEqual(Color.yellow, _screen.stats[0].back.color);
        Assert.AreEqual(1, _haptics.Wins);
    }

    [Test]
    public void No_Best_Row_No_Win_Cue()
    {
        Open(Data(Stat("A", 1)));

        Assert.AreEqual(0, _haptics.Wins);
    }

    [Test]
    public void Uncovering_It_Does_Not_Play_Again()
    {
        Open(Data(Stat("A", 1, true)));
        var next = _scene.Node("next", _screen.transform.parent).AddComponent<UiScreen>();

        _navigator.Push(next);
        _navigator.Back();
        Assert.AreEqual(1, _haptics.Wins);

        _screen.Show(Data(Stat("A", 2, true)));
        Assert.AreEqual(2, _haptics.Wins);
    }

    [Test]
    public void Buttons_Work_While_Counters_Run()
    {
        int replays = 0, menus = 0, extras = 0;
        _screen.onReplay.AddListener(() => replays++);
        _screen.onMenu.AddListener(() => menus++);
        _screen.onContext.AddListener(() => extras++);
        Open(Data(Stat("A", 1000)));

        _screen.replay.onClick.Invoke();
        _screen.menu.onClick.Invoke();
        _screen.context.onClick.Invoke();

        Assert.AreEqual((1, 1, 1), (replays, menus, extras));
        Assert.IsTrue(_screen.replay.IsInteractable());
    }

    [UnityTest]
    public IEnumerator Showing_Again_Clears_The_Previous_Result()
    {
        Open(new ResultData
        {
            title = "First", rule = "r", earned = "+1", rewardTitle = "t",
            stats = new[] { new ResultStat { label = "A", value = 5, note = "n", isBest = true }, Stat("B", 6) }
        });
        var back = _screen.stats[0].back;

        _screen.Show(Data(Stat("C", 7)));
        yield return Counted();

        Assert.AreEqual("C", _screen.stats[0].label.text);
        Assert.AreEqual("7", Value(_screen.stats[0]));
        Assert.AreNotEqual(Color.yellow, back.color);
        Assert.AreEqual(Color.white, _screen.stats[0].label.color);
        Assert.IsFalse(_screen.stats[0].note.gameObject.activeSelf);
        Assert.IsFalse(_screen.stats[1].root.activeSelf);
        Assert.IsFalse(_screen.reward.activeSelf);
        Assert.IsFalse(_screen.rule.gameObject.activeSelf);
        Assert.IsFalse(_screen.earned.gameObject.activeSelf);
    }
}
