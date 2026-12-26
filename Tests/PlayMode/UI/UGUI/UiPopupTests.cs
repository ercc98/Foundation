using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;

public class UiPopupTests
{
    private readonly UiTestScene _scene = new();
    private readonly List<UiPopupResult> _answers = new();
    private ScreenNavigator _navigator;
    private RectTransform _canvas;
    private UiScreen _home;
    private UiPopup _popup;
    private EventSystem _events;

    [SetUp]
    public void SetUp()
    {
        _answers.Clear();
        _events    = _scene.Track(new GameObject("events")).AddComponent<EventSystem>();
        _canvas    = _scene.Canvas();
        _navigator = _scene.Node("navigator").AddComponent<ScreenNavigator>();
        _home      = _scene.Node("home", _canvas).AddComponent<UiScreen>();
        _navigator.Push(_home);

        var go = _scene.Node("popup", _canvas);
        go.SetActive(false);
        _popup       = go.AddComponent<UiPopup>();
        _popup.title = _scene.Node("title", go.transform).AddComponent<TextMeshProUGUI>();
        _popup.body  = _scene.Node("body", go.transform).AddComponent<TextMeshProUGUI>();
        _popup.art   = _scene.Node("art", go.transform, typeof(Image)).GetComponent<Image>();
        _popup.left  = Button(go.transform);
        _popup.right = Button(go.transform);
    }

    [TearDown] public void TearDown() => _scene.Clear();

    private class StubbornPopup : UiPopup
    {
        protected internal override bool OnBack() => true;
    }

    [Test]
    public void Buttons_Close_A_Popup_That_Refuses_Back()
    {
        var go = _scene.Node("stubborn", _canvas);
        go.SetActive(false);
        var popup = go.AddComponent<StubbornPopup>();
        popup.right      = Button(go.transform);
        popup.backTarget = _popup;
        popup.Ask(_navigator, new UiPopupContent { right = "Ok" }, _answers.Add);

        _navigator.Back();
        Assert.AreSame(popup, _navigator.Current, "Back is refused");

        Tap(popup.right);

        CollectionAssert.AreEqual(new[] { UiPopupResult.Right }, _answers);
        Assert.AreSame(_home, _navigator.Current);
    }

    /// <summary>A game's own navigator: it only has the public interface to work with.</summary>
    private class OwnNavigator : IScreenNavigator
    {
        private readonly List<UiScreen> _stack = new();

        public UiScreen Current => _stack.Count > 0 ? _stack[^1] : null;
        public int Depth => _stack.Count;
        public event System.Action<UiScreen> Changed;

        public void Push(UiScreen screen)  { _stack.Add(screen); screen.gameObject.SetActive(true); Changed?.Invoke(Current); }
        public void Reset(UiScreen root)   { _stack.Clear(); _stack.Add(root); Changed?.Invoke(Current); }

        public bool Refuses;

        public bool Back()
        {
            if (Refuses || _stack.Count == 0) return false;
            Current.gameObject.SetActive(false);
            _stack.RemoveAt(_stack.Count - 1);
            Changed?.Invoke(Current);
            return true;
        }
    }

    [Test]
    public void A_Custom_Navigator_Gets_The_Answer()
    {
        var navigator = new OwnNavigator();
        navigator.Push(_home);
        var content = new UiPopupContent { left = "No", right = "Yes" };

        _popup.Ask(navigator, content, _answers.Add);
        Tap(_popup.right);
        _popup.Ask(navigator, content, _answers.Add);
        navigator.Back();

        CollectionAssert.AreEqual(new[] { UiPopupResult.Right, UiPopupResult.Dismissed }, _answers);

        _popup.Ask(navigator, content, _answers.Add);
        navigator.Push(_home);
        Assert.AreEqual(2, _answers.Count, "covered is not closed");
        navigator.Reset(_home);
        Assert.AreEqual(3, _answers.Count);
    }

