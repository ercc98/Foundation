using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;

public class ScreenNavigatorTests : InputTestFixture
{
    private class Screen : UiScreen
    {
        public int Shown, Hidden;
        protected internal override void OnShown()  => Shown++;
        protected internal override void OnHidden() => Hidden++;
    }

    private readonly UiTestScene _scene = new();
    private ScreenNavigator _navigator;
    private RectTransform _canvas;
    private bool _reduced;

    public override void Setup()
    {
        base.Setup();
        _reduced = UiMotionSettings.Reduced;
        UiMotionSettings.Reduced = false;
        _canvas    = _scene.Canvas();
        _navigator = _scene.Node("navigator").AddComponent<ScreenNavigator>();
    }

    public override void TearDown()
    {
        Time.timeScale = 1f;
        UiMotionSettings.Reduced = _reduced;
        _scene.Clear();
        base.TearDown();
    }

    private Screen New(string name, bool overlay = false)
    {
        var go = _scene.Node(name, _canvas);
        go.SetActive(false);
        var screen = go.AddComponent<Screen>();
        screen.isOverlay = overlay;
        return screen;
    }

    private static CanvasGroup Group(UiScreen screen) => screen.GetComponent<CanvasGroup>();
    private static IEnumerator Settle() => UiTestScene.Wait(.5f);

    [UnityTest]
    public IEnumerator Back_Waits_While_The_Input_Is_Held()
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        _navigator.Push(New("home"));
        _navigator.Push(New("next"));
        yield return null;

