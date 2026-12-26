using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ErccDev.Foundation.Core.Notifications;
using ErccDev.Foundation.UI.Screens;
using ErccDev.Foundation.UI.UGUI;

public class ModeScreenTests
{
    private class FakeNotifications : INotificationService
    {
        public readonly List<NotificationData> sent = new();
        public event System.Action<NotificationData> OnNotification;
        public void Notify(in NotificationData data) { sent.Add(data); OnNotification?.Invoke(data); }
    }

    private readonly ScreenTestScene _scene = new();
    private readonly FakeNotifications _toasts = new();
    private readonly List<string> _played = new(), _requested = new();
    private ModeScreen _screen;
    private ScreenNavigator _navigator;
    private UiCarousel _carousel;
    private RectTransform _content;
    private bool _reduced;

    [SetUp]
    public void SetUp()
    {
        _reduced = UiMotionSettings.Reduced;
        UiMotionSettings.Reduced = true;
        _toasts.sent.Clear();
        _played.Clear();
        _requested.Clear();
        NotificationService.SetDefault(_toasts);

        var canvas = _scene.Canvas();
        _navigator = _scene.Node("navigator").AddComponent<ScreenNavigator>();

        var go = _scene.Node("modes", canvas);
        go.SetActive(false);
        _screen = go.AddComponent<ModeScreen>();

        var view = (RectTransform)_scene.Node("carousel", go.transform).transform;
        view.sizeDelta = new Vector2(360f, 400f);
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        _content = (RectTransform)_scene.Node("content", view).transform;
        scroll.content = _content;
        _carousel = view.gameObject.AddComponent<UiCarousel>();

        _screen.carousel = _carousel;
        _screen.card     = Card(true);
        _screen.main     = _scene.Button(go.transform);
        _screen.popup    = Popup(canvas);

        _screen.Bind(_navigator);
        _screen.Played          += _played.Add;
        _screen.UnlockRequested += _requested.Add;
        _navigator.Push(_screen);
    }

    [TearDown]
    public void TearDown()
    {
        NotificationService.ClearDefault(_toasts);
        UiMotionSettings.Reduced = _reduced;
        _scene.Clear();
    }

    private ModeCard Card(bool withImage)
    {
        var go = _scene.Node("card");
        go.SetActive(false);
        ((RectTransform)go.transform).sizeDelta = new Vector2(236f, 300f);
        var card = go.AddComponent<ModeCard>();
        card.title = _scene.Text(go.transform, "title");
        card.text  = _scene.Text(go.transform, "text");
        card.how   = _scene.Text(go.transform, "how");
        card.price = _scene.Text(go.transform, "price");
        card.chip     = _scene.Node("chip", go.transform);
        card.lockMark = _scene.Node("lock", go.transform);
        if (withImage) card.art = _scene.Image(go.transform, "art");
        else card.shape = _scene.Node("shape", go.transform).AddComponent<UiShape>();
        return card;
    }

    private UiPopup Popup(RectTransform canvas)
    {
        var go = _scene.Node("popup", canvas);
        go.SetActive(false);
        var popup = go.AddComponent<UiPopup>();
        popup.left  = _scene.Button(go.transform);
        popup.right = _scene.Button(go.transform);
        return popup;
    }

    private List<ModeInfo> Modes() => new()
    {
        new ModeInfo { id = "race",  title = "Race",  text = "Run", state = ModeState.Open, art = _scene.Sprite() },
        new ModeInfo { id = "drift", title = "Drift", how = "Buy it", state = ModeState.Purchasable, cost = 300 },
        new ModeInfo { id = "night", title = "Night", how = "Win 3 races", state = ModeState.Locked, cost = 500 }
    };

    private ModeCard CardAt(int index) => _content.GetChild(index).GetComponent<ModeCard>();

    private void Main() => _screen.main.OnSubmit(null);

    [UnityTest]
    public IEnumerator Main_Button_Follows_The_Centred_Mode()
    {
        _screen.Show(Modes());
        yield return null;
        Assert.AreEqual("Play", _screen.main.label.text);
        Main();
        CollectionAssert.AreEqual(new[] { "race" }, _played);

        _carousel.Go(1, true);
        Assert.AreEqual("Unlock", _screen.main.label.text);
        Assert.IsFalse(_screen.main.Locked);

        _carousel.Go(2, true);
        Assert.AreEqual("Locked", _screen.main.label.text);
        Assert.IsTrue(_screen.main.Locked);
    }

