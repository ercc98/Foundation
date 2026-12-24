using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ErccDev.Foundation.Input.Devices;
using ErccDev.Foundation.Input.Gamepad;
using ErccDev.Foundation.Input.UGUI;
using Pad = UnityEngine.InputSystem.Gamepad;

/// <summary>A canvas with buttons and a joystick, driven through their pointer handlers.</summary>
public abstract class TouchControlsFixture : InputTestFixture
{
    protected static readonly Vector2 Center = new(300f, 300f);

    private readonly List<Object> _owned = new();
    private GameObject _canvas;

    public override void Setup()
    {
        base.Setup();
        ActiveInputDevice.ResetForTests();
        Own(new GameObject("EventSystem", typeof(EventSystem)));
        _canvas = Own(new GameObject("Canvas", typeof(Canvas), typeof(GraphicRaycaster)));
        _canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
    }

    public override void TearDown()
    {
        for (int i = _owned.Count - 1; i >= 0; i--)
            if (_owned[i] != null) Object.DestroyImmediate(_owned[i]);
        _owned.Clear();

        ActiveInputDevice.ResetForTests();
        base.TearDown();
    }

    protected GameObject Own(GameObject go)
    {
        _owned.Add(go);
        return go;
    }

    protected RectTransform Rect(string name, float size, Transform parent = null)
    {
        var rect = (RectTransform)new GameObject(name, typeof(Image)).transform;
        rect.SetParent(parent != null ? parent : _canvas.transform, false);
        rect.sizeDelta = Vector2.one * size;
        rect.position  = Center;
        return rect;
    }

    protected static PointerEventData At(Vector2 position, int pointerId = 1)
        => new(EventSystem.current) { position = position, pointerId = pointerId };

    protected static void Set(object target, string field, object value)
        => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
}

public class TouchButtonTests : TouchControlsFixture
{
    private TouchButton _button;
    private readonly List<string> _log = new();

    public override void Setup()
    {
        base.Setup();
        _button = Rect("Button", 100f).gameObject.AddComponent<TouchButton>();
        _log.Clear();
        _button.Pressed  += () => _log.Add("Pressed");
        _button.Released += () => _log.Add("Released");
        _button.onClicked.AddListener(() => _log.Add("clicked"));
    }

    [UnityTest]
    public IEnumerator Release_Inside_Is_A_Click()
    {
        yield return null;
        _button.OnPointerDown(At(Center));
        Assert.IsTrue(_button.IsPressed);

        _button.OnPointerUp(At(Center));

        CollectionAssert.AreEqual(new[] { "Pressed", "Released", "clicked" }, _log);
    }

    [UnityTest]
    public IEnumerator Release_Outside_Is_Not_A_Click()
    {
        yield return null;
        _button.OnPointerDown(At(Center));

        _button.OnPointerUp(At(Center + new Vector2(500f, 0f)));

        CollectionAssert.AreEqual(new[] { "Pressed", "Released" }, _log);
    }

    [Test]
    public void A_Second_Finger_Is_Ignored()
    {
        _button.OnPointerDown(At(Center, 1));
        _button.OnPointerDown(At(Center, 2));
        _button.OnPointerUp(At(Center, 2));

        Assert.IsTrue(_button.IsPressed);
        CollectionAssert.AreEqual(new[] { "Pressed" }, _log);
    }

    [Test]
    public void Disabling_Releases_Without_A_Click()
    {
        _button.OnPointerDown(At(Center));

        _button.enabled = false;

        Assert.IsFalse(_button.IsPressed);
        CollectionAssert.AreEqual(new[] { "Pressed", "Released" }, _log);
    }
}

public class TouchGamepadInputTests : TouchControlsFixture
{
    private TouchGamepadInput _input;
    private VirtualJoystick _move;
    private TouchButton _a;
    private TouchButton _b;
    private readonly List<string> _log = new();

    public override void Setup()
    {
        base.Setup();

        _move = Rect("Move", 4000f).gameObject.AddComponent<VirtualJoystick>();
        _a    = Rect("A", 100f).gameObject.AddComponent<TouchButton>();
        _b    = Rect("B", 100f).gameObject.AddComponent<TouchButton>();

        var go = Own(new GameObject("Merged"));
        go.SetActive(false);
        _input = go.AddComponent<TouchGamepadInput>();
        Set(_input, "move", _move);
        Set(_input, "buttons", new List<TouchGamepadInput.ButtonBinding>
        {
            new() { button = _a, role = GamepadButton.South },
            new() { button = _b, role = GamepadButton.South },
        });
        go.SetActive(true);

        _log.Clear();
        _input.ButtonPressed  += role => _log.Add("down " + role);
        _input.ButtonReleased += role => _log.Add("up " + role);
    }

