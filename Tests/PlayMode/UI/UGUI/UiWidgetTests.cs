using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;

public class UiWidgetTests : InputTestFixture
{
    private readonly UiTestScene _scene = new();
    private bool _reduced;

    public override void Setup()
    {
        base.Setup();
        _reduced = UiMotionSettings.Reduced;
        UiMotionSettings.Reduced = false;
    }

    public override void TearDown()
    {
        UiMotionSettings.Reduced = _reduced;
        _scene.Clear();
        base.TearDown();
    }

    private TextMeshProUGUI Text(Transform parent = null) => _scene.Node("text", parent).AddComponent<TextMeshProUGUI>();

    private UiCounter Counter()
    {
        var counter = Text(_scene.Canvas()).gameObject.AddComponent<UiCounter>();
        return counter;
    }

    [UnityTest]
    public IEnumerator Counter_Ends_On_The_Exact_Value()
    {
        var counter = Counter();
        counter.Play(1234.5f, "{0:0.0}");
        yield return UiTestScene.Wait(1.3f);

        Assert.AreEqual(string.Format(System.Globalization.CultureInfo.CurrentCulture, "{0:0.0}", 1234.5f), counter.GetComponent<TMP_Text>().text);
    }

    [UnityTest]
    public IEnumerator Second_Play_Replaces_The_First()
    {
        var counter = Counter();
        counter.Play(1000f);
        yield return null;
        counter.Play(7f);
        yield return UiTestScene.Wait(1.3f);

        Assert.AreEqual("7", counter.GetComponent<TMP_Text>().text);
    }

    [Test]
    public void Stars_Clamp_The_Count()
    {
        UiMotionSettings.Reduced = true;
        var stars = _scene.Node("stars", _scene.Canvas()).AddComponent<UiStars>();
        stars.marks = new Image[3];
        for (int i = 0; i < 3; i++) stars.marks[i] = _scene.Node("mark", stars.transform, typeof(Image)).GetComponent<Image>();

        int Lit() => System.Array.FindAll(stars.marks, m => m.gameObject.activeSelf).Length;

        foreach (var reveal in new[] { UiStarReveal.Pop, UiStarReveal.Wipe })
        {
            stars.reveal = reveal;
            stars.Play(7);  Assert.AreEqual(3, Lit());
            stars.Play(-2); Assert.AreEqual(0, Lit());
            stars.Play(2);  Assert.AreEqual(2, Lit());
            Assert.AreEqual(1f, stars.marks[0].fillAmount);
            Assert.AreEqual(Vector3.one, stars.marks[0].rectTransform.localScale);
        }
    }

    [UnityTest]
    public IEnumerator Stars_Reveal_In_Order_And_End_At_Rest()
    {
        var stars = _scene.Node("stars", _scene.Canvas()).AddComponent<UiStars>();
        stars.delay = 0f; stars.every = .3f; stars.each = .1f;
        stars.marks = new[] { _scene.Node("a", stars.transform, typeof(Image)).GetComponent<Image>(),
                              _scene.Node("b", stars.transform, typeof(Image)).GetComponent<Image>() };

        stars.Play(2);
        yield return UiTestScene.Wait(.15f);
        Assert.AreEqual(0f, stars.marks[1].rectTransform.localScale.x, "the second one waits");

        yield return UiTestScene.Wait(.6f);
        Assert.AreEqual(Vector3.one, stars.marks[1].rectTransform.localScale);
    }

    [UnityTest]
    public IEnumerator A_Zero_Length_Star_Waits_And_Then_Snaps()
    {
        var stars = _scene.Node("stars", _scene.Canvas()).AddComponent<UiStars>();
        stars.reveal = UiStarReveal.Wipe;
        stars.delay = .4f; stars.each = 0f;
        stars.marks = new[] { _scene.Node("a", stars.transform, typeof(Image)).GetComponent<Image>() };

        stars.Play(1);
        yield return UiTestScene.Wait(.2f);
        Assert.AreEqual(0f, stars.marks[0].fillAmount);

        yield return UiTestScene.Wait(.5f);
        Assert.AreEqual(1f, stars.marks[0].fillAmount);
    }