    [UnityTest]
    public IEnumerator Purchase_Needs_Confirmation_And_Is_Requested_Once()
    {
        _screen.Show(Modes(), "drift");
        yield return null;

        Main();
        Main();
        Assert.AreSame(_screen.popup, _navigator.Current);
        Assert.IsEmpty(_requested);

        _screen.popup.right.onClick.Invoke();
        _screen.popup.right.onClick.Invoke();

        CollectionAssert.AreEqual(new[] { "drift" }, _requested);
        Assert.AreEqual("Unlock", _screen.main.label.text, "nothing changes until the game says so");
    }

    [UnityTest]
    public IEnumerator Refusing_The_Question_Requests_Nothing()
    {
        _screen.Show(Modes(), "drift");
        yield return null;

        Main();
        _screen.popup.left.onClick.Invoke();

        Assert.IsEmpty(_requested);
    }

    [UnityTest]
    public IEnumerator A_Mode_Opened_While_Asking_Is_Not_Requested()
    {
        _screen.Show(Modes(), "drift");
        yield return null;
        Main();

        var drift = Modes()[1];
        drift.state = ModeState.Open;
        _screen.Set(drift);
        _screen.popup.right.onClick.Invoke();

        Assert.IsEmpty(_requested);
    }

    [UnityTest]
    public IEnumerator A_Mode_Locked_While_Asking_Is_Not_Requested()
    {
        _screen.Show(Modes(), "drift");
        yield return null;
        Main();

        var drift = Modes()[1];
        drift.state = ModeState.Locked;
        _screen.Set(drift);
        _screen.popup.right.onClick.Invoke();

        Assert.IsEmpty(_requested);
    }

    [UnityTest]
    public IEnumerator Locked_Mode_Explains_And_Does_Not_Play()
    {
        _screen.Show(Modes(), "night");
        yield return null;

        Main();

        Assert.IsEmpty(_played);
        Assert.IsEmpty(_requested);
        Assert.AreEqual("Win 3 races", _toasts.sent[0].Message);
    }

    [UnityTest]
    public IEnumerator Set_Updates_One_Card_And_Keeps_The_Position()
    {
        _screen.Show(Modes(), "drift");
        yield return null;
        Assert.AreEqual("300", CardAt(1).price.text);

        var drift = Modes()[1];
        drift.state = ModeState.Open;
        drift.text  = "Slide";
        _screen.Set(drift);

        Assert.AreEqual(1, _carousel.Index);
        Assert.AreEqual("Play", _screen.main.label.text);
        Assert.AreEqual("Slide", CardAt(1).text.text);
        Assert.IsFalse(CardAt(1).chip.activeSelf);
    }

    [Test]
    public void A_Card_Shows_What_Its_State_Needs()
    {
        _screen.Show(Modes());

        Assert.IsFalse(CardAt(0).chip.activeSelf);
        Assert.IsFalse(CardAt(1).lockMark.activeSelf);
        Assert.IsTrue(CardAt(2).lockMark.activeSelf);
        Assert.AreEqual("500", CardAt(2).price.text, "a price that cannot be paid stays visible");
        Assert.IsFalse(CardAt(2).text.gameObject.activeSelf);
    }

    [Test]
    public void Card_Fills_An_Image_Or_A_Shape([Values] bool image)
    {
        _screen.card = Card(image);
        var modes = Modes();

        _screen.Show(modes);

        var card = CardAt(0);
        Assert.AreSame(modes[0].art, image ? card.art.sprite : card.shape.Art);
    }

    [Test]
    public void Opens_On_The_Selected_Mode()
    {
        _screen.Show(Modes(), "night");

        Assert.AreEqual(2, _carousel.Index);
    }

    [Test]
    public void Unknown_Selected_Id_Opens_The_First()
    {
        _screen.Show(Modes(), "nope");

        Assert.AreEqual(0, _carousel.Index);
    }

    [Test]
    public void No_Modes_Leave_Only_The_Rest_Of_The_Screen()
    {
        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("no modes"));

        _screen.Show(new List<ModeInfo>());

        Assert.IsFalse(_screen.main.gameObject.activeSelf);
        Assert.IsFalse(_carousel.gameObject.activeSelf);
    }
}
