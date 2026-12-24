using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ErccDev.Foundation.Input.Joystick;
using ErccDev.Foundation.Input.Shared;
using ErccDev.Foundation.Input.UGUI;

public class VirtualJoystickTests
{
    private static readonly Vector2 Center = new(300f, 300f);

    private GameObject _canvas;
    private GameObject _eventSystem;
    private VirtualJoystick _joystick;
    private VirtualJoystickConfig _config;
    private RectTransform _background;
    private RectTransform _handle;
    private float _radius;   // screen pixels
    private readonly List<string> _log = new();

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        _eventSystem = new GameObject("EventSystem", typeof(EventSystem));
        _canvas = new GameObject("Canvas", typeof(Canvas), typeof(GraphicRaycaster));
        _canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        _config = ScriptableObject.CreateInstance<VirtualJoystickConfig>();
        _radius = _config.radiusPixels * ScreenDpi.Scale;

        // A 4000 px area around the background, so every point used here is inside.
        var area = Rect("Joystick", _canvas.transform, 4000f);
        area.gameObject.SetActive(false);   // wire the fields before Awake
        _background = Rect("Background", area, 200f);
        _handle     = Rect("Handle", _background, 50f);
        _joystick   = area.gameObject.AddComponent<VirtualJoystick>();
        Set("config", _config);
        Set("background", _background);
        Set("handle", _handle);
        area.gameObject.SetActive(true);

        yield return null;   // the canvas is laid out on its first frame
        area.position = Center;

        _log.Clear();
        _joystick.Pressed      += () => _log.Add("pressed");
        _joystick.Released     += () => _log.Add("released");
        _joystick.ValueChanged += _ => _log.Add("value");
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_canvas);
        Object.DestroyImmediate(_eventSystem);
        Object.DestroyImmediate(_config);
    }

    private static RectTransform Rect(string name, Transform parent, float size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(Image)).transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = Vector2.one * size;
        return rect;
    }

    private void Set(string field, object value)
        => typeof(VirtualJoystick).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_joystick, value);

    private static PointerEventData At(Vector2 position, int pointerId = 1)
        => new(EventSystem.current) { position = position, pointerId = pointerId };

    private static void AssertNear(Vector2 expected, Vector2 actual, float tolerance = 0.01f)
        => Assert.Less(Vector2.Distance(expected, actual), tolerance, $"Expected {expected}, got {actual}");

    [UnityTest]
    public IEnumerator Moves_With_No_Config_Assigned()
    {
        var area = Rect("Bare", _canvas.transform, 4000f);
        var joystick = area.gameObject.AddComponent<VirtualJoystick>();
        yield return null;
        area.position = Center;

        joystick.OnPointerDown(At(Center));
        joystick.OnDrag(At(Center + Vector2.right * _radius * 2f));

        Assert.IsNotNull(joystick.Config);
        AssertNear(Vector2.right, joystick.Value);
    }

    [Test]
    public void Half_Radius_Right_Reads_Half_Minus_The_Dead_Zone()
    {
        _joystick.OnPointerDown(At(Center));
        _joystick.OnDrag(At(Center + Vector2.right * _radius * 0.5f));

        AssertNear(new Vector2(0.4f / 0.9f, 0f), _joystick.Value);
        AssertNear(Center + Vector2.right * _radius * 0.5f, _handle.position, 0.5f);
    }

    [Test]
    public void Beyond_The_Radius_Has_Magnitude_One_And_The_Handle_Stays_Inside()
    {
        _joystick.OnPointerDown(At(Center));
        _joystick.OnDrag(At(Center + new Vector2(3f, 4f) * _radius));

        Assert.AreEqual(1f, _joystick.Value.magnitude, 0.01f);
        Assert.AreEqual(_radius, Vector2.Distance(Center, _handle.position), 0.5f);
    }

    [Test]
    public void Horizontal_Axes_Ignore_Y()
    {
        _config.axes = JoystickAxes.Horizontal;
        _joystick.OnPointerDown(At(Center));
        _joystick.OnDrag(At(Center + Vector2.one * _radius));

        Assert.AreEqual(0f, _joystick.Value.y);
        Assert.AreEqual(1f, _joystick.Value.x, 0.01f);
    }

    [Test]
    public void Snaps_To_Eight_Directions()
    {
        _config.snapToEightDirections = true;
        _joystick.OnPointerDown(At(Center));
        _joystick.OnDrag(At(Center + new Vector2(2f, 0.3f) * _radius));

        AssertNear(Vector2.right, _joystick.Value);
    }

    [Test]
    public void Floating_Recenters_The_Background_And_Puts_It_Back()
    {
        _config.mode = JoystickMode.Floating;
        Vector2 press = Center + new Vector2(150f, -80f);

        _joystick.OnPointerDown(At(press));
        Assert.AreEqual(Vector2.zero, _joystick.Value);
        AssertNear(press, _background.position, 0.5f);

        _joystick.OnPointerUp(At(press));
        AssertNear(Center, _background.position, 0.5f);
    }

    [Test]
    public void Dynamic_Follows_The_Finger_Past_The_Radius()
    {
        _config.mode = JoystickMode.Dynamic;
        _joystick.OnPointerDown(At(Center));
        _joystick.OnDrag(At(Center + Vector2.right * _radius * 3f));

        AssertNear(Center + Vector2.right * _radius * 2f, _background.position, 0.5f);

        _joystick.OnDrag(At(Center + Vector2.right * _radius));
        AssertNear(Vector2.left, _joystick.Value);
    }

    [Test]
    public void A_Second_Pointer_Is_Ignored()
    {
        _joystick.OnPointerDown(At(Center, 1));
        _joystick.OnPointerDown(At(Center, 2));
        _joystick.OnDrag(At(Center + Vector2.right * _radius, 2));
        _joystick.OnPointerUp(At(Center, 2));

        Assert.IsTrue(_joystick.IsPressed);
        Assert.AreEqual(Vector2.zero, _joystick.Value);
        CollectionAssert.AreEqual(new[] { "pressed" }, _log);
    }

    [Test]
    public void Release_Resets_The_Value_And_Raises_The_Events()
    {
        _joystick.OnPointerDown(At(Center));
        _joystick.OnDrag(At(Center + Vector2.right * _radius));
        _joystick.OnPointerUp(At(Center + Vector2.right * _radius));

        Assert.AreEqual(Vector2.zero, _joystick.Value);
        Assert.IsFalse(_joystick.IsPressed);
        AssertNear(Center, _handle.position, 0.5f);
        CollectionAssert.AreEqual(new[] { "pressed", "value", "value", "released" }, _log);
    }

    [Test]
    public void Disabling_Releases()
    {
        _joystick.OnPointerDown(At(Center));
        _joystick.OnDrag(At(Center + Vector2.right * _radius));

        _joystick.enabled = false;

        Assert.IsFalse(_joystick.IsPressed);
        Assert.AreEqual(Vector2.zero, _joystick.Value);
        Assert.AreEqual("released", _log[^1]);
    }
}