    [Test]
    public void A_Refused_Choice_Is_Not_Reported_Later()
    {
        var navigator = new OwnNavigator();
        navigator.Push(_home);
        _popup.Ask(navigator, new UiPopupContent { right = "Yes" }, _answers.Add);

        navigator.Refuses = true;
        Tap(_popup.right);
        CollectionAssert.IsEmpty(_answers);

        navigator.Reset(_home);
        CollectionAssert.AreEqual(new[] { UiPopupResult.Dismissed }, _answers);
    }

    private UiButton Button(Transform parent)
    {
        var button = _scene.Node("button", parent).AddComponent<UiButton>();
        button.label = _scene.Node("label", button.transform).AddComponent<TextMeshProUGUI>();
        return button;
    }

    private void Ask(string left = "No", string right = "Yes")
        => _popup.Ask(_navigator, new UiPopupContent { title = "Quit?", body = "Progress is lost.", left = left, right = right,
                                                       leftKind = UiButtonKind.Leave, rightKind = UiButtonKind.Advance }, _answers.Add);

    private void Tap(UiButton button) => button.OnPointerClick(new PointerEventData(_events));

    [Test]
    public void It_Shows_Its_Content_Over_The_Screen()
    {
        Ask();

        Assert.IsTrue(_popup.IsOverlay);
        Assert.AreSame(_popup, _navigator.Current);
        Assert.IsTrue(_home.gameObject.activeSelf);
        Assert.AreEqual("Quit?", _popup.title.text);
        Assert.AreEqual("Progress is lost.", _popup.body.text);
        Assert.AreEqual("No", _popup.left.label.text);
        Assert.AreEqual("Yes", _popup.right.label.text);
        Assert.AreEqual(UiButtonKind.Leave, _popup.left.Kind);
        Assert.IsFalse(_popup.art.gameObject.activeSelf, "no art");
    }

    [Test]
    public void Answers_Exactly_Once()
    {
        Ask();

        Tap(_popup.right);
        Tap(_popup.right);
        Tap(_popup.left);

        CollectionAssert.AreEqual(new[] { UiPopupResult.Right }, _answers);
        Assert.AreSame(_home, _navigator.Current);
    }

    [Test]
    public void Back_Answers_Dismissed()
    {
        Ask();

        _navigator.Back();

        CollectionAssert.AreEqual(new[] { UiPopupResult.Dismissed }, _answers);
        Assert.AreSame(_home, _navigator.Current);
    }

    [UnityTest]
    public IEnumerator Answer_Can_Ask_Again()
    {
        var content = new UiPopupContent { title = "Sure?", left = "No", right = "Yes" };
        _popup.Ask(_navigator, content, first =>
        {
            _answers.Add(first);
            _popup.Ask(_navigator, content, _answers.Add);
        });

        Tap(_popup.left);
        Assert.AreSame(_popup, _navigator.Current);
        yield return UiTestScene.Wait(.5f);
        Assert.IsTrue(_popup.gameObject.activeSelf, "the exit of the first one was cancelled");

        Tap(_popup.right);
        CollectionAssert.AreEqual(new[] { UiPopupResult.Left, UiPopupResult.Right }, _answers);
    }

    [Test]
    public void Empty_Left_Label_Hides_The_Left_Button()
    {
        Ask(left: "");

        Assert.IsFalse(_popup.left.gameObject.activeSelf);
        Assert.IsTrue(_popup.right.gameObject.activeSelf);
    }

    [Test]
    public void Resetting_The_Navigator_Answers_Dismissed()
    {
        Ask();

        _navigator.Reset(_home);

        CollectionAssert.AreEqual(new[] { UiPopupResult.Dismissed }, _answers);
    }

    [Test]
    public void A_Second_Question_While_Open_Is_Dismissed_At_Once()
    {
        Ask();
        var second = new List<UiPopupResult>();
        LogAssert.Expect(LogType.Warning, "[UI] popup is already asking; the new question is dismissed.");

        _popup.Ask(_navigator, new UiPopupContent { title = "Other" }, second.Add);

        CollectionAssert.AreEqual(new[] { UiPopupResult.Dismissed }, second);
        CollectionAssert.IsEmpty(_answers);
        Assert.AreEqual("Quit?", _popup.title.text);
    }
}
