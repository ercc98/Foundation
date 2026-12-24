using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Input;
using ErccDev.Foundation.Input.Gamepad;
using ErccDev.Foundation.Input.Pan;
using ErccDev.Foundation.Input.Pinch;
using ErccDev.Foundation.Input.Shared;
using ErccDev.Foundation.Input.Swipe;
using ErccDev.Foundation.Input.Tap;
using ErccDev.Foundation.Input.Touch;
using ErccDev.Foundation.Input.Twist;
using Pad = UnityEngine.InputSystem.Gamepad;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;
using DefaultInputActions = ErccDev.Foundation.Input.Shared.DefaultInputActions;

/// <summary>Every system works when it is added with nothing assigned.</summary>
public class DefaultConfigTests : InputTestFixture
{
    private readonly List<Object> _owned = new();
    private Touchscreen _screen;

    public override void Setup()
    {
        base.Setup();
        DefaultInputActions.ResetForTests();
        _screen = InputSystem.AddDevice<Touchscreen>();
    }

    public override void TearDown()
    {
        for (int i = _owned.Count - 1; i >= 0; i--)
            if (_owned[i] != null) Object.DestroyImmediate(_owned[i]);
        _owned.Clear();

        DefaultInputActions.ResetForTests();
        base.TearDown();
    }

    private T Add<T>() where T : Component
    {
        var go = new GameObject(typeof(T).Name + "_Default");
        _owned.Add(go);
        var system = go.AddComponent<T>();
        PointerActionsFixture.PinDpiScale(system);
        return system;
    }

    private void Drag(Vector2 from, Vector2 to)
    {
        BeginTouch(1, from);
        MoveTouch(1, to);
        EndTouch(1, to);
    }

    [Test]
    public void Swipe_Works_With_Nothing_Assigned()
    {
        var system = Add<SwipeInputSystem>();
        int rights = 0;
        system.SwipeRight += () => rights++;

        Drag(new Vector2(100f, 100f), new Vector2(400f, 100f));

        Assert.AreEqual(1, rights);
    }

    [Test]
    public void Tap_Works_With_Nothing_Assigned()
    {
        var system = Add<TapInputSystem>();
        var taps = new List<Vector2>();
        system.Tapped += taps.Add;

        Drag(new Vector2(100f, 100f), new Vector2(100f, 100f));

        Assert.AreEqual(1, taps.Count);
        Assert.AreEqual(new Vector2(100f, 100f), taps[0]);
    }

    [Test]
    public void Pan_Works_With_Nothing_Assigned()
    {
        var system = Add<PanInputSystem>();
        int started = 0;
        system.PanStarted += () => started++;

        Drag(new Vector2(100f, 100f), new Vector2(300f, 100f));

        Assert.AreEqual(1, started);
    }

    [Test]
    public void Steering_Works_With_Nothing_Assigned()
    {
        var system = Add<SteeringTouchInputSystem>();
        int rights = 0;
        system.MovedRight += () => rights++;

        BeginTouch(1, new Vector2(Screen.width * 0.9f, Screen.height * 0.5f));

        Assert.AreEqual(1, rights);
        EndTouch(1, new Vector2(Screen.width * 0.9f, Screen.height * 0.5f));
    }

    [Test]
    public void Gamepad_Works_With_Nothing_Assigned()
    {
        var pad = InputSystem.AddDevice<Pad>();
        var system = Add<GamepadInputSystem>();
        var pressed = new List<GamepadButton>();
        system.ButtonPressed += pressed.Add;

        Press(pad.buttonSouth);
        Press(pad.startButton);
        Set(pad.leftStick, new Vector2(1f, 0f));
        Set(pad.rightTrigger, 1f);
        Press(pad.dpad.up);

        CollectionAssert.AreEqual(new[] { GamepadButton.South, GamepadButton.Start }, pressed);
        Assert.AreEqual(1f, system.Move.x, 0.01f);
        Assert.AreEqual(1f, system.RightTrigger, 0.01f);
        Assert.IsTrue(system.IsUp);
    }