        ScreenNavigator.InputHolds++;
        try
        {
            Press(keyboard.escapeKey, queueEventOnly: true);
            yield return null;
            yield return null;
            Assert.AreEqual(2, _navigator.Depth);
        }
        finally { ScreenNavigator.InputHolds--; }
    }

    [Test]
    public void Push_Twice_In_A_Frame_Adds_One_Screen()
    {
        var home = New("home");
        int changes = 0;
        _navigator.Changed += _ => changes++;

        _navigator.Push(home);
        _navigator.Push(home);

        Assert.AreEqual(1, _navigator.Depth);
        Assert.AreEqual(1, changes);
        Assert.AreEqual(1, home.Shown);
        Assert.IsTrue(home.gameObject.activeSelf);
    }

    [UnityTest]
    public IEnumerator Overlay_Keeps_The_Screen_Below_Visible_But_Blocked()
    {
        var home = New("home");
        var pause = New("pause", overlay: true);
        _navigator.Push(home);
        _navigator.Push(pause);
        yield return Settle();

        Assert.IsTrue(home.gameObject.activeSelf);
        Assert.IsFalse(Group(home).blocksRaycasts);
        Assert.IsTrue(Group(pause).blocksRaycasts);
        Assert.Greater(pause.transform.GetSiblingIndex(), home.transform.GetSiblingIndex());

        _navigator.Back();
        yield return Settle();

        Assert.IsTrue(Group(home).blocksRaycasts);
        Assert.IsTrue(Group(home).interactable);
        Assert.IsFalse(pause.gameObject.activeSelf);
    }

    [UnityTest]
    public IEnumerator A_Screen_Uncovered_By_An_Overlay_Does_Not_Enter_Again()
    {
        var home = New("home");
        var piece = _scene.Node("piece", home.transform).AddComponent<UiEntrance>();
        _navigator.Push(home);
        yield return Settle();

        _navigator.Push(New("pause", overlay: true));
        _navigator.Back();

        Assert.AreEqual(1, home.Shown);
        Assert.AreEqual(1f, piece.GetComponent<CanvasGroup>().alpha);
    }

    [Test]
    public void Entering_Plays_The_Entrances()
    {
        var home = New("home");
        var piece = _scene.Node("piece", home.transform).AddComponent<UiEntrance>();

        _navigator.Push(home);

        Assert.AreEqual(0f, piece.GetComponent<CanvasGroup>().alpha);
    }

    [UnityTest]
    public IEnumerator Leaving_Screen_Blocks_No_Touches()
    {
        var home = New("home");
        var next = New("next");
        _navigator.Push(home);
        _navigator.Push(next);

        Assert.IsFalse(Group(home).blocksRaycasts);
        Assert.IsTrue(home.gameObject.activeSelf, "still animating");
        Assert.AreEqual(1, home.Hidden);
        yield return Settle();

        Assert.IsFalse(home.gameObject.activeSelf);
        Assert.AreEqual(1f, Group(home).alpha);
        UiTestScene.AssertClose(Vector3.one, home.transform.localScale);
    }

    [Test]
    public void Pushing_A_Screen_Of_The_Stack_Closes_Those_Above()
    {
        var home = New("home");
        _navigator.Push(home);
        _navigator.Push(New("a"));
        _navigator.Push(New("b"));

        _navigator.Push(home);

        Assert.AreSame(home, _navigator.Current);
        Assert.AreEqual(1, _navigator.Depth);
    }

    [Test]
    public void Back_Uses_The_Back_Target()
    {
        var hud = New("hud");
        var pause = New("pause", overlay: true);
        hud.backTarget = pause;
        _navigator.Push(hud);

        Assert.IsTrue(_navigator.Back());
        Assert.AreSame(pause, _navigator.Current);
        Assert.AreEqual(2, _navigator.Depth);

        Assert.IsTrue(_navigator.Back());
        Assert.AreSame(hud, _navigator.Current);
    }

    [Test]
    public void Back_At_Root_Raises_The_Event_And_Keeps_The_Screen()
    {
        var home = New("home");
        int raised = 0;
        _navigator.onBackAtRoot.AddListener(() => raised++);
        _navigator.Push(home);

        Assert.IsFalse(_navigator.Back());

        Assert.AreEqual(1, raised);
        Assert.AreSame(home, _navigator.Current);
        Assert.IsTrue(home.gameObject.activeSelf);
    }

    [UnityTest]
    public IEnumerator Escape_Closes_One_Level_Per_Press()
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var gamepad  = InputSystem.AddDevice<Gamepad>();
        var home = New("home");
        _navigator.Push(home);
        _navigator.Push(New("a"));
        _navigator.Push(New("b"));
        _navigator.Push(New("c"));
        yield return null;

        Press(keyboard.escapeKey, queueEventOnly: true);
        Press(gamepad.buttonEast, queueEventOnly: true);
        yield return null;
        yield return null;
        Assert.AreEqual(3, _navigator.Depth, "one per frame, and holding repeats nothing");

        Release(keyboard.escapeKey, queueEventOnly: true);
        Release(gamepad.buttonEast, queueEventOnly: true);
        yield return null;
        Press(gamepad.buttonEast, queueEventOnly: true);
        yield return null;
        Assert.AreEqual(2, _navigator.Depth);
    }

    [UnityTest]
    public IEnumerator The_First_Selectable_Is_Selected_Only_With_A_Gamepad_Or_Keyboard()
    {
        var events  = _scene.Track(new GameObject("events")).AddComponent<EventSystem>();
        var gamepad = InputSystem.AddDevice<Gamepad>();
        var home = New("home");
        home.firstSelected = _scene.Node("button", home.transform).AddComponent<Button>();
        _navigator.Push(home);
        yield return null;
        Assert.IsNull(events.currentSelectedGameObject);

        Press(gamepad.dpad.down, queueEventOnly: true);
        yield return null;
        yield return null;

        Assert.AreSame(home.firstSelected.gameObject, events.currentSelectedGameObject);
    }

    [UnityTest]
    public IEnumerator Back_During_An_Animation_Leaves_One_Active_Screen()
    {
        var home = New("home");
        var next = New("next");
        _navigator.Push(home);
        _navigator.Push(next);
        yield return null;
        _navigator.Back();
        yield return Settle();

        Assert.IsTrue(home.gameObject.activeSelf);
        Assert.IsFalse(next.gameObject.activeSelf);
        Assert.IsTrue(Group(home).blocksRaycasts);
        Assert.AreEqual(1f, Group(home).alpha);
    }

    [UnityTest]
    public IEnumerator Works_With_TimeScale_Zero()
    {
        Time.timeScale = 0f;
        var home = New("home");
        var next = New("next");
        _navigator.Push(home);
        _navigator.Push(next);
        yield return Settle();

        Assert.IsFalse(home.gameObject.activeSelf);
        Assert.IsTrue(Group(next).blocksRaycasts);
    }

    [UnityTest]
    public IEnumerator Destroyed_Screen_Is_Skipped()
    {
        var home = New("home");
        var a = New("a");
        var b = New("b");
        _navigator.Push(home);
        _navigator.Push(a);
        _navigator.Push(b);
        Object.DestroyImmediate(a.gameObject);
        Object.DestroyImmediate(b.gameObject);

        Assert.AreSame(home, _navigator.Current);
        Assert.AreEqual(1, _navigator.Depth);
        yield return null;

        Assert.IsTrue(home.gameObject.activeSelf);
        Assert.IsTrue(Group(home).blocksRaycasts);
    }

    [UnityTest]
    public IEnumerator An_Exit_Cut_By_A_Disabled_Parent_Does_Not_Come_Back()
    {
        var home = New("home");
        var next = New("next");
        _navigator.Push(home);
        _navigator.Push(next);

        _canvas.gameObject.SetActive(false);
        _canvas.gameObject.SetActive(true);
        yield return Settle();

        Assert.IsFalse(home.gameObject.activeSelf);
        Assert.AreEqual(1f, Group(home).alpha);
        Assert.IsTrue(next.gameObject.activeSelf);
    }

    [Test]
    public void Navigating_To_The_Screen_Under_A_Destroyed_One_Shows_It()
    {
        UiMotionSettings.Reduced = true;
        var home = New("home");
        var a = New("a");
        _navigator.Push(home);
        _navigator.Push(a);
        Object.DestroyImmediate(a.gameObject);

        _navigator.Push(home);

        Assert.IsTrue(home.gameObject.activeSelf);
        Assert.IsTrue(Group(home).blocksRaycasts);
    }

    [UnityTest]
    public IEnumerator The_First_Screen_Goes_Under_An_Overlay_Opened_Before_Start()
    {
        var home = New("home");
        var popup = New("popup", overlay: true);
        var go = _scene.Node("late");
        go.SetActive(false);
        var navigator = go.AddComponent<ScreenNavigator>();
        navigator.first = home;
        go.SetActive(true);
        navigator.Push(popup);
        yield return null;

        Assert.AreEqual(2, navigator.Depth);
        Assert.AreSame(popup, navigator.Current);
        Assert.IsTrue(home.gameObject.activeSelf);
    }

    [Test]
    public void Reset_Leaves_Only_The_Root()
    {
        UiMotionSettings.Reduced = true;
        var home = New("home");
        var a = New("a");
        _navigator.Push(a);
        _navigator.Push(New("b", overlay: true));

        _navigator.Reset(home);

        Assert.AreSame(home, _navigator.Current);
        Assert.AreEqual(1, _navigator.Depth);
        Assert.IsFalse(a.gameObject.activeSelf);
    }
}