    private UiSwitch Switch(out RectTransform knob, out TextMeshProUGUI label)
    {
        var go = _scene.Node("switch", _scene.Canvas());
        go.SetActive(false);
        var toggle = go.AddComponent<UiSwitch>();
        knob  = (RectTransform)_scene.Node("knob", go.transform).transform;
        label = Text(go.transform);
        toggle.knob  = knob;
        toggle.label = label;
        go.SetActive(true);
        return toggle;
    }

    [UnityTest]
    public IEnumerator Switch_Shows_Its_State_As_Text()
    {
        var toggle = Switch(out _, out var label);
        Assert.AreEqual("Off", label.text);

        toggle.isOn = true;
        yield return null;
        Assert.AreEqual("On", label.text);

        toggle.SetTexts("Sí", "No");
        Assert.AreEqual("Sí", label.text);
    }

    [UnityTest]
    public IEnumerator SetIsOnWithoutNotify_Moves_The_Knob_Without_The_Event()
    {
        var toggle = Switch(out var knob, out _);
        int events = 0;
        toggle.onValueChanged.AddListener(_ => events++);
        Assert.AreEqual(0f, knob.anchorMin.x);

        toggle.SetIsOnWithoutNotify(true);
        yield return UiTestScene.Wait(.5f);

        Assert.AreEqual(1f, knob.anchorMin.x, .001f);
        Assert.AreEqual(1f, knob.anchorMax.x, .001f);
        Assert.AreEqual(1f, knob.pivot.x, .001f);
        Assert.AreEqual(0, events);
    }

    [Test]
    public void Progress_Bar_Clamps_Its_Value()
    {
        var bar = _scene.Node("bar").AddComponent<UiProgressBar>();
        bar.fill = (RectTransform)_scene.Node("fill", bar.transform).transform;

        bar.Set(.25f); Assert.AreEqual(.25f, bar.fill.anchorMax.x);
        bar.Set(4f);   Assert.AreEqual(1f, bar.fill.anchorMax.x);
        bar.Set(-1f);  Assert.AreEqual(0f, bar.fill.anchorMax.x);
    }

    private UiIdleNudge Nudge(UiNudgeKind kind)
    {
        var go = _scene.Node("nudge", _scene.Canvas());
        go.SetActive(false);
        var nudge = go.AddComponent<UiIdleNudge>();
        nudge.kind  = kind;
        nudge.delay = .3f;
        go.SetActive(true);
        return nudge;
    }

    [UnityTest]
    public IEnumerator Nudge_Waits_Again_After_Input()
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var nudge = Nudge(UiNudgeKind.Grow);
        for (int i = 0; i < 3; i++)
        {
            yield return UiTestScene.Wait(.15f);
            Press(keyboard.aKey, queueEventOnly: true);
            yield return null;
            Release(keyboard.aKey, queueEventOnly: true);
            yield return null;
            Assert.AreEqual(Vector3.one, nudge.transform.localScale, "input restarts the wait");
        }

        float largest = 1f;
        for (float end = Time.realtimeSinceStartup + 1f; Time.realtimeSinceStartup < end;)
        {
            yield return null;
            largest = Mathf.Max(largest, nudge.transform.localScale.x);
        }
        Assert.Greater(largest, 1.02f);

        nudge.enabled = false;
        UiTestScene.AssertClose(Vector3.one, nudge.transform.localScale);
    }

    [UnityTest]
    public IEnumerator Nudge_Is_Off_With_Reduced_Motion()
    {
        UiMotionSettings.Reduced = true;
        var nudge = Nudge(UiNudgeKind.Slide);
        var rect = (RectTransform)nudge.transform;
        var rest = rect.anchoredPosition;

        for (float end = Time.realtimeSinceStartup + .9f; Time.realtimeSinceStartup < end;)
        {
            yield return null;
            UiTestScene.AssertClose(rest, rect.anchoredPosition);
        }
    }
}
