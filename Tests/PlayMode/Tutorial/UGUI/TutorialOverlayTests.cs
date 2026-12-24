using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using ErccDev.Foundation.Core.Tutorial;
using ErccDev.Foundation.Core.Tutorial.UGUI;
using Is = UnityEngine.TestTools.Constraints.Is;

/// <summary>The overlay: the hole and what it blocks, following the target, the text, the hand and the skip button.</summary>
public class TutorialOverlayTests
{
    private readonly TutorialScene _scene = new();
    private RectTransform   _canvas, _frame, _bubble;
    private TutorialDimmer  _dimmer;
    private TutorialHand    _hand;
    private TMP_Text        _label;
    private Button          _skip;
    private TutorialOverlay _overlay;
    private UGUITestRunner  _runner;

    private class Provider : ITutorialTextProvider
    {
        public string Text = "uno";
        public string GetText(string key, string fallback) => Text;
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        TutorialText.SetProvider(null);
        _scene.Clear();
    }

    private GameObject Part(string name, Transform parent, params System.Type[] components)
    {
        var go = new GameObject(name, components);
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void Bind(object target, string field, object value)
        => typeof(TutorialOverlay).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

    private void Build(bool withLabel = true)
    {
        _canvas = _scene.Canvas();

        _dimmer = Part("dimmer", _canvas, typeof(RectTransform), typeof(TutorialDimmer)).GetComponent<TutorialDimmer>();
        var full = _dimmer.rectTransform;
        full.anchorMin = Vector2.zero; full.anchorMax = Vector2.one; full.offsetMin = full.offsetMax = Vector2.zero;

        _frame  = (RectTransform)Part("frame", _canvas, typeof(RectTransform)).transform;
        _bubble = (RectTransform)Part("bubble", _canvas, typeof(RectTransform)).transform;
        _bubble.sizeDelta = new Vector2(200f, 80f);
        _label  = withLabel ? Part("label", _bubble, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>() : null;
        _hand   = Part("hand", _canvas, typeof(RectTransform), typeof(TutorialHand)).GetComponent<TutorialHand>();
        _skip   = Part("skip", _canvas, typeof(RectTransform), typeof(Button)).GetComponent<Button>();

        var go = _scene.Track(new GameObject("overlay"));
        go.SetActive(false);
        _overlay = go.AddComponent<TutorialOverlay>();
        Bind(_overlay, "dimmer", _dimmer);
        Bind(_overlay, "frame", _frame);
        Bind(_overlay, "bubble", _bubble);
        Bind(_overlay, "label", _label);
        Bind(_overlay, "hand", _hand);
        Bind(_overlay, "skipButton", _skip);
        _runner = _scene.Runner(_overlay, false);
        Bind(_overlay, "runner", _runner);
        go.SetActive(true);
    }

    private TutorialStep Run(TutorialStep step, params TutorialStep[] more)
    {
        var steps = new TutorialStep[more.Length + 1];
        steps[0] = step;
        more.CopyTo(steps, 1);
        _runner.Setup(new System.Collections.Generic.List<TutorialStep>(steps), _overlay);
        _runner.StartTutorial();
        Canvas.ForceUpdateCanvases();
        _overlay.Layout();
        return step;
    }

    private TutorialTarget Target(string id, float x = 200f, float y = 150f) => _scene.UITarget(id, _canvas, new Vector2(x, y));

    private static Vector2 CenterOf(TutorialTarget target)
    {
        Assert.IsTrue(target.TryGetScreenRect(out var rect));
        return rect.center;
    }

    private bool Blocks(Vector2 screenPoint) => _dimmer.enabled && _dimmer.IsRaycastLocationValid(screenPoint, null);

    [Test]
    public void Taps_Pass_Through_The_Hole_And_Are_Blocked_Outside()
    {
        Build();
        var target = Target("a");
        Run(_scene.Step("a"));

        Assert.IsFalse(_dimmer.IsRaycastLocationValid(CenterOf(target), null));
        Assert.IsTrue(_dimmer.IsRaycastLocationValid(CenterOf(target) + new Vector2(300f, 0f), null));
        Assert.IsTrue(_dimmer.raycastTarget);
        Assert.IsTrue(_frame.gameObject.activeSelf);
    }

    [Test]
    public void No_Target_Means_No_Dimming_And_No_Blocking()
    {
        Build();
        var step = _scene.Step("");
        step.condition  = _scene.Make<NeverCondition>();
        step.handMotion = TutorialHandMotion.SwipeLeft;
        Run(step);

        Assert.IsFalse(_dimmer.enabled);
        Assert.IsFalse(Blocks(Vector2.one));
        Assert.IsFalse(_frame.gameObject.activeSelf);
        Assert.IsTrue(_hand.gameObject.activeSelf, "a swipe still shows");
        Assert.IsTrue(_bubble.gameObject.activeSelf);
    }

    [Test]
    public void A_Missing_Target_Never_Blocks_And_The_Hole_Appears_When_It_Registers()
    {
        Build();
        _overlay.missingTargetWarningDelay = 0f;
        var step = _scene.Step("late");
        step.handMotion = TutorialHandMotion.Tap;
        LogAssert.Expect(LogType.Warning, new Regex("'late'"));
        Run(step);

        Assert.IsFalse(Blocks(Vector2.one));
        Assert.IsFalse(_hand.gameObject.activeSelf);
        Assert.IsTrue(_bubble.gameObject.activeSelf);

        var target = Target("late");
        Canvas.ForceUpdateCanvases();
        _overlay.Layout();

        Assert.IsTrue(_dimmer.Hole.HasValue);
        Assert.IsTrue(_hand.gameObject.activeSelf);

        Object.DestroyImmediate(target.gameObject);
        _overlay.Layout();

        Assert.IsFalse(Blocks(Vector2.one));
    }

    [Test]
    public void A_Target_Off_Screen_Never_Blocks()
    {
        Build();
        _overlay.missingTargetWarningDelay = 0f;
        Target("a", -500f, 150f);
        LogAssert.Expect(LogType.Warning, new Regex("'a'"));
        Run(_scene.Step("a"));

        Assert.IsFalse(Blocks(Vector2.one));
        Assert.IsFalse(_frame.gameObject.activeSelf);
    }

    [Test]
    public void Ending_The_Runner_Mid_Step_Hides_The_Overlay()
    {
        Build();
        Target("a");
        Run(_scene.Step("a"));

        _runner.End();

        Assert.IsFalse(_dimmer.enabled);
        Assert.IsFalse(_bubble.gameObject.activeSelf);
    }

    [Test]
    public void Enabling_The_Overlay_Again_Reads_The_Text_Again()
    {
        Build();
        var provider = new Provider();
        TutorialText.SetProvider(provider);
        var step = _scene.Step("a");
        step.textKey = "k";
        Run(step);

        _overlay.enabled = false;
        provider.Text    = "dos";
        _overlay.enabled = true;

        Assert.AreEqual("dos", _label.text);
    }

    [Test]
    public void Without_A_Dimmer_The_Other_Parts_Still_Follow_The_Target()
    {
        Build();
        Bind(_overlay, "dimmer", null);
        var target = Target("a");
        var step   = _scene.Step("a");
        step.handMotion = TutorialHandMotion.Tap;
        Run(step);

        Assert.IsTrue(_hand.gameObject.activeSelf);
        Assert.IsTrue(_frame.gameObject.activeSelf);
        Assert.AreEqual(CenterOf(target).x, _frame.position.x, 0.5f);
        Assert.AreEqual(CenterOf(target).x, _bubble.position.x, Screen.width * 0.5f);
        Assert.AreNotEqual(Vector3.zero, _bubble.position);
    }

    [Test]
    public void The_Hole_Follows_A_Moving_Target()
    {
        Build();
        var target = Target("a");
        Run(_scene.Step("a"));
        var before = _dimmer.Hole.Value;

        ((RectTransform)target.transform).anchoredPosition += new Vector2(80f, 40f);
        _overlay.Layout();

        Assert.AreEqual(before.center + new Vector2(80f, 40f), _dimmer.Hole.Value.center);
    }

    [Test]
    public void The_Hole_Is_The_Target_Plus_The_Padding()
    {
        Build();
        Target("a");
        Run(_scene.Step("a"));

        Assert.AreEqual(132f, _dimmer.Hole.Value.width, 0.01f);
        Assert.AreEqual(92f, _dimmer.Hole.Value.height, 0.01f);
        Assert.AreEqual(_dimmer.Hole.Value.size, _frame.sizeDelta);
    }

    [UnityTest]
    public IEnumerator The_Hand_Moves_While_Time_Is_Stopped()
    {
        Build();
        var step = _scene.Step("");
        step.condition  = _scene.Make<NeverCondition>();
        step.handMotion = TutorialHandMotion.SwipeRight;
        Time.timeScale = 0f;
        Run(step);
        yield return null;
        var before = _hand.transform.localPosition;

        yield return new WaitForSecondsRealtime(0.3f);

        Assert.AreNotEqual(before, _hand.transform.localPosition);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void The_Skip_Button_Follows_Skippable(bool skippable)
    {
        Build();
        Target("a");
        var step = _scene.Step("a");
        step.skippable = skippable;
        Run(step, _scene.Step("b"));

        Assert.AreEqual(skippable, _skip.gameObject.activeSelf);
    }

    [Test]
    public void The_Skip_Button_Moves_To_The_Next_Step()
    {
        Build();
        Target("a");
        var next = _scene.Step("b");
        Run(_scene.Step("a"), next);

        _skip.onClick.Invoke();

        Assert.AreSame(next, _runner.CurrentStep);
    }

    [Test]
    public void The_Text_Updates_On_Refresh()
    {
        Build();
        var provider = new Provider();
        TutorialText.SetProvider(provider);
        var step = _scene.Step("a");
        step.textKey = "k";
        Run(step);
        Assert.AreEqual("uno", _label.text);

        provider.Text = "dos";
        TutorialText.Refresh();

        Assert.AreEqual("dos", _label.text);
    }

    [Test]
    public void Hide_Clears_Everything()
    {
        Build();
        Target("a");
        var step = _scene.Step("a");
        step.handMotion = TutorialHandMotion.Tap;
        Run(step);

        _overlay.Hide();

        Assert.IsFalse(_dimmer.enabled);
        Assert.IsNull(_dimmer.Hole);
        foreach (var part in new Component[] { _frame, _bubble, _hand, _skip })
            Assert.IsFalse(part.gameObject.activeSelf, part.name);
    }

    [Test]
    public void A_Null_Label_Does_Not_Throw()
    {
        Build(withLabel: false);
        Target("a");

        Assert.DoesNotThrow(() => { Run(_scene.Step("a")); TutorialText.Refresh(); _overlay.Hide(); });
    }

    [Test]
    public void A_Still_Target_Allocates_Nothing_Per_Frame()
    {
        Build();
        Target("a");
        var step = _scene.Step("a");
        step.handMotion = TutorialHandMotion.Tap;
        Run(step);
        _overlay.Layout();

        Assert.That(() => _overlay.Layout(), Is.Not.AllocatingGCMemory());
    }
}

internal class NeverCondition : TutorialCondition
{
    public override void Initialize(ErccDev.Foundation.Core.Services.IServiceContext context) { }
    public override bool IsCompleted() => false;
    public override void Cleanup() { }
}