    [UnityTest]
    public IEnumerator Pinch_Works_With_Nothing_Assigned()
    {
        var system = Add<PinchInputSystem>();
        int started = 0, outs = 0;
        system.PinchStarted += () => started++;
        system.PinchedOut   += () => outs++;

        BeginTouch(1, new Vector2(100f, 100f));
        BeginTouch(2, new Vector2(200f, 100f));
        yield return null;
        MoveTouch(2, new Vector2(400f, 100f));
        yield return null;

        Assert.AreEqual(1, started);
        Assert.Greater(outs, 0);
    }

    [UnityTest]
    public IEnumerator Twist_Works_With_Nothing_Assigned()
    {
        var system = Add<TwistInputSystem>();
        float total = 0f;
        system.Twisted += degrees => total += degrees;

        BeginTouch(1, new Vector2(100f, 100f));
        BeginTouch(2, new Vector2(200f, 100f));
        yield return null;
        MoveTouch(2, new Vector2(100f, 200f));
        yield return null;

        Assert.AreEqual(90f, total, 0.5f);
    }

    [Test]
    public void Assigned_Config_Is_Not_Replaced()
    {
        var config = ScriptableObject.CreateInstance<TapInputConfig>();
        _owned.Add(config);
        var go = new GameObject("Assigned");
        _owned.Add(go);
        go.SetActive(false);
        var system = go.AddComponent<TapInputSystem>();
        system.Config = config;

        LogAssert.Expect(LogType.Warning, new Regex("pointerPosition, pointerPress"));
        go.SetActive(true);

        Assert.AreSame(config, system.Config);
    }

    [Test]
    public void Assigned_Config_Without_Actions_Stays_Inert()
    {
        var config = ScriptableObject.CreateInstance<TapInputConfig>();
        _owned.Add(config);
        var go = new GameObject("Inert");
        _owned.Add(go);
        go.SetActive(false);
        var system = go.AddComponent<TapInputSystem>();
        system.Config = config;
        LogAssert.Expect(LogType.Warning, new Regex("pointerPress"));
        go.SetActive(true);

        int taps = 0;
        system.Tapped += _ => taps++;
        Drag(new Vector2(100f, 100f), new Vector2(100f, 100f));

        Assert.AreEqual(0, taps);
        Assert.IsNull(config.pointerPress, "An assigned asset is never written to.");
    }

    [Test]
    public void Setting_Config_To_Null_Still_Disables()
    {
        var system = Add<TapInputSystem>();
        int taps = 0;
        system.Tapped += _ => taps++;

        system.Config = null;
        Drag(new Vector2(100f, 100f), new Vector2(100f, 100f));

        Assert.AreEqual(0, taps);
        Assert.IsTrue(system.Config == null);
    }

    [Test]
    public void Two_Systems_Share_The_Default_Actions_And_One_Can_Be_Disabled()
    {
        var tap = Add<TapInputSystem>();
        var pan = Add<PanInputSystem>();
        int taps = 0;
        tap.Tapped += _ => taps++;

        Assert.AreSame(tap.Config.pointerPress, pan.Config.pointerPress);

        pan.enabled = false;
        Drag(new Vector2(100f, 100f), new Vector2(100f, 100f));

        Assert.AreEqual(1, taps);
    }

    [Test]
    public void Default_Actions_Are_Rebuilt_After_A_Static_Reset()
    {
        var first = DefaultInputActions.PointerPress;

        DefaultInputActions.ResetForTests();
        var second = DefaultInputActions.PointerPress;

        Assert.AreNotSame(first, second);
        Assert.AreNotSame(first.action.actionMap.asset, second.action.actionMap.asset);
    }

    [UnityTest]
    public IEnumerator Generated_Config_Is_Destroyed_With_The_System()
    {
        var system = Add<PinchInputSystem>();
        var config = system.Config;

        Object.Destroy(system.gameObject);
        yield return null;

        Assert.IsTrue(config == null);
    }
}