    [Test]
    public void The_Larger_Stick_Wins()
    {
        var pad = InputSystem.AddDevice<Pad>();

        Set(pad.leftStick, new Vector2(0f, 0.5f));
        Assert.Greater(_input.Move.y, 0.3f);

        _move.OnPointerDown(At(Center));
        _move.OnDrag(At(Center + Vector2.right * 2000f));

        Assert.AreEqual(1f, _input.Move.x, 0.01f);
        _move.OnPointerUp(At(Center));
        Assert.AreEqual(0f, _input.Move.x, 0.01f);
        Assert.Greater(_input.Move.y, 0.3f);
    }

    [Test]
    public void Overlapping_Presses_Give_One_Press_And_One_Release()
    {
        var pad = InputSystem.AddDevice<Pad>();

        _a.OnPointerDown(At(Center, 1));
        Press(pad.buttonSouth);
        _b.OnPointerDown(At(Center, 2));
        _a.OnPointerUp(At(Center, 1));
        Release(pad.buttonSouth);
        Assert.IsTrue(_input.IsPressed(GamepadButton.South));
        _b.OnPointerUp(At(Center, 2));

        CollectionAssert.AreEqual(new[] { "down South", "up South" }, _log);
        Assert.IsFalse(_input.IsPressed(GamepadButton.South));
    }

    [Test]
    public void It_Adds_The_Gamepad_System_It_Needs()
    {
        Assert.IsNotNull(_input.GetComponent<GamepadInputSystem>());
        Assert.IsFalse(_input.IsConnected);
    }

    // The Input System's own on-screen controls create a virtual pad.
    [Test]
    public void IsConnected_Means_A_Real_Pad_Even_Next_To_A_Virtual_One()
    {
        var real = InputSystem.AddDevice<Pad>();
        Assert.IsTrue(_input.IsConnected);

        var go = Own(new GameObject("OnScreen"));
        go.SetActive(false);
        go.AddComponent<OnScreenButton>().controlPath = "<Gamepad>/buttonSouth";
        go.SetActive(true);
        Assert.AreEqual(2, Pad.all.Count);
        Assert.IsTrue(_input.IsConnected);

        InputSystem.RemoveDevice(real);

        Assert.AreEqual(1, Pad.all.Count);
        Assert.IsFalse(_input.IsConnected);
    }

    [Test]
    public void Enabling_Again_Reads_What_Is_Still_Held()
    {
        var pad = InputSystem.AddDevice<Pad>();
        _a.OnPointerDown(At(Center));
        _move.OnPointerDown(At(Center));
        _move.OnDrag(At(Center + Vector2.right * 2000f));
        _input.enabled = false;
        _log.Clear();

        _input.enabled = true;

        CollectionAssert.AreEqual(new[] { "down South" }, _log);
        Assert.AreEqual(1f, _input.Move.x, 0.01f);
    }

    [Test]
    public void Disabling_Releases_What_Is_Held()
    {
        _a.OnPointerDown(At(Center));

        _input.enabled = false;

        CollectionAssert.AreEqual(new[] { "down South", "up South" }, _log);
    }
}

public class TouchControlsVisibilityTests : TouchControlsFixture
{
    [Test]
    public void Hiding_While_The_Stick_Is_Held_Releases_It()
    {
        var root = Own(new GameObject("Root"));
        var controls = Rect("Controls", 100f).gameObject;
        var stick    = Rect("Stick", 4000f, controls.transform).gameObject.AddComponent<VirtualJoystick>();

        root.SetActive(false);
        var visibility = root.AddComponent<TouchControlsVisibility>();
        Set(visibility, "controls", controls);
        root.SetActive(true);
        var pad = InputSystem.AddDevice<Pad>();   // connecting it alone changes nothing
        InputSystem.Update();
        Assert.IsTrue(controls.activeSelf);

        int released = 0;
        stick.Released += () => released++;
        stick.OnPointerDown(At(Center));
        stick.OnDrag(At(Center + Vector2.right * 2000f));
        Assert.IsTrue(stick.IsPressed);

        Press(pad.buttonSouth);

        Assert.IsFalse(controls.activeSelf);
        Assert.AreEqual(1, released);
        Assert.AreEqual(Vector2.zero, stick.Value);

        Release(pad.buttonSouth);
        var screen = InputSystem.AddDevice<Touchscreen>();
        BeginTouch(1, new Vector2(10f, 10f), screen: screen);

        Assert.IsTrue(controls.activeSelf);
    }
}
